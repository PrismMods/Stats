using System;
using System.Collections.Generic;
using System.Linq;

namespace Stats.Core
{
    /// <summary>Which numbers a run counts for: the player's own at 100 %, slower is practice, faster a speed trial.</summary>
    public enum Pitch { Main, Practice, Speed }

    public static class Pitches
    {
        public static int Percent(float speed) => (int)Math.Round(speed * 100.0, MidpointRounding.AwayFromZero);

        public static Pitch Of(float speed)
        {
            int percent = Percent(speed);
            return percent == 100 ? Pitch.Main : percent < 100 ? Pitch.Practice : Pitch.Speed;
        }
    }

    /// <summary>One attempt at a level, held apart until it ends: a run that used autoplay is dropped whole.</summary>
    public sealed class Run
    {
        // A frame is never longer than this: the computer slept, or the game stood still.
        private const float LongestFrame = 1f;

        internal const string Unsaved = "unsaved";

        /// <summary>The map's key; a custom level's is known only once its tiles are hashed, away from the game's own thread.</summary>
        public string Map;
        /// <summary>A custom level's file, if it has been saved.</summary>
        public string File;
        public readonly string Title, Artist;
        /// <summary>The title as its level styles it (Chart.Styled); null when it does not.</summary>
        public string Style;
        public readonly float Speed;
        public readonly DateTime Start;
        private readonly bool _whole;
        public readonly Dictionary<string, long> Keys = new Dictionary<string, long>(), Hits = new Dictionary<string, long>();
        /// <summary>The game's name of it, as the run began: Lenient, Normal or Strict.</summary>
        public string Difficulty;
        public double Seconds { get; internal set; }
        public int Deaths { get; private set; }
        public int PeakKeys { get; private set; }
        public int Streak { get; internal set; }
        public float Closest { get; private set; }
        public float Best { get; private set; }
        /// <summary>Began at the start, got to the end, and was on Strict all the way.</summary>
        public bool Cleared => _ended && !_eased;
        /// <summary>A clear on which every judgement was perfect; the game lets a multipress pass.</summary>
        public bool Pure => Cleared && AllPerfect;
        private bool AllPerfect => OnlyPerfect(Hits);
        internal static bool OnlyPerfect(Dictionary<string, long> hits) => hits.Count > 0 && hits.Keys.All(m => Perfect(m) || m == "Multipress");
        /// <summary>Played on Strict without a miss until its end or a death, but for the misses that were the death.</summary>
        public bool NoMiss => (_finished || Deaths > 0 && Judged >= Shortest) && !_eased && Judged > 0 && Early == 0 && (Deaths > 0 || !Hits.Keys.Any(Ends));
        /// <summary>And with every judgement perfect.</summary>
        public bool PureSection => NoMiss && Hits.Keys.All(m => Perfect(m) || m == "Multipress" || m == "TooEarly" || Ends(m));
        // Fewer judgements before a death say nothing about how the section went.
        private const int Shortest = 10;
        private long Judged => Hits.Where(h => h.Key != "TooEarly" && !Ends(h.Key)).Sum(h => h.Value);
        private long Early => (Hits.TryGetValue("TooEarly", out long n) ? n : 0) - (Deaths > 0 ? _hot : 0);
        /// <summary>What ends a run says nothing about how it was played: it is a death, not a judgement.</summary>
        internal static bool Ends(string margin) => margin == "TooLate" || margin.StartsWith("Fail", StringComparison.Ordinal);
        /// <summary>Played to clear the level: on Strict, from its start, far enough, and well as far as it went.</summary>
        public bool Attempt => Cleared || _whole && !_eased && Past(Best, Settings.Now.Progress) && Past(Tally.Accuracy(Hits) ?? 0, Settings.Now.Accuracy);
        // Over before it was a run at all. How far one got that no-fail let go on is not known.
        private bool TooShort => _whole && !Cleared && !_carried && !Past(Best, Settings.Now.Progress);
        private static bool Past(double part, double percent) => percent <= 0 || Math.Round(part * 100, 4) > percent;
        /// <summary>Practice when it began partway, whatever its speed.</summary>
        public Pitch Pitch => _whole ? Pitches.Of(Speed) : Pitch.Practice;

        private readonly Queue<float> _recent = new Queue<float>(64);
        private int _streak, _hot;   // _hot: presses too early that the game still holds against the player
        private bool _auto, _carried, _eased, _ended, _finished;

        /// <summary>whole: it began at the first tile, so how far it gets is a result.</summary>
        public Run(string map, string title, string artist, float speed, DateTime start, bool whole = true)
        {
            Map = map; Title = title; Artist = artist; Speed = speed; Start = start; _whole = whole;
        }

        /// <summary>Not when it was too short, or autoplay had a part in it; ended without a hit it is a chart of nothing but autoplay tiles.</summary>
        public bool Counts => !_auto && !TooShort && !(_ended && Hits.Count == 0);

        /// <summary>Stays set once autoplay was on.</summary>
        public bool Auto { get => _auto; set => _auto |= value; }

        /// <summary>Stays set once no-fail let the run go on past a miss: nothing after that is a result.</summary>
        public bool Carried { get => _carried; set => _carried |= value; }

        /// <summary>Stays set once the judgement was Normal or Lenient: such a run is no clear.</summary>
        public bool Eased { get => _eased; set => _eased |= value; }

        public void Tick(float seconds) => Seconds += Math.Max(0f, Math.Min(LongestFrame, seconds));

        public void Press(string key, float now)
        {
            Keys.TryGetValue(key, out long n);
            Keys[key] = n + 1;
            _recent.Enqueue(now);
            while (now - _recent.Peek() >= 1f) _recent.Dequeue();
            PeakKeys = Math.Max(PeakKeys, _recent.Count);
        }

        public void Hit(string margin)
        {
            // Tiles the player never presses for: no judgement, and they neither extend nor end a streak.
            if (margin == "Midspin" || margin == "Auto") return;
            // The game goes on past what would have ended the run, and misses are no judgements here: only good hits would show.
            if (_carried) return;
            Hits.TryGetValue(margin, out long n);
            Hits[margin] = n + 1;
            if (margin == "TooEarly") _hot++;
            _streak = Perfect(margin) ? _streak + 1 : 0;
            Streak = Math.Max(Streak, _streak);
        }

        // "Perfect" is what versions before the split call all three.
        private static bool Perfect(string margin) => margin == "XPerfect" || margin == "PerfectMinus" || margin == "PerfectPlus" || margin == "Perfect";

        public void Reach(float progress) { if (_whole) Best = Math.Max(Best, Math.Max(0f, Math.Min(1f, progress))); }

        /// <summary>The game's overload bar is empty: the presses too early until now cannot be what the run ends by.</summary>
        public void Calm() { if (Deaths == 0) _hot = 0; }

        public void Die(float progress)
        {
            Deaths++;
            Reach(progress);
            if (_whole) Closest = Math.Max(Closest, Math.Max(0f, Math.Min(1f, progress)));
        }

        /// <summary>The end of the level or of a practised section. It is a clear when this run began at the level's start.</summary>
        public void Clear()
        {
            if (_carried) return;
            _finished = true;
            if (!_whole) return;
            _ended = true;
            Reach(1f);
        }
    }
}
