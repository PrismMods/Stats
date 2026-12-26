using System;
using System.Collections.Generic;
using System.Globalization;

namespace Stats.Core
{
    public enum Reach { All, Year, Month, Week }

    /// <summary>A calendar week from Monday, a month, a year, or everything.</summary>
    public struct Period
    {
        /// <summary>One bar of a graph: its short name under the graph and its full one.</summary>
        public struct Part { public DateTime From, To; public string Label, Name; }

        public Reach Reach;
        /// <summary>To is the day after the last.</summary>
        public DateTime From, To;

        public static Period Of(Reach reach, DateTime day)
        {
            day = day.Date;
            switch (reach)
            {
                case Reach.Week: day = day.AddDays(-(((int)day.DayOfWeek + 6) % 7)); return new Period { Reach = reach, From = day, To = day.AddDays(7) };
                case Reach.Month: day = new DateTime(day.Year, day.Month, 1); return new Period { Reach = reach, From = day, To = day.AddMonths(1) };
                case Reach.Year: day = new DateTime(day.Year, 1, 1); return new Period { Reach = reach, From = day, To = day.AddYears(1) };
                default: return new Period { From = DateTime.MinValue, To = DateTime.MaxValue };
            }
        }

        /// <summary>The one so many after this, or before it.</summary>
        public Period Step(int by) => Reach == Reach.All ? this
            : Of(Reach, Reach == Reach.Week ? From.AddDays(7 * by) : Reach == Reach.Month ? From.AddMonths(by) : From.AddYears(by));

        /// <summary>Another reach around the same days: around today if they hold it, or else around their last one.</summary>
        public Period Turn(Reach reach, DateTime today) => Of(reach, From <= today && today < To ? today : To.AddDays(-1));

        public string Name(bool korean)
        {
            DateTime last = Reach == Reach.All ? To : To.AddDays(-1);
            switch (Reach)
            {
                case Reach.Year: return From.Year + (korean ? "년" : "");
                case Reach.Month: return MonthOf(From, korean, "MMMM yyyy");
                case Reach.Week:
                    bool one = last.Month == From.Month;
                    return korean ? Format.Date(From, true) + " – " + (one ? "" : last.Month + "월 ") + last.Day + "일"
                        : Text(From, "MMM d") + " – " + Text(last, one ? "%d" : "MMM d") + ", " + last.Year;
                default: return "";
            }
        }

        private static string Text(DateTime day, string format) => day.ToString(format, CultureInfo.InvariantCulture);
        private static string MonthOf(DateTime day, bool korean, string format) => korean ? day.Year + "년 " + day.Month + "월" : Text(day, format);

        /// <summary>The bars of a graph over it. first: the first day of the record, today: how far all time goes.</summary>
        public List<Part> Steps(DateTime first, DateTime today, bool korean)
        {
            var parts = new List<Part>();
            Reach by = Reach == Reach.Year ? Reach.Month : Reach.Week;   // Week stands for days here
            DateTime at = From, to = To;
            if (Reach == Reach.All)
            {
                at = first.Date; to = today.Date.AddDays(1);
                if ((to - at).TotalDays <= 31) { if ((to - at).TotalDays < 7) at = to.AddDays(-7); }
                else
                {
                    by = (to.Year - at.Year) * 12 + to.Month - at.Month < 24 ? Reach.Month : Reach.Year;
                    at = Of(by, at).From;
                }
            }
            while (at < to)
            {
                DateTime next = by == Reach.Year ? at.AddYears(1) : by == Reach.Month ? at.AddMonths(1) : at.AddDays(1);
                string label, name;
                if (by == Reach.Year) label = name = at.Year + (korean ? "년" : "");
                else if (by == Reach.Month)
                {
                    name = MonthOf(at, korean, "MMMM yyyy");
                    label = Reach == Reach.All ? MonthOf(at, korean, "MMM yyyy") : korean ? at.Month + "월" : Text(at, "MMM");
                }
                else
                {
                    name = Format.Date(at, korean);
                    label = Reach == Reach.Week ? korean ? "일월화수목금토".Substring((int)at.DayOfWeek, 1) : Text(at, "ddd")
                        : Reach == Reach.Month ? at.Day + (korean ? "일" : "") : korean ? at.Month + "월 " + at.Day + "일" : Text(at, "MMM d");
                }
                parts.Add(new Part { From = at, To = next, Label = label, Name = name });
                at = next;
            }
            return parts;
        }
    }

    /// <summary>The scale beside a graph: one to four round steps that hold every value.</summary>
    public struct Axis
    {
        private const double Close = 1e-9;
        public double Low, High, Step;

        /// <summary>From 0, for seconds: in whole minutes or hours.</summary>
        public static Axis Time(double most)
        {
            foreach (double step in new double[] { 60, 120, 300, 600, 1800 })
                if (most <= step * 4) return From0(most, step);
            return From0(most, 3600 * Round(most / 3600));
        }

        /// <summary>From 0, for whole numbers.</summary>
        public static Axis Count(double most) => From0(most, Round(most));

        /// <summary>For parts of 1, as close as they lie.</summary>
        public static Axis Share(double low, double high)
        {
            foreach (double step in new[] { 0.005, 0.01, 0.02, 0.05, 0.1, 0.2, 0.25 })
            {
                double from = Math.Floor(low / step + Close), to = Math.Ceiling(high / step - Close);
                while (to - from < 2) if (from > 0) from--; else to++;
                if (to - from <= 4) return new Axis { Low = from * step, High = to * step, Step = step };
            }
            return new Axis { High = 1, Step = 0.25 };
        }

        // The smallest of 1, 2, 5, 10, 20, 50 and so on that reaches it in four steps.
        private static double Round(double most)
        {
            for (double ten = 1; ; ten *= 10)
                foreach (double step in new[] { ten, 2 * ten, 5 * ten })
                    if (most <= step * 4) return step;
        }

        private static Axis From0(double most, double step) => new Axis { High = Math.Max(1, Math.Ceiling(most / step - Close)) * step, Step = step };
    }
}
