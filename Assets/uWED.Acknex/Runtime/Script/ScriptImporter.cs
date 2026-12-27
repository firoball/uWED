using System;
using System.Collections.Generic;
using System.Text;
using uWED.Acknex.Runtime.Model;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.UI.Manipulator;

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
    /// All Templates are created first and filled afterwards, so references between them resolve in any
    /// order. Registries not available are skipped with a warning.
    /// </summary>
    public sealed class ScriptImporter
    {
        const int k_maxListedInUse = 50;

        readonly TemplateRegistry<TextureTemplate> m_textures;
        readonly TemplateRegistry<WallTemplate> m_walls;
        readonly TemplateRegistry<RegionTemplate> m_regions;
        readonly TemplateRegistry<ThingTemplate> m_things;
        readonly TemplateRegistry<ActorTemplate> m_actors;
        readonly TemplateRegistry<WayTemplate> m_ways;
        readonly IMapUsageProvider m_usage;

        /// <summary>Creates an importer for the given registries (each may be null) and, optionally, the
        /// usage information of the open map.</summary>
        public ScriptImporter(
            TemplateRegistry<TextureTemplate> textures,
            TemplateRegistry<WallTemplate> walls,
            TemplateRegistry<RegionTemplate> regions,
            TemplateRegistry<ThingTemplate> things,
            TemplateRegistry<ActorTemplate> actors,
            TemplateRegistry<WayTemplate> ways,
            IMapUsageProvider usage)
        {
            m_textures = textures;
            m_walls = walls;
            m_regions = regions;
            m_things = things;
            m_actors = actors;
            m_ways = ways;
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
                + CountExisting(data, ScriptData.TypeWay, m_ways);
        }

        static int CountExisting<T>(ScriptData data, string type, TemplateRegistry<T> registry) where T : TemplateAsset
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
                ResolveTarget = new ActorTargetResolver(m_ways, m_actors, m_things, m_walls).Resolve,
            };

            var pending = new List<Action>();
            BeginBatch();
            try
            {
                Prepare(data, ScriptData.TypeTexture, m_textures, AcknexPropertyMaps.Texture, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeWall, m_walls, AcknexPropertyMaps.Wall, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeRegion, m_regions, AcknexPropertyMaps.Region, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeThing, m_things, AcknexPropertyMaps.Thing, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeActor, m_actors, AcknexPropertyMaps.Actor, mode, context, summary, log, pending);
                Prepare(data, ScriptData.TypeWay, m_ways, AcknexPropertyMaps.Way, mode, context, summary, log, pending);

                foreach (var action in pending)
                    action();
            }
            finally
            {
                EndBatch();
            }

            summary.WarningCount = issues.DistinctCount;
            issues.Flush(log);

            ReportAssetTypes(data, log);
            CollectInUse(data, summary, log);
            return summary;
        }

        void BeginBatch()
        {
            if (m_textures != null) m_textures.BeginBatch();
            else if (m_walls != null) m_walls.BeginBatch();
        }

        void EndBatch()
        {
            if (m_textures != null) m_textures.EndBatch();
            else if (m_walls != null) m_walls.EndBatch();
        }

        static T Find<T>(TemplateRegistry<T> registry, string name) where T : TemplateAsset
        {
            if (registry == null || string.IsNullOrEmpty(name))
                return null;
            string sanitized = NameSanitizer.Sanitize(name);
            return sanitized.Length == 0 ? null : registry.Get(sanitized);
        }

        // Creates the Templates of one type and queues the work of filling them.
        static void Prepare<T>(ScriptData data, string type, TemplateRegistry<T> registry, PropertyMap<T> map,
            ScriptImportMode mode, ImportContext context, ScriptImportSummary summary, ScriptLog log, List<Action> pending)
            where T : TemplateAsset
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
                        log.Warning($"{type} '{itemName}': the name is used by a Template of another type; skipped.");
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

        // The asset types have no Template registries yet; say so once per type instead of per item.
        static void ReportAssetTypes(ScriptData data, ScriptLog log)
        {
            string[] assetTypes = { "Bmap", "Ovly", "Font", "Flic", "Model", "Sound", "Music", "Palette" };
            foreach (var type in assetTypes)
            {
                int count = data.Count(type);
                if (count > 0)
                    log.Warning($"{count} {type} asset(s) in the script are kept in the script data but not imported (no registry for this type yet).");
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

        static void CollectInUse<T>(ScriptData data, string type, TemplateRegistry<T> registry,
            IReadOnlyDictionary<string, int> usage, ScriptImportSummary summary) where T : TemplateAsset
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
