using System;
using System.Collections.Generic;
using System.Linq;
using Stats.Core;

internal static partial class Program
{
    private static void Breaking()
    {
        // Signed: a piece wound the other way counts against the rest.
        float Area(Spot[] p)
        {
            float twice = 0f;
            for (int i = 0; i < p.Length; i++) { Spot a = p[i], b = p[(i + 1) % p.Length]; twice += a.X * b.Y - a.Y * b.X; }
            return twice * 0.5f;
        }
        var hit = new Spot(0.4f, 0.7f);
        List<Spot[]> Cut(float width) => Cracks.Cut(width, 0.75f, hit, 5);

        Test("the pieces of a broken number make up the whole number", () =>
        {
            List<Spot[]> pieces = Cut(1.3f);
            True(pieces.Count >= 15 && pieces.Count <= 60, pieces.Count + " pieces");
            Near(1.3 * 0.75, pieces.Sum(Area));
            True(pieces.All(p => Area(p) > 0f), "a piece is wound the other way");
            True(pieces.All(p => p.All(s => s.X >= -0.0001f && s.X <= 1.3001f && s.Y >= -0.0001f && s.Y <= 0.7501f)), "a piece reaches out of the number");
        });

        Test("a number breaks small where it was hit and large far off", () =>
        {
            double Far(Spot[] p) => Math.Pow(p.Average(s => s.X) - hit.X, 2) + Math.Pow(p.Average(s => s.Y) - hit.Y, 2);
            List<float> areas = Cut(1.3f).OrderBy(Far).Select(Area).ToList();
            True(areas.Take(5).Average() * 3f < areas.Skip(areas.Count - 5).Average(), areas.Take(5).Average() + " near, " + areas.Skip(areas.Count - 5).Average() + " far");
        });

        Test("a number breaks the same way every time", () =>
        {
            List<Spot[]> a = Cut(1.3f), b = Cut(1.3f);
            Equal(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) True(a[i].SequenceEqual(b[i]), "piece " + i);
        });

        Test("a long number breaks into no more pieces than are light to draw", () => True(Cut(5.4f).Count <= 160, Cut(5.4f).Count + " pieces"));

        Test("pieces cut to one digit make up that digit", () => Near(0.5 * 0.65, Cut(1.3f).Sum(p => Area(Cracks.Within(p, 0.1f, 0.05f, 0.6f, 0.7f)))));

        Test("nothing is left of a piece beside the digit", () =>
            Equal(0, Cracks.Within(new[] { new Spot(0f, 0f), new Spot(1f, 0f), new Spot(1f, 1f) }, 2f, 2f, 3f, 3f).Length));
    }
}
