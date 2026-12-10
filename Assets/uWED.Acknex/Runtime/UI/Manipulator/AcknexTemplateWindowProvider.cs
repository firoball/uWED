using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Acknex.Runtime.UI.TemplateEditor;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Acknex.Runtime.UI.Manipulator
{
    /// <summary>uWED.Acknex's ITemplateWindowProvider: creates the Template window covering the Segment,
    /// Region, Thing, Actor, Way and Texture Templates.</summary>
    public class AcknexTemplateWindowProvider : ITemplateWindowProvider
    {
        const string ObjectNoun = "object";
        static readonly string[] s_types = { "Segment", "Region", "Thing", "Actor", "Way", "Texture" };

        readonly TemplateRegistry<WallTemplate> m_wallRegistry;
        readonly TemplateResolver<WallTemplate> m_wallResolver;
        readonly TemplateRegistry<RegionTemplate> m_regionRegistry;
        readonly TemplateResolver<RegionTemplate> m_regionResolver;
        readonly TemplateRegistry<ThingTemplate> m_thingRegistry;
        readonly TemplateResolver<ThingTemplate> m_thingResolver;
        readonly TemplateRegistry<ActorTemplate> m_actorRegistry;
        readonly TemplateResolver<ActorTemplate> m_actorResolver;
        readonly TemplateRegistry<WayTemplate> m_wayRegistry;
        readonly TemplateResolver<WayTemplate> m_wayResolver;
        readonly TemplateRegistry<TextureTemplate> m_textureRegistry;
        readonly TemplateResolver<TextureTemplate> m_textureResolver;

        /// <summary>Creates windows editing the Templates of the given registries.</summary>
        public AcknexTemplateWindowProvider(
            TemplateRegistry<WallTemplate> wallRegistry, TemplateResolver<WallTemplate> wallResolver,
            TemplateRegistry<RegionTemplate> regionRegistry, TemplateResolver<RegionTemplate> regionResolver,
            TemplateRegistry<ThingTemplate> thingRegistry, TemplateResolver<ThingTemplate> thingResolver,
            TemplateRegistry<ActorTemplate> actorRegistry, TemplateResolver<ActorTemplate> actorResolver,
            TemplateRegistry<WayTemplate> wayRegistry, TemplateResolver<WayTemplate> wayResolver,
            TemplateRegistry<TextureTemplate> textureRegistry, TemplateResolver<TextureTemplate> textureResolver)
        {
            m_textureRegistry = textureRegistry;
            m_textureResolver = textureResolver;
            m_wallRegistry = wallRegistry;
            m_wallResolver = wallResolver;
            m_regionRegistry = regionRegistry;
            m_regionResolver = regionResolver;
            m_thingRegistry = thingRegistry;
            m_thingResolver = thingResolver;
            m_actorRegistry = actorRegistry;
            m_actorResolver = actorResolver;
            m_wayRegistry = wayRegistry;
            m_wayResolver = wayResolver;
        }

        /// <inheritdoc/>
        public IReadOnlyList<string> TemplateTypes => s_types;

        /// <inheritdoc/>
        public ITemplateWindow Create(VisualTreeAsset uxml, IManipulatorSettings settings)
        {
            var targets = new ActorTargetRenamer(m_actorRegistry);

            // Same order as s_types.
            var panes = new List<ITemplateTypePane>
            {
                new TemplateTypePane<WallTemplate>(s_types[0], typeof(Segment), m_wallRegistry, m_wallResolver,
                    WallTemplateLayout.Groups, "segment", template => BaseObjectTemplateRow.Build(template)),
                new TemplateTypePane<RegionTemplate>(s_types[1], typeof(Region), m_regionRegistry, m_regionResolver,
                    RegionTemplateLayout.Groups, "region", RegionTemplateRow.Build),
                new TemplateTypePane<ThingTemplate>(s_types[2], typeof(MapObject), m_thingRegistry, m_thingResolver,
                    ThingTemplateLayout.Groups, ObjectNoun, template => BaseObjectTemplateRow.Build(template), targets.RenameObject,
                    typeId => typeId != (int)AcknexObjectType.Actor && typeId != (int)AcknexObjectType.Player),
                new TemplateTypePane<ActorTemplate>(s_types[3], typeof(MapObject), m_actorRegistry, m_actorResolver,
                    ActorTemplateLayout.Groups, ObjectNoun, template => BaseObjectTemplateRow.Build(template), targets.RenameObject,
                    typeId => typeId == (int)AcknexObjectType.Actor),
                new TemplateTypePane<WayTemplate>(s_types[4], typeof(Way), m_wayRegistry, m_wayResolver,
                    Array.Empty<TemplatePropertyGroup>(), "way", BuildWayRow, targets.RenameWay),
                new TemplateTypePane<TextureTemplate>(s_types[5], null, m_textureRegistry, m_textureResolver,
                    TextureTemplateLayout.Groups, "map item", BuildNameRow, usageTracked: false),
            };

            return new TemplateWindow(uxml, settings, panes);
        }

        static VisualElement BuildWayRow(WayTemplate template) => new Label(template.Name);

        static VisualElement BuildNameRow(TemplateAsset template) => new Label(template.Name);
    }
}
