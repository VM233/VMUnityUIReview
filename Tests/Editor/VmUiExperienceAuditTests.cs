using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using VMUnityAutomation.Runtime;

namespace VMUnityAutomation.Editor.Tests
{
    [Category(VmAutomationPackageTestCommands.DefaultPackageSmokeCategory)]
    [Category(VmAutomationPackageTestCommands.FullPackageRegressionCategory)]
    public sealed class VmUiExperienceAuditTests
    {
        [TestCase(false), TestCase(true)]
        public void DirectedPlacementAdmitsForwardAndReverseDestinations(bool reverse)
        {
            var values = new[] { 84f, 180f, 347f, 462f, 474f, 474f };
            var frames = values.Select((value, index) => new VmUiTransitionAudit.Frame
            {
                Number = index, Seconds = index * .02, Published = true,
                Position = reverse ? new Vector2(558 - value, 208) : new Vector2(value, 208)
            }).ToArray();
            Assert.That(VmUiTransitionAudit.Review(frames, true, 100, .25f, true).Passed, Is.True);
        }

        [TestCase(false), TestCase(true)]
        public void DirectedPlacementRejectsBackwardDetoursAndEndpointOvershoot(bool overshoot)
        {
            // A real warm placement can contain smooth intermediate frames and still move backward first.
            var values = overshoot ? new[] { 84f, 180f, 490f, 480f, 474f, 474f }
                : new[] { 84f, 32f, 347f, 462f, 474f, 474f };
            var frames = values.Select((value, index) => new VmUiTransitionAudit.Frame
            {
                Number = index, Seconds = index * .02, Published = true, Position = new Vector2(value, 208)
            }).ToArray();
            Assert.That(VmUiTransitionAudit.Review(frames, true, 100, .25f).Passed, Is.True,
                "Timing, settlement and intermediate frames alone miss this counterexample.");
            Assert.That(VmUiTransitionAudit.Review(frames, true, 100, .25f, true).Findings,
                Does.Contain("position-reversal"));
        }

        private sealed class AuditWindow : EditorWindow { }
        private AuditWindow window;
        private EditorWindow previousFocus;
        private VisualElement surface;
        private Button action;
        private Label requirement;

        [UnitySetUp]
        public IEnumerator AttachNativePanel()
        {
            previousFocus = EditorWindow.focusedWindow;
            window = ScriptableObject.CreateInstance<AuditWindow>();
            window.position = new Rect(100, 100, 480, 400);
            surface = new VisualElement { name = "AuditSurface" };
            Place(surface, 0, 0, 440, 340);
            action = new Button { name = "Action", text = "Continue" };
            Place(action, 20, 20, 180, 48);
            requirement = new Label("Wood 2 / 3") { name = "Requirement" };
            Place(requirement, 20, 90, 280, 40);
            requirement.style.fontSize = 16;
            requirement.style.color = Color.black;
            surface.Add(action);
            surface.Add(requirement);
            window.rootVisualElement.Add(surface);
            window.Show();
            yield return null;
            yield return null;
            Assert.That(surface.panel, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator RetireNativePanel()
        {
            if (window != null) window.Close();
            if (previousFocus != null) previousFocus.Focus();
            yield return null;
        }

#if UNITY_6000_7_OR_NEWER
        [UnityTest]
        public IEnumerator NativeGapCountsActiveNeighboursAndWrappedLines()
        {
            var group = new VisualElement { name = "Offers" };
            Place(group, 20, 145, 140, 120);
            group.style.flexDirection = FlexDirection.Row;
            group.style.flexWrap = Wrap.Wrap;
            group.style.rowGap = 12;
            group.style.columnGap = 10;
            surface.Add(group);

            for (int index = 0; index < 3; index++)
            {
                var item = new VisualElement();
                item.style.width = 60;
                item.style.height = 30;
                item.style.flexShrink = 0;
                group.Add(item);
            }
            var decoration = new VisualElement();
            Place(decoration, 8, 1, 80, 30);
            group.Insert(1, decoration);
            yield return null;

            var wrapped = Review();
            AssertPass(wrapped);
            Assert.That(wrapped.NativeGapContainers, Is.EqualTo(1));
            Assert.That(wrapped.NativeGapComparisons, Is.EqualTo(2));
            Assert.That(wrapped.NativeUnsupportedGapContainers, Is.Zero);
            Assert.That(group[2].layout.xMin - group[0].layout.xMax, Is.EqualTo(10).Within(1));
            Assert.That(group[3].layout.yMin - group[0].layout.yMax, Is.EqualTo(12).Within(1));

            group[2].style.display = DisplayStyle.None;
            yield return null;
            var reduced = Review();
            AssertPass(reduced);
            Assert.That(reduced.NativeGapComparisons, Is.EqualTo(1));
            Assert.That(group[3].layout.xMin - group[0].layout.xMax, Is.EqualTo(10).Within(1));
            Assert.That(group[3].layout.yMin, Is.EqualTo(group[0].layout.yMin).Within(1));
        }

        [UnityTest]
        public IEnumerator ZIndexChangesTheNativeOverlapHitWithoutReorderingTheTree()
        {
            var front = new VisualElement { name = "Front" };
            var behind = new VisualElement { name = "Behind" };
            Place(front, 20, 145, 110, 85);
            Place(behind, 30, 150, 110, 85);
            surface.Add(front);
            surface.Add(behind);
            var expected = new VmUiAuditExpectation
            {
                Element = front,
                Owner = "overlay",
                Geometry = new VmUiAuditExpectation.GeometryContract
                {
                    Kind = VmUiAuditExpectation.GeometryKind.HitOrder,
                    Reference = behind
                }
            };
            var options = Options();
            options.GeometryOnly = true;
            yield return null;

            var wrong = VmUiExperienceAudit.Review(surface, options, new[] { expected });
            AssertRule(wrong, "hit-order");
            Assert.That(wrong.HitOrderChecks, Is.EqualTo(1));
            Assert.That(wrong.Findings.Single(finding => finding.Rule == "hit-order").Observed, Is.EqualTo(behind.name));

            front.style.zIndex = 1;
            yield return null;
            var correct = VmUiExperienceAudit.Review(surface, options, new[] { expected });
            AssertPass(correct);
            Assert.That(correct.HitOrderChecks, Is.EqualTo(1));
            Assert.That(surface.IndexOf(front), Is.LessThan(surface.IndexOf(behind)));
            Assert.That(Review().NativeStackingContexts, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator NativePaintInventoryTracksGradientsAndBoxShadows()
        {
            var tile = new VisualElement { name = "NativePaint" };
            Place(tile, 20, 145, 160, 44);
            surface.Add(tile);
            Assert.That(Review().NativeBackgroundGradients, Is.Zero);

            tile.style.backgroundImage = Background.FromGradient(BackgroundGradient.Linear(Mathf.PI / 2, new[]
            {
                BackgroundGradientStop.Percent(Color.red, 0),
                BackgroundGradientStop.Percent(Color.blue, 1)
            }));
            tile.style.boxShadow = new BoxShadow { offset = new Vector2(8, 8), color = Color.black };
            yield return null;
            var painted = Review();
            AssertPass(painted);
            Assert.That(painted.NativeBackgroundGradients, Is.EqualTo(1));
            Assert.That(painted.NativeBoxShadows, Is.EqualTo(1));
        }
#endif

        [UnityTest]
        public IEnumerator EmptyListReviewRejectsNativeCopyAndAcceptsTheAuthoredEmptyState()
        {
            var list = new ListView { name = "SavedRuns", selectionType = SelectionType.None };
            list.makeItem = () => new Label();
            list.bindItem = (row, index) => ((Label)row).text = (string)list.itemsSource[index];
            list.itemsSource = Array.Empty<string>();
            Place(list, 20, 145, 280, 125);
            surface.Add(list);
            yield return null;

            var generated = list.Q<Label>(className: ListView.emptyLabelUssClassName);
            Assert.That(generated, Is.Not.Null, "The negative control needs the actual native default label.");
            Assert.That(generated.text, Is.Not.Empty);
            var authored = new Label(generated.text) { name = "AuthoredCopy" };
            Place(authored, 20, 280, 280, 32);
            surface.Add(authored);
            yield return null;

            var original = Review();
            AssertRule(original, VmUiExperienceAudit.NativeEmptyListLabelRule);
            Assert.That(original.NativeEmptyListLabels, Is.EqualTo(1));
            var finding = original.Findings.Single(item => item.Rule == VmUiExperienceAudit.NativeEmptyListLabelRule);
            Assert.That(finding.Observed, Is.EqualTo(generated.text));
            Assert.That(finding.Path, Is.Not.Empty);

            generated.style.display = DisplayStyle.None;
            authored.text = "No saved runs";
            yield return null;
            var repaired = Review();
            AssertPass(repaired);
            Assert.That(repaired.NativeEmptyListLabels, Is.EqualTo(1), "The hidden generated element is still inspected.");

            list.itemsSource = new[] { "Saved run" };
            yield return null;
            var populated = Review();
            AssertPass(populated);
            Assert.That(populated.NativeEmptyListLabels, Is.Zero);

            list.itemsSource = new List<string>();
            yield return null;
            AssertRule(Review(), VmUiExperienceAudit.NativeEmptyListLabelRule);
        }

        [UnityTest]
        public IEnumerator AlignmentIntentRejectsTopAlignedStretchedSeparatorAndAcceptsCenteredText()
        {
            var chord = new VisualElement();
            Place(chord, 20, 160, 280, 40);
            chord.style.flexDirection = FlexDirection.Row;
            chord.style.alignItems = Align.Center;
            chord.AddToClassList("ui-audit-center-y");
            chord.AddToClassList("ui-audit-row");
            var key = new Button { text = "Control" };
            key.style.width = 90; key.style.height = 30;
            var separator = new Label("+");
            separator.style.height = 30; separator.style.width = 20;
            separator.style.marginTop = separator.style.marginBottom = 0;
            separator.style.paddingTop = separator.style.paddingBottom = 0;
            separator.style.unityTextAlign = TextAnchor.UpperCenter;
            chord.Add(key); chord.Add(separator); surface.Add(chord);
            yield return null;
            AssertRule(Review(), "layout-align-center-y");
            separator.style.unityTextAlign = TextAnchor.MiddleCenter;
            yield return null;
            Assert.That(Review().Findings.Any(f => f.Rule.StartsWith("layout-")), Is.False);
            separator.style.marginTop = 12;
            yield return null;
            AssertRule(Review(), "layout-align-center-y");
            separator.style.display = DisplayStyle.None;
            yield return null;
            Assert.That(Review().Findings.Any(f => f.Rule.StartsWith("layout-")), Is.False);
        }

#if UNITY_6000_0_OR_NEWER
        [UnityTest]
        public IEnumerator PeerWidthsUseNativeContentContainerAndRejectUnequalContentBasis()
        {
            var tabs = new ToggleButtonGroup { name = "Workflow" };
            Place(tabs, 20, 160, 300, 40);
            tabs.AddToClassList("ui-audit-equal-width");
            var a = new Button { text = "Learn" };
            var b = new Button { text = "Automatic combat" };
            tabs.Add(a); tabs.Add(b); surface.Add(tabs);
            a.style.width = 70; b.style.width = 160;
            yield return null;
            AssertRule(Review(), "layout-align-equal-width");
            a.style.width = b.style.width = 120;
            yield return null;
            var valid = Review();
            Assert.That(valid.LayoutPeerComparisons, Is.GreaterThan(0));
            Assert.That(valid.Findings.Any(f => f.Rule == "layout-align-equal-width"), Is.False);
        }
#endif

        [Test]
        public void TransitionWitnessRejectsOriginalWaitAndSnap()
        {
            VmUiTransitionAudit.Frame F(int n, float x, bool published = true) =>
                new VmUiTransitionAudit.Frame { Number = n, Seconds = n * .02, Position = new Vector2(x, 0), Published = published };
            var valid = new[] { F(0, 0), F(1, 30), F(2, 60), F(3, 90), F(4, 100), F(5, 100), F(6, 100) };
            Assert.That(VmUiTransitionAudit.Review(valid, true, 150, .25f).Passed, Is.True);
            var delayed = (VmUiTransitionAudit.Frame[])valid.Clone();
            delayed[0] = F(0, 0, false);
            Assert.That(VmUiTransitionAudit.Review(delayed, true, 150, .25f).Findings, Does.Contain("delayed-publication"));
            var snap = new[] { F(0, 0), F(1, 100), F(2, 100), F(3, 100) };
            Assert.That(VmUiTransitionAudit.Review(snap, true, 150, .25f).Findings, Does.Contain("position-snap"));
            Assert.That(VmUiTransitionAudit.Review(new[] { F(0, 100), F(1, 100), F(2, 100) }, false, 150, .25f).Passed, Is.True);
            Assert.Throws<ArgumentException>(() => VmUiTransitionAudit.Review(new[] { F(0, 0), F(0, 50), F(1, 100) }, true, 150, .25f));
        }

        [Test]
        public void InputBaselineAndCompletedPaintKeepTheirActualSharedNativeFrame()
        {
            var frames = new[]
            {
                new VmUiTransitionAudit.Frame { Number = 4, Phase = VmUiTransitionAudit.SamplePhase.InputBaseline,
                    Seconds = 1, Position = Vector2.zero, Published = true },
                new VmUiTransitionAudit.Frame { Number = 4, Seconds = 1.01,
                    Position = new Vector2(50, 0), Published = true },
                new VmUiTransitionAudit.Frame { Number = 5, Seconds = 1.02,
                    Position = new Vector2(100, 0), Published = true },
                new VmUiTransitionAudit.Frame { Number = 6, Seconds = 1.03,
                    Position = new Vector2(100, 0), Published = true }
            };
            Assert.That(VmUiTransitionAudit.Review(frames, true, 100, .25f).Passed, Is.True);
            frames[0].Phase = VmUiTransitionAudit.SamplePhase.CompletedFrame;
            Assert.Throws<ArgumentException>(() => VmUiTransitionAudit.Review(frames, true, 100, .25f));
            frames[0].Phase = VmUiTransitionAudit.SamplePhase.InputBaseline;
            frames[2].Number = 4;
            Assert.Throws<ArgumentException>(() => VmUiTransitionAudit.Review(frames, true, 100, .25f));
        }

        [Test]
        public void InputBaselineCannotAppearAfterTheInitialSampleOrInventAPhase()
        {
            var frames = new[]
            {
                new VmUiTransitionAudit.Frame { Number = 4, Seconds = 1, Published = true },
                new VmUiTransitionAudit.Frame { Number = 5, Phase = VmUiTransitionAudit.SamplePhase.InputBaseline,
                    Seconds = 1.01, Published = true },
                new VmUiTransitionAudit.Frame { Number = 6, Seconds = 1.02, Published = true }
            };
            Assert.Throws<ArgumentException>(() => VmUiTransitionAudit.Review(frames, false, 100, .25f));
            frames[1].Phase = VmUiTransitionAudit.SamplePhase.CompletedFrame;
            frames[0].Phase = (VmUiTransitionAudit.SamplePhase)9;
            Assert.Throws<ArgumentException>(() => VmUiTransitionAudit.Review(frames, false, 100, .25f));
        }

        [Test]
        public void ReturningMotionRetainsItsIntermediatePaintsAndRejectsStationaryCoverage()
        {
            float[] opacity = { 1000, 926.5f, 964.9583f, 987.9583f, 998.5f, 1000, 1000 };
            var frames = opacity.Select((value, index) => new VmUiTransitionAudit.Frame
            {
                Number = index, Seconds = index * .016, Position = new Vector2(value, 0), Published = true
            }).ToArray();
            var report = VmUiTransitionAudit.Review(frames, true, 100, 1);
            Assert.That(report.Passed, Is.True, string.Join(",", report.Findings));
            Assert.That(report.IntermediateFrames, Is.GreaterThan(0));
            for (int index = 0; index < frames.Length; index++) frames[index].Position = Vector2.zero;
            Assert.That(VmUiTransitionAudit.Review(frames, true, 100, 1).Findings,
                Does.Contain("motion-coverage-empty"));
        }

        [UnityTest]
        public IEnumerator EmptyRowsAndAllAlignmentAxesHaveMatchedNegativeControls()
        {
            var group = new VisualElement();
            Place(group, 20, 160, 180, 100);
            group.AddToClassList("ui-audit-nonempty-rows");
            var child = new VisualElement();
            child.style.width = 40; child.style.height = 30;
            group.Add(child); surface.Add(group);
            yield return null;
            AssertRule(Review(), "layout-empty-row");
            child.Add(new Label("Value"));
            yield return null;
            Assert.That(Review().Findings.Any(f => f.Rule == "layout-empty-row"), Is.False);
            string[] axes = { "left", "right", "top", "bottom", "center-x", "center-y" };
            foreach (string axis in axes)
            {
                group.AddToClassList("ui-audit-align-" + axis);
                if (axis.StartsWith("center")) group.AddToClassList("ui-audit-" + axis);
                child.style.width = 180; child.style.height = 100;
                child.style.marginLeft = child.style.marginTop = 0;
                child.style.flexShrink = 0;
                yield return null;
                Assert.That(Review().Findings.Any(f => f.Rule.StartsWith("layout-align-")), Is.False, axis);
                if (axis == "left" || axis == "right" || axis == "center-x") child.style.marginLeft = 12;
                else child.style.marginTop = 12;
                yield return null;
                AssertRule(Review(), "layout-align-" + axis);
                group.RemoveFromClassList("ui-audit-align-" + axis);
                group.RemoveFromClassList("ui-audit-" + axis);
            }
        }

        [UnityTest]
        public IEnumerator NativeBestFitUsesItsConstraintsAndStillRejectsMinimumFontOverflow()
        {
#if UNITY_6000_3_OR_NEWER
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/VmNativeBestFitAudit.uss");
            System.IO.File.WriteAllText(path, ".native-bestfit-audit { -unity-text-generator: advanced; -unity-text-auto-size: best-fit 10px 28px; }");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(path);
            requirement.styleSheets.Add(sheet);
            requirement.AddToClassList("native-bestfit-audit");
            requirement.style.whiteSpace = WhiteSpace.NoWrap;
            requirement.style.width = 70; requirement.style.height = 30;
            requirement.text = "Graphics";
            try
            {
                yield return null;
                yield return null;
                Assert.That(requirement.MeasureTextSize(requirement.text, 0, VisualElement.MeasureMode.Undefined,
                    0, VisualElement.MeasureMode.Undefined).x, Is.GreaterThan(requirement.contentRect.width),
                    "The old unconstrained measurement must reject this valid best-fit witness.");
                Assert.That(Review().Findings.Any(f => f.Rule == "text-overflow"), Is.False);
                requirement.text = new string('W', 100);
                yield return null;
                AssertRule(Review(), "text-overflow");
            }
            finally
            {
                requirement.styleSheets.Remove(sheet);
                requirement.RemoveFromClassList("native-bestfit-audit");
                Assert.That(AssetDatabase.DeleteAsset(path), Is.True);
            }
#else
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator NativeHitTestingDetectsOnlyTheObstructedControl()
        {
            AssertPass(Review());
            var overlay = new VisualElement { name = "BlockingOverlay" };
            Place(overlay, 20, 20, 180, 48);
            surface.Add(overlay);
            yield return null;
            AssertRule(Review(), "hit-target-obstructed");
            overlay.RemoveFromHierarchy();
            yield return null;
            AssertPass(Review());
        }

        [UnityTest]
        public IEnumerator SharedVisibleBoundsRejectUnlaidAndDisjointGeometry()
        {
            var pending = new VisualElement { name = "PendingNativeLayout" };
            Place(pending, 10, 160, 100, 60); surface.Add(pending);
            Assert.That(float.IsNaN(pending.layout.width), Is.True);
            Assert.That(VmUiExperienceAudit.VisibleBounds(pending, surface.worldBound).size, Is.EqualTo(Vector2.zero));
            yield return null;
            var settled = VmUiExperienceAudit.VisibleBounds(pending, surface.worldBound);
            Assert.That(settled.width, Is.EqualTo(100).Within(.1));
            Assert.That(settled.height, Is.EqualTo(60).Within(.1));
            AssertPass(Review());
            Place(requirement, 500, 500, 100, 40); yield return null;
            var disjoint = VmUiExperienceAudit.VisibleBounds(requirement, new Rect(0, 0, 100, 100));
            Assert.That(disjoint.width <= 0 || disjoint.height <= 0, Is.True);
        }

        [UnityTest]
        public IEnumerator SharedVisibleBoundsPreserveNativePartialAndZeroClipping()
        {
            var clip = new VisualElement(); Place(clip, 0, 0, 100, 160);
            clip.style.overflow = Overflow.Hidden;
            surface.Add(clip); clip.Add(requirement);
            yield return null;
            var partial = VmUiExperienceAudit.VisibleBounds(requirement, surface.worldBound);
            Assert.That(partial.width, Is.EqualTo(80).Within(.1));
            Assert.That(partial.height, Is.EqualTo(40).Within(.1));
            Assert.That(partial.width, Is.LessThan(requirement.worldBound.width));
            clip.style.height = 0; yield return null;
            var empty = VmUiExperienceAudit.VisibleBounds(requirement, surface.worldBound);
            Assert.That(empty.width <= 0 || empty.height <= 0, Is.True);
            clip.style.height = 160; yield return null;
            var restored = VmUiExperienceAudit.VisibleBounds(requirement, surface.worldBound);
            Assert.That(restored, Is.EqualTo(partial));
        }

        [UnityTest]
        public IEnumerator NativeSizeAndAncestorClipHaveMatchedControls()
        {
            AssertPass(Review());
            action.style.width = 12;
            yield return null;
            AssertRule(Review(), "hit-target-small");
            action.style.width = 180;
            var clip = new VisualElement();
            Place(clip, 0, 0, 100, 160);
            clip.style.overflow = Overflow.Hidden;
            surface.Add(clip);
            clip.Add(requirement);
            yield return null;
            AssertRule(Review(), "ancestor-clipping");
            surface.Add(requirement);
            clip.RemoveFromHierarchy();
            yield return null;
            AssertPass(Review());
        }

        [UnityTest]
        public IEnumerator HiddenDisplayAndOverriddenVisibilityFollowNativeSemantics()
        {
            surface.style.display = DisplayStyle.None;
            yield return null;
            Assert.That(VmUiExperienceAudit.Displayed(requirement), Is.False);
            surface.style.display = DisplayStyle.Flex;
            surface.style.visibility = Visibility.Hidden;
            requirement.style.visibility = Visibility.Visible;
            yield return null;
            Assert.That(requirement.resolvedStyle.visibility, Is.EqualTo(Visibility.Visible));
            Assert.That(VmUiExperienceAudit.Displayed(requirement), Is.True);
            requirement.style.visibility = StyleKeyword.Null;
            yield return null;
            Assert.That(VmUiExperienceAudit.Displayed(requirement), Is.False);
        }

        [UnityTest]
        public IEnumerator RequiredInformationCannotBeDimmedByDisabledContainer()
        {
            var contracts = new[] { new VmUiAuditExpectation { Owner = "Eligibility", Element = requirement,
                Displayed = true, MinimumOpacity = .8f } };
            AssertPass(Review(contracts));
            surface.style.opacity = .2f;
            yield return null;
            AssertRule(Review(contracts), "expectation-opacity");
            surface.style.opacity = 1;
            yield return null;
            AssertPass(Review(contracts));
        }

        [UnityTest]
        public IEnumerator ChangedAuthoritativeModelDetectsStaleTextAndEligibility()
        {
            int wood = 2;
            Func<VmUiAuditExpectation[]> capture = () => new[] {
                new VmUiAuditExpectation { Owner = "Inventory", Element = requirement, Text = "Wood " + wood + " / 3" },
                new VmUiAuditExpectation { Owner = "Eligibility", Element = action, Enabled = wood >= 3 } };
            action.SetEnabled(false);
            yield return null;
            AssertPass(Review(capture()));
            wood = 3;
            AssertRule(Review(capture()), "expectation-text");
            AssertRule(Review(capture()), "expectation-enabled");
            requirement.text = "Wood 3 / 3";
            action.SetEnabled(true);
            yield return null;
            AssertPass(Review(capture()));
        }

        [UnityTest]
        public IEnumerator NativeTextMeasurementFindsClippedTranslation()
        {
            AssertPass(Review());
            requirement.style.whiteSpace = WhiteSpace.NoWrap;
            requirement.style.width = 30;
            yield return null;
            AssertRule(Review(), "text-overflow");
            requirement.style.width = 280;
            yield return null;
            AssertPass(Review());
        }

        [UnityTest]
        public IEnumerator BrandContractUsesResolvedNativeAsset()
        {
            var texture = new Texture2D(4, 4);
            try
            {
                var contracts = new[] { new VmUiAuditExpectation { Owner = "Branding", Element = action, Background = texture } };
                AssertRule(Review(contracts), "expectation-background");
                action.style.backgroundImage = new StyleBackground(texture);
                yield return null;
                AssertPass(Review(contracts));
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        [UnityTest]
        public IEnumerator WrappedTextUsesTheSameDeclaredWidthAndHeightTolerance()
        {
            requirement.text = "Native wrapping boundary";
            requirement.style.whiteSpace = WhiteSpace.Normal;
            requirement.style.paddingLeft = requirement.style.paddingRight = 0;
            requirement.style.paddingTop = requirement.style.paddingBottom = 0;
            yield return null;
            var intrinsic = requirement.MeasureTextSize(requirement.text, 0, VisualElement.MeasureMode.Undefined,
                0, VisualElement.MeasureMode.Undefined);
            requirement.style.width = intrinsic.x - 1;
            requirement.style.height = intrinsic.y;
            yield return null;
            var content = requirement.contentRect;
            var options = Options();
            var strict = requirement.MeasureTextSize(requirement.text, content.width, VisualElement.MeasureMode.AtMost,
                0, VisualElement.MeasureMode.Undefined);
            TestContext.WriteLine($"Native text tolerance: intrinsic={intrinsic}; content={content}; strict={strict}.");
            Assert.That(intrinsic.x - content.width, Is.GreaterThan(0).And.LessThanOrEqualTo(options.GeometryTolerance));
            Assert.That(strict.y, Is.GreaterThan(content.height + options.GeometryTolerance),
                "The native strict-width control must reproduce the extra-line rejection.");
            AssertPass(Review());
            requirement.style.width = intrinsic.x - 4;
            yield return null;
            AssertRule(Review(), "text-overflow");
        }

        [UnityTest]
        public IEnumerator ContentContainersUsePhysicalAncestryForRigidGeometryOpacityAndVisibility()
        {
            var scroll = new ScrollView();
            Place(scroll, 20, 160, 240, 120);
            var child = new VisualElement { name = "ContentContainerChild" };
            Place(child, 0, 0, 60, 40);
            scroll.contentContainer.style.marginTop = 7;
            scroll.Add(child);
            surface.Add(scroll);
            var contracts = new[]
            {
                new VmUiAuditExpectation { Owner = "PhysicalAncestry", Element = child,
                    Geometry = new VmUiAuditExpectation.GeometryContract
                    { Kind = VmUiAuditExpectation.GeometryKind.Untransformed } }
            };
            var options = Options(); options.GeometryOnly = true;
            yield return null;
            surface.panel.Pick(Vector2.zero);
            Assert.That(child.parent, Is.SameAs(scroll));
            Assert.That(child.hierarchy.parent, Is.SameAs(scroll.contentContainer));
            Assert.That(VmUiExperienceAudit.Review(surface, options, contracts).Passed, Is.True);
#if UNITY_2022_2_OR_NEWER
            child.style.translate = new Translate(0, 1);
#else
            child.transform.position = new Vector3(0, 1, 0);
#endif
            yield return null;
            surface.panel.Pick(Vector2.zero);
            AssertRule(VmUiExperienceAudit.Review(surface, options, contracts), "visual-attached-transform");
#if UNITY_2022_2_OR_NEWER
            child.style.translate = new Translate(0, 0);
#else
            child.transform.position = Vector3.zero;
#endif
            scroll.contentContainer.style.opacity = .2f;
            yield return null;
            surface.panel.Pick(Vector2.zero);
            Assert.That(VmUiExperienceAudit.EffectiveOpacity(child), Is.EqualTo(.2f).Within(.001f));
            scroll.contentContainer.style.display = DisplayStyle.None;
            yield return null;
            surface.panel.Pick(Vector2.zero);
            Assert.That(VmUiExperienceAudit.Displayed(child), Is.False);
        }

        [UnityTest]
        public IEnumerator FrameSeamsRejectMovedAndPressedControlsWithoutLosingAncestorScale()
        {
            var frame = new VisualElement { name = "Frame" };
            var tab = new VisualElement { name = "AttachedTab" };
            Place(frame, 20, 160, 200, 80); Place(tab, 220, 173, 60, 54);
            surface.Add(frame); surface.Add(tab);
            var contracts = new[]
            {
                new VmUiAuditExpectation { Owner = "Frame", Element = tab, Geometry = new VmUiAuditExpectation.GeometryContract
                { Kind = VmUiAuditExpectation.GeometryKind.Anchors, Reference = frame, TolerancePixels = 1,
                    ElementAnchor = new Vector2(0, .5f), ReferenceAnchor = new Vector2(1, .5f) } },
                new VmUiAuditExpectation { Owner = "Frame", Element = tab, Geometry = new VmUiAuditExpectation.GeometryContract
                { Kind = VmUiAuditExpectation.GeometryKind.Untransformed } }
            };
            yield return null;
            AssertPass(Review(contracts));
            Assert.That(Review(contracts).GeometryChecks, Is.EqualTo(2));
            tab.style.left = 223;
            yield return null;
            AssertRule(Review(contracts), "visual-anchor");
            tab.style.left = 220;
#if UNITY_2022_2_OR_NEWER
            tab.style.scale = new Scale(new Vector3(.98f, .98f, 1));
#else
            tab.transform.scale = new Vector3(.98f, .98f, 1);
#endif
            yield return null;
            AssertRule(Review(contracts), "visual-attached-transform");
#if UNITY_2022_2_OR_NEWER
            tab.style.scale = new Scale(Vector3.one);
            surface.style.scale = new Scale(new Vector3(1.5f, 1.5f, 1));
#else
            tab.transform.scale = Vector3.one;
            surface.transform.scale = new Vector3(1.5f, 1.5f, 1);
#endif
            yield return null;
            Assert.That(Review(contracts).Findings.Any(f => f.Rule.StartsWith("visual-")), Is.False);
        }

        [UnityTest]
        public IEnumerator IconCanvasRejectsShadowInsetsAnd42PixelShrinkButRetainsSourceTransparency()
        {
            var texture = new Texture2D(16, 16);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), Vector2.one * .5f);
            try
            {
                var frame = new VisualElement(); var icon = new VisualElement();
                Place(frame, 20, 160, 54, 54); Place(icon, 3, 3, 48, 48);
                frame.Add(icon); surface.Add(frame); icon.style.backgroundImage = new StyleBackground(sprite);
#if UNITY_2022_2_OR_NEWER
                icon.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
#else
                icon.style.unityBackgroundScaleMode = ScaleMode.StretchToFill;
#endif
                var contracts = new[]
                {
                    new VmUiAuditExpectation { Owner = "Slot", Element = icon, Geometry = new VmUiAuditExpectation.GeometryContract
                    { Kind = VmUiAuditExpectation.GeometryKind.Insets, Reference = frame, Insets = Vector4.one * 3, TolerancePixels = 1 } },
                    new VmUiAuditExpectation { Owner = "Slot", Element = icon, Geometry = new VmUiAuditExpectation.GeometryContract
                    { Kind = VmUiAuditExpectation.GeometryKind.PixelScale, PixelUnits = 3, TolerancePixels = 1 } }
                };
                yield return null;
                AssertPass(Review(contracts));
                Place(icon, 6, 6, 42, 42);
                yield return null;
                AssertRule(Review(contracts), "visual-frame-inset");
                AssertRule(Review(contracts), "visual-image-pixels");
                Place(icon, 3, 6, 48, 45);
                yield return null;
                AssertRule(Review(contracts), "visual-frame-inset");
                AssertRule(Review(contracts), "visual-image-pixels");
                icon.style.display = DisplayStyle.None;
                yield return null;
                Assert.Throws<ArgumentException>(() => Review(contracts));
            }
            finally { UnityEngine.Object.DestroyImmediate(sprite); UnityEngine.Object.DestroyImmediate(texture); }
        }

        [UnityTest]
        public IEnumerator ExplicitGapUsesNativeEdgesAndRejectsZeroOrDetachedReferences()
        {
            var first = new VisualElement(); var next = new VisualElement();
            Place(first, 20, 160, 80, 33); Place(next, 70, 202, 30, 30);
            surface.Add(first); surface.Add(next);
            var contract = new VmUiAuditExpectation { Owner = "Party", Element = next,
                Geometry = new VmUiAuditExpectation.GeometryContract { Kind = VmUiAuditExpectation.GeometryKind.Anchors, TolerancePixels = 1,
                    Reference = first, ReferenceAnchor = new Vector2(0, 1), ReferenceOffset = new Vector2(0, 9), CheckX = false } };
            yield return null;
            AssertPass(Review(new[] { contract }));
            next.style.top = 193;
            yield return null;
            AssertRule(Review(new[] { contract }), "visual-anchor");
            first.RemoveFromHierarchy();
            Assert.Throws<ArgumentException>(() => Review(new[] { contract }));
            Assert.That(Review().GeometryChecks, Is.Zero, "No supplied geometry must never report an evaluated visual contract.");
        }

        [Test]
        public void DetachedAndOverBudgetInputsCannotReturnPassingReports()
        {
            Assert.Throws<ArgumentException>(() => VmUiExperienceAudit.Review(new VisualElement(), Options(), Array.Empty<VmUiAuditExpectation>()));
            Assert.Throws<VmUiAuditLimitException>(() => Review(new VmUiAuditExpectation[VmUiExperienceAudit.MaximumExpectations + 1]));
            var parent = surface;
            for (int index = 0; index <= VmUiExperienceAudit.MaximumDepth; index++)
            {
                var child = new VisualElement();
                parent.Add(child);
                parent = child;
            }
            Assert.Throws<VmUiAuditLimitException>(() => Review());
        }

        [UnityTest]
        public IEnumerator DeclaredGeometryScopeDoesNotQualifyCoveredBackgroundControlsOrEmptyInput()
        {
            var overlay = new VisualElement();
            Place(overlay, 20, 20, 180, 48); surface.Add(overlay);
            yield return null;
            AssertRule(Review(), "hit-target-obstructed");
            var options = Options(); options.GeometryOnly = true;
            var contract = new VmUiAuditExpectation { Owner = "Frame", Element = overlay,
                Geometry = new VmUiAuditExpectation.GeometryContract { Kind = VmUiAuditExpectation.GeometryKind.Untransformed } };
            var report = VmUiExperienceAudit.Review(surface, options, new[] { contract });
            AssertPass(report);
            Assert.That(report.MeasurementScope, Is.EqualTo("DeclaredGeometry"));
            Assert.That(report.GeometryChecks, Is.EqualTo(1));
            Assert.That(report.HitTests, Is.Zero);
            Assert.That(report.SemanticCoverage, Is.EqualTo("None"));
            Assert.Throws<ArgumentException>(() => VmUiExperienceAudit.Review(surface, options, Array.Empty<VmUiAuditExpectation>()));
            contract.Geometry = null;
            Assert.Throws<ArgumentException>(() => VmUiExperienceAudit.Review(surface, options, new[] { contract }));
        }

        [UnityTest]
        public IEnumerator DesignContractsRejectRedundantCaptionAndMisplacedAction()
        {
            var contracts = new[] {
                new VmUiAuditExpectation { Owner = "TaskDesign", Element = surface,
                    TextContent = new TextElement[] { action, requirement } },
                new VmUiAuditExpectation { Owner = "TaskDesign", Element = action, Group = surface }
            };
            var valid = Review(contracts);
            Assert.That(valid.InformationCompositionChecks, Is.GreaterThanOrEqualTo(3));
            AssertPass(valid);
            var redundant = new Label("Scan this QR code to join") { name = "RedundantCaption" };
            Place(redundant, 20, 145, 300, 30); surface.Add(redundant);
            yield return null;
            AssertRule(Review(contracts), "design-unclassified-text");
            redundant.style.display = DisplayStyle.None;
            yield return null;
            AssertPass(Review(contracts));
            redundant.style.display = DisplayStyle.Flex;
            yield return null;
            AssertRule(Review(contracts), "design-unclassified-text");
            redundant.RemoveFromHierarchy();
            var secondary = new VisualElement { name = "SecondaryTaskActions" };
            surface.Add(secondary);
            contracts[1].Group = secondary;
            yield return null;
            AssertRule(Review(contracts), "design-action-group");
            secondary.Add(action);
            yield return null;
            AssertPass(Review(contracts));
            contracts[0].TextContent = new TextElement[] { action, requirement, action };
            Assert.Throws<ArgumentException>(() => Review(contracts));
        }

        private VmUiAuditReport Review(IReadOnlyList<VmUiAuditExpectation> expectations = null) =>
            VmUiExperienceAudit.Review(surface, Options(), expectations ?? Array.Empty<VmUiAuditExpectation>());

        private static VmUiAuditOptions Options() => new VmUiAuditOptions
        { SourceIdentity = "native-fixture", Scenario = "matched-control", PixelsPerPanelUnit = 1 };

        private static void AssertPass(VmUiAuditReport report)
        {
            Assert.That(report.Complete, Is.True);
            Assert.That(report.ManualVisualReviewRequired, Is.True);
            Assert.That(report.Passed, Is.True, string.Join("\n", report.Findings.Select(item => item.Rule + ": " + item.ElementName + " " + item.Message +
                " actual=" + item.Observed + " expected=" + item.Expected + " tolerance=" + item.Required)));
            TestContext.WriteLine("Native review: " + report.ElapsedMilliseconds + "ms, " + report.ScannedElements + " nodes.");
        }

        private static void AssertRule(VmUiAuditReport report, string rule)
        {
            Assert.That(report.Complete, Is.True);
            Assert.That(report.Passed, Is.False);
            Assert.That(report.Findings.Any(item => item.Rule == rule), Is.True,
                "Expected " + rule + "; observed " + string.Join(", ", report.Findings.Select(item => item.Rule)));
        }

        private static void Place(VisualElement element, float x, float y, float width, float height)
        {
            element.style.position = Position.Absolute;
            element.style.left = x;
            element.style.top = y;
            element.style.width = width;
            element.style.height = height;
            element.style.marginLeft = 0;
            element.style.marginRight = 0;
            element.style.marginTop = 0;
            element.style.marginBottom = 0;
        }
    }
}
