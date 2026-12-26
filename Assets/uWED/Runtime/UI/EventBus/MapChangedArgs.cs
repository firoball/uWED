using uWED.Runtime.Core.Map.Container;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Runtime.UI.EventBus
{
    /// <summary>
    /// Payload of EditorEventBus.MapChanged. It carries no map data: a subscriber asks Usage for the
    /// names it needs.
    /// </summary>
    public readonly struct MapChangedArgs
    {
        /// <summary>Gives the names, and how many items carry each, for every kind of map item.</summary>
        public IMapUsageProvider Usage { get; }

        /// <summary>What changed since the last notification, combined.</summary>
        public MapChangeFlags Flags { get; }

        /// <summary>The scope the map's names are resolved in.</summary>
        public ScopeId Scope { get; }

        /// <summary>Creates the payload.</summary>
        public MapChangedArgs(IMapUsageProvider usage, MapChangeFlags flags, ScopeId scope)
        {
            Usage = usage;
            Flags = flags;
            Scope = scope;
        }
    }
}
