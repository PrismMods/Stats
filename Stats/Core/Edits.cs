using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Stats.Core
{
    /// <summary>What was done in the level editor.</summary>
    public sealed class Edits
    {
        public double Seconds;
        public long TilesPlaced, TilesDeleted, EventsDeleted, Decorations;
        /// <summary>Events placed, by kind.</summary>
        public Dictionary<string, long> Events = new Dictionary<string, long>();
        /// <summary>The files of the levels that were changed.</summary>
        public HashSet<string> Levels = new HashSet<string>();
        [JsonExtensionData] public IDictionary<string, JToken> Newer;

        [JsonIgnore] public long EventsPlaced => Events.Values.Sum();
        [JsonIgnore] public string FavouriteEvent => Events.OrderByDescending(e => e.Value).FirstOrDefault().Key;
        [JsonIgnore] public bool Any => Seconds > 0 || TilesPlaced > 0 || TilesDeleted > 0 || EventsDeleted > 0 || Decorations > 0 || Events.Count > 0;

        internal void Add(Edits more)
        {
            Seconds += more.Seconds;
            TilesPlaced += more.TilesPlaced;
            TilesDeleted += more.TilesDeleted;
            EventsDeleted += more.EventsDeleted;
            Decorations += more.Decorations;
            Tally.Sum(Events, more.Events);
            Levels.UnionWith(more.Levels);
        }
    }

    /* Compares the open level with itself a moment ago, so that whatever changes it is counted: a click, a paste, a
       cut, a shortcut, another mod. Something replaced by as many of its kind within one frame goes unseen. */
    public sealed class EditWatch
    {
        private object _level;
        private int _tiles, _decorations, _events;
        private Dictionary<string, int> _kinds;

        /// <summary>Another level was put into the same place: what it holds was not placed now.</summary>
        public void Forget() => _level = null;

        /// <summary>level: undo, redo and opening put another object there. kinds reads the events by kind, which takes a while in a long level.</summary>
        public void Look(object level, string file, int tiles, int decorations, int events, Func<object, Dictionary<string, int>> kinds, Edits to)
        {
            bool same = level == _level;
            if (same && tiles == _tiles && decorations == _decorations && events == _events) return;
            Dictionary<string, int> now = same && events == _events ? _kinds : kinds(level);
            if (same)
            {
                to.TilesPlaced += Math.Max(0, tiles - _tiles);
                to.TilesDeleted += Math.Max(0, _tiles - tiles);
                to.Decorations += Math.Max(0, decorations - _decorations);
                foreach (string kind in now.Keys.Union(_kinds.Keys))
                {
                    now.TryGetValue(kind, out int is_);
                    _kinds.TryGetValue(kind, out int was);
                    if (is_ < was) to.EventsDeleted += was - is_;
                    if (is_ <= was) continue;
                    to.Events.TryGetValue(kind, out long n);
                    to.Events[kind] = n + is_ - was;
                }
                if (!string.IsNullOrEmpty(file)) to.Levels.Add(file);
            }
            _level = level; _tiles = tiles; _decorations = decorations; _events = events; _kinds = now;
        }
    }
}
