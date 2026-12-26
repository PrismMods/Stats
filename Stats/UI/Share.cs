using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using Stats.Core;
using Stats.Game;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Stats.UI
{
    /// <summary>Saves pages as pictures, as they look on the screen when they have played, without the buttons.</summary>
    internal sealed class Share : MonoBehaviour
    {
        internal static bool Busy { get; private set; }
        internal static Action<string> Reveal = folder => Application.OpenURL(new Uri(folder).AbsoluteUri);

        internal static void Take(bool all)
        {
            if (Busy) return;
            // Of the pages; a number's details are a picture of their own.
            if (all) StatsScreen.Back(true);
            Busy = true;
            new GameObject("Stats pictures").AddComponent<Share>()._all = all;
        }

        private bool _all;

        private IEnumerator Start()
        {
            DateTime now = DateTime.Now;
            int page = StatsScreen.Page, first = _all ? 0 : page, last = _all ? StatsScreen.Pages - 1 : page;
            Task<bool> saving = Task.FromResult(true);
            bool good = true, saved = false;
            string path = null;
            try
            {
                for (int i = first; i <= last; i++)
                {
                    // The first frame moves the page into view, the second draws it there.
                    for (int f = 0; f < 2; f++)
                    {
                        if (!StatsScreen.Pose(i)) yield break;
                        yield return null;
                    }
                    yield return new WaitForEndOfFrame();
                    Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                    Color32[] pixels = shot.GetPixels32();
                    uint wide = (uint)shot.width, high = (uint)shot.height;
                    Destroy(shot);
                    while (!saving.IsCompleted) yield return null;
                    good &= saving.Result;
                    string to = path = Disk.Picture(Recorder.Folder, now, i, _all);
                    saving = Task.Run(() => Save(pixels, wide, high, to));
                }
                while (!saving.IsCompleted) yield return null;
                saved = good && saving.Result;
            }
            finally
            {
                Busy = false;
                StatsScreen.Shared(page, _all, saved);
                Destroy(gameObject);
            }
            if (saved) Reveal(Path.GetDirectoryName(path));
        }

        private void OnDestroy() => Busy = false;

        internal static bool Save(Color32[] pixels, uint wide, uint high, string path)
        {
            try
            {
                // What lies in the screen's alpha is nothing to look at.
                for (int i = 0; i < pixels.Length; i++) pixels[i].a = 255;
                return Disk.WriteAll(path, ImageConversion.EncodeArrayToPNG(pixels, GraphicsFormat.R8G8B8A8_SRGB, wide, high));
            }
            catch (Exception) { return false; }
        }
    }
}
