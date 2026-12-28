using System;
using System.Collections.Generic;
using System.IO;

namespace uWED.Acknex.Runtime.Script
{
    /// <summary>
    /// The content of one parsed WDL script, kept in the structure the parser delivers so it can be
    /// edited and written back later: type -> name -> property -> value sets, each value set being the
    /// list of values of one occurrence of the property. Type keys use the parser's spelling
    /// (Texture, Wall, Region, Thing, Actor, Way, Bmap, ...); item names and identifier values arrive
    /// lowercase, property keys with a leading capital (Floor_tex).
    /// </summary>
    public sealed class ScriptData
    {
        public const string TypeTexture = "Texture";
        public const string TypeWall = "Wall";
        public const string TypeRegion = "Region";
        public const string TypeThing = "Thing";
        public const string TypeActor = "Actor";
        public const string TypeWay = "Way";
        public const string TypeBmap = "Bmap";
        public const string TypeOvly = "Ovly";
        public const string TypeFont = "Font";
        public const string TypeFlic = "Flic";
        public const string TypeModel = "Model";
        public const string TypeSound = "Sound";
        public const string TypeMusic = "Music";
        public const string TypePalette = "Palette";

        static readonly Dictionary<string, List<List<string>>> s_emptyItem = new Dictionary<string, List<List<string>>>();
        static readonly Dictionary<string, Dictionary<string, List<List<string>>>> s_emptyType = new Dictionary<string, Dictionary<string, List<List<string>>>>();

        /// <summary>Creates the data for the script at path from the parser's table.</summary>
        public ScriptData(string path, Dictionary<string, Dictionary<string, Dictionary<string, List<List<string>>>>> types)
        {
            Path = path ?? string.Empty;
            Name = System.IO.Path.GetFileName(Path);
            Types = types ?? new Dictionary<string, Dictionary<string, Dictionary<string, List<List<string>>>>>();
        }

        /// <summary>Full path of the script file the data was read from.</summary>
        public string Path { get; }

        /// <summary>File name of the script, without directory.</summary>
        public string Name { get; }

        /// <summary>The parser's table; mutable on purpose, see the class summary.</summary>
        public Dictionary<string, Dictionary<string, Dictionary<string, List<List<string>>>>> Types { get; }

        /// <summary>All items of one type (name -> properties); empty if the type is not present.</summary>
        public Dictionary<string, Dictionary<string, List<List<string>>>> Items(string type)
        {
            return Types.TryGetValue(type, out var items) ? items : s_emptyType;
        }

        /// <summary>The properties of one item; empty if the item is not present.</summary>
        public Dictionary<string, List<List<string>>> Properties(string type, string name)
        {
            return Items(type).TryGetValue(name, out var props) ? props : s_emptyItem;
        }

        /// <summary>Number of items of one type.</summary>
        public int Count(string type) => Items(type).Count;

        /// <summary>Total number of items over all types.</summary>
        public int TotalCount()
        {
            int total = 0;
            foreach (var kv in Types)
                total += kv.Value.Count;
            return total;
        }
    }
}
