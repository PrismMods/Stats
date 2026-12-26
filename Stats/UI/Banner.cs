using PrismLib.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using static PrismLib.UI.Toolkit.ReelKit;

namespace Stats.UI
{
    /// <summary>A frame of a level behind everything on its page: dim, and gone where the texts begin and at the edges.</summary>
    internal sealed class Banner
    {
        private const int Across = 32, Down = 24;
        // How much of the page it takes from the right, and how much closer it is when it comes.
        private const float Wide = 0.78f, Close = 0.08f;
        // How strongly a dark frame and a bright one are seen.
        private const float Dark = 0.8f, Bright = 0.17f;
        private readonly VisualElement _root;
        private readonly Texture2D _picture;
        private readonly float _strength;
        private float _t;

        /// <summary>file: a picture as it lies on disk; null when there is none.</summary>
        internal Banner(VisualElement page, byte[] file)
        {
            _root = Fill(Box("Banner", page));
            _root.SendToBack();
            if (file == null) return;
            _picture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            if (!_picture.LoadImage(file)) { Object.Destroy(_picture); return; }
            float light = 0f;
            for (int i = 0; i < 64; i++) light += _picture.GetPixelBilinear((i % 8 + 0.5f) / 8f, (i / 8 + 0.5f) / 8f).grayscale / 64f;
            _strength = Mathf.Lerp(Dark, Bright, light * 1.6f);
            _root.generateVisualContent += Draw;
            // The pages are made anew each time the window opens.
            _root.RegisterCallback<DetachFromPanelEvent>(_ => Object.Destroy(_picture));
        }

        internal void Pose(float t) { _t = t; _root.MarkDirtyRepaint(); }

        private static float Ease(float from, float to, float at) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, at));

        private void Draw(MeshGenerationContext context)
        {
            Vector2 page = _root.layout.size;
            if (_picture == null || !(page.x > 0f) || !(page.y > 0f)) return;
            var over = new Rect(page.x * (1f - Wide), 0f, page.x * Wide, page.y);
            // The middle of the picture fills it.
            float scale = Mathf.Max(over.width / _picture.width, over.height / _picture.height) * (1f + Close * (1f - OutExpo(_t / 1.4f)));
            Vector2 part = over.size / scale / new Vector2(_picture.width, _picture.height), from = (Vector2.one - part) * 0.5f;
            float come = Ease(0f, 0.8f, _t) * _strength;
            Backlight.Net(context, _picture, Across, Down, over, (at, of) =>
                (from + new Vector2(of.x, 1f - of.y) * part, Alpha(Color.white, come * Ease(0f, 0.62f, of.x) * Ease(0f, 0.34f, of.y) * Ease(0.94f, 0.6f, of.y))));
        }
    }
}
