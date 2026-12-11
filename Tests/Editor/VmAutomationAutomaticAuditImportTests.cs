#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.TestTools;

namespace VMUnityAutomation.Editor.Tests
{
    public sealed class VmAutomationAutomaticAuditImportTests
    {
        private const string Root = "Assets/VM Unity Automation Audit Import Tests";
        private const string StylePath = Root + "/Audit Style.uss";
        private const string LayoutPath = Root + "/Audit Layout.uxml";
        private const string ThemePath = Root + "/Audit Theme.tss";
        private string configurationPath;
        private byte[] originalConfiguration;
        private bool folderOwned;
        private bool configurationOwned;

        [SetUp]
        public void CreateFixture()
        {
            Assert.That(Directory.Exists(Root), Is.False, "The fixture folder must not pre-exist.");
            configurationPath = Path.Combine(VmAutomationUIToolkitAuditUtility.GetProjectRoot(),
                VmAutomationUIToolkitAuditProjectSettings.ConfigPath);
            if (File.Exists(configurationPath))
            {
                Assert.That(new FileInfo(configurationPath).Length, Is.LessThanOrEqualTo(65536));
                originalConfiguration = File.ReadAllBytes(configurationPath);
            }
            AssetDatabase.CreateFolder("Assets", "VM Unity Automation Audit Import Tests");
            folderOwned = true;
            configurationOwned = true;
            Configure(true);
        }

        [TearDown]
        public void RetireFixture()
        {
            if (folderOwned)
                Assert.That(AssetDatabase.DeleteAsset(Root), Is.True);
            if (configurationOwned)
            {
                if (originalConfiguration == null)
                    File.Delete(configurationPath);
                else
                    File.WriteAllBytes(configurationPath, originalConfiguration);
            }
        }

        [UnityTest]
        public IEnumerator SourceInvalidationRetiresNativeWorkWithoutPublishingAnAutomaticFinding()
        {
            Configure(false);
            bool published = false;
            bool invalidated = false;
            var work = new VmUiFeedbackWork(new VmUiFeedbackCoverage(), Steps(), _ => { });
            VmUiFeedbackContinuation.Run(work, () => published = true, () => invalidated = true);
            WriteStyle(3);
            AssetDatabase.ImportAsset(StylePath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            for (int frame = 0; frame < 240 && !invalidated; frame++) yield return null;
            Assert.That(invalidated, Is.True, "The real project-change event must invalidate its earlier source.");
            Assert.That(published, Is.False, "An interrupted automatic audit has no qualified finding to publish.");
            Assert.That(work.Finished, Is.True);
            Assert.That(work.Coverage.Complete, Is.False);

            System.Collections.Generic.IEnumerator<object> Steps()
            {
                while (true) yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ImportedAssetsDriveAuditsAcrossUpdatesAndEnableChanges()
        {
            int before = RunCount();
            Assert.That(Status()["changeSource"], Is.EqualTo("asset-import"));
            Assert.That(Status().ContainsKey("watcherActive"), Is.False);
            File.WriteAllText(LayoutPath,
                "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\"><Style src=\"Audit Style.uss\"/>" +
                "<ui:VisualElement class=\"shared-entry\"/><ui:VisualElement class=\"shared-entry\"/></ui:UXML>\n");
            WriteStyle(3);
            AssetDatabase.ImportAsset(StylePath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(LayoutPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            yield return AwaitRun(before + 1);
            Assert.That((string[])Status()["lastPaths"], Is.EqualTo(new[] { StylePath }));
            Assert.That(Status()["lastErrorCount"], Is.EqualTo(0));
            Assert.That(Status()["lastWarningCount"], Is.EqualTo(0));

            WriteStyle(6);
            AssetDatabase.ImportAsset(StylePath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            yield return AwaitRun(before + 2);
            AssetDatabase.ImportAsset(StylePath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            for (int frame = 0; frame < 20; frame++) yield return null;
            Assert.That(RunCount(), Is.EqualTo(before + 2), "An unchanged import must not rerun the audit.");

            Configure(false);
            WriteStyle(9);
            AssetDatabase.ImportAsset(StylePath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            for (int frame = 0; frame < 20; frame++) yield return null;
            Assert.That(RunCount(), Is.EqualTo(before + 2), "Disabled imports must not run an audit.");

            Configure(true);
            WriteStyle(12);
            AssetDatabase.ImportAsset(StylePath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            yield return AwaitRun(before + 3);
            Assert.That(Status()["lastErrorCount"], Is.EqualTo(0));
            Assert.That(Status()["lastWarningCount"], Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator FocusSelectorsAreRejectedInImportedUssAndTssOutsideLayoutRoots()
        {
            var settings = new VmAutomationUIToolkitAuditProjectSettings
            {
                AutomaticUssSingleUseStyles = true,
                AutomaticUxmlLayoutContracts = false,
                RejectFocusAppearance = true
            };
            settings.AssetRoots.Clear();
            settings.AssetRoots.Add(Root + "/Layout Root");
            settings.FocusStyleRoots.Add(Root);
            settings.RuntimeSourceRoots.Clear();
            settings.RuntimeSourceRoots.Add(Root);
            settings.Save();

            int before = RunCount();
            File.WriteAllText(StylePath, ".test:hover:focus > .child { color: white; }\n");
            File.WriteAllText(ThemePath, "@import url(\"unity-theme://default\");\n.test:focus { color: white; }\n");
            foreach (string path in new[] { StylePath, ThemePath })
            {
                LogAssert.Expect(LogType.Error,
                    new System.Text.RegularExpressions.Regex(@"\[USS Style Audit\] " +
                        System.Text.RegularExpressions.Regex.Escape(path) + @":\d+ .*Remove the focus-dependent selector"));
                Import(path);
            }
            yield return AwaitRun(before + 1);
            Assert.That(Status()["lastErrorCount"], Is.EqualTo(2));
            Assert.That((string[])Status()["lastPaths"], Is.EquivalentTo(new[] { StylePath, ThemePath }));

            var options = VmAutomationUIToolkitAuditOptions.FromProjectSettings(null);
            var report = VmAutomationUssStyleAuditor.Audit(null, false, 30, options);
            Assert.That(report.ScannedFocusStyleSheetCount, Is.EqualTo(2));
            Assert.That(report.Issues.Where(issue => issue.Kind == VmUiFocusAppearanceAudit.SelectorFinding)
                .Select(issue => issue.AssetPath), Is.EquivalentTo(new[] { StylePath, ThemePath }));
            Assert.That(report.Passed, Is.False);
        }

        [UnityTest]
        public IEnumerator PrefabImpactRetainsBindingsAndTheirRemovalWithoutAuditingPureGeometry()
        {
            var settings = new VmAutomationUIToolkitAuditProjectSettings
            {
                AutomaticUssSingleUseStyles = false,
                AutomaticUxmlLayoutContracts = true,
                UxmlLocalizedText = false
            };
            settings.AssetRoots.Clear(); settings.AssetRoots.Add(Root);
            settings.RuntimeSourceRoots.Clear(); settings.RuntimeSourceRoots.Add(Root);
            settings.Save();
            int initialLayoutRuns = LayoutRunCount();
            File.WriteAllText(LayoutPath,
                "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\"><ui:VisualElement name=\"Crafting\"/></ui:UXML>\n");
            AssetDatabase.ImportAsset(LayoutPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            yield return AwaitLayoutRun(initialLayoutRuns + 1);
            string prefabPath = Root + "/Stock Box.prefab";
            var fixture = new GameObject("Crafting");
            try
            {
                fixture.AddComponent<BoxCollider>();
                PrefabUtility.SaveAsPrefabAsset(fixture, prefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(fixture); }
            for (int frame = 0; frame < 30; frame++) yield return null;
            int before = LayoutRunCount();
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                contents.GetComponent<BoxCollider>().center = new Vector3(1, 2, 3);
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
            for (int frame = 0; frame < 30; frame++) yield return null;
            Assert.That(LayoutRunCount(), Is.EqualTo(before), "Pure stock bounds must not audit all layouts.");

            contents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                contents.AddComponent<UIDocument>().visualTreeAsset =
                    AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath);
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
            yield return AwaitLayoutRun(before + 1);
            before = LayoutRunCount();
            contents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                UnityEngine.Object.DestroyImmediate(contents.GetComponent<UIDocument>());
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
            yield return AwaitLayoutRun(before + 1);

            before = LayoutRunCount();
            contents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                contents.AddComponent<UIDocument>().visualTreeAsset =
                    AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath);
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
            yield return AwaitLayoutRun(before + 1);
            before = LayoutRunCount();
            string movedPath = Root + "/Moved Panel.prefab";
            Assert.That(AssetDatabase.MoveAsset(prefabPath, movedPath), Is.Empty);
            yield return AwaitLayoutRun(before + 1);
            before = LayoutRunCount();
            Assert.That(AssetDatabase.DeleteAsset(movedPath), Is.True);
            yield return AwaitLayoutRun(before + 1);
        }

#if UNITY_6000_7_OR_NEWER
        [UnityTest]
        public IEnumerator ImportsMigrateLegacyUssTssAndInlineGradientsToNativePaint()
        {
            Configure(false, migrateGradients: true);
            const string legacy = VmUiLegacyGradientSource.LegacyProperty;
            const string native = VmUiLegacyGradientSource.NativeProperty;
            const string linear = "linear-gradient(90deg, #ff0000 0%, #0000ff 100%)";
            const string radial = "radial-gradient(ellipse, #ff0000 0%, #0000ff 100%)";
            string styleSource = "/* " + legacy + ": unchanged; */\r\n" +
                ".linear { " + legacy + ": " + linear + "; }\r\n";
            string themeSource = "@import url(\"unity-theme://default\");\n" +
                ".radial { " + legacy + ": " + radial + "; }\n";
            string layoutSource = "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\">\r\n" +
                "  <ui:VisualElement class=\"linear\"/><ui:VisualElement class=\"radial\"/>\r\n" +
                "  <ui:VisualElement class=\"inline\" style='/* &quot;;&amp; */\r\n" +
                "    " + legacy + ": " + radial + ";' />\r\n</ui:UXML>\r\n";
            File.WriteAllText(StylePath, styleSource, new UTF8Encoding(true));
            File.WriteAllText(ThemePath, themeSource);
            File.WriteAllText(LayoutPath, layoutSource);
            var paths = new[] { StylePath, ThemePath, LayoutPath };
            foreach (string path in paths) Import(path);
            var guids = paths.Select(path => AssetDatabase.AssetPathToGUID(path)).ToArray();
            Assert.That(guids, Has.All.Not.Empty);

            var options = AuditOptions();
            var preview = VmUiLegacyGradientMigration.Run(paths, options, apply: false);
            Assert.That(preview.LegacyDeclarations, Is.EqualTo(3));
            Assert.That(preview.ChangedFiles, Is.Zero);
            Assert.That(preview.Findings.Select(row => row["line"]), Is.EqualTo(new object[] { 2, 2, 4 }));
            Assert.That(File.ReadAllText(LayoutPath), Is.EqualTo(layoutSource));

            var styleAudit = VmAutomationUssStyleAuditor.Audit(new[] { ThemePath }, false, 40, options);
            Assert.That(styleAudit.Issues.Any(issue => issue.AssetPath == ThemePath &&
                issue.Kind == VmUiLegacyGradientSource.FindingKind), Is.True);
            var layoutAudit = VmAutomationUxmlLayoutAuditor.Audit(new[] { LayoutPath }, false, 40, options);
            Assert.That(layoutAudit.Issues.Any(issue => issue.AssetPath == LayoutPath &&
                issue.Kind == VmUiLegacyGradientSource.FindingKind), Is.True);

            for (int frame = 0; frame < 240 && File.ReadAllText(LayoutPath) == layoutSource; frame++)
                yield return null;
            Assert.That(File.ReadAllText(LayoutPath), Is.EqualTo(layoutSource.Replace(legacy, native)));
            Assert.That(File.ReadAllText(StylePath), Is.EqualTo(styleSource.Replace(legacy + ": " + linear, native + ": " + linear)));
            Assert.That(File.ReadAllBytes(StylePath).Take(3), Is.EqualTo(new byte[] { 0xef, 0xbb, 0xbf }));
            Assert.That(File.ReadAllText(ThemePath), Is.EqualTo(themeSource.Replace(legacy, native)));
            Assert.That(paths.Select(path => AssetDatabase.AssetPathToGUID(path)), Is.EqualTo(guids));
            Assert.That(paths.SelectMany(VmUiNativeImportDiagnostics.Read), Is.Empty);
            Assert.That(VmUiLegacyGradientMigration.Run(paths, options, apply: true).LegacyDeclarations, Is.Zero);

            var focus = EditorWindow.focusedWindow;
            var window = ScriptableObject.CreateInstance<GradientFixtureWindow>();
            try
            {
                var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath).Instantiate();
                layout.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath));
                layout.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(ThemePath));
                window.rootVisualElement.Add(layout);
                window.Show();
                yield return null;
                yield return null;
                AssertGradient(layout.Q(className: "linear"), GradientType.Linear);
                AssertGradient(layout.Q(className: "radial"), GradientType.Radial);
                AssertGradient(layout.Q(className: "inline"), GradientType.Radial);
            }
            finally
            {
                window.Close();
                if (focus != null) focus.Focus();
            }
        }

        [Test]
        public void MigrationReportsConflictingPaintAndLeavesOutOfScopeFilesUntouched()
        {
            Configure(false);
            string source = ".example { -unity-background-image-gradient: linear-gradient(red, blue); " +
                "background-image: none; }\n";
            File.WriteAllText(StylePath, source);
            Import(StylePath);
            var options = AuditOptions();
            var report = VmUiLegacyGradientMigration.Run(new[] { StylePath, "Assets/Unowned.uss" }, options, apply: true);
            Assert.That(report.LegacyDeclarations, Is.EqualTo(1));
            Assert.That(report.ChangedFiles, Is.Zero);
            Assert.That(report.BlockedFiles, Is.EqualTo(2));
            Assert.That(report.Findings.Single(row => (string)row["path"] == StylePath)["message"],
                Does.Contain("also sets background-image"));
            Assert.That(File.ReadAllText(StylePath), Is.EqualTo(source));
        }

        [TestCase("gap", "3px invalid")]
        [TestCase("z-index", "invalid")]
        [TestCase("box-shadow", "invalid")]
        [TestCase("background-image", "linear-gradient(invalid, bogus)")]
        public void NativeImportDiagnosticsRejectInvalidUnity67Styles(string property, string value)
        {
            Configure(false);
            File.WriteAllText(StylePath, $".example {{ {property}: {value}; }}\n");
            bool previousLogPolicy = LogAssert.ignoreFailingMessages;
            try
            {
                LogAssert.ignoreFailingMessages = true;
                Import(StylePath);
            }
            finally { LogAssert.ignoreFailingMessages = previousLogPolicy; }
            var report = VmAutomationUssStyleAuditor.Audit(new[] { StylePath }, false, 40, AuditOptions());
            Assert.That(report.Passed, Is.False);
            string expectedKind = property == "background-image" ? VmUiLegacyGradientSource.NativeFindingKind :
                "native-style-import";
            Assert.That(report.Issues.Any(issue => issue.AssetPath == StylePath && issue.Kind == expectedKind),
                Is.True);
        }

        [UnityTest]
        public IEnumerator AThemeOnlyChangeRunsFullLayoutRulesOnItsUnchangedUxml()
        {
            Configure(false);
            File.WriteAllText(ThemePath, "@import url(\"unity-theme://default\");\n.example { gap: 6px; }\n");
            File.WriteAllText(LayoutPath, "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\">" +
                "<ui:VisualElement class=\"example\" tooltip=\"Authored tooltip\"/>" +
                "<ui:VisualElement class=\"example\"/></ui:UXML>");
            Import(ThemePath);
            Import(LayoutPath);
            int before = LayoutRunCount();
            Configure(true, layout: true);
            File.WriteAllText(ThemePath, "@import url(\"unity-theme://default\");\n.example { gap: 9px; }\n");
            Import(ThemePath);
            yield return AwaitLayoutRun(before + 1);

            var state = VmAutomationUIToolkitAutomaticAuditCoordinator.GetStatus(".uxml");
            Assert.That((string[])state["lastPaths"], Is.EqualTo(new[] { LayoutPath }));
            Assert.That(Convert.ToInt32(state["lastWarningCount"]), Is.GreaterThan(0),
                "A stylesheet graph refresh must run normal UXML rules, including authored attributes.");
            Assert.That((string[])Status()["lastPaths"], Is.EqualTo(new[] { ThemePath }));
        }

        private static VmAutomationUIToolkitAuditOptions AuditOptions() =>
            VmAutomationUIToolkitAuditOptions.FromProjectSettings(VmAutomationUIToolkitAuditProjectSettings.Load());

        private static void Import(string path) =>
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

        private static void AssertGradient(VisualElement element, GradientType type)
        {
            Assert.That(element.panel, Is.Not.Null);
            var gradient = element.resolvedStyle.backgroundImage.gradient;
            Assert.That(gradient.IsEmpty(), Is.False);
            Assert.That(gradient.type, Is.EqualTo(type));
            Assert.That(gradient.stops.Select(stop => stop.color), Is.EqualTo(new[] { Color.red, Color.blue }));
            Assert.That(gradient.stops.Select(stop => stop.position), Is.EqualTo(new[] { 0f, 1f }));
        }

        private sealed class GradientFixtureWindow : EditorWindow { }
#endif

        [Test]
        public void PrefabObjectIdentityIsNotAnElementBindingButRealReferencesRemain()
        {
            var names = new VmAutomationUxmlLayoutModels.UxmlElementNameReferenceIndex(true);
            names.AddDefinition("Crafting");
            foreach (string text in new[]
                     {
                         "  m_Name: Crafting\n",
                         "  m_Name: \"Crafting\"\n",
                         "    propertyPath: m_Name\n    value: Crafting\n    objectReference: {fileID: 0}\n"
                     })
            {
                names.ClearReferences();
                VmAutomationUxmlLayoutContractIndexer.IndexTextNameReferences(
                    text, names, true, ignoreUnityObjectNames: true);
                Assert.That(names.HasReferences, Is.False, text);
            }
            foreach (string text in new[]
                     {
                         "  names:\n  - Crafting\n", "  target: \"Crafting\"\n",
                         "    propertyPath: m_Name\n    value: Crafting\n" +
                         "    propertyPath: target\n    value: Crafting\n"
                     })
            {
                names.ClearReferences();
                VmAutomationUxmlLayoutContractIndexer.IndexTextNameReferences(
                    text, names, true, ignoreUnityObjectNames: true);
                Assert.That(names.IsReferenced("Crafting"), Is.True, text);
            }
        }

        [Test]
        public void ReusedNameIndexRetiresOnlyReferencesAndPreservesDefinitions()
        {
            var names = new VmAutomationUxmlLayoutModels.UxmlElementNameReferenceIndex(true);
            names.AddDefinition("InventoryList"); names.AddDefinition("ActionLabel");
            VmAutomationUxmlLayoutContractIndexer.IndexTextNameReferences(
                "  names:\n    - InventoryList\n", names, true);
            Assert.That(names.HasReferences, Is.True);
            Assert.That(names.IsReferenced("InventoryList"), Is.True);
            names.ClearReferences();
            VmAutomationUxmlLayoutContractIndexer.IndexTextNameReferences(
                "  m_Center: {x: 1, y: 2, z: 3}\n", names, true);
            Assert.That(names.HasReferences, Is.False);
            Assert.That(names.DefinitionCount, Is.EqualTo(2));
            VmAutomationUxmlLayoutContractIndexer.IndexTextNameReferences(
                "  target: \"ActionLabel\"\n", names, true);
            Assert.That(names.IsReferenced("ActionLabel"), Is.True);
            Assert.That(names.IsReferenced("InventoryList"), Is.False);
        }

        private static int LayoutRunCount() => Convert.ToInt32(
            VmAutomationUIToolkitAutomaticAuditCoordinator.GetStatus(".uxml")["runCount"]);

        private static IEnumerator AwaitLayoutRun(int expected)
        {
            double started = EditorApplication.timeSinceStartup;
            for (int frame = 0; frame < 240; frame++)
            {
                if (LayoutRunCount() >= expected) yield break;
                yield return null;
            }
            Assert.Fail("The native prefab import did not reach its automatic layout audit owner. " +
                "elapsed=" + (EditorApplication.timeSinceStartup - started) + "; updating=" + EditorApplication.isUpdating +
                "; status=" + MiniJson.Serialize(VmAutomationUIToolkitAutomaticAuditCoordinator.GetStatus(".uxml")));
        }

        private static System.Collections.Generic.Dictionary<string, object> Status() =>
            VmAutomationUIToolkitAutomaticAuditCoordinator.GetStatus(".uss");

        private static int RunCount() => Convert.ToInt32(Status()["runCount"]);

        private static IEnumerator AwaitRun(int expected)
        {
            double started = EditorApplication.timeSinceStartup;
            for (int frame = 0; frame < 240; frame++)
            {
                if (RunCount() >= expected) yield break;
                yield return null;
            }
            Assert.Fail("The native import did not reach its automatic audit owner. " +
                "elapsed=" + (EditorApplication.timeSinceStartup - started) + "; updating=" + EditorApplication.isUpdating +
                "; status=" + MiniJson.Serialize(Status()));
        }

        private static void WriteStyle(int margin) =>
            File.WriteAllText(StylePath, ".shared-entry { margin-left: " + margin + "px; }\n");

        private static void Configure(bool enabled, bool migrateGradients = false, bool layout = false)
        {
            var settings = new VmAutomationUIToolkitAuditProjectSettings
            {
                AutomaticUssSingleUseStyles = enabled,
                AutomaticUxmlLayoutContracts = layout,
                AutomaticMigrateLegacyGradients = migrateGradients
            };
            settings.AssetRoots.Clear();
            settings.AssetRoots.Add(Root);
            settings.RuntimeSourceRoots.Clear();
            settings.RuntimeSourceRoots.Add(Root);
            settings.Save();
        }
    }
}
#endif
