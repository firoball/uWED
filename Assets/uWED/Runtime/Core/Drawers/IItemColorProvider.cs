using System;
using UnityEngine;

namespace uWED.Runtime.Core.Drawers
{
    /// <summary>
    /// Lets the format layer color map items by their TypeId, which the core treats as an opaque number.
    /// Registered in the ServiceLocator. Hover, selection, drag and highlight colors take priority over it.
    /// </summary>
    public interface IItemColorProvider
    {
        /// <summary>The color for an item of itemType (Segment, Region, Way or MapObject) with the given
        /// TypeId, or null to use the default color.</summary>
        Color? GetColor(Type itemType, int typeId);
    }
}
