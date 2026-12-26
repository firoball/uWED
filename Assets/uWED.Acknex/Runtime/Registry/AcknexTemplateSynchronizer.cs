using uWED.Acknex.Runtime.Model;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.Core.Map.Container;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.UI.EventBus;
using UnityEngine;

namespace uWED.Acknex.Runtime.Registry
{
    /// <summary>
    /// Keeps a Template present for every name used in the open map. On each map change that can
    /// introduce a name (load, add, edit) it reads the names per item kind from the map and creates a
    /// blank Template for each name that has none. Walls, Regions, Ways, Things and Actors are handled;
    /// the Player has no Template. Existing Templates are never touched.
    /// </summary>
    public sealed class AcknexTemplateSynchronizer
    {
        const MapChangeFlags k_namesChanged = MapChangeFlags.Loaded | MapChangeFlags.Added | MapChangeFlags.Edited;

        readonly TemplateResolver<WallTemplate> m_wallResolver;
        readonly TemplateResolver<RegionTemplate> m_regionResolver;
        readonly TemplateResolver<WayTemplate> m_wayResolver;
        readonly TemplateResolver<ThingTemplate> m_thingResolver;
        readonly TemplateResolver<ActorTemplate> m_actorResolver;

        /// <summary>Creates the synchronizer and starts listening to EditorEventBus.MapChanged.</summary>
        public AcknexTemplateSynchronizer(
            TemplateResolver<WallTemplate> wallResolver,
            TemplateResolver<RegionTemplate> regionResolver,
            TemplateResolver<WayTemplate> wayResolver,
            TemplateResolver<ThingTemplate> thingResolver,
            TemplateResolver<ActorTemplate> actorResolver)
        {
            m_wallResolver = wallResolver;
            m_regionResolver = regionResolver;
            m_wayResolver = wayResolver;
            m_thingResolver = thingResolver;
            m_actorResolver = actorResolver;

            EditorEventBus.Instance.MapChanged.Subscribe(OnMapChanged);
        }

        void OnMapChanged(MapChangedArgs args)
        {
            if ((args.Flags & k_namesChanged) == 0 || args.Usage == null)
                return;

            var usage = args.Usage;
            int created = 0;
            created += m_wallResolver.EnsureAll(usage.GetNameCounts(typeof(Segment)).Keys);
            created += m_regionResolver.EnsureAll(usage.GetNameCounts(typeof(Region)).Keys);
            created += m_wayResolver.EnsureAll(usage.GetNameCounts(typeof(Way)).Keys);
            created += m_thingResolver.EnsureAll(
                usage.GetNameCounts(typeof(MapObject), id => id == (int)AcknexObjectType.Thing).Keys);
            created += m_actorResolver.EnsureAll(
                usage.GetNameCounts(typeof(MapObject), id => id == (int)AcknexObjectType.Actor).Keys);

            if (created > 0)
                Debug.Log($"Created {created} blank Template(s) for names in the open map (scope {args.Scope}).");
        }
    }
}
