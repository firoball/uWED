using System;
using uWED.Acknex.Runtime.Model;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.UI.Inspector;

namespace uWED.Acknex.Runtime.UI.Inspector
{
    /// <summary>Gives unnamed map items the name of the default Template of their type. The Player has no
    /// Template and therefore no default name.</summary>
    public sealed class AcknexDefaultNameProvider : IDefaultNameProvider
    {
        /// <inheritdoc/>
        public string GetDefaultName(Type itemType, int typeId)
        {
            if (itemType == typeof(Segment)) return TemplateResolver<WallTemplate>.DefaultName;
            if (itemType == typeof(Region)) return TemplateResolver<RegionTemplate>.DefaultName;
            if (itemType == typeof(Way)) return TemplateResolver<WayTemplate>.DefaultName;
            if (itemType == typeof(MapObject))
            {
                switch ((AcknexObjectType)typeId)
                {
                    case AcknexObjectType.Thing: return TemplateResolver<ThingTemplate>.DefaultName;
                    case AcknexObjectType.Actor: return TemplateResolver<ActorTemplate>.DefaultName;
                }
            }
            return null;
        }
    }
}
