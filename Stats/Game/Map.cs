using System;
using System.Runtime.CompilerServices;
using Stats.Core;

namespace Stats.Game
{
    /// <summary>Which level a run is in.</summary>
    internal static class Map
    {
        private sealed class Tiles { public string Author, Artist, Song, Letters; public float[] Angles; }

        // What to make a custom level's key from; it goes with its run.
        private static readonly ConditionalWeakTable<Run, Tiles> Waiting = new ConditionalWeakTable<Run, Tiles>();

        internal static Run Begin(scrController controller, float speed)
        {
            var level = scnGame.instance;
            ADOFAI.LevelData data = level != null ? level.levelData : null;
            string name = controller.levelName;
            bool official = !string.IsNullOrEmpty(name) && name != "scnGame", whole = GCS.checkpointNum == 0 && !GCS.practiceMode;
            string file = official || level == null ? null : level.levelPath;
            string song = official ? ADOBase.GetLocalizedLevelName(name) : data?.song, title = Chart.Plain(song);
            if (title.Length == 0) title = official ? Chart.Plain(controller.caption) : Chart.FileTitle(file);
            if (title.Length == 0 && official) title = name;
            var run = new Run(official ? name : null, title, Chart.Plain(data?.artist), speed, DateTime.Now, whole) { File = file, Style = Chart.Styled(official ? null : data?.fullCaptionTagged, song) };
            if (!official && data != null)
                Waiting.Add(run, new Tiles
                {
                    // Copied, not kept: in the editor the tiles change in place.
                    Author = data.author, Artist = data.artist, Song = data.song, Letters = data.pathData, Angles = data.angleData?.ToArray(),
                });
            return run;
        }

        /// <summary>Takes milliseconds for a long chart: not for the game's own thread.</summary>
        internal static string Key(Run run)
        {
            if (run.Map != null || !Waiting.TryGetValue(run, out Tiles t)) return run.Map;
            Waiting.Remove(run);
            // Every edit of a level that was never saved would be a map of its own.
            return string.IsNullOrEmpty(run.File) ? Run.Unsaved : Chart.Key(t.Author, t.Artist, t.Song, t.Angles, t.Letters) ?? run.File;
        }
    }
}
