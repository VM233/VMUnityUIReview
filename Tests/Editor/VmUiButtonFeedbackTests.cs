using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;
using UnityEngine;
using UnityEngine.UIElements;

namespace VMUnityAutomation.Editor.Tests
{
    public sealed class VmUiButtonFeedbackTests
    {
        [Test]
        public void FocusPolicyChecksCompleteSelectorsAndIgnoresUnrelatedText()
        {
            const string css = "/* .comment:focus { color: red; } */\n" +
                               "@import url(\"project://database/Assets/path:focus.uss\");\n" +
                               ".focus-control, .literal\\:focus { color: white; }\n" +
                               ".example[x=\":focus-within\"] { background-image: url(\"path:focus\"); }\n" +
                               ".button:enabled:hover:focus > .child, .unrelated:hover { opacity: 0.5; }\n" +
                               ".outer:focus-within .item:not(:focus-visible) { color: white; }\n" +
                               ".escaped:f\\6f cus { color: red; }\n";
            var issues = new List<VmAutomationUssStyleAuditIssue>();
            VmUiFocusAppearanceAudit.AuditSelectors(
                VmAutomationUssStyleSheetParser.ParseStyleSheet("Focus Fixture.tss", css), issues.Add);

            Assert.That(issues.Select(issue => issue.Line), Is.EqualTo(new[] { 5, 6, 7 }));
            Assert.That(issues.Select(issue => issue.Selector), Is.EqualTo(new[]
            {
                ".button:enabled:hover:focus > .child",
                ".outer:focus-within .item:not(:focus-visible)", ".escaped:f\\6f cus"
            }));
            Assert.That(issues.All(issue => issue.IsError && issue.Kind == VmUiFocusAppearanceAudit.SelectorFinding),
                Is.True);
        }

        [TestCase(".target:hover { color: yellow; }", 0)]
        [TestCase(".target:focus { color: yellow; }", 3)]
        [TestCase(".target:hover:focus { color: yellow; }", 2)]
        public void NativeFocusPolicyMeasuresLabelPaintAtSamePointerState(string css, int expected)
        {
            string packagePath = PackageInfo.FindForAssembly(typeof(VmUiFocusAppearanceAudit).Assembly).assetPath;
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(packagePath + "/Editor/Fixtures/Default Theme.tss");
            var sheet = ScriptableObject.CreateInstance<StyleSheet>();
            var host = new VisualElement();
            var label = new Label("Focus fixture") { name = "Description", focusable = true };
            label.AddToClassList("target");
            host.styleSheets.Add(sheet);
            host.Add(label);
            var issues = new List<VmAutomationUssStyleAuditIssue>();
            var coverage = new VmUiFeedbackCoverage();
            try
            {
                VmUiButtonFeedbackSelfTests.Import(sheet, ".target { color: white; }" + css);
                using (var panel = new VmUiFeedbackPanel(host, theme))
                    foreach (var step in VmUiFocusAppearanceAudit.Steps(panel, new List<VisualElement> { label },
                                 "Focus Fixture.uxml", coverage, issues.Add)) { }

                Assert.That(coverage.FocusOwners, Is.EqualTo(1));
                Assert.That(coverage.FocusPairs, Is.EqualTo(3));
                Assert.That(issues.Count, Is.EqualTo(expected));
                Assert.That(issues.All(issue => issue.Kind == VmUiFocusAppearanceAudit.NativeFinding &&
                    issue.Token == "Description" && issue.Property == "color"), Is.True);
            }
            finally { Object.DestroyImmediate(sheet); }
        }

        [Test]
        public void NativeCascadeFeedbackAndRetirementControls()
        {
            var cases = VmUiButtonFeedbackSelfTests.Run().Concat(VmUiButtonContrastSelfTests.Run()).ToArray();
            Assert.That(cases.Length, Is.GreaterThanOrEqualTo(12));
            foreach (var result in cases)
                Assert.That(result["passed"], Is.True, MiniJson.Serialize(result));
        }
    }
}
