using System;

namespace uWED.Runtime.Core.Map.Container
{
    /// <summary>What kind of change a MapData.Changed notification reports. Several flags can be combined.</summary>
    [Flags]
    public enum MapChangeFlags
    {
        /// <summary>No change.</summary>
        None = 0,

        /// <summary>A map was loaded and replaced the previous data.</summary>
        Loaded = 1,

        /// <summary>An item was added.</summary>
        Added = 2,

        /// <summary>An item was removed.</summary>
        Removed = 4,

        /// <summary>Regions were assigned to or removed from segment sides.</summary>
        Assigned = 8,

        /// <summary>An item was edited in a Manipulator, which can change its name and type.</summary>
        Edited = 16,
    }
}
