using System;
using System.Globalization;

namespace Stats.Core
{
    public static class Format
    {
        public static string Date(string day, bool korean) =>
            !DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date) ? ""
            : Date(date, korean);
        public static string Date(DateTime day, bool korean) =>
            korean ? day.Year + "년 " + day.Month + "월 " + day.Day + "일" : day.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);

        public static string Count(long n) => n.ToString("N0", CultureInfo.InvariantCulture);

        /// <summary>No minutes from 100 hours on, as in Celestine Client.</summary>
        public static string Time(double seconds, bool korean)
        {
            if (seconds < 60) return (long)seconds + (korean ? "초" : " s");
            long minutes = (long)(seconds / 60), hours = minutes / 60;
            minutes %= 60;
            if (hours >= 100) return Count(hours) + (korean ? "시간" : " h");
            if (hours == 0) return minutes + (korean ? "분" : " m");
            return korean ? hours + "시간 " + minutes + "분" : hours + " h " + minutes + " m";
        }

        /// <summary>To the second, for a number that is watched.</summary>
        public static string Clock(double seconds, bool korean)
        {
            long all = (long)seconds, hours = all / 3600;
            if (all < 60 || hours >= 100) return Time(seconds, korean);
            string text = all / 60 % 60 + (korean ? "분 " : " m ") + all % 60 + (korean ? "초" : " s");
            return hours > 0 ? hours + (korean ? "시간 " : " h ") + text : text;
        }

        /// <summary>For the round times beside a graph: no "0 m" after the hours.</summary>
        public static string Tick(double seconds, bool korean) => seconds < 1 ? "0" : seconds % 3600 < 1 ? Count((long)(seconds / 3600)) + (korean ? "시간" : " h") : Time(seconds, korean);

        public static string Hour(int hour, bool korean)
        {
            int twelve = hour % 12 == 0 ? 12 : hour % 12;
            return korean ? (hour < 12 ? "오전 " : "오후 ") + twelve + "시" : twelve + (hour < 12 ? " AM" : " PM");
        }

        /// <summary>One decimal, so that they stand in line below each other, never rounded up: 100% is only for the end of the level, and 0% only for nothing.</summary>
        public static string Percent(float part) => part > 0f && part < 0.00099f ? "<0.1%" :
            (Math.Floor(Math.Round(part * 100.0, 3) * 10) / 10).ToString(part <= 0f || part >= 1f ? "0" : "0.0", CultureInfo.InvariantCulture) + "%";
    }
}
