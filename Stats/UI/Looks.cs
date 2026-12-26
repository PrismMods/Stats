using PrismLib.UI.Toolkit;
using UnityEngine;

namespace Stats.UI
{
    /// <summary>One neutral dark page and grey cards everywhere. A kind of page has only its accent, for what the eye should find first.</summary>
    internal static class Looks
    {
        internal static readonly ReelLook Main = Of(0.42f, 0.93f, 0.73f), Deaths = Of(1f, 0.42f, 0.42f), Pure = Of(1f, 0.82f, 0.34f),
            Practice = Of(0.50f, 0.78f, 1f), Speed = Of(1f, 0.66f, 0.30f), Editor = Of(0.77f, 0.66f, 1f);

        /// <summary>A clear's number and the light on the edges of it, the fog's light, and that of a pure perfect as it lands.</summary>
        internal static readonly Color Silver = new Color(0.72f, 0.74f, 0.79f), Lining = new Color(0.97f, 0.98f, 1f), SilverLight = new Color(0.78f, 0.80f, 0.85f), GoldLight = Color.Lerp(Pure.Accent, new Color(1f, 0.5f, 0f), 0.35f);

        /// <summary>What says something about something else.</summary>
        internal static readonly Color Quiet = new Color(1f, 1f, 1f, 0.6f);
        internal static readonly Color Rule = new Color(1f, 1f, 1f, 0.14f);
        internal const float Corner = 2f;

        private static ReelLook Of(float r, float g, float b) =>
            new ReelLook { Accent = new Color(r, g, b), Surface = new Color32(0x1C, 0x1D, 0x1F, 0xFF), Back = new Color32(0x10, 0x11, 0x12, 0xFF) };
    }

    /// <summary>Everything arrives in the same way: a short step up, one closely after another.</summary>
    internal static class Motion
    {
        internal const float Seconds = 0.45f, Next = 0.025f;

        /// <summary>order: its place in the row of what arrives.</summary>
        internal static float In(float t, float order) => ReelKit.OutExpo(ReelKit.Part(t, order * Next, Seconds));

        internal static float Rise(UnityEngine.UIElements.VisualElement e, float t, float order, float step = 14f)
        {
            float u = In(t, order);
            ReelKit.Move(e, 0f, (1f - u) * step);
            e.style.opacity = u;
            return u;
        }
    }
}
