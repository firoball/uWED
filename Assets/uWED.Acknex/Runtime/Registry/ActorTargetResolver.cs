using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.UI.Manipulator;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Runtime.Registry
{
    /// <summary>
    /// Finds the Template an Actor Target name stands for. The name can belong to a Way, Actor, Thing
    /// or Wall; where several have it, the first in that order wins.
    /// </summary>
    public sealed class ActorTargetResolver
    {
        readonly NamedAssetRegistry<WayTemplate> m_ways;
        readonly NamedAssetRegistry<ActorTemplate> m_actors;
        readonly NamedAssetRegistry<ThingTemplate> m_things;
        readonly NamedAssetRegistry<WallTemplate> m_walls;

        /// <summary>Creates a resolver over the registries; each may be null.</summary>
        public ActorTargetResolver(
            NamedAssetRegistry<WayTemplate> ways,
            NamedAssetRegistry<ActorTemplate> actors,
            NamedAssetRegistry<ThingTemplate> things,
            NamedAssetRegistry<WallTemplate> walls)
        {
            m_ways = ways;
            m_actors = actors;
            m_things = things;
            m_walls = walls;
        }

        /// <summary>Returns the Target for name, or null if no registry has it. matches is the number of
        /// registries that have the name.</summary>
        public ActorTargetRef Resolve(string name, out int matches)
        {
            matches = 0;
            string sanitized = string.IsNullOrEmpty(name) ? string.Empty : NameSanitizer.Sanitize(name);
            if (sanitized.Length == 0)
                return null;

            ActorTargetRef result = null;
            Consider(m_ways, ActorTargetKind.Way, sanitized, ref result, ref matches);
            Consider(m_actors, ActorTargetKind.Actor, sanitized, ref result, ref matches);
            Consider(m_things, ActorTargetKind.Thing, sanitized, ref result, ref matches);
            Consider(m_walls, ActorTargetKind.Wall, sanitized, ref result, ref matches);
            return result;
        }

        static void Consider<T>(NamedAssetRegistry<T> registry, ActorTargetKind kind, string name,
            ref ActorTargetRef result, ref int matches) where T : TemplateAsset
        {
            var template = registry?.Get(name);
            if (template == null)
                return;

            matches++;
            if (result == null)
                result = new ActorTargetRef { Kind = kind, Template = template };
        }
    }
}
