using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static VMUnityAutomation.Editor.VmAutomationUIToolkitAuditUtility;

namespace VMUnityAutomation.Editor
{
    internal static class VmUiLegacyGradientMigration
    {
        private const int MaxFiles = 4096;
        private const int MaxFileBytes = 512 * 1024;
        private const int MaxTotalBytes = 16 * 1024 * 1024;
        private const int MaxFindings = 256;
        private const int MaxWrites = 32;
        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);

        internal static Report Run(IEnumerable<string> requested, VmAutomationUIToolkitAuditOptions options,
            bool apply)
        {
            var report = new Report();
            if (!VmUiLegacyGradientSource.Supported)
                throw new InvalidOperationException("Native background gradients require Unity 6000.7 or later.");
            if (apply && (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                          EditorApplication.isUpdating))
                throw new InvalidOperationException("Wait for the Editor to reach stable Edit Mode.");

            var paths = (requested ?? FindStyleSheetFiles(options).Concat(FindAssetFiles(".uxml", options)))
                .Select(NormalizeAssetPath).Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxFiles + 1).ToArray();
            if (paths.Length > MaxFiles)
                throw new InvalidDataException($"Select at most {MaxFiles} stylesheet/UXML sources.");

            var changes = new List<Change>();
            int totalBytes = 0;
            foreach (string path in paths.OrderBy(ImportOrder).ThenBy(path => path, StringComparer.Ordinal))
            {
                try
                {
                    string fullPath = ValidatePath(path, options);
                    byte[] bytes = ReadSource(fullPath);
                    totalBytes += bytes.Length;
                    if (totalBytes > MaxTotalBytes)
                        throw new InvalidOperationException($"The combined source exceeds {MaxTotalBytes} bytes.");
                    bool hasBom = bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf;
                    int start = hasBom ? 3 : 0;
                    string source = StrictUtf8.GetString(bytes, start, bytes.Length - start);
                    report.ScannedFiles++;
                    var edits = VmUiLegacyGradientSource.Find(path, source)
                        .Take(MaxFindings - report.Findings.Count + 1).ToArray();
                    if (edits.Length + report.Findings.Count > MaxFindings)
                        throw new InvalidOperationException($"There are more than {MaxFindings} findings. Select fewer files.");
                    if (edits.Length == 0)
                        continue;

                    report.LegacyDeclarations += edits.Length;
                    bool blocked = edits.Any(edit => edit.Blocker != null);
                    foreach (var edit in edits)
                        report.Add(path, edit.Line, blocked ? "blocked" : "pending", edit.Blocker ??
                            (blocked ? "Resolve the other legacy declarations in this asset before migrating." :
                                "Replace the legacy property with background-image at this source position."));
                    if (!blocked && apply)
                        changes.Add(new Change(path, fullPath, bytes,
                            EncodeSource(VmUiLegacyGradientSource.Replace(source, edits), hasBom)));
                }
                catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException ||
                                                   exception is ArgumentException || exception is System.Xml.XmlException)
                {
                    report.Add(path, 1, "blocked", exception.Message);
                }
            }

            if (changes.Count > MaxWrites)
                throw new InvalidOperationException($"Apply accepts at most {MaxWrites} changed assets. Select fewer files.");
            if (changes.Count > 0)
                AssertBuilderSourcesAreSaved();
            foreach (var change in changes)
                report.Complete(change.Path, Publish(change));
            return report;
        }

        internal static string NativeIssue(string path)
        {
#if UNITY_6000_7_OR_NEWER
            if (IsStyleSheetPath(path))
            {
                var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(path);
                return ImportSeverity(sheet != null, sheet != null && sheet.importedWithErrors,
                    sheet != null && sheet.importedWithWarnings);
            }
            var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(path);
            return ImportSeverity(layout != null, layout != null && layout.importedWithErrors,
                layout != null && layout.importedWithWarnings);
#else
            return null;
#endif
        }

        private static string ImportSeverity(bool exists, bool errors, bool warnings) =>
            !exists || errors ? "error" : warnings ? "warning" : null;

        internal static string NativeIssueMessage(string severity) => severity == "error"
            ? "Unity reported an import error or did not produce a UI asset. See the importer details in the Console."
            : "Unity reported an import warning. See the importer details in the Console.";

        internal static bool IsMigrationPath(string path) =>
            IsStyleSheetPath(path) || path.EndsWith(".uxml", StringComparison.OrdinalIgnoreCase);

        private static int ImportOrder(string path) =>
            path.EndsWith(".uss", StringComparison.OrdinalIgnoreCase) ? 0 : IsStyleSheetPath(path) ? 1 : 2;

        private static string ValidatePath(string path, VmAutomationUIToolkitAuditOptions options)
        {
            string fullPath = ToFullPath(path);
            if (!path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) || !IsMigrationPath(path) ||
                !options.Includes(path) || !string.Equals(path, ToAssetPath(fullPath), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Select a USS, TSS or UXML source inside the configured Assets scope.");
            string assetsRoot = Path.GetFullPath(Application.dataPath);
            for (string current = fullPath; current != null && !current.Equals(assetsRoot,
                     StringComparison.OrdinalIgnoreCase); current = Path.GetDirectoryName(current))
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("The source is reached through a file or directory link.");
            return fullPath;
        }

        private static byte[] ReadSource(string fullPath)
        {
            using var stream = File.OpenRead(fullPath);
            using var reader = new BinaryReader(stream);
            byte[] bytes = reader.ReadBytes((int)Math.Min(stream.Length, MaxFileBytes + 1));
            if (bytes.Length > MaxFileBytes || stream.ReadByte() != -1)
                throw new InvalidDataException($"The source exceeds {MaxFileBytes} bytes.");
            return bytes;
        }

        private static byte[] EncodeSource(string source, bool hasBom)
        {
            byte[] encoded = StrictUtf8.GetBytes(source);
            return hasBom ? new byte[] { 0xef, 0xbb, 0xbf }.Concat(encoded).ToArray() : encoded;
        }

        private static void AssertBuilderSourcesAreSaved()
        {
            var binding = new VmUIBuilderDocumentBinding();
            foreach (EditorWindow window in Resources.FindObjectsOfTypeAll(binding.WindowType))
            {
                var state = binding.Read(window);
                if (state.HasUnsavedChanges || state.WindowHasUnsavedChanges)
                    throw new InvalidOperationException("Save the open UI Builder document before migrating styled assets.");
            }
        }

        private static string Publish(Change change)
        {
            string guid = AssetDatabase.AssetPathToGUID(change.Path, AssetPathToGUIDOptions.OnlyExistingAssets);
            if (string.IsNullOrEmpty(guid))
                return "Unity has not imported this asset.";
            bool published = false;
            try
            {
                if (!ReadSource(change.FullPath).SequenceEqual(change.Before))
                    return "The source changed while the migration was being prepared.";
                ReplaceSource(change.FullPath, change.After);
                published = true;
                Reimport(change.Path);
                string severity = NativeIssue(change.Path);
                if (severity == null && AssetDatabase.AssetPathToGUID(change.Path) == guid &&
                    ReadSource(change.FullPath).SequenceEqual(change.After))
                    return null;
                throw new InvalidDataException(severity == null
                    ? "Unity returned a different asset identity or the source changed during import." : NativeIssueMessage(severity));
            }
            catch (Exception failure)
            {
                if (!published)
                    return failure.Message;
                if (!ReadSource(change.FullPath).SequenceEqual(change.After))
                    throw new IOException($"'{change.Path}' changed during import. Its current source requires review.", failure);
                ReplaceSource(change.FullPath, change.Before);
                Reimport(change.Path);
                return "Restored the original source after Unity rejected the migration. " + failure.Message;
            }
        }

        private static void ReplaceSource(string fullPath, byte[] bytes)
        {
            string temp = Path.Combine(Path.GetDirectoryName(fullPath), "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    stream.Write(bytes, 0, bytes.Length);
                File.Replace(temp, fullPath, null);
            }
            finally
            {
                if (File.Exists(temp))
                    File.Delete(temp);
            }
        }

        private static void Reimport(string path) =>
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

        private sealed class Change
        {
            internal readonly string Path;
            internal readonly string FullPath;
            internal readonly byte[] Before;
            internal readonly byte[] After;

            internal Change(string path, string fullPath, byte[] before, byte[] after)
            {
                Path = path;
                FullPath = fullPath;
                Before = before;
                After = after;
            }
        }

        internal sealed class Report
        {
            internal int ScannedFiles;
            internal int LegacyDeclarations;
            internal int ChangedFiles;
            internal readonly List<Dictionary<string, object>> Findings = new List<Dictionary<string, object>>();
            internal int BlockedFiles => Findings.Where(row => (string)row["status"] == "blocked")
                .Select(row => (string)row["path"]).Distinct(StringComparer.OrdinalIgnoreCase).Count();

            internal void Add(string path, int line, string status, string message)
            {
                if (Findings.Count >= MaxFindings)
                    throw new InvalidOperationException($"There are more than {MaxFindings} findings. Select fewer files.");
                Findings.Add(new Dictionary<string, object>
                {
                    { "path", path }, { "line", line }, { "status", status }, { "message", message }
                });
            }

            internal void Complete(string path, string failure)
            {
                if (failure == null)
                    ChangedFiles++;
                foreach (var row in Findings.Where(row => (string)row["path"] == path))
                {
                    row["status"] = failure == null ? "migrated" : "blocked";
                    if (failure != null)
                        row["message"] = failure;
                }
            }
        }
    }

    [VmProjectTool("uitoolkit/migrate-legacy-gradients",
        Description = "Inspect USS, TSS and UXML for Unity's retired experimental background gradient in the configured Assets scope. Apply rewrites unambiguous authored linear or radial gradients, verifies Unity import and retains the same asset GUID.",
        InputSchemaJson = InputSchema, OutputSchemaJson = OutputSchema, MutatesAssets = true,
        SideEffects = VmProjectToolSideEffect.ReadsProjectState | VmProjectToolSideEffect.WritesAssets,
        ErrorCodes = new[] { "legacy_gradient_migration_unavailable" },
        CompletionEvidence = "Each migrated source keeps its original GUID and has verified Unity importer diagnostics. Findings identify the paths, source lines and any blocked declarations.")]
    public sealed class VmUiLegacyGradientMigrationTool : IVmProjectTool
    {
        private const string InputSchema = @"{""type"":""object"",""additionalProperties"":false,""properties"":{
            ""apply"":{""type"":""boolean"",""description"":""Write eligible sources in stable Edit Mode. Defaults to preview.""},
            ""paths"":{""type"":""array"",""minItems"":1,""maxItems"":4096,""uniqueItems"":true,""items"":{""type"":""string"",""minLength"":1,""maxLength"":1024}}}}";
        private const string OutputSchema = @"{""type"":""object"",""additionalProperties"":false,
            ""required"":[""success"",""applied"",""scannedFiles"",""legacyDeclarations"",""changedFiles"",""blockedFiles"",""findings""],
            ""properties"":{""success"":{""type"":""boolean""},""applied"":{""type"":""boolean""},
            ""scannedFiles"":{""type"":""integer""},""legacyDeclarations"":{""type"":""integer""},
            ""changedFiles"":{""type"":""integer""},""blockedFiles"":{""type"":""integer""},
            ""findings"":{""type"":""array"",""maxItems"":256,""items"":{""type"":""object"",""additionalProperties"":false,
            ""required"":[""path"",""line"",""status"",""message""],""properties"":{""path"":{""type"":""string""},
            ""line"":{""type"":""integer""},""status"":{""enum"":[""pending"",""migrated"",""blocked""]},""message"":{""type"":""string""}}}}}}";

        public object Execute(Dictionary<string, object> args)
        {
            try
            {
                bool apply = GetBool(args, "apply");
                var options = VmAutomationUIToolkitAuditOptions.FromProjectSettings(
                    VmAutomationUIToolkitAuditProjectSettings.Load());
                var report = VmUiLegacyGradientMigration.Run(args.ContainsKey("paths") ? GetStringList(args, "paths") :
                    null, options, apply);
                return new Dictionary<string, object>
                {
                    { "success", report.BlockedFiles == 0 }, { "applied", apply },
                    { "scannedFiles", report.ScannedFiles }, { "legacyDeclarations", report.LegacyDeclarations },
                    { "changedFiles", report.ChangedFiles }, { "blockedFiles", report.BlockedFiles },
                    { "findings", report.Findings }
                };
            }
            catch (Exception failure) when (failure is IOException || failure is InvalidOperationException)
            {
                throw new VmProjectToolException("legacy_gradient_migration_unavailable", failure.Message);
            }
        }
    }
}
