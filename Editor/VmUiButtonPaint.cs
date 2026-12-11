using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

namespace VMUnityAutomation.Editor
{
    internal sealed class VmUiButtonPaint
    {
        private static readonly Unity.Profiling.ProfilerMarker CaptureMarker = new Unity.Profiling.ProfilerMarker("VM.UIFeedback.Paint");
        private static readonly string[] TransformNames = { "scale", "translate", "rotate" };
        private static readonly PropertyInfo[] Transforms = TransformNames.Select(name =>
            typeof(IResolvedStyle).GetProperty(name) ?? throw new MissingMemberException(typeof(IResolvedStyle).FullName, name)).ToArray();
        private static readonly string[] PaintNames = new[]
        {
            "background-color", "background-image", "-unity-background-image-tint-color", "opacity",
            "color", "font-size", "border-left-width", "border-top-width", "border-right-width", "border-bottom-width",
            "border-left-color", "border-top-color", "border-right-color", "border-bottom-color", "scale", "translate", "rotate",
#if UNITY_2022_2_OR_NEWER
            "background-size",
#endif
#if UNITY_6000_7_OR_NEWER
            "box-shadow",
#endif
            "display", "visibility", "font", "-unity-font-definition", "-unity-font-style", "letter-spacing",
            "text-shadow", "-unity-text-outline-width", "-unity-text-outline-color", "border-radius"
        };
        private readonly object[] values;
        private readonly Vector3 nativeScale;
        internal VmUiButtonContrast Contrast { get; private set; }
        internal string ScaleEvidence => string.Join(",", nativeScale.x.ToString("R", CultureInfo.InvariantCulture),
            nativeScale.y.ToString("R", CultureInfo.InvariantCulture), nativeScale.z.ToString("R", CultureInfo.InvariantCulture));

        private VmUiButtonPaint(VisualElement element, bool focusAppearance)
        {
            IResolvedStyle style = element.resolvedStyle;
            bool image = !style.backgroundImage.Equals(default(Background));
            bool text = element is TextElement label && !string.IsNullOrWhiteSpace(label.text);
            Vector4 borders = VmUiComputedStyleValues.Read(element);
            if (!focusAppearance) Contrast = VmUiButtonContrast.Capture(element, borders);
            var paint = new List<object>(24)
            {
                VisibleColor(style.backgroundColor), image ? style.backgroundImage : default(Background),
                image ? VisibleColor(style.unityBackgroundImageTintColor) : Color.clear,
                style.opacity,
                text ? VisibleColor(style.color) : Color.clear,
                text ? style.fontSize : 0,
                style.borderLeftColor.a > 0 ? borders.x : 0,
                style.borderTopColor.a > 0 ? borders.y : 0,
                style.borderRightColor.a > 0 ? borders.z : 0,
                style.borderBottomColor.a > 0 ? borders.w : 0,
                borders.x > 0 ? VisibleColor(style.borderLeftColor) : Color.clear,
                borders.y > 0 ? VisibleColor(style.borderTopColor) : Color.clear,
                borders.z > 0 ? VisibleColor(style.borderRightColor) : Color.clear,
                borders.w > 0 ? VisibleColor(style.borderBottomColor) : Color.clear
            };
            object scale = Transforms[0].GetValue(style);
            nativeScale = ((Scale)scale).value;
            paint.Add(scale);
            for (int index = 1; index < Transforms.Length; index++) paint.Add(Transforms[index].GetValue(style));
#if UNITY_2022_2_OR_NEWER
            paint.Add(image ? style.backgroundSize : default(BackgroundSize));
#endif
#if UNITY_6000_7_OR_NEWER
            paint.Add(style.boxShadow.color.a > 0 ? style.boxShadow : default(BoxShadow));
#endif
            if (focusAppearance)
            {
                paint.Add(style.display);
                paint.Add(style.visibility);
                paint.Add(text ? style.unityFont : null);
                paint.Add(text ? style.unityFontDefinition : default(FontDefinition));
                paint.Add(text ? style.unityFontStyleAndWeight : default(FontStyle));
                paint.Add(text ? style.letterSpacing : 0f);
                paint.Add(text && style.textShadow.color.a > 0 ? style.textShadow : default(TextShadow));
                paint.Add(text && style.unityTextOutlineColor.a > 0 ? style.unityTextOutlineWidth : 0f);
                paint.Add(text && style.unityTextOutlineWidth > 0 ? VisibleColor(style.unityTextOutlineColor) : Color.clear);
                paint.Add(paint[0].Equals(Color.clear) && !image && (borders == Vector4.zero) ? Vector4.zero :
                    new Vector4(style.borderTopLeftRadius, style.borderTopRightRadius,
                        style.borderBottomRightRadius, style.borderBottomLeftRadius));
            }
            values = paint.ToArray();
        }

        private static Color VisibleColor(Color color) => color.a > 0 ? color : Color.clear;

        internal static VmUiButtonPaint[] Capture(IReadOnlyList<VisualElement> elements,
            VmUiFeedbackCoverage coverage, bool focusAppearance = false)
        {
            using var measurement = CaptureMarker.Auto();
            coverage.Samples += elements.Count;
            coverage.CheckBudget();
            return elements.Select(element => new VmUiButtonPaint(element, focusAppearance)).ToArray();
        }

        internal string FocusDifference(VmUiButtonPaint focused)
        {
            for (int i = 0; i < values.Length; i++)
                if (!Equals(values[i], focused.values[i])) return PaintNames[i];
            return null;
        }

        internal static bool Same(VmUiButtonPaint[] left, VmUiButtonPaint[] right)
        {
            if (left.Length != right.Length) throw new InvalidOperationException("Feedback snapshot identity changed.");
            for (int i = 0; i < left.Length; i++)
                if (!left[i].values.SequenceEqual(right[i].values)) return false;
            return true;
        }
    }
}
