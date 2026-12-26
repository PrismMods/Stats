using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Stats.UI
{
    /* The cards' pictures, drawn as lines, since Stats ships no images. On a grid of 24:
       M x y and L x y a line, C a curve, O x y r a circle, A x y r from to a part of one in degrees,
       R x y w h r a rounded box, D x y r a dot, Z back to the start of the line. */
    internal static class Icons
    {
        private static readonly Dictionary<string, string> Of = new Dictionary<string, string>
        {
            { "Time", "O 12 12 9 M 12 7 L 12 12 L 15.5 14" },
            { "Keypresses", "R 2.5 6 19 12 2.5 D 7 10 1 D 12 10 1 D 17 10 1 M 8 14.5 L 16 14.5" },
            { "Deaths", "A 12 10.5 7.5 130 410 L 15.5 16.8 L 15.5 20.5 L 8.5 20.5 L 8.5 16.8 Z D 9.2 11 1.5 D 14.8 11 1.5" },
            { "Judgements", "O 12 12 9 O 12 12 4.5 D 12 12 1.2" },
            { "Average XAcc", "O 12 12 7 M 12 2 L 12 7.5 M 12 16.5 L 12 22 M 2 12 L 7.5 12 M 16.5 12 L 22 12" },
            { "Clears", "M 6 21.5 L 6 3.5 L 18.5 3.5 L 15.5 8 L 18.5 12.5 L 6 12.5" },
            { "Pure perfects", "M 12 3.1 L 14.4 9.3 L 21 9.7 L 15.9 13.9 L 17.6 20.3 L 12 16.7 L 6.4 20.3 L 8.1 13.9 L 3 9.7 L 9.6 9.3 Z" },
            { "No-miss sections", "O 12 12 9 M 7.6 12.4 L 10.7 15.5 L 16.6 9.2" },
            { "Pure perfect sections", "M 12 3.1 L 14.4 9.3 L 21 9.7 L 15.9 13.9 L 17.6 20.3 L 12 16.7 L 6.4 20.3 L 8.1 13.9 L 3 9.7 L 9.6 9.3 Z" },
            { "Runs", "O 12 12 9 M 10 8.5 L 15.5 12 L 10 15.5 Z" },
            { "Practice runs", "O 12 12 9 M 10 8.5 L 15.5 12 L 10 15.5 Z" },
            { "Fastest clear", "M 13 2.5 L 5 13.5 L 11.5 13.5 L 11 21.5 L 19 10.5 L 12.5 10.5 Z" },
            { "Most played level", "O 7 17.5 3 M 10 17.5 L 10 5 L 19 3 L 19 15.5 O 16 15.5 3" },
            { "Levels played", "M 12 3 L 21 8 L 12 13 L 3 8 Z M 3 12.5 L 12 17.5 L 21 12.5 M 3 17 L 12 22 L 21 17" },
            { "Levels practiced", "M 12 3 L 21 8 L 12 13 L 3 8 Z M 3 12.5 L 12 17.5 L 21 12.5 M 3 17 L 12 22 L 21 17" },
            { "Longest perfect combo", "M 12 2.5 C 13 6 18.5 8.5 18.5 14.5 C 18.5 18.5 15.5 21.5 12 21.5 C 8.5 21.5 5.5 18.5 5.5 14.5 C 5.5 12 7 10 8.2 8.8 C 8.6 10.3 9.4 11 10.3 11.2 C 9.8 8 10.2 5 12 2.5 Z" },
            { "Longest session", "M 6 3 L 18 3 M 6 21 L 18 21 M 7.5 3 L 7.5 7 L 12 12 L 7.5 17 L 7.5 21 M 16.5 3 L 16.5 7 L 12 12 L 16.5 17 L 16.5 21" },
            { "Most days in a row", "R 3.5 5 17 15.5 2.5 M 3.5 10 L 20.5 10 M 8 2.8 L 8 6.8 M 16 2.8 L 16 6.8" },
            { "Favorite hour", "O 12 12 4 M 12 2.5 L 12 4.5 M 12 19.5 L 12 21.5 M 2.5 12 L 4.5 12 M 19.5 12 L 21.5 12 M 5.3 5.3 L 6.7 6.7 M 17.3 17.3 L 18.7 18.7 M 5.3 18.7 L 6.7 17.3 M 17.3 6.7 L 18.7 5.3" },
            { "Time editing", "O 12 12 9 M 12 7 L 12 12 L 15.5 14" },
            { "Tiles placed", "R 3.5 3.5 17 17 3 M 12 8 L 12 16 M 8 12 L 16 12" },
            { "Tiles deleted", "R 3.5 3.5 17 17 3 M 8 12 L 16 12" },
            { "Events placed", "M 12 3 C 12.8 8.5 15.5 11.2 21 12 C 15.5 12.8 12.8 15.5 12 21 C 11.2 15.5 8.5 12.8 3 12 C 8.5 11.2 11.2 8.5 12 3 Z" },
            { "Events deleted", "M 4 6.5 L 20 6.5 M 9 6.5 L 9 3.5 L 15 3.5 L 15 6.5 M 6 6.5 L 7 20.5 L 17 20.5 L 18 6.5 M 10 10.5 L 10 16.5 M 14 10.5 L 14 16.5" },
            { "Decorations placed", "R 3 4.5 18 15 2.5 D 8.5 9.5 1.6 M 3.5 17 L 9 12.5 L 12.5 15.5 L 16 11.5 L 20.5 16" },
            { "Favorite event", "M 12 20.5 C 4 15 2.5 11.5 2.5 8.7 C 2.5 5.8 4.8 3.8 7.3 3.8 C 9.3 3.8 11 4.9 12 6.7 C 13 4.9 14.7 3.8 16.7 3.8 C 19.2 3.8 21.5 5.8 21.5 8.7 C 21.5 11.5 20 15 12 20.5 Z" },
            { "Levels edited", "M 4 20 L 5 15.5 L 16 4.5 L 19.5 8 L 8.5 19 Z M 13.5 7 L 17 10.5" },
        };

#if DEBUG
        internal static readonly HashSet<string> Missing = new HashSet<string>();
#endif

        /// <summary>By the card's English caption; as large as it is made.</summary>
        internal static VisualElement Make(VisualElement parent, string caption, Color color)
        {
            VisualElement icon = PrismLib.UI.Toolkit.ReelKit.Box("Icon", parent);
            if (!Of.TryGetValue(caption, out string drawing))
            {
#if DEBUG
                Missing.Add(caption);
#endif
                return icon;
            }
            string[] parts = drawing.Split(' ');
            icon.generateVisualContent += context => Draw(context.painter2D, parts, icon.contentRect.width / 24f, color);
            return icon;
        }

        private static void Draw(Painter2D pen, string[] parts, float unit, Color color)
        {
            if (!(unit > 0f)) return;
            pen.strokeColor = pen.fillColor = color;
            pen.lineWidth = Mathf.Max(1.25f, 1.5f * unit);
            pen.lineCap = LineCap.Butt;
            pen.lineJoin = LineJoin.Miter;
            int i = 0;
            float Next() => float.Parse(parts[i++], CultureInfo.InvariantCulture) * unit;
            Vector2 Point() { float x = Next(); return new Vector2(x, Next()); }
            bool open = false;
            void Finish() { if (open) pen.Stroke(); open = false; }
            void Begin() { Finish(); pen.BeginPath(); open = true; }
            while (i < parts.Length)
                switch (parts[i++])
                {
                    case "M": Begin(); pen.MoveTo(Point()); break;
                    case "L": pen.LineTo(Point()); break;
                    case "C": { Vector2 a = Point(), b = Point(); pen.BezierCurveTo(a, b, Point()); break; }
                    case "Z": pen.ClosePath(); break;
                    case "O": Begin(); { Vector2 at = Point(); pen.Arc(at, Next(), 0f, 360f); } pen.ClosePath(); break;
                    case "A": Begin(); { Vector2 at = Point(); float r = Next(), from = Next() / unit; pen.Arc(at, r, from, Next() / unit); } break;
                    case "D": Finish(); pen.BeginPath(); { Vector2 at = Point(); pen.Arc(at, Next(), 0f, 360f); } pen.Fill(); pen.BeginPath(); break;
                    case "R":
                    {
                        float x = Next(), y = Next(), w = Next(), h = Next(), r = Next() * 0.3f;
                        Begin();
                        pen.MoveTo(new Vector2(x + r, y));
                        pen.ArcTo(new Vector2(x + w, y), new Vector2(x + w, y + h), r);
                        pen.ArcTo(new Vector2(x + w, y + h), new Vector2(x, y + h), r);
                        pen.ArcTo(new Vector2(x, y + h), new Vector2(x, y), r);
                        pen.ArcTo(new Vector2(x, y), new Vector2(x + w, y), r);
                        pen.ClosePath();
                        break;
                    }
                }
            Finish();
        }
    }
}
