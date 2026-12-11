using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine.UIElements;
using UssRule = VMUnityAutomation.Editor.VmAutomationUssAuditContext.UssRule;

namespace VMUnityAutomation.Editor
{
    internal static class VmUiFocusAppearanceAudit
    {
        internal const string SelectorFinding = "focus-style-selector";
        internal const string NativeFinding = "focus-appearance-differs";

        // Comments were removed by the USS parser. Skip quoted text and escaped punctuation;
        // match the entire pseudo-class name, including CSS identifier escapes.
        private static readonly Regex PseudoClass = new Regex(
            @"(?:""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*'|\\.)|:(?<name>(?:[\w-]|\\(?:[a-f0-9]{1,6}(?:\r\n|[ \t\r\n\f])?|[^\r\n\f]))+)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex EscapedIdentifier = new Regex(
            @"\\(?:([a-fA-F0-9]{1,6})(?:\r\n|[ \t\r\n\f])?|([^\r\n\f]))", RegexOptions.Compiled);
        private static readonly HashSet<string> FocusNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "focus", "focus-visible", "focus-within"
        };

        internal static void AuditSelectors(IEnumerable<UssRule> rules, Action<VmAutomationUssStyleAuditIssue> record)
        {
            foreach (UssRule rule in rules)
            foreach (string selector in rule.Selectors)
            {
                Match focus = PseudoClass.Matches(selector).Cast<Match>()
                    .FirstOrDefault(match => match.Groups["name"].Success &&
                        FocusNames.Contains(EscapedIdentifier.Replace(match.Groups["name"].Value, DecodeEscape)));
                if (focus == null) continue;
                record(new VmAutomationUssStyleAuditIssue
                {
                    AssetPath = rule.AssetPath, Line = rule.Line, Selector = selector, Token = focus.Value,
                    Severity = "error", Kind = SelectorFinding,
                    Message = "Remove the focus-dependent selector. Put the appearance on the control's normal, hover, pressed, or selected state as appropriate."
                });
            }
        }

        private static string DecodeEscape(Match match)
        {
            if (!match.Groups[1].Success) return match.Groups[2].Value;
            int codePoint = Convert.ToInt32(match.Groups[1].Value, 16);
            return codePoint > 0 && codePoint <= 0x10ffff && (codePoint < 0xd800 || codePoint > 0xdfff)
                ? char.ConvertFromUtf32(codePoint) : "\ufffd";
        }

        internal static IEnumerable<object> Steps(VmUiFeedbackPanel panel, List<VisualElement> nodes,
            string path, VmUiFeedbackCoverage coverage, Action<VmAutomationUssStyleAuditIssue> record)
        {
            panel.SetState(panel.Root, false, false, false);
            foreach (VisualElement owner in nodes)
            {
                if (!owner.focusable || !owner.enabledInHierarchy || !IsDisplayed(owner)) continue;

                var field = owner;
                for (VisualElement ancestor = owner; ancestor != null && ancestor != panel.Root;
                     ancestor = ancestor.hierarchy.parent)
                    if (ancestor.ClassListContains(BaseField<int>.ussClassName))
                    {
                        field = ancestor;
                        break;
                    }

                List<VisualElement> sampled = VmAutomationUssButtonFeedbackAuditor.Descendants(
                    field, VmUiFeedbackCoverage.MaximumDescendants);
                foreach (VisualElement node in sampled)
                {
                    node.style.transitionDuration = new List<TimeValue> { new TimeValue(0) };
                    node.style.transitionDelay = new List<TimeValue> { new TimeValue(0) };
                }

                var boolean = field as INotifyValueChanged<bool>;
                bool originalValue = boolean != null && boolean.value;
                bool selectableButton = owner is Button && panel.HasSelectionOwner(owner);
                bool originallyChecked = selectableButton && panel.IsChecked(owner);
                coverage.FocusOwners++;
                try
                {
                    CompareStates("");
                    if (boolean != null || selectableButton)
                    {
                        boolean?.SetValueWithoutNotify(!originalValue);
                        if (selectableButton) panel.SetChecked(owner, !originallyChecked);
                        CompareStates(" / alternate selection");
                    }
                }
                finally
                {
                    boolean?.SetValueWithoutNotify(originalValue);
                    if (selectableButton) panel.SetChecked(owner, originallyChecked);
                    panel.SetState(panel.Root, false, false, false);
                }
                yield return null;

                void CompareStates(string variant)
                {
                    // Keep the pointer and value state identical within each comparison.
                    // Fields can put the pointer on a generated input while the wrapper owns focus.
                    VisualElement input = field.Q(className: BaseField<int>.inputUssClassName);
                    VisualElement pointer = field.Q(className: "unity-base-slider__dragger") ?? input ?? owner;
                    Compare("normal" + variant, false, false);
                    Compare("hover" + variant, true, false);
                    Compare("pressed" + variant, true, true);

                    void Compare(string state, bool hovered, bool pressed)
                    {
                        VmUiButtonPaint[] before = Capture(false);
                        VmUiButtonPaint[] after = Capture(true);
                        coverage.FocusPairs++;
                        for (int i = 0; i < before.Length; i++)
                        {
                            if (!IsDisplayed(sampled[i], ignoreOwnVisibility: true)) continue;
                            string properties = string.Join(", ", before[i].FocusDifferences(after[i]));
                            if (properties.Length == 0) continue;
                            string ownerPath = VmAutomationUIToolkitElementUtility.GetElementPath(panel.Root, owner);
                            string target = VmAutomationUIToolkitElementUtility.GetElementPath(panel.Root, sampled[i]);
                            record(new VmAutomationUssStyleAuditIssue
                            {
                                AssetPath = path, Selector = ownerPath, Token = owner.name, Property = properties,
                                Severity = "error", Kind = NativeFinding,
                                Message = "Focus changes " + properties + " in " + state + " at " + target +
                                    ". Use the same resolved appearance with and without focus."
                            });
                        }

                        VmUiButtonPaint[] Capture(bool focused)
                        {
                            panel.SetState(pointer, hovered, pressed, focused, field, owner);
                            coverage.StateUpdates++;
                            return VmUiButtonPaint.Capture(sampled, coverage, focusAppearance: true);
                        }
                    }
                }
            }
        }

        private static bool IsDisplayed(VisualElement element, bool ignoreOwnVisibility = false)
        {
            if (!ignoreOwnVisibility && element.resolvedStyle.visibility == Visibility.Hidden) return false;
            // The sampled node may itself become hidden due to focus.
            if (ignoreOwnVisibility) element = element.hierarchy.parent;
            for (; element != null; element = element.hierarchy.parent)
                if (element.resolvedStyle.display == DisplayStyle.None || element.resolvedStyle.opacity <= 0)
                    return false;
            return true;
        }
    }
}
