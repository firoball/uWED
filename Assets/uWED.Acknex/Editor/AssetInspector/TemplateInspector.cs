using System;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Runtime.Platform;

namespace uWED.Acknex.Editor.AssetInspector
{
    /// <summary>
    /// AcknexInspector for one Template type: builds the name matcher of the map highlight from the type's
    /// resolver. A concrete Inspector only names its layout groups and the kind of map data using the
    /// Template.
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

        /// <summary>Whether map data of the given TypeId can use the inspected Template. All types by
        /// default; Templates sharing a data type with others (Thing and Actor) narrow it.</summary>
        protected virtual bool MatchesTypeId(int typeId) => true;
    }
}
