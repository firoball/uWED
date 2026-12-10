using System;
using System.Collections.Generic;

namespace uWED.Runtime.UI.Manipulator
{
    /// <summary>
    /// Read access to how the open map uses names, for windows that work on data referenced by name
    /// (e.g. a Template window of an extension). Registered with ServiceLocator by the host.
    /// </summary>
    public interface IMapUsageProvider
    {
        /// <summary>Number of map data items carrying each name, for dataType (Segment, Region, MapObject
        /// or Way). A name that no item carries is absent. Empty for any other type.</summary>
        IReadOnlyDictionary<string, int> GetNameCounts(Type dataType);

        /// <summary>Like GetNameCounts(Type), counting only the items whose IndexedData.TypeId satisfies
        /// typeFilter (null counts every item).</summary>
        IReadOnlyDictionary<string, int> GetNameCounts(Type dataType, Func<int, bool> typeFilter);
    }
}
