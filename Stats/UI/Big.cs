using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using PrismLib.UI.Toolkit;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Stats.UI
{
    /// <summary>The letters of headlines and large numbers. The window's own font is kept as pictures of 64 pixels, whose corners turn
    /// round when they are drawn several times as large; here the same bold font is kept finer.</summary>
    internal static class Big
    {
        private const int Pixels = 180, Padding = 12, Atlas = 2048;
        private static FontAsset _face;
        private static readonly Dictionary<FontAsset, FontAsset> Softs = new Dictionary<FontAsset, FontAsset>();
        private static string _file;
        private static bool _none;

        /// <summary>Before the first text. root: of the window, with its font.</summary>
        internal static void Load(VisualElement root)
        {
            if (_face != null || _none) return;
            FontAsset own = root.style.unityFontDefinition.value.fontAsset, bold = Facet.Fonts.BoldFace(own) ?? own;
            try
            {
                // Null for a font that Unity found by its name: that one stays as it is.
                string file = bold == null ? null : Path(bold);
                if (!string.IsNullOrEmpty(file) && File.Exists(file)) _face = FontAsset.CreateFontAsset(file, 0, Pixels, Padding, GlyphRenderMode.SDFAA, Atlas, Atlas);
                if (_face != null)
                {
                    _face.name = bold.name + " large";
                    _file = file;
                    _face.isMultiAtlasTexturesEnabled = true;
                    // Which has the other languages' letters behind it.
                    _face.fallbackFontAssetTable = new List<FontAsset> { bold };
                }
            }
            catch (System.Exception e) { Main.Log("No large letters: " + e.Message); }
            _none = _face == null;
        }

        private static string Path(FontAsset face) => typeof(FontAsset).GetField("m_SourceFontFilePath", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(face) as string;

        /// <summary>The empty strip before a text's first letter, in heights of the text: without it large text stands right on an edge.</summary>
        internal static float Margin(string text) => _face != null && text.Length > 0 && _face.HasCharacter(text[0], false, true) && _face.characterLookupTable.TryGetValue(text[0], out Character c)
            ? c.glyph.metrics.horizontalBearingX / _face.faceInfo.pointSize : 0f;

        /// <summary>How far the middle of a line lies above the ground its letters stand on, in heights of the text.</summary>
        internal static float Middle => _face == null ? 0f : (_face.faceInfo.ascentLine + _face.faceInfo.descentLine) * 0.5f / _face.faceInfo.pointSize;

        /// <summary>One letter as a picture, to be cut up.</summary>
        internal sealed class Letter
        {
            /// <summary>In heights of the text: x from where the letter begins, y downwards from the ground.</summary>
            internal Rect Place;
            private readonly Task<Color32[]> _drawn;
            private readonly int _wide, _high;
            private Texture2D _picture;

            internal Letter(Rect place, int wide, int high, Task<Color32[]> drawn) { Place = place; _wide = wide; _high = high; _drawn = drawn; }

            /// <summary>How much of it is at a place, 0 to 1; waits until it is drawn, so away from the game's thread.</summary>
            internal float At(float x, float y)
            {
                float u = (x - Place.x) / Place.width * _wide - 0.5f, v = (Place.yMax - y) / Place.height * _high - 0.5f;
                if (u < 0f || v < 0f || u >= _wide - 1 || v >= _high - 1) return 0f;
                int i = (int)u, j = (int)v, at = j * _wide + i;
                Color32[] of = _drawn.Result;
                return Mathf.Lerp(Mathf.Lerp(of[at].a, of[at + 1].a, u - i), Mathf.Lerp(of[at + _wide].a, of[at + _wide + 1].a, u - i), v - j) / 255f;
            }

            /// <summary>Whether the picture is there without waiting for it.</summary>
            internal bool Drawn => _drawn.IsCompleted;

            internal Texture2D Picture
            {
                get
                {
                    if (_picture != null) return _picture;
                    _picture = new Texture2D(_wide, _high, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                    _picture.SetPixels32(_drawn.Result);
                    _picture.Apply(true, true);
                    return _picture;
                }
            }
        }
        private static readonly Dictionary<char, Letter> Letters = new Dictionary<char, Letter>(), Halos = new Dictionary<char, Letter>();
        // Of the picture to the font's own; one pixel around the letter for its soft edge.
        private const int Finer = 4, Around = 1;
        // The light around a letter reaches as far as the font's padding, so it has a coarse font of its own with much of that.
        private const int LightPixels = 48, LightPadding = 40;

        /// <summary>Null when the font does not give its letters away.</summary>
        internal static Letter Shape(char letter) => Of(letter, _face, Letters, Around, Finer, Draw);

        /// <summary>Whether letters can give off light at all.</summary>
        internal static bool Lights => _file != null;

        /// <summary>The light a letter gives off, to lie under it.</summary>
        internal static Letter Light(char letter)
        {
            FontAsset face = Drawer(_face, letter, 3);
            if (face == null) return null;
            if (!Softs.TryGetValue(face, out FontAsset soft))
            {
                string file = face == _face ? _file : Path(face);
                // One that Unity found by its name is found by it again.
                soft = !string.IsNullOrEmpty(file) && File.Exists(file) ? FontAsset.CreateFontAsset(file, 0, LightPixels, LightPadding, GlyphRenderMode.SDFAA, 1024, 1024)
                    : FontAsset.CreateFontAsset(face.faceInfo.familyName, face.faceInfo.styleName, LightPixels, LightPadding, GlyphRenderMode.SDFAA);
                if (soft != null) soft.isMultiAtlasTexturesEnabled = true;
                Softs[face] = soft;
            }
            return Of(letter, soft, Halos, LightPadding, 1, Shine);
        }

        // The one a letter is from: this face, or one of those behind it, so many deep. A face also keeps the letters it once got from another.
        private static FontAsset Drawer(FontAsset face, char letter, int deep)
        {
            if (face == null || deep < 0) return null;
            if (face.HasCharacter(letter, false, true)) return face.characterLookupTable.TryGetValue(letter, out Character c) && c.textAsset is FontAsset own ? own : face;
            return face.fallbackFontAssetTable?.Select(f => Drawer(f, letter, deep - 1)).FirstOrDefault(f => f != null);
        }

        /// <summary>A letter and the light that comes round its edges from behind: close to them, and further out. The three lie over each other.</summary>
        internal sealed class Lining
        {
            internal Letter Ink, Near, Far;
            internal bool Drawn => Ink.Drawn && Near.Drawn && Far.Drawn;
        }

        /// <summary>Null when the font does not give its letters away.</summary>
        internal static Lining Lined(char letter)
        {
            Letter ink = Shape(letter);
            return ink == null ? null : new Lining
            {
                Ink = ink,
                Near = Of(letter, _face, Nears, Padding, Finer, (far, w, h, place) => Rim(far, w, h, place, Finer, false)),
                Far = Of(letter, _face, Fars, Padding, 2, (far, w, h, place) => Rim(far, w, h, place, 2, true)),
            };
        }
        private static readonly Dictionary<char, Letter> Nears = new Dictionary<char, Letter>(), Fars = new Dictionary<char, Letter>();

        private static Letter Of(char letter, FontAsset face, Dictionary<char, Letter> kept, int around, int finer, System.Func<byte[], int, int, Rect, Color32[]> draw)
        {
            if (kept.TryGetValue(letter, out Letter known)) return known;
            if (face == null || !face.HasCharacter(letter, false, true) || !face.characterLookupTable.TryGetValue(letter, out Character c)) return null;
            Texture2D atlas = face.atlasTextures[c.glyph.atlasIndex];
            var on = c.glyph.glyphRect; var size = c.glyph.metrics; float point = face.faceInfo.pointSize;
            if (!atlas.isReadable || atlas.format != TextureFormat.Alpha8 || on.width < 1 || on.height < 1) return null;
            // The font keeps how far each pixel is from the letter's edge, half being on it: that is drawn finer, away from the game's thread.
            var all = atlas.GetRawTextureData<byte>();
            int w = on.width + around * 2, h = on.height + around * 2;
            var far = new byte[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) far[y * w + x] = all[Mathf.Clamp(on.y - around + y, 0, atlas.height - 1) * atlas.width + Mathf.Clamp(on.x - around + x, 0, atlas.width - 1)];
            float left = size.horizontalBearingX - around, top = -size.horizontalBearingY - around;
            var place = new Rect(left / point, top / point, (size.width + around * 2) / point, (size.height + around * 2) / point);
            return kept[letter] = new Letter(place, w * finer, h * finer, Task.Run(() => draw(far, w, h, place)));
        }

        // Full on the letter, then falling off fast at first and slowly far out, as light does.
        private static Color32[] Shine(byte[] far, int w, int h, Rect place)
        {
            var drawn = new Color32[w * h];
            for (int i = 0; i < drawn.Length; i++)
            {
                float off = Mathf.Clamp01((0.5f - far[i] / 255f) * 2f * (LightPadding + 1) / LightPadding);
                drawn[i] = new Color32(255, 255, 255, (byte)(Mathf.Pow(1f - off, 2.6f) * 255f + 0.5f));
            }
            return drawn;
        }

        // As the sun behind a cloud: it burns the edge out, creeps into the thin of it, and hangs in the mist outside. This is all of it; how much there is where changes.
        private static Color32[] Rim(byte[] far, int w, int h, Rect place, int finer, bool broad)
        {
            int wide = w * finer, high = h * finer;
            var drawn = new Color32[wide * high];
            const float Reach = Padding / (float)Pixels;
            // Heights of the text from the letter's edge, inwards.
            float In(float x, float y)
            {
                float u = Mathf.Clamp(x / finer - 0.5f, 0f, w - 1.001f), v = Mathf.Clamp(y / finer - 0.5f, 0f, h - 1.001f);
                int i = (int)u, j = (int)v, at = j * w + i;
                return (Mathf.Lerp(Mathf.Lerp(far[at], far[at + 1], u - i), Mathf.Lerp(far[at + w], far[at + w + 1], u - i), v - j) / 255f - 0.5f) * 2f * (Padding + 1) / Pixels;
            }
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                {
                    float deep = In(x + 0.5f, y + 0.5f), inside = Mathf.Max(0f, deep), outside = Mathf.Max(0f, -deep), off = 0.9f * finer;
                    // Which way the edge looks: the light comes a little from above. Deep inside the nearest edge changes from one side to the other.
                    float up = new Vector2(In(x + 0.5f - off, y + 0.5f) - In(x + 0.5f + off, y + 0.5f), In(x + 0.5f, y + 0.5f - off) - In(x + 0.5f, y + 0.5f + off)).normalized.y * Mathf.Exp(-inside / 0.012f);
                    float light;
                    if (broad)
                    {
                        // Curls: each place looks some way off, as the noise itself says.
                        float u = (x + 0.5f) / wide * place.width, v = (y + 0.5f) / high * place.height, bent = Noise(u * 9f, v * 9f) - 0.5f, thick = 0.55f + 0.85f * Mathf.SmoothStep(0f, 1f, (Noise(u * 15f + bent, v * 15f) - 0.25f) / 0.5f);
                        light = deep > 0f ? 0.84f * Mathf.Exp(-inside / (0.0035f + 0.017f * thick)) + 0.16f * Mathf.Exp(-inside / 0.035f) : Mathf.Exp(-outside / (0.003f + 0.022f * thick));
                    }
                    else light = Mathf.Exp(-inside / 0.0055f - outside / 0.0045f);
                    drawn[y * wide + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(light * (0.88f + 0.12f * up) * Mathf.SmoothStep(1f, 0f, outside / Reach)));
                }
            return drawn;
        }

        // Clouds of two sizes, 0 to 1.
        private static float Noise(float x, float y) => Bumps(x, y) * 0.67f + Bumps(x * 2.1f + 5f, y * 2.1f + 9f) * 0.33f;
        internal static float Bumps(float x, float y)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float a = Mathf.SmoothStep(0f, 1f, x - i), b = Mathf.SmoothStep(0f, 1f, y - j);
            return Mathf.Lerp(Mathf.Lerp(Chance(i, j), Chance(i + 1, j), a), Mathf.Lerp(Chance(i, j + 1), Chance(i + 1, j + 1), a), b);
        }
        private static float Chance(int i, int j)
        {
            uint mixed = unchecked((uint)(i * 374761393 + j * 668265263));
            mixed = unchecked((mixed ^ (mixed >> 13)) * 1274126177u);
            return ((mixed ^ (mixed >> 16)) & 0xffff) / 65535f;
        }

        private static Color32[] Draw(byte[] far, int w, int h, Rect place)
        {
            var drawn = new Color32[w * Finer * h * Finer];
            for (int y = 0, i = 0; y < h * Finer; y++)
            {
                float v = Mathf.Clamp((y + 0.5f) / Finer - 0.5f, 0f, h - 1.001f); int below = (int)v; v -= below;
                for (int x = 0; x < w * Finer; x++, i++)
                {
                    float u = Mathf.Clamp((x + 0.5f) / Finer - 0.5f, 0f, w - 1.001f); int beside = (int)u; u -= beside;
                    int at = below * w + beside;
                    float value = Mathf.Lerp(Mathf.Lerp(far[at], far[at + 1], u), Mathf.Lerp(far[at + w], far[at + w + 1], u), v) / 255f;
                    // From nothing to full over one pixel of the picture.
                    float shown = Mathf.Clamp01((value - 0.5f) * 2f * (Padding + 1) * Finer + 0.5f);
                    drawn[i] = new Color32(255, 255, 255, (byte)(shown * 255f + 0.5f));
                }
            }
            return drawn;
        }

#if DEBUG
        internal static string Used => _face != null ? _face.name : "none";
#endif

        internal static Label Text(string name, VisualElement parent, string value, TextAnchor align = TextAnchor.MiddleLeft)
        {
            Label text = ReelKit.Text(name, parent, value, align);
            if (_face != null) text.style.unityFontDefinition = FontDefinition.FromSDFFont(_face);
            else text.style.unityFontStyleAndWeight = FontStyle.Bold;
            return text;
        }
    }
}
