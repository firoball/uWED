using System;
using System.Collections.Generic;
using System.IO;
using uWED.Runtime.Platform;

namespace uWED.Acknex.Runtime.Bitmaps
{
    /// <summary>
    /// Finds the files named by assets. A name is looked up in the folder of the loaded script and its
    /// subfolders, ignoring case and the kind of path separator. The folder is kept in the preferences.
    /// </summary>
    public static class AssetFileResolver
    {
        const string FolderKey = "uWED.Acknex.ScriptFolder";

        static string s_folder;
        static Dictionary<string, string> s_index;
        static List<(string Relative, string Full)> s_entries;

        /// <summary>Folder files are looked up in, empty if unknown.</summary>
        public static string ScriptFolder
        {
            get
            {
                if (s_folder == null)
                {
                    s_folder = ServiceLocator.TryGet<IPrefsProvider>(out var prefs)
                        ? prefs.GetString(FolderKey, string.Empty)
                        : string.Empty;
                }
                return s_folder;
            }
            set
            {
                value ??= string.Empty;
                if (value == ScriptFolder)
                    return;

                s_folder = value;
                Invalidate();
                if (ServiceLocator.TryGet<IPrefsProvider>(out var prefs))
                    prefs.SetString(FolderKey, value);
            }
        }

        /// <summary>Forgets the list of files in the script folder, so that it is read again on the next lookup.</summary>
        public static void Invalidate()
        {
            s_index = null;
            s_entries = null;
        }

        /// <summary>Returns the full path of file, or null if it cannot be found (reason tells why).</summary>
        public static string Resolve(string file, out string reason)
        {
            reason = null;
            if (string.IsNullOrWhiteSpace(file))
            {
                reason = "no file";
                return null;
            }

            string name = file.Trim().Replace('\\', '/');
            if (Path.IsPathRooted(name) && File.Exists(name))
                return name;

            string folder = ScriptFolder;
            if (folder.Length == 0 || !Directory.Exists(folder))
            {
                reason = "the folder of the script is unknown";
                return null;
            }

            string direct = Path.Combine(folder, name);
            if (File.Exists(direct))
                return direct;

            EnsureIndex(folder);
            string key = name.ToLowerInvariant();
            if (s_index.TryGetValue(key, out var found))
                return found;

            string suffix = "/" + key;
            foreach (var entry in s_entries)
            {
                if (entry.Relative.EndsWith(suffix, StringComparison.Ordinal))
                    return entry.Full;
            }

            string fileName = Path.GetFileName(key);
            foreach (var entry in s_entries)
            {
                if (Path.GetFileName(entry.Relative) == fileName)
                    return entry.Full;
            }

            reason = $"'{file}' not found below {folder}";
            return null;
        }

        static void EnsureIndex(string folder)
        {
            if (s_index != null)
                return;

            s_index = new Dictionary<string, string>();
            s_entries = new List<(string, string)>();
            string root = folder.TrimEnd('/', '\\');
            foreach (var full in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                string relative = full.Substring(root.Length).TrimStart('/', '\\').Replace('\\', '/').ToLowerInvariant();
                s_index[relative] = full;
                s_entries.Add((relative, full));
            }
        }
    }
}
