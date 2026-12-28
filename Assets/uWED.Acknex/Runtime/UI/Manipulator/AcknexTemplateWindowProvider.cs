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
    /// Region, Thing, Actor, Way and Texture Templates and, when their registries are given, the classic
    /// assets.</summary>
    public class AcknexTemplateWindowProvider : ITemplateWindowProvider
    {
        const string ObjectNoun = "object";
        static readonly string[] s_templateTypes = { "Segment", "Region", "Thing", "Actor", "Way", "Texture" };
        static readonly string[] s_assetTypes = { "Bmap", "Ovly", "Font", "Flic", "Model", "Sound", "Music", "Palette" };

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
        readonly AcknexAssetRegistries m_assets;
        readonly string[] m_types;

        /// <summary>Creates windows editing the Templates of the given registries.</summary>
        public AcknexTemplateWindowProvider(
            TemplateRegistry<WallTemplate> wallRegistry, TemplateResolver<WallTemplate> wallResolver,
            TemplateRegistry<RegionTemplate> regionRegistry, TemplateResolver<RegionTemplate> regionResolver,
            TemplateRegistry<ThingTemplate> thingRegistry, TemplateResolver<ThingTemplate> thingResolver,
            TemplateRegistry<ActorTemplate> actorRegistry, TemplateResolver<ActorTemplate> actorResolver,
            TemplateRegistry<WayTemplate> wayRegistry, TemplateResolver<WayTemplate> wayResolver,
            TemplateRegistry<TextureTemplate> textureRegistry, TemplateResolver<TextureTemplate> textureResolver,
            AcknexAssetRegistries assets = null)
        {
            m_assets = assets;
            m_types = assets == null ? s_templateTypes : Concat(s_templateTypes, s_assetTypes);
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
        public IReadOnlyList<string> TemplateTypes => m_types;

        /// <inheritdoc/>
        public ITemplateWindow Create(VisualTreeAsset uxml, IManipulatorSettings settings)
        {
            // Same order as s_templateTypes.
            var panes = new List<ITemplateTypePane>
            {
                new TemplateTypePane<WallTemplate>(s_templateTypes[0], typeof(Segment), m_wallRegistry, m_wallResolver,
                    WallTemplateLayout.Groups, "segment", template => BaseObjectTemplateRow.Build(template)),
                new TemplateTypePane<RegionTemplate>(s_templateTypes[1], typeof(Region), m_regionRegistry, m_regionResolver,
                    RegionTemplateLayout.Groups, "region", RegionTemplateRow.Build),
                new TemplateTypePane<ThingTemplate>(s_templateTypes[2], typeof(MapObject), m_thingRegistry, m_thingResolver,
                    ThingTemplateLayout.Groups, ObjectNoun, template => BaseObjectTemplateRow.Build(template), null,
                    typeId => typeId != (int)AcknexObjectType.Actor && typeId != (int)AcknexObjectType.Player),
                new TemplateTypePane<ActorTemplate>(s_templateTypes[3], typeof(MapObject), m_actorRegistry, m_actorResolver,
                    ActorTemplateLayout.Groups, ObjectNoun, template => BaseObjectTemplateRow.Build(template), null,
                    typeId => typeId == (int)AcknexObjectType.Actor),
                new TemplateTypePane<WayTemplate>(s_templateTypes[4], typeof(Way), m_wayRegistry, m_wayResolver,
                    Array.Empty<TemplatePropertyGroup>(), "way", BuildWayRow),
                new TemplateTypePane<TextureTemplate>(s_templateTypes[5], null, m_textureRegistry, m_textureResolver,
                    TextureTemplateLayout.Groups, "map item", BuildNameRow, usageTracked: false),
            };

            if (m_assets != null)
            {
                // Same order as s_assetTypes.
                panes.Add(AssetPane(s_assetTypes[0], m_assets.Bmaps, ClassicAssetLayouts.Bitmap));
                panes.Add(AssetPane(s_assetTypes[1], m_assets.Ovlys, ClassicAssetLayouts.Bitmap));
                panes.Add(AssetPane(s_assetTypes[2], m_assets.Fonts, ClassicAssetLayouts.Font));
                panes.Add(AssetPane(s_assetTypes[3], m_assets.Flics, ClassicAssetLayouts.FileOnly));
                panes.Add(AssetPane(s_assetTypes[4], m_assets.Models, ClassicAssetLayouts.FileOnly));
                panes.Add(AssetPane(s_assetTypes[5], m_assets.Sounds, ClassicAssetLayouts.FileOnly));
                panes.Add(AssetPane(s_assetTypes[6], m_assets.Musics, ClassicAssetLayouts.FileOnly));
                panes.Add(AssetPane(s_assetTypes[7], m_assets.Palettes, ClassicAssetLayouts.Palette));
            }

            return new TemplateWindow(uxml, settings, panes);
        }

        static string[] Concat(string[] first, string[] second)
        {
            var result = new string[first.Length + second.Length];
            first.CopyTo(result, 0);
            second.CopyTo(result, first.Length);
            return result;
        }

        // Assets are not used by name in the map, so no usage is tracked.
        static ITemplateTypePane AssetPane<T>(string caption, TemplateRegistry<T> registry, IReadOnlyList<TemplatePropertyGroup> groups)
            where T : TemplateAsset
            => new TemplateTypePane<T>(caption, null, registry, new TemplateResolver<T>(registry), groups, "map item", BuildNameRow, usageTracked: false);

        static VisualElement BuildWayRow(WayTemplate template) => new Label(template.Name);

        static VisualElement BuildNameRow(TemplateAsset template) => new Label(template.Name);
    }
}
