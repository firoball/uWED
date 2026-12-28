using System;
using System.Collections.Generic;
using System.Globalization;
using uWED.Acknex.Runtime.Model.Assets;
using uWED.Acknex.Runtime.Model.Templates;
using AssetFont = uWED.Acknex.Runtime.Model.Assets.Font;
using AssetModel = uWED.Acknex.Runtime.Model.Assets.Model;

namespace uWED.Acknex.Runtime.Script
{
    /// <summary>
    /// Collects the problems found while importing, one entry per distinct message with a count and the
    /// first item it occurred on, so a script with thousands of items yields a readable list.
    /// </summary>
    sealed class ImportIssues
    {
        sealed class Entry
        {
            public int Count;
            public string FirstItem;
        }

        readonly Dictionary<string, Entry> m_entries = new Dictionary<string, Entry>();

        public int DistinctCount => m_entries.Count;

        public void Add(string message, string item)
        {
            if (!m_entries.TryGetValue(message, out var entry))
            {
                entry = new Entry { FirstItem = item };
                m_entries.Add(message, entry);
            }
            entry.Count++;
        }

        /// <summary>Writes every collected problem to log as a warning and clears the collection.</summary>
        public void Flush(ScriptLog log)
        {
            foreach (var kv in m_entries)
            {
                string where = kv.Value.Count == 1
                    ? $"'{kv.Value.FirstItem}'"
                    : $"{kv.Value.Count} items, first '{kv.Value.FirstItem}'";
                log.Warning($"{kv.Key} ({where})");
            }
            m_entries.Clear();
        }
    }

    delegate ActorTargetRef TargetResolve(string name, out int matches);

    /// <summary>State shared by the property handlers during one import: where the item being filled
    /// comes from, how to find referenced Templates, and where problems are reported.</summary>
    sealed class ImportContext
    {
        public ImportContext(ScriptData data, ImportIssues issues)
        {
            Data = data;
            Issues = issues;
        }

        public ScriptData Data { get; }
        public ImportIssues Issues { get; }

        public Func<string, TextureTemplate> FindTexture { get; set; }
        public Func<string, RegionTemplate> FindRegion { get; set; }
        public Func<string, ThingTemplate> FindThing { get; set; }
        public Func<string, Bmap> FindBmap { get; set; }
        public Func<string, Flic> FindFlic { get; set; }
        public Func<string, AssetModel> FindModel { get; set; }
        public Func<string, Sound> FindSound { get; set; }
        public Func<string, AssetFont> FindFont { get; set; }
        public TargetResolve ResolveTarget { get; set; }

        /// <summary>Script type (Wall, Region, ...) of the item being filled.</summary>
        public string ScriptType { get; private set; }

        /// <summary>Name of the item being filled, as written in the script.</summary>
        public string ItemName { get; private set; }

        public void Begin(string scriptType, string itemName)
        {
            ScriptType = scriptType;
            ItemName = itemName;
        }

        public void Warn(string property, string message) => Issues.Add($"{ScriptType}.{property}: {message}", ItemName);

        /// <summary>The values of the last occurrence of a property; empty if there is none.</summary>
        public static IReadOnlyList<string> LastValues(List<List<string>> sets)
        {
            return sets != null && sets.Count > 0 && sets[sets.Count - 1] != null
                ? (IReadOnlyList<string>)sets[sets.Count - 1]
                : Array.Empty<string>();
        }

        public static bool TryParseFloat(string text, out float value)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        public static string Format(float value) => value.ToString("R", CultureInfo.InvariantCulture);

        /// <summary>Removes the quoting the parser puts around strings.</summary>
        public static string Unquote(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;
            text = text.Trim();
            if (text.StartsWith("@"))
                text = text.Substring(1);
            if (text.Length >= 2 && text.StartsWith("\"") && text.EndsWith("\""))
                text = text.Substring(1, text.Length - 2);
            return text.Replace("\"\"", "\"");
        }

        /// <summary>First value of the property as a number. Reports and returns false if there is no
        /// value or it is not a number (the parser delivers e.g. skill or global references for
        /// non-literal values).</summary>
        public bool TryGetFloat(string property, List<List<string>> sets, out float value)
        {
            value = 0f;
            var values = LastValues(sets);
            if (values.Count == 0)
            {
                Warn(property, "has no value; default kept");
                return false;
            }
            if (!TryParseFloat(values[0], out value))
            {
                Warn(property, $"expected a number, got '{values[0]}'; default kept");
                return false;
            }
            if (values.Count > 1)
                Warn(property, "has more than one value; extra values ignored");
            return true;
        }

        /// <summary>Like TryGetFloat, rounded to an integer.</summary>
        public bool TryGetInt(string property, List<List<string>> sets, out int value)
        {
            value = 0;
            if (!TryGetFloat(property, sets, out float f))
                return false;
            value = (int)Math.Round(f);
            return true;
        }
    }
}
