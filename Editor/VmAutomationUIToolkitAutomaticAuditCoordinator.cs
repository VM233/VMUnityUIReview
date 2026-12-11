#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace VMUnityAutomation.Editor
{
    [InitializeOnLoad]
    internal static class VmAutomationUIToolkitAutomaticAuditCoordinator
    {
        private static readonly HashSet<string> PendingUss =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> PendingUxml =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> PendingUiPrefabs =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> PendingMigrations =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static bool pendingStyleGraphChange;
        private static readonly Dictionary<string, string> LastFingerprints =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> LastMigrationFingerprints =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly AutomaticAuditState UssState = new AutomaticAuditState();
        private static readonly AutomaticAuditState UxmlState = new AutomaticAuditState();

        private static double auditNotBefore;
        private static double settingsCheckNotBefore;
        private static bool automaticEnabled;
        private static VmAutomationUxmlPrefabImpactIndex prefabImpacts;

        static VmAutomationUIToolkitAutomaticAuditCoordinator()
        {
            if (!VmAutomationEditorProcess.OwnsAutomationState) return;
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;
            AssemblyReloadEvents.beforeAssemblyReload -= Unsubscribe;
            AssemblyReloadEvents.beforeAssemblyReload += Unsubscribe;
            EditorApplication.quitting -= Unsubscribe;
            EditorApplication.quitting += Unsubscribe;
            ObserveAutomaticSettings(true);
        }

        internal static void QueueImportedAssets(IEnumerable<string> assetPaths)
        {
            var settings = VmAutomationUIToolkitAuditProjectSettings.Load();
            AdoptSettings(settings);
            if (!settings.Valid)
                return;

            var options = VmAutomationUIToolkitAuditOptions.FromProjectSettings(settings);
            foreach (string assetPath in assetPaths ?? Enumerable.Empty<string>())
                QueuePath(assetPath, settings, options);
        }

        internal static Dictionary<string, object> GetStatus(string extension)
        {
            var settings = VmAutomationUIToolkitAuditProjectSettings.Load();
            bool uss = string.Equals(extension, ".uss", StringComparison.OrdinalIgnoreCase);
            bool enabled = settings.Valid &&
                           (uss
                               ? settings.AutomaticUssSingleUseStyles
                               : settings.AutomaticUxmlLayoutContracts);
            AutomaticAuditState state = uss ? UssState : UxmlState;
            return new Dictionary<string, object>
            {
                { "enabled", enabled },
                { "migrateLegacyGradients", settings.AutomaticMigrateLegacyGradients },
                { "rejectFocusAppearance", settings.RejectFocusAppearance },
                { "changeSource", "asset-import" },
                { "runCount", state.RunCount },
                { "lastRunAt", state.LastRunAt },
                { "lastPaths", state.LastPaths },
                { "lastWarningCount", state.LastWarningCount },
                { "lastErrorCount", state.LastErrorCount },
                { "configPath", VmAutomationUIToolkitAuditProjectSettings.ConfigPath },
                { "configFound", settings.Found },
                { "configValid", settings.Valid },
                { "configError", settings.Error }
            };
        }

        private static void OnEditorUpdate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;
            ObserveAutomaticSettings(false);
            if (!automaticEnabled)
            {
                PendingUss.Clear();
                PendingUxml.Clear();
                PendingUiPrefabs.Clear();
                PendingMigrations.Clear();
                LastMigrationFingerprints.Clear();
                pendingStyleGraphChange = false;
                return;
            }

            if (PendingUss.Count == 0 && PendingUxml.Count == 0 &&
                PendingUiPrefabs.Count == 0 && PendingMigrations.Count == 0 && !pendingStyleGraphChange)
            {
                if (prefabImpacts == null && !EditorApplication.isCompiling && !EditorApplication.isUpdating)
                {
                    var idleSettings = VmAutomationUIToolkitAuditProjectSettings.Load();
                    if (idleSettings.Valid && idleSettings.AutomaticUxmlLayoutContracts)
                        EnsurePrefabImpacts(VmAutomationUIToolkitAuditOptions.FromProjectSettings(idleSettings));
                }
                return;
            }

            var settings = VmAutomationUIToolkitAuditProjectSettings.Load();
            if (!settings.Valid)
                return;
            var options = VmAutomationUIToolkitAuditOptions.FromProjectSettings(settings);
            if (EditorApplication.timeSinceStartup < auditNotBefore ||
                EditorApplication.isCompiling ||
                EditorApplication.isUpdating || VmUiFeedbackContinuation.Pending > 0)
                return;

            MigratePendingGradients(settings, options);
            string[] changedSheetPaths = TakeChangedPaths(PendingUss, LastFingerprints);
            if (settings.AutomaticUxmlLayoutContracts && changedSheetPaths.Length > 0)
                pendingStyleGraphChange = true;
            if (settings.AutomaticUssSingleUseStyles && changedSheetPaths.Length > 0)
                AuditPendingUss(changedSheetPaths.Where(path => File.Exists(
                    VmAutomationUIToolkitAuditUtility.ToFullPath(path))).ToArray(), options);

            if (VmUiFeedbackContinuation.Pending > 0) return;

            if (settings.AutomaticUxmlLayoutContracts)
                AuditPendingUxml(options, EnsurePrefabImpacts(options));
            else
            {
                PendingUxml.Clear();
                PendingUiPrefabs.Clear();
                pendingStyleGraphChange = false;
            }
        }

        private static void QueuePath(string assetPath,
            VmAutomationUIToolkitAuditProjectSettings settings, VmAutomationUIToolkitAuditOptions options)
        {
            string normalized = VmAutomationUIToolkitAuditUtility.NormalizeAssetPath(assetPath);
            if (!options.Includes(normalized) &&
                !(settings.AutomaticUssSingleUseStyles && options.IncludesFocusStyle(normalized)))
                return;

            bool queued = false;
            if (VmAutomationUIToolkitAuditUtility.IsStyleSheetPath(normalized))
            {
                queued = settings.AutomaticUssSingleUseStyles ||
                         settings.AutomaticUxmlLayoutContracts;
                if (queued)
                    PendingUss.Add(normalized);
            }
            else if (settings.AutomaticUxmlLayoutContracts &&
                     normalized.EndsWith(".uxml", StringComparison.OrdinalIgnoreCase))
            {
                PendingUxml.Add(normalized);
                queued = true;
            }
            else if (settings.AutomaticUxmlLayoutContracts &&
                     normalized.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                PendingUiPrefabs.Add(normalized);
                queued = true;
            }
            if (settings.AutomaticMigrateLegacyGradients && VmUiLegacyGradientMigration.IsMigrationPath(normalized))
            {
                PendingMigrations.Add(normalized);
                queued = true;
            }

            if (queued)
                auditNotBefore = EditorApplication.timeSinceStartup + 0.35d;
        }

        private static void MigratePendingGradients(VmAutomationUIToolkitAuditProjectSettings settings,
            VmAutomationUIToolkitAuditOptions options)
        {
            if (!settings.AutomaticMigrateLegacyGradients)
            {
                PendingMigrations.Clear();
                LastMigrationFingerprints.Clear();
                return;
            }
            string[] paths = TakeChangedPaths(PendingMigrations, LastMigrationFingerprints)
                .Where(path => File.Exists(VmAutomationUIToolkitAuditUtility.ToFullPath(path))).ToArray();
            if (paths.Length == 0)
                return;
            try
            {
                var report = VmUiLegacyGradientMigration.Run(paths, options, apply: true);
                if (report.ChangedFiles > 0)
                    Debug.Log($"UI Toolkit migrated legacy gradients in {report.ChangedFiles} asset(s).");
                foreach (var issue in report.Findings.Where(row => (string)row["status"] == "blocked"))
                    Debug.LogWarning($"UI Toolkit gradient migration at {issue["path"]}:{issue["line"]} {issue["message"]}");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"UI Toolkit gradient migration did not finish. {exception.Message}");
            }
        }

        private static void AuditPendingUss(string[] paths, VmAutomationUIToolkitAuditOptions options)
        {
            if (paths.Length == 0)
                return;

            VmAutomationUssStyleAuditReport report =
                VmAutomationUssStyleAuditor.Audit(paths, false, 5000, options, deferNative: true);
            VmUiFeedbackContinuation.Run(report.FeedbackWork, () =>
            {
                report.SortIssues();
                UssState.Record(paths, report.WarningCount, report.ErrorCount + report.Errors.Count);
                VmAutomationUssStyleAuditConsoleReporter.Log(report, true);
            }, () => Requeue(paths, PendingUss));
        }

        private static bool EnsurePrefabImpacts(VmAutomationUIToolkitAuditOptions options)
        {
            if (prefabImpacts != null && prefabImpacts.Scope == VmAutomationUxmlPrefabImpactIndex.ScopeIdentity(options))
                return false;
            prefabImpacts = new VmAutomationUxmlPrefabImpactIndex(options);
            return true;
        }

        private static void AuditPendingUxml(VmAutomationUIToolkitAuditOptions options, bool impactRebuilt)
        {
            string[] changedUxmlPaths = TakeChangedPaths(PendingUxml, LastFingerprints);
            string[] changedPrefabPaths = TakeChangedPaths(PendingUiPrefabs, LastFingerprints);
            bool styleGraphChanged = pendingStyleGraphChange;
            pendingStyleGraphChange = false;
            if (changedUxmlPaths.Length == 0 && changedPrefabPaths.Length == 0 &&
                !styleGraphChanged)
                return;

            bool prefabAffectsUi = impactRebuilt && changedPrefabPaths.Length > 0;
            foreach (string path in changedPrefabPaths)
                prefabAffectsUi |= prefabImpacts.Observe(path);
            if (changedUxmlPaths.Length > 0)
                prefabImpacts = new VmAutomationUxmlPrefabImpactIndex(options);
            if (changedUxmlPaths.Length == 0 && !prefabAffectsUi && !styleGraphChanged)
                return;
            string[] layoutPaths = prefabAffectsUi || styleGraphChanged
                ? VmAutomationUIToolkitAuditUtility.FindAssetFiles(".uxml", options).ToArray()
                : changedUxmlPaths;
            VmAutomationUxmlLayoutAuditReport report = layoutPaths.Length > 0
                ? VmAutomationUxmlLayoutAuditor.Audit(layoutPaths,
                    false, 5000, options, deferNative: true)
                : new VmAutomationUxmlLayoutAuditReport(5000);
            VmUiFeedbackContinuation.Run(report.FeedbackWork, () =>
            {
                report.SortIssues();
                UxmlState.Record(layoutPaths, report.WarningCount, report.ErrorCount + report.Errors.Count);
                VmAutomationUxmlLayoutAuditConsoleReporter.Log(report, true);
            }, () => Requeue(layoutPaths, PendingUxml));
        }

        private static void Requeue(IEnumerable<string> paths, ICollection<string> pending)
        {
            foreach (string path in paths)
            {
                LastFingerprints.Remove(path);
                pending.Add(path);
            }
        }

        private static string[] TakeChangedPaths(ICollection<string> pending, IDictionary<string, string> fingerprints)
        {
            string[] paths = pending
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            pending.Clear();
            return paths.Where(path => HasChangedSinceLastAudit(path, fingerprints)).ToArray();
        }

        private static bool HasChangedSinceLastAudit(string assetPath, IDictionary<string, string> fingerprints)
        {
            string fullPath = VmAutomationUIToolkitAuditUtility.ToFullPath(assetPath);
            if (!File.Exists(fullPath))
            {
                fingerprints.Remove(assetPath);
                return VmAutomationUIToolkitAuditUtility.IsStyleSheetPath(assetPath) ||
                       assetPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase);
            }

            string fingerprint;
            using (SHA256 sha256 = SHA256.Create())
            using (var stream = File.OpenRead(fullPath))
            {
                fingerprint = BitConverter.ToString(
                        sha256.ComputeHash(stream))
                    .Replace("-", "");
            }

            string previous;
            if (fingerprints.TryGetValue(assetPath, out previous) &&
                string.Equals(previous, fingerprint, StringComparison.Ordinal))
                return false;

            fingerprints[assetPath] = fingerprint;
            return true;
        }

        private static void ObserveAutomaticSettings(bool force)
        {
            if (!force && EditorApplication.timeSinceStartup < settingsCheckNotBefore)
                return;

            AdoptSettings(VmAutomationUIToolkitAuditProjectSettings.Load());
        }

        private static void AdoptSettings(VmAutomationUIToolkitAuditProjectSettings settings)
        {
            settingsCheckNotBefore = EditorApplication.timeSinceStartup + 1d;
            automaticEnabled = settings.Valid &&
                               (settings.AutomaticUssSingleUseStyles ||
                                settings.AutomaticUxmlLayoutContracts || settings.AutomaticMigrateLegacyGradients);
        }

        private static void Unsubscribe()
        {
            EditorApplication.update -= OnEditorUpdate;
            AssemblyReloadEvents.beforeAssemblyReload -= Unsubscribe;
            EditorApplication.quitting -= Unsubscribe;
        }

        private sealed class AutomaticAuditState
        {
            internal int RunCount;
            internal string LastRunAt = "";
            internal string[] LastPaths = new string[0];
            internal int LastWarningCount;
            internal int LastErrorCount;

            internal void Record(string[] paths, int warningCount, int errorCount)
            {
                RunCount++;
                LastRunAt = DateTime.UtcNow.ToString("O");
                LastPaths = paths;
                LastWarningCount = warningCount;
                LastErrorCount = errorCount;
            }
        }
    }
}
#endif
