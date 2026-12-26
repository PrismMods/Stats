using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PrismLib.UI.Toolkit;
using UnityEngine;
using UnityEngine.UIElements;
using static PrismLib.UI.Toolkit.ReelKit;

namespace Stats.UI
{
    /// <summary>One bank of fog over a page with a light in it behind each number: a haze, shafts that come past its letters, and wisps that drift through both.</summary>
    internal sealed class Backlight
    {
        // How far a light's picture reaches beyond the letters, and how high those are, in font sizes.
        private const float Aside = 1.5f, Above = 1.15f, Cap = 0.73f;
        private const int Fine = 48, Steps = 40, Tile = 256, Across = 40, Down = 20;
        // Over how much of the way to an edge of the page the fog goes out, and how far it lies above and below the numbers.
        private const float Edge = 0.75f, Thick = 1.5f;
        /// <summary>How far apart a light pushes the fog in the end.</summary>
        internal const float Blown = 1.6f;
        // How much of the page behind it the fog takes away.
        private const float Dense = 0.6f;
        private static readonly Color Light = Looks.SilverLight;
        // Once per number: a count seldom changes. ponytail: never freed, some 100 KB for each count seen.
        private static readonly Dictionary<string, (Task<Color32[]> Drawn, int Wide, int High)> Kept = new Dictionary<string, (Task<Color32[]>, int, int)>();
        private static readonly Dictionary<string, Texture2D> Pictures = new Dictionary<string, Texture2D>();
        private static Task<Color32[]> _clouds;
        private static Texture2D _cloud;

        private sealed class Lamp { public string Key; public Vector2 Middle, Size; public float Half, Power, Blown = 1f; }
        private readonly List<Lamp> _lamps = new List<Lamp>();
        private readonly VisualElement _root;
        private float _em, _t;

        /// <summary>Behind everything that is on the page.</summary>
        internal Backlight(VisualElement page)
        {
            _root = Fill(Box("Backlight", page));
            _root.SendToBack();
            _root.generateVisualContent += Draw;
            _clouds = _clouds ?? Task.Run(Clouds);
        }

        /// <summary>One more light; its number in the others.</summary>
        internal int Add() { _lamps.Add(new Lamp()); return _lamps.Count - 1; }

        /// <summary>pens: where each letter begins, in font sizes from the left edge; ground: what they stand on.</summary>
        internal void Arrange(int lamp, string digits, float[] pens, float wide, float left, float ground, float em)
        {
            Lamp own = _lamps[lamp];
            _em = em;
            own.Size = new Vector2(wide + Aside * 2f, Cap + Above * 2f) * em;
            own.Middle = new Vector2(left + wide * em * 0.5f, ground - Cap * em * 0.5f);
            own.Half = Mathf.Max(0f, wide * 0.5f - 0.2f);
            if (own.Key != null) return;
            Big.Letter[] letters = digits.Select(Big.Light).ToArray();
            // A font that does not give its letters away gives only fog.
            if (letters.Any(l => l == null)) return;
            own.Key = digits;
            if (Kept.ContainsKey(digits)) return;
            int w = Mathf.CeilToInt((wide + Aside * 2f) * Fine), h = Mathf.CeilToInt((Cap + Above * 2f) * Fine);
            Kept[digits] = (Task.Run(() => Rays(letters, pens, wide, w, h)), w, h);
        }

        /// <summary>power: 0 to about 1, how bright it is; blown: 1, or how far it has pushed the fog apart; t: since when the fog drifts, by the first light.</summary>
        internal void Show(int lamp, float power, float blown, float t)
        {
            _lamps[lamp].Power = power; _lamps[lamp].Blown = blown;
            if (lamp == 0) _t = t;
            _root.MarkDirtyRepaint();
        }

        private static Texture2D Picture(string key)
        {
            if (Pictures.TryGetValue(key, out Texture2D known) && known != null) return known;
            var (drawn, wide, high) = Kept[key];
            return Pictures[key] = Texture(drawn.Result, wide, high, TextureWrapMode.Clamp);
        }

        private static Texture2D Texture(Color32[] drawn, int wide, int high, TextureWrapMode wrap)
        {
            var picture = new Texture2D(wide, high, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = wrap, filterMode = FilterMode.Bilinear };
            picture.SetPixels32(drawn);
            picture.Apply(false, true);
            return picture;
        }

        // The lights, and the wisps: some catch them, others stand before them.
        private void Draw(MeshGenerationContext context)
        {
            float most = _lamps.Max(l => l.Power);
            if (most <= 0f) return;
            foreach (Lamp lamp in _lamps)
            {
                if (lamp.Power <= 0f || lamp.Key == null || !Kept[lamp.Key].Drawn.IsCompleted) continue;
                Vector2 size = lamp.Size * (0.9f + 0.1f * lamp.Power), from = lamp.Middle - size * 0.5f;
                Layer(context, Picture(lamp.Key), 28, 14, new Rect(from, size), (at, part) => (new Vector2(part.x, 1f - part.y), Alpha(Color.white, Dense * Mathf.Min(1f, lamp.Power))));
            }
            if (_cloud == null) { if (!_clouds.IsCompleted) return; _cloud = Texture(_clouds.Result, Tile, Tile, TextureWrapMode.Repeat); }
            Vector2 page = _root.layout.size;
            float middle = _lamps[0].Middle.y, reach = Mathf.Min(Thick * _em, page.y * 0.5f);
            var bank = new Rect(0f, middle - reach, page.x, reach * 2f);
            // All of it lies in the light of the brightest, and more of it is seen the nearer it is to one.
            Layer(context, _cloud, Across, Down, bank, (at, part) => (Cloud(at, 0.36f, new Vector2(0.020f, -0.007f)), Alpha(Light, Dense * (0.26f * most + 0.34f * Near(at)) * Flat(part.y))));
            Layer(context, _cloud, Across, Down, bank, (at, part) => (Cloud(at, 0.27f, new Vector2(-0.013f, -0.004f)), Alpha(Looks.Main.Back, 0.5f * Mathf.Min(1f, most * 2f) * Flat(part.y))));
        }

        // Which part of the clouds is seen at a place of the page: each light has pushed what is around it outwards.
        private Vector2 Cloud(Vector2 at, float scale, Vector2 drift)
        {
            Vector2 seen = at;
            foreach (Lamp lamp in _lamps)
            {
                Vector2 from = at - lamp.Middle;
                seen -= from * ((1f - 1f / lamp.Blown) * Mathf.Exp(-from.sqrMagnitude / (_em * _em * 2.2f)));
            }
            return seen * (scale / (Blown * _em)) + drift * _t;
        }

        // How much light there is at a place, 0 to about 1.
        private float Near(Vector2 at)
        {
            float sum = 0f;
            foreach (Lamp lamp in _lamps)
            {
                Vector2 off = (at - lamp.Middle) / _em;
                off.x = Mathf.Max(0f, Mathf.Abs(off.x) - lamp.Half);
                sum += lamp.Power * Mathf.Exp(-off.sqrMagnitude / 0.8f);
            }
            return Mathf.Min(1.3f, sum);
        }

        // Of the bank from its top to its foot.
        private static float Flat(float part) => Mathf.SmoothStep(1f, 0f, Mathf.Abs(part * 2f - 1f));

        // One that goes out towards the edges of the page.
        private void Layer(MeshGenerationContext context, Texture2D picture, int across, int down, Rect over, Func<Vector2, Vector2, (Vector2 Uv, Color Tint)> look)
        {
            Vector2 page = _root.layout.size;
            Net(context, picture, across, down, over, (at, part) =>
            {
                var (uv, tint) = look(at, part);
                tint.a *= Mathf.SmoothStep(0f, 1f, Mathf.Min(Mathf.Min(at.x, page.x - at.x), Mathf.Min(at.y, page.y - at.y)) / (Edge * _em));
                return (uv, tint);
            });
        }

        /// <summary>A picture on a net of points, row by row. look: gives a point's place in the picture and its colour, by where it is and which part of the net that is.</summary>
        internal static void Net(MeshGenerationContext context, Texture2D picture, int across, int down, Rect over, Func<Vector2, Vector2, (Vector2 Uv, Color Tint)> look)
        {
            MeshWriteData mesh = context.Allocate((across + 1) * (down + 1), across * down * 6, picture);
            for (int y = 0; y <= down; y++)
                for (int x = 0; x <= across; x++)
                {
                    var part = new Vector2(x / (float)across, y / (float)down);
                    Vector2 at = over.position + part * over.size;
                    var (uv, tint) = look(at, part);
                    mesh.SetNextVertex(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), uv = uv, tint = tint });
                }
            for (int y = 0; y < down; y++)
                for (int x = 0; x < across; x++)
                {
                    int a = y * (across + 1) + x, b = a + across + 1;
                    mesh.SetNextIndex((ushort)a); mesh.SetNextIndex((ushort)(a + 1)); mesh.SetNextIndex((ushort)(b + 1));
                    mesh.SetNextIndex((ushort)a); mesh.SetNextIndex((ushort)(b + 1)); mesh.SetNextIndex((ushort)b);
                }
        }

        // 1 in the middle and 0 at the edge of the oval that fits in, without a corner anywhere.
        private static float Within(float u, float v) => Mathf.SmoothStep(1f, 0f, new Vector2(u * 2f - 1f, v * 2f - 1f).magnitude);

        // The light at each place of the picture: what comes straight from behind the letters, and all of them drawn out away from the middle.
        private static Color32[] Rays(Big.Letter[] letters, float[] pens, float wide, int w, int h)
        {
            var solid = new float[w * h];
            for (int i = 0; i < letters.Length; i++)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        // From the letter's pen and the ground, y downwards; the picture counts upwards.
                        float on = letters[i].At((x + 0.5f) / Fine - Aside - pens[i], (h - y - 0.5f) / Fine - Above - Cap);
                        solid[y * w + x] = Mathf.Max(solid[y * w + x], Mathf.SmoothStep(0f, 1f, (on - 0.75f) / 0.25f));
                    }
            var drawn = new Color32[w * h];
            var random = new System.Random(5);
            float middleX = w * 0.5f, middleY = h * 0.5f, half = Mathf.Max(0f, wide * 0.5f - 0.2f);
            var streaks = new float[64];
            for (int i = 0; i < streaks.Length; i++) streaks[i] = (float)random.NextDouble();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - middleX, dy = y + 0.5f - middleY, sum = 0f, all = 0f, weight = 1f;
                    for (int k = 0; k < Steps; k++, weight *= 0.965f)
                    {
                        float back = 1f - 0.6f * k / Steps;
                        sum += weight * Sample(solid, w, h, middleX + dx * back, middleY + dy * back);
                        all += weight;
                    }
                    // Not every way out is as clear as the next.
                    float turn = (Mathf.Atan2(dy, dx) / (Mathf.PI * 2f) + 0.5f) * streaks.Length; int at = (int)turn;
                    float clear = Mathf.Lerp(streaks[at % streaks.Length], streaks[(at + 1) % streaks.Length], Mathf.SmoothStep(0f, 1f, turn - at));
                    float off = new Vector2(Mathf.Max(0f, Mathf.Abs(dx) / Fine - half), dy / Fine).magnitude;
                    float haze = 0.9f * Mathf.Exp(-off * off / 0.22f) + 0.8f * Mathf.Exp(-off / 0.42f);
                    // At the light itself there are no shafts yet.
                    float shaft = sum / all * Mathf.Lerp(1f, Mathf.Lerp(0.75f, 1.35f, clear), Mathf.SmoothStep(0f, 1f, off / 0.5f)) * Mathf.SmoothStep(0.2f, 1f, new Vector2(dx, dy).magnitude / Fine / 0.7f);
                    float bright = (1f - Mathf.Exp(-(haze + shaft))) * Mathf.SmoothStep(0f, 1f, Within((x + 0.5f) / w, (y + 0.5f) / h) * 1.7f);
                    Color color = Color.Lerp(Light, Color.white, bright * bright * 0.28f);
                    // A little uneven, or its steps would show in the dark.
                    color.a = bright * 0.6f + ((float)random.NextDouble() - 0.5f) / 160f * Mathf.Min(1f, bright * 20f);
                    drawn[y * w + x] = color;
                }
            return drawn;
        }

        private static float Sample(float[] of, int w, int h, float x, float y)
        {
            x = Mathf.Clamp(x - 0.5f, 0f, w - 1.001f); y = Mathf.Clamp(y - 0.5f, 0f, h - 1.001f);
            int i = (int)x, j = (int)y, at = j * w + i;
            return Mathf.Lerp(Mathf.Lerp(of[at], of[at + 1], x - i), Mathf.Lerp(of[at + w], of[at + w + 1], x - i), y - j);
        }

        // Fog that goes on without a seam where it begins again.
        private static Color32[] Clouds()
        {
            var random = new System.Random(11);
            var sum = new float[Tile * Tile];
            float share = 0.5f;
            for (int cells = 4; cells <= 64; cells *= 2, share *= 0.52f)
            {
                var grid = new float[cells * cells];
                for (int i = 0; i < grid.Length; i++) grid[i] = (float)random.NextDouble();
                for (int y = 0; y < Tile; y++)
                    for (int x = 0; x < Tile; x++)
                    {
                        float u = x * cells / (float)Tile, v = y * cells / (float)Tile;
                        int i = (int)u, j = (int)v, right = (i + 1) % cells, up = (j + 1) % cells;
                        float a = Mathf.SmoothStep(0f, 1f, u - i), b = Mathf.SmoothStep(0f, 1f, v - j);
                        sum[y * Tile + x] += share * Mathf.Lerp(Mathf.Lerp(grid[j * cells + i], grid[j * cells + right], a), Mathf.Lerp(grid[up * cells + i], grid[up * cells + right], a), b);
                    }
            }
            float least = sum.Min(), most = sum.Max();
            // Each place takes what is some way off, as the fog itself says: that makes curls of its squares.
            float Of(int x, int y) => (sum[(y & Tile - 1) * Tile + (x & Tile - 1)] - least) / (most - least);
            float Near(float x, float y)
            {
                int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
                return Mathf.Lerp(Mathf.Lerp(Of(i, j), Of(i + 1, j), x - i), Mathf.Lerp(Of(i, j + 1), Of(i + 1, j + 1), x - i), y - j);
            }
            var drawn = new Color32[Tile * Tile];
            for (int y = 0; y < Tile; y++)
                for (int x = 0; x < Tile; x++)
                {
                    float thick = Near(x + 110f * (Of(x + 37, y + 91) - 0.5f), y + 110f * (Of(x + 171, y + 13) - 0.5f));
                    drawn[y * Tile + x] = new Color32(255, 255, 255, (byte)(Mathf.SmoothStep(0f, 1f, (thick - 0.2f) / 0.6f) * 255f));
                }
            return drawn;
        }
    }
}
