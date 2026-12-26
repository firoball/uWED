using System;
using uWED.Runtime.Platform;

namespace uWED.Runtime.UI.Inspector
{
    /// <summary>
    /// Tells the editor which name a map item stands for when it has no name of its own, so displays can
    /// show it. Format specific; registered in the ServiceLocator by the format layer.
    /// </summary>
    public interface IDefaultNameProvider
    {
        /// <summary>The default name for an unnamed item of itemType (Segment, Region, Way or MapObject);
        /// typeId is the MapObject's TypeId and ignored for other types. Null if there is none.</summary>
        string GetDefaultName(Type itemType, int typeId);
    }

    /// <summary>Chooses the text that displays show for an item's name.</summary>
    public static class NameDisplay
    {
        const string k_unnamed = "(default)";

        /// <summary>The item's name, or its default name if it has none, or "(default)" if no provider
        /// knows one.</summary>
        public static string Of(string name, Type itemType, int typeId = -1)
        {
            if (!string.IsNullOrEmpty(name))
                return name;

            if (ServiceLocator.TryGet<IDefaultNameProvider>(out var provider))
            {
                string defaultName = provider.GetDefaultName(itemType, typeId);
                if (!string.IsNullOrEmpty(defaultName))
                    return defaultName;
            }
            return k_unnamed;
        }
    }
}
