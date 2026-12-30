using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using uWED.Acknex.Runtime.Model;
using uWED.Acknex.Runtime.Model.Templates;
using PaletteAsset = uWED.Acknex.Runtime.Model.Assets.Palette;
using uWED.Acknex.Runtime.Registry;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.UI.Manipulator;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Runtime.Script
{
    /// <summary>What to do with Templates that already exist when a script is imported.</summary>
    public enum ScriptImportMode
    {
        /// <summary>Only add Templates that do not exist yet. Placeholders created from a map count as not existing.</summary>
        Keep,
        /// <summary>Also overwrite existing Templates with the script's definition.</summary>
        Override,
    }

    /// <summary>Counts for one script type.</summary>
    public sealed class ScriptTypeSummary
    {
        public ScriptTypeSummary(string type)
        {
            Type = type;
        }

        public string Type { get; }
        /// <summary>New Templates.</summary>
        public int Created { get; internal set; }
        /// <summary>Generated placeholders that were filled from the script.</summary>
        public int Filled { get; internal set; }
        /// <summary>Existing Templates replaced by the script's definition.</summary>
        public int Overwritten { get; internal set; }
        /// <summary>Existing Templates left alone.</summary>
        public int Kept { get; internal set; }
        /// <summary>Script items that could not be imported.</summary>
        public int Skipped { get; internal set; }

        public int Total => Created + Filled + Overwritten + Kept + Skipped;
    }

    /// <summary>Outcome of an import.</summary>
    public sealed class ScriptImportSummary
    {
        public List<ScriptTypeSummary> Types { get; } = new List<ScriptTypeSummary>();

        /// <summary>Templates used by the open map that the script does not define ("Wall 'x' (3 in map)"). They are left unchanged.</summary>
        public List<string> InUseNotInScript { get; } = new List<string>();

        /// <summary>Number of distinct problems reported as warnings (properties not imported, unusable values).</summary>
        public int WarningCount { get; internal set; }

        /// <summary>Durations of the import phases: create, fill, and storage and events at the end.</summary>
        public string Timing { get; internal set; } = "";

        public ScriptTypeSummary Get(string type)
        {
            foreach (var t in Types)
            {
                if (t.Type == type)
                    return t;
            }
            var created = new ScriptTypeSummary(type);
            Types.Add(created);
            return created;
        }

        public string ToText()
        {
            var sb = new StringBuilder();
            foreach (var t in Types)
            {
                if (t.Total == 0)
                    continue;
                sb.Append(t.Type).Append(": ");
                var parts = new List<string>();
                if (t.Created > 0) parts.Add($"{t.Created} new");
                if (t.Filled > 0) parts.Add($"{t.Filled} placeholders filled");
                if (t.Overwritten > 0) parts.Add($"{t.Overwritten} overwritten");
                if (t.Kept > 0) parts.Add($"{t.Kept} kept");
                if (t.Skipped > 0) parts.Add($"{t.Skipped} skipped");
                sb.AppendLine(string.Join(", ", parts));
            }
            if (sb.Length == 0)
                sb.AppendLine("Nothing to import.");
            if (InUseNotInScript.Count > 0)
                sb.AppendLine($"{InUseNotInScript.Count} Template(s) used by the map are not defined in the script (see log).");
            if (WarningCount > 0)
                sb.AppendLine($"{WarningCount} warning(s), see log.");
            return sb.ToString().TrimEnd();
        }
    }

    /// <summary>
    /// Turns the items of a parsed script into Templates in the registries. Nothing is ever deleted.
    /// All Templates and assets are created first and filled afterwards, so references between them
    /// resolve in any order. Registries not available are skipped with a warning.
    /// </summary>
    public sealed class ScriptImporter
    {
        const int k_maxListedInUse = 50;

        readonly NamedAssetRegistry<TextureTemplate> m_textures;
        readonly NamedAssetRegistry<WallTemplate> m_walls;
        readonly NamedAssetRegistry<RegionTemplate> m_regions;
        readonly NamedAssetRegistry<ThingTemplate> m_things;
        readonly NamedAssetRegistry<ActorTemplate> m_actors;
        readonly NamedAssetRegistry<WayTemplate> m_ways;
        readonly MediaRegistries m_assets;
        readonly IMapUsageProvider m_usage;

        /// <summary>Creates an importer for the given registries (each may be null) and, optionally, the
        /// usage information of the open map.</summary>
        public ScriptImporter(
            NamedAssetRegistry<TextureTemplate> textures,
            NamedAssetRegistry<WallTemplate> walls,
            NamedAssetRegistry<RegionTemplate> regions,
            NamedAssetRegistry<ThingTemplate> things,
            NamedAssetRegistry<ActorTemplate> actors,
            NamedAssetRegistry<WayTemplate> ways,
            MediaRegistries assets,
            IMapUsageProvider usage)
        {
            m_textures = textures;
            m_walls = walls;
            m_regions = regions;
            m_things = things;
            m_actors = actors;
            m_ways = ways;
            m_assets = assets;
            m_usage = usage;
        }

        /// <summary>Number of script items that already exist as a real Template (not a generated placeholder).
        /// Only these are affected by the choice between Keep and Override.</summary>
        public int CountExisting(ScriptData data)
        {
            return CountExisting(data, ScriptData.TypeTexture, m_textures)
                + CountExisting(data, ScriptData.TypeWall, m_walls)
                + CountExisting(data, ScriptData.TypeRegion, m_regions)
                + CountExisting(data, ScriptData.TypeThing, m_things)
                + CountExisting(data, ScriptData.TypeActor, m_actors)
                + CountExisting(data, ScriptData.TypeWay, m_ways)
                + CountExisting(data, ScriptData.TypeBmap, m_assets?.Bmaps)
                + CountExisting(data, ScriptData.TypeOvly, m_assets?.Ovlys)
                + CountExisting(data, ScriptData.TypeFont, m_assets?.Fonts)
                + CountExisting(data, ScriptData.TypeFlic, m_assets?.Flics)
                + CountExisting(data, ScriptData.TypeModel, m_assets?.Models)
                + CountExisting(data, ScriptData.TypeSound, m_assets?.Sounds)
                + CountExisting(data, ScriptData.TypeMusic, m_assets?.Musics)
                + CountExisting(data, ScriptData.TypePalette, m_assets?.Palettes);
        }

        static int CountExisting<T>(ScriptData data, string type, NamedAssetRegistry<T> registry) where T : AcknexAsset
        {
            if (registry == null)
                return 0;
            int count = 0;
            foreach (var name in data.Items(type).Keys)
            {
                var existing = registry.Get(NameSanitizer.Sanitize(name));
                if (existing != null && !existing.IsGenerated)
                    count++;
            }
            return count;
        }

        /// <summary>Imports every importable item of data. Problems and per-property warnings go to log.</summary>
        public ScriptImportSummary Import(ScriptData data, ScriptImportMode mode, ScriptLog log)
        {
            var summary = new ScriptImportSummary();
            var issues = new ImportIssues();
            var context = new ImportContext(data, issues)
            {
                FindTexture = name => Find(m_textures, name),
                FindRegion = name => Find(m_regions, name),
                FindThing = name => Find(m_things, name),
                FindBmap = name => Find(m_assets?.Bmaps, name),
                FindFlic = name => Find(m_assets?.Flics, name),
                FindModel = name => Find(m_assets?.Models, name),
                FindSound = name => Find(m_assets?.Sounds, name),
                FindFont = name => Find(m_assets?.Fonts, name),
                ResolveTarget = new ActorTargetResolver(m_ways, m_actors, m_things, m_walls).Resolve,
            };

            var pending = new List<Action>();
            var watch = Stopwatch.StartNew();
            long createMs = 0;
            long fillMs = 0;
            BeginBatch();
            try
            {
                Prepare(data, ScriptData.TypeBmap, m_assets?.Bmaps, AcknexAssetPropertyMaps.Bmap, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeOvly, m_assets?.Ovlys, AcknexAssetPropertyMaps.Ovly, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeFont, m_assets?.Fonts, AcknexAssetPropertyMaps.Font, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeFlic, m_assets?.Flics, AcknexAssetPropertyMaps.Flic, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeModel, m_assets?.Models, AcknexAssetPropertyMaps.Model, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeSound, m_assets?.Sounds, AcknexAssetPropertyMaps.Sound, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeMusic, m_assets?.Musics, AcknexAssetPropertyMaps.Music, mode, context, summary, log, pending);
                var palettes = new List<PaletteAsset>();
                Prepare(data, ScriptData.TypePalette, m_assets?.Palettes, AcknexAssetPropertyMaps.Palette, mode, context, summary, log, pending, palettes);
                Prepare(data, ScriptData.TypeTexture, m_textures, AcknexPropertyMaps.Texture, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeWall, m_walls, AcknexPropertyMaps.Wall, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeRegion, m_regions, AcknexPropertyMaps.Region, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeThing, m_things, AcknexPropertyMaps.Thing, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeActor, m_actors, AcknexPropertyMaps.Actor, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeWay, m_ways, AcknexPropertyMaps.Way, mode, context, summary, log, pending);

                createMs = watch.ElapsedMilliseconds;

                foreach (var action in pending)
                    action();

                // The palette imported last becomes the active one.
                if (palettes.Count > 0)
                {
                    palettes[palettes.Count - 1].Active = true;
                    m_assets.Palettes.MarkDirty(palettes[palettes.Count - 1]);
                }
                fillMs = watch.ElapsedMilliseconds - createMs;
            }
            finally
            {
                EndBatch();
            }
            long endMs = watch.ElapsedMilliseconds - createMs - fillMs;
            long storageMs = (m_textures?.LastBatchMilliseconds ?? 0) + (m_assets?.Bmaps.LastBatchMilliseconds ?? 0);
            summary.Timing = $"{data.TotalCount()} items: create {createMs} ms, fill {fillMs} ms, "
                + $"unity import and save {storageMs} ms, events {Math.Max(0, endMs - storageMs)} ms";

            summary.WarningCount = issues.DistinctCount;
            issues.Flush(log);

            CollectInUse(data, summary, log);
            return summary;
        }

        void BeginBatch()
        {
            m_textures?.BeginBatch();
            m_walls?.BeginBatch();
            m_regions?.BeginBatch();
            m_things?.BeginBatch();
            m_actors?.BeginBatch();
            m_ways?.BeginBatch();
            m_assets?.BeginBatch();
        }

        void EndBatch()
        {
            m_textures?.EndBatch();
            m_walls?.EndBatch();
            m_regions?.EndBatch();
            m_things?.EndBatch();
            m_actors?.EndBatch();
            m_ways?.EndBatch();
            m_assets?.EndBatch();
        }

        static T Find<T>(NamedAssetRegistry<T> registry, string name) where T : AcknexAsset
        {
            if (registry == null || string.IsNullOrEmpty(name))
                return null;
            string sanitized = NameSanitizer.Sanitize(name);
            return sanitized.Length == 0 ? null : registry.Get(sanitized);
        }

        // Creates the Templates of one type and queues the work of filling them.
        static void Prepare<T>(ScriptData data, string type, NamedAssetRegistry<T> registry, PropertyMap<T> map,
            ScriptImportMode mode, ImportContext context, ScriptImportSummary summary, ScriptLog log, List<Action> pending,
            List<T> imported = null)
            where T : AcknexAsset
        {
            var items = data.Items(type);
            if (items.Count == 0)
                return;

            if (registry == null)
            {
                log.Warning($"no registry for {type}; {items.Count} item(s) not imported.");
                return;
            }

            var counts = summary.Get(type);
            foreach (var kv in items)
            {
                string itemName = kv.Key;
                string name = NameSanitizer.Sanitize(itemName);
                if (name.Length == 0)
                {
                    log.Warning($"{type} '{itemName}': the name is not usable as an identifier; skipped.");
                    counts.Skipped++;
                    continue;
                }

                T template = registry.Get(name);
                bool reset = false;
                if (template == null)
                {
                    if (registry.IsNameTaken(name))
                    {
                        log.Warning($"{type} '{itemName}': the name is already used by another type; skipped.");
                        counts.Skipped++;
                        continue;
                    }
                    template = registry.Create(name);
                    counts.Created++;
                }
                else if (template.IsGenerated)
                {
                    counts.Filled++;
                }
                else if (mode == ScriptImportMode.Keep)
                {
                    counts.Kept++;
                    continue;
                }
                else
                {
                    counts.Overwritten++;
                    reset = true;
                }

                T target = template;
                imported?.Add(target);
                var properties = kv.Value;
                pending.Add(() =>
                {
                    context.Begin(type, itemName);
                    map.Apply(target, properties, context, reset);
                    target.IsGenerated = false;
                    registry.MarkDirty(target);
                });
            }
        }

        void CollectInUse(ScriptData data, ScriptImportSummary summary, ScriptLog log)
        {
            if (m_usage == null)
                return;

            CollectInUse(data, ScriptData.TypeWall, m_walls, m_usage.GetNameCounts(typeof(Segment)), summary);
            CollectInUse(data, ScriptData.TypeRegion, m_regions, m_usage.GetNameCounts(typeof(Region)), summary);
            CollectInUse(data, ScriptData.TypeWay, m_ways, m_usage.GetNameCounts(typeof(Way)), summary);
            CollectInUse(data, ScriptData.TypeThing, m_things,
                m_usage.GetNameCounts(typeof(MapObject), id => id == (int)AcknexObjectType.Thing), summary);
            CollectInUse(data, ScriptData.TypeActor, m_actors,
                m_usage.GetNameCounts(typeof(MapObject), id => id == (int)AcknexObjectType.Actor), summary);

            if (summary.InUseNotInScript.Count == 0)
                return;

            log.Warning($"{summary.InUseNotInScript.Count} Template(s) used by the open map are not defined in the script and were left unchanged:");
            int shown = Math.Min(summary.InUseNotInScript.Count, k_maxListedInUse);
            for (int i = 0; i < shown; i++)
                log.Warning("  " + summary.InUseNotInScript[i]);
            if (shown < summary.InUseNotInScript.Count)
                log.Warning($"  ... and {summary.InUseNotInScript.Count - shown} more.");
        }

        static void CollectInUse<T>(ScriptData data, string type, NamedAssetRegistry<T> registry,
            IReadOnlyDictionary<string, int> usage, ScriptImportSummary summary) where T : AcknexAsset
        {
            if (registry == null || usage == null)
                return;

            var inScript = new HashSet<string>();
            foreach (var name in data.Items(type).Keys)
                inScript.Add(NameSanitizer.Sanitize(name));

            foreach (var kv in usage)
            {
                if (string.IsNullOrEmpty(kv.Key))
                    continue;
                string name = NameSanitizer.Sanitize(kv.Key);
                if (name.Length == 0 || inScript.Contains(name) || registry.Get(name) == null)
                    continue;
                summary.InUseNotInScript.Add($"{type} '{name}' ({kv.Value} in map)");
            }
        }
    }
}
