using System;
using System.Collections.Generic;

namespace Stats.Core
{
    internal readonly struct Spot
    {
        internal readonly float X, Y;
        internal Spot(float x, float y) { X = x; Y = y; }
    }

    /// <summary>Cuts a rectangle into straight-edged pieces: each is what lies nearest to its own seed.
    /// Many seeds stand where it was hit, so that it breaks small there.</summary>
    internal static class Cracks
    {
        // In heights of the letters.
        private const float Cell = 0.25f, Reach = 0.27f;
        private const int Near = 22;

        /// <summary>From 0,0 at the top left; every piece is wound clockwise as seen on screen.</summary>
        internal static List<Spot[]> Cut(float width, float height, Spot hit, int seed)
        {
            var random = new Random(seed);
            float Next(float from, float to) => from + (to - from) * (float)random.NextDouble();
            var seeds = new List<Spot>();
            int columns = Math.Max(1, (int)Math.Round(width / Cell)), rows = Math.Max(1, (int)Math.Round(height / Cell));
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    var at = new Spot((x + Next(0.1f, 0.9f)) * width / columns, (y + Next(0.1f, 0.9f)) * height / rows);
                    // The small ones have that place.
                    if (Square(at, hit) > Reach * Reach * 0.5f) seeds.Add(at);
                }
            for (int i = 0; i < Near; i++)
            {
                double angle = random.NextDouble() * Math.PI * 2d, far = random.NextDouble() * Reach;
                var at = new Spot(hit.X + (float)(Math.Cos(angle) * far), hit.Y + (float)(Math.Sin(angle) * far));
                if (at.X > 0f && at.X < width && at.Y > 0f && at.Y < height) seeds.Add(at);
            }

            var pieces = new List<Spot[]>();
            foreach (Spot own in seeds)
            {
                var piece = new[] { new Spot(0f, 0f), new Spot(width, 0f), new Spot(width, height), new Spot(0f, height) };
                foreach (Spot other in seeds)
                {
                    float x = other.X - own.X, y = other.Y - own.Y;
                    // Halfway to the other seed.
                    if (x != 0f || y != 0f) piece = Keep(piece, x, y, x * (own.X + other.X) * 0.5f + y * (own.Y + other.Y) * 0.5f);
                }
                if (piece.Length > 2) pieces.Add(piece);
            }
            return pieces;
        }

        /// <summary>What of a piece lies in a rectangle; empty for nothing.</summary>
        internal static Spot[] Within(Spot[] piece, float left, float top, float right, float bottom) =>
            Keep(Keep(Keep(Keep(piece, -1f, 0f, -left), 1f, 0f, right), 0f, -1f, -top), 0f, 1f, bottom);

        // The part where x * X + y * Y is at most the limit.
        private static Spot[] Keep(Spot[] piece, float x, float y, float limit)
        {
            var kept = new List<Spot>(piece.Length + 1);
            for (int i = 0; i < piece.Length; i++)
            {
                Spot a = piece[i], b = piece[(i + 1) % piece.Length];
                float over = x * a.X + y * a.Y - limit, next = x * b.X + y * b.Y - limit;
                if (over <= 0f) kept.Add(a);
                if (over < 0f && next > 0f || over > 0f && next < 0f)
                {
                    float part = over / (over - next);
                    kept.Add(new Spot(a.X + (b.X - a.X) * part, a.Y + (b.Y - a.Y) * part));
                }
            }
            return kept.Count > 2 ? kept.ToArray() : Array.Empty<Spot>();
        }

        private static float Square(Spot a, Spot b) => (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y);
    }
}
