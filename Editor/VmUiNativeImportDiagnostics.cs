using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine.UIElements;

namespace VMUnityAutomation.Editor
{
    internal static class VmUiNativeImportDiagnostics
    {
        internal static IEnumerable<Issue> Read(string path)
        {
#if UNITY_6000_7_OR_NEWER
            bool foundError = false;
            bool foundWarning = false;
            var log = AssetImporter.GetImportLog(path);
            if (log != null)
                foreach (var entry in log.logEntries)
                {
                    bool error = (entry.flags & ImportLogFlags.Error) != 0;
                    bool warning = (entry.flags & ImportLogFlags.Warning) != 0;
                    if (!error && !warning)
                        continue;
                    foundError |= error;
                    foundWarning |= warning && !error;
                    bool ownedLine = string.IsNullOrEmpty(entry.file) ||
                        string.Equals(entry.file.Replace('\\', '/'), path, StringComparison.OrdinalIgnoreCase);
                    string message = ownedLine ? entry.message : $"{entry.file}:{entry.line} {entry.message}";
                    yield return new Issue(ownedLine ? Math.Max(1, entry.line) : 1,
                        error ? "error" : "warning", message);
                }

            bool exists;
            bool errors;
            bool warnings;
            if (VmAutomationUIToolkitAuditUtility.IsStyleSheetPath(path))
            {
                var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(path);
                exists = sheet != null;
                errors = exists && sheet.importedWithErrors;
                warnings = exists && sheet.importedWithWarnings;
            }
            else
            {
                var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(path);
                exists = layout != null;
                errors = exists && layout.importedWithErrors;
                warnings = exists && layout.importedWithWarnings;
            }
            if (!foundError && (!exists || errors))
                yield return new Issue(1, "error", "Unity reported an import error or did not produce a UI asset.");
            if (!foundWarning && warnings)
                yield return new Issue(1, "warning", "Unity marked this asset as imported with a warning.");
#else
            yield break;
#endif
        }

        internal sealed class Issue
        {
            internal readonly int Line;
            internal readonly string Severity;
            internal readonly string Message;

            internal Issue(int line, string severity, string message)
            {
                Line = line;
                Severity = severity;
                Message = message;
            }
        }
    }
}
