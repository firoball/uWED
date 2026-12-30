using System;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Runtime.Platform;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Acknex.Editor.AssetInspector
{
    /// <summary>
    /// AcknexInspector for one Template type: builds the name matcher of the map highlight from the type's
    /// resolver and shows how often the open map uses the Template. A concrete Inspector only names its
    /// layout groups and the kind of map data using the Template.
    /// </summary>
    /// <typeparam name="T">The inspected Template type.</typeparam>
    public abstract class TemplateInspector<T> : AcknexInspector<T> where T : TemplateAsset
    {
        /// <summary>Matches map data names resolving to the inspected Template, by the same rule the resolver
        /// uses (empty name = default Template, other names sanitized).</summary>
        protected override Func<string, int, bool> CreateNameMatcher()
        {
            if (!ServiceLocator.TryGet<TemplateResolver<T>>(out var resolver))
                return null;

            var template = (T)target;
            return (name, typeId) => MatchesTypeId(typeId) && resolver.Matches(name, template);
        }

        /// <summary>The number of map items using the Template, or null while no map data is available.</summary>
        protected override string UsageText
        {
            get
            {
                if (!ServiceLocator.TryGet<IMapUsageProvider>(out var usage)
                    || !ServiceLocator.TryGet<TemplateResolver<T>>(out var resolver))
                    return null;

                var countByName = usage.GetNameCounts(HighlightedDataType, MatchesTypeId);
                int count = resolver.CountUsers(countByName, (T)target);
                if (count == 0)
                    return "Not used in the open map";

                string noun = typeof(T).Name.Replace("Template", string.Empty).ToLowerInvariant();
                return $"Used by {count} {noun}{(count == 1 ? string.Empty : "s")} in the open map";
            }
        }

        /// <summary>Whether map data of the given TypeId can use the inspected Template. All types by
        /// default; Templates sharing a data type with others (Thing and Actor) narrow it.</summary>
        protected virtual bool MatchesTypeId(int typeId) => true;
    }
}
