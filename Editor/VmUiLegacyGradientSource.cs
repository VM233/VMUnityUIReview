using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using static VMUnityAutomation.Editor.VmAutomationUssStyleSheetParser;
using UssRule = VMUnityAutomation.Editor.VmAutomationUssAuditContext.UssRule;

namespace VMUnityAutomation.Editor
{
    internal static class VmUiLegacyGradientSource
    {
        internal const string LegacyProperty = "-unity-background-image-gradient";
        internal const string NativeProperty = "background-image";
        internal const string FindingKind = "legacy-background-gradient";
        internal const string NativeFindingKind = "invalid-background-gradient";
        internal static string FindingKindFor(string property) =>
            property == LegacyProperty ? FindingKind : NativeFindingKind;
#if UNITY_6000_7_OR_NEWER
        internal static bool Supported => true;
#else
        internal static bool Supported => false;
#endif

        internal static IEnumerable<Edit> Find(string path, string source,
            IReadOnlyList<UssRule> rules = null, XDocument document = null, string property = LegacyProperty)
        {
            if (!Supported || source.IndexOf(property, StringComparison.OrdinalIgnoreCase) < 0 &&
                !path.EndsWith(".uxml", StringComparison.OrdinalIgnoreCase))
                yield break;
            if (property == NativeProperty && !ContainsGradientFunction(source) && document == null)
                yield break;

            if (path.EndsWith(".uxml", StringComparison.OrdinalIgnoreCase))
            {
                document ??= XDocument.Parse(source, LoadOptions.PreserveWhitespace | LoadOptions.SetLineInfo);
                List<int> lineStarts = null;
                foreach (var element in document.Descendants())
                {
                    var attribute = element.Attribute("style");
                    if (attribute == null ||
                        attribute.Value.IndexOf(property, StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    var lineInfo = (IXmlLineInfo)attribute;
                    lineStarts ??= GetLineStarts(source);
                    int offset = lineStarts[lineInfo.LineNumber - 1] + lineInfo.LinePosition - 1;
                    int[] map = MapAttribute(source, offset, attribute.Value);
                    foreach (var edit in FindInBlock(attribute.Value, 0,
                                 element.Name.LocalName, lineInfo.LineNumber, property))
                    {
                        int index = map?[edit.Offset] ?? -1;
                        int end = map?[edit.Offset + property.Length] ?? -1;
                        bool ownsToken = index >= 0 && end - index == property.Length &&
                                         string.Compare(source, index, property, 0,
                                             property.Length, StringComparison.OrdinalIgnoreCase) == 0;
                        int line = ownsToken ? GetSourceLine(lineStarts, index) : edit.Line;
                        yield return new Edit(index, line, edit.Selector, edit.Value, ownsToken || property == NativeProperty
                            ? edit.Blocker : "The property token is XML-escaped or has no exact authored source span.");
                    }
                }
                yield break;
            }

            List<int> stylesheetLineStarts = null;
            foreach (var rule in rules ?? ParseStyleSheet(path, source))
            {
                string body = source.Substring(rule.BodyStart, rule.BodyLength);
                if (body.IndexOf(property, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                stylesheetLineStarts ??= GetLineStarts(source);
                foreach (var edit in FindInBlock(body, rule.BodyStart, rule.SelectorGroup, rule.Line, property))
                    yield return new Edit(edit.Offset, GetSourceLine(stylesheetLineStarts, edit.Offset),
                        edit.Selector, edit.Value, edit.Blocker);
            }
        }

        internal static string Replace(string source, IReadOnlyList<Edit> edits)
        {
            var updated = new StringBuilder(source.Length);
            int offset = 0;
            foreach (var edit in edits)
            {
                updated.Append(source, offset, edit.Offset - offset).Append(NativeProperty);
                offset = edit.Offset + LegacyProperty.Length;
            }
            updated.Append(source, offset, source.Length - offset);
            return updated.ToString();
        }

        private static IEnumerable<Edit> FindInBlock(string body, int offset, string selector, int line,
            string property)
        {
            var declarations = ParseDeclarationRanges(body, includeEmptyValues: true);
            bool hasNative = property == LegacyProperty && declarations.Any(declaration =>
                declaration.Property.Equals(NativeProperty, StringComparison.OrdinalIgnoreCase));
            foreach (var declaration in declarations)
            {
                if (!declaration.Property.Equals(property, StringComparison.OrdinalIgnoreCase))
                    continue;
                string blocker = GetGradientBlocker(declaration.Value, property == LegacyProperty, hasNative);
                if (property == NativeProperty && blocker == null)
                    continue;
                yield return new Edit(offset + declaration.Start, line, selector, declaration.Value, blocker);
            }
        }

        private static string GetGradientBlocker(string value, bool legacy, bool hasOtherBackground)
        {
            if (hasOtherBackground)
                return "This declaration block also sets background-image.";
            bool gradient = value.StartsWith("linear-gradient(", StringComparison.OrdinalIgnoreCase) ||
                            value.StartsWith("radial-gradient(", StringComparison.OrdinalIgnoreCase);
            if (!gradient)
                return legacy ? "Only an authored linear-gradient() or radial-gradient() can be migrated automatically." : null;
#if UNITY_6000_7_OR_NEWER
            bool? readable = VmAutomationUIToolkitInitialStyleComparer.CanReadGradient(value);
            if (readable == false)
                return "Unity's computed style parser could not decode this background gradient.";
            if (legacy && !readable.HasValue)
                return "This gradient requires panel variables to resolve before it can be verified.";
#endif
            return null;
        }

        private static bool ContainsGradientFunction(string text) =>
            text.IndexOf("linear-gradient(", StringComparison.OrdinalIgnoreCase) >= 0 ||
            text.IndexOf("radial-gradient(", StringComparison.OrdinalIgnoreCase) >= 0;

        private static List<int> GetLineStarts(string source)
        {
            var starts = new List<int> { 0 };
            for (int index = 0; index < source.Length; index++)
            {
                if (source[index] == '\r' && index + 1 < source.Length && source[index + 1] == '\n')
                    index++;
                if (source[index] == '\r' || source[index] == '\n')
                    starts.Add(index + 1);
            }
            return starts;
        }

        private static int GetSourceLine(List<int> starts, int offset)
        {
            int index = starts.BinarySearch(offset);
            return index >= 0 ? index + 1 : ~index;
        }

        private static int[] MapAttribute(string source, int offset, string parsedValue)
        {
            int equals = source.IndexOf('=', offset);
            int start = equals + 1;
            while (equals >= 0 && start < source.Length && char.IsWhiteSpace(source[start]))
                start++;
            if (equals < 0 || start == source.Length || source[start] != '"' && source[start] != '\'')
                return null;

            char quote = source[start++];
            var offsets = new int[parsedValue.Length + 1];
            int logical = 0;
            int raw = start;
            while (raw < source.Length && source[raw] != quote)
            {
                int original = raw;
                char character = source[raw++];
                if (character == '&')
                {
                    int end = source.IndexOf(';', raw);
                    if (end < 0) return null;
                    string value = WebUtility.HtmlDecode(source.Substring(original, end + 1 - original));
                    if (value.Length > parsedValue.Length - logical ||
                        string.CompareOrdinal(parsedValue, logical, value, 0, value.Length) != 0)
                        return null;
                    for (int index = 0; index < value.Length; index++)
                        offsets[logical++] = original;
                    raw = end + 1;
                    continue;
                }
                if (character == '\r' && raw < source.Length && source[raw] == '\n')
                    raw++;
                if (character == '\r' || character == '\n' || character == '\t')
                    character = ' ';
                if (logical == parsedValue.Length || parsedValue[logical] != character)
                    return null;
                offsets[logical++] = original;
            }
            if (logical != parsedValue.Length || raw == source.Length)
                return null;
            offsets[logical] = raw;
            return offsets;
        }

        internal readonly struct Edit
        {
            internal readonly int Offset;
            internal readonly int Line;
            internal readonly string Selector;
            internal readonly string Value;
            internal readonly string Blocker;
            internal string AuditMessage => Blocker ??
                "Use the native background-image gradient. The legacy-gradient migration can replace this declaration.";

            internal Edit(int offset, int line, string selector, string value, string blocker)
            {
                Offset = offset;
                Line = line;
                Selector = selector;
                Value = value;
                Blocker = blocker;
            }
        }
    }
}
