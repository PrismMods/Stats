using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace Stats.Core
{
    /// <summary>The record's files: read with care, written whole or not at all.</summary>
    public static class Disk
    {
        /// <summary>What read makes of the file. One it can make nothing of is set aside, and the copy from before the last write used.
        /// locked: the file could be neither read nor moved, so nothing may be written over it.</summary>
        internal static T Load<T>(string path, Func<string, T> read, out bool locked) where T : class
        {
            T Try(string file)
            {
                try { return File.Exists(file) ? read(File.ReadAllText(file)) : null; }
                catch (Exception) { return null; }
            }
            locked = false;
            if (File.Exists(path) || Directory.Exists(path))
            {
                T now = Try(path);
                if (now != null) return now;
                try { File.Move(path, path + ".bad-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture)); }
                catch (Exception) { locked = true; }
            }
            return Try(path + ".bak");
        }

        internal static bool Write(string path, string json)
        {
            string temp = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temp, json);
                if (!File.Exists(path)) File.Move(temp, path);
                else
                    try { File.Replace(temp, path, path + ".bak"); }
                    catch (Exception)
                    {
                        // Some disks can't swap files: a copy each way does the same, only not at once.
                        File.Copy(path, path + ".bak", true);
                        File.Copy(temp, path, true);
                        File.Delete(temp);
                    }
                return true;
            }
            catch (Exception) { return false; }
        }

        /// <summary>Where the picture of a page goes, counted from 0. One of all pages lies in a folder with the others.</summary>
        public static string Picture(string folder, DateTime when, int page, bool all)
        {
            string at = Path.Combine(folder, "pictures", when.ToString("yyyy-MM-dd HH.mm.ss", CultureInfo.InvariantCulture));
            return all ? Path.Combine(at, "page " + (page + 1).ToString("00") + ".png") : at + " page " + (page + 1) + ".png";
        }

        /// <summary>Where the frame of a level lies, by its map's key.</summary>
        public static string Frame(string folder, string map)
        {
            string name = Regex.Replace(map, "[^A-Za-z0-9-]", "_");
            // The end of a path tells more than its beginning.
            return Path.Combine(folder, "frames", (name.Length > 120 ? name.Substring(name.Length - 120) : name) + ".jpg");
        }

        /// <summary>Null when there is no such file, or it cannot be read.</summary>
        public static byte[] ReadAll(string path)
        {
            try { return File.Exists(path) ? File.ReadAllBytes(path) : null; }
            catch (Exception) { return null; }
        }

        public static bool WriteAll(string path, byte[] data)
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllBytes(path, data); return true; }
            catch (Exception) { return false; }
        }

        /// <summary>Moves the whole record into a folder of its own beside it, for a reset. That folder, or null when it did not all
        /// move, and then nothing has.</summary>
        public static string SetAside(string folder, DateTime when, Func<string, string, bool> move = null)
        {
            move = move ?? Move;
            string name = Path.Combine(folder, "before reset " + when.ToString("yyyy-MM-dd HH.mm.ss", CultureInfo.InvariantCulture)), to = name;
            for (int i = 2; Directory.Exists(to); i++) to = name + " " + i;
            string[] parts = { Book.FileName, Book.FileName + ".bak", Diary.Folder };
            for (int i = 0; i < parts.Length; i++)
            {
                string from = Path.Combine(folder, parts[i]);
                if (!File.Exists(from) && !Directory.Exists(from)) continue;
                bool moved = false;
                try { Directory.CreateDirectory(to); moved = move(from, Path.Combine(to, parts[i])); }
                catch (Exception) { }
                if (moved) continue;
                while (--i >= 0)
                    try { Move(Path.Combine(to, parts[i]), Path.Combine(folder, parts[i])); }
                    catch (Exception) { }   // it was not there to begin with, or stays in the folder set aside
                try { Directory.Delete(to); } catch (Exception) { }   // only when empty
                return null;
            }
            return to;
        }

        private static bool Move(string from, string to)
        {
            if (Directory.Exists(from)) Directory.Move(from, to); else File.Move(from, to);
            return true;
        }
    }
}
