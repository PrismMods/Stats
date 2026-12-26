using System;
using System.Collections.Generic;
using System.Globalization;

namespace Stats.Core
{
    /// <summary>A year of days in columns of weeks from Monday: the year of the period, or the twelve months to its last day so far.</summary>
    public sealed class YearGrid
    {
        public const int Levels = 5;
        /// <summary>To is the day after the last.</summary>
        public readonly DateTime From, To;
        public readonly int Weeks, Played;
        private readonly DateTime _start;
        private readonly double[] _seconds;
        private readonly double _most;

        public YearGrid(Period period, DateTime today, Func<DateTime, double> seconds)
        {
            DateTime tomorrow = today.Date.AddDays(1);
            bool year = period.Reach == Reach.Year;
            To = year || period.To < tomorrow ? period.To : tomorrow;
            From = year ? period.From : To.AddYears(-1);
            _start = Period.Of(Reach.Week, From).From;
            Weeks = ((To - _start).Days + 6) / 7;
            _seconds = new double[Weeks * 7];
            for (int i = 0; i < _seconds.Length; i++)
            {
                if (!Has(_start.AddDays(i))) continue;
                _seconds[i] = seconds(_start.AddDays(i));
                _most = Math.Max(_most, _seconds[i]);
                if (_seconds[i] > 0) Played++;
            }
        }

        public bool Has(DateTime day) => day >= From && day < To;
        public DateTime At(int week, int weekday) => _start.AddDays(week * 7 + weekday);

        /// <summary>0 for nothing, then 1 to 4 by the share of the day with the most.</summary>
        public int Level(DateTime day)
        {
            double seconds = Has(day) ? _seconds[(day - _start).Days] : 0;
            return seconds > 0 ? Math.Max(1, (int)Math.Ceiling(seconds / _most * (Levels - 1) - 1e-9)) : 0;
        }

        /// <summary>The week each month begins in; the first may have begun before.</summary>
        public IEnumerable<(int Week, string Label)> Months(bool korean)
        {
            for (DateTime day = From; day < To; day = new DateTime(day.Year, day.Month, 1).AddMonths(1))
                yield return ((day - _start).Days / 7, korean ? day.Month + "월" : day.ToString("MMM", CultureInfo.InvariantCulture));
        }
    }
}
