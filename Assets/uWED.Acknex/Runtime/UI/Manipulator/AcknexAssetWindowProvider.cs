using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Acknex.Runtime.UI.TemplateEditor;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.UI.Editing;
using uWED.Runtime.UI.Manipulator;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Runtime.UI.Manipulator
{
    /// <summary>uWED.Acknex's IAssetWindowProvider: creates the Template window covering the Segment,
    /// Region, Thing, Actor, Way and Texture Templates and, when their registries are given, the media
    /// assets.</summary>
    public class AcknexAssetWindowProvider : IAssetWindowProvider
    {
        const string ObjectNoun = "object";
        static readonly string[] s_templateTypes = { "Segment", "Region", "Thing", "Actor", "Way", "Texture" };
        static readonly string[] s_assetTypes = { "Bmap", "Ovly", "Font", "Flic", "Model", "Sound", "Music", "Palette" };

        readonly NamedAssetRegistry<WallTemplate> m_wallRegistry;
        readonly TemplateResolver<WallTemplate> m_wallResolver;
        readonly NamedAssetRegistry<RegionTemplate> m_regionRegistry;
        readonly TemplateResolver<RegionTemplate> m_regionResolver;
        readonly NamedAssetRegistry<ThingTemplate> m_thingRegistry;
        readonly TemplateResolver<ThingTemplate> m_thingResolver;
        readonly NamedAssetRegistry<ActorTemplate> m_actorRegistry;
        readonly TemplateResolver<ActorTemplate> m_actorResolver;
        readonly NamedAssetRegistry<WayTemplate> m_wayRegistry;
        readonly TemplateResolver<WayTemplate> m_wayResolver;
        readonly NamedAssetRegistry<TextureTemplate> m_textureRegistry;
        readonly TemplateResolver<TextureTemplate> m_textureResolver;
        readonly MediaRegistries m_assets;
        readonly string[] m_types;

        /// <summary>Creates windows editing the Templates of the given registries.</summary>
        public AcknexAssetWindowProvider(
            NamedAssetRegistry<WallTemplate> wallRegistry, TemplateResolver<WallTemplate> wallResolver,
            NamedAssetRegistry<RegionTemplate> regionRegistry, TemplateResolver<RegionTemplate> regionResolver,
            NamedAssetRegistry<ThingTemplate> thingRegistry, TemplateResolver<ThingTemplate> thingResolver,
            NamedAssetRegistry<ActorTemplate> actorRegistry, TemplateResolver<ActorTemplate> actorResolver,
            NamedAssetRegistry<WayTemplate> wayRegistry, TemplateResolver<WayTemplate> wayResolver,
            NamedAssetRegistry<TextureTemplate> textureRegistry, TemplateResolver<TextureTemplate> textureResolver,
            MediaRegistries assets = null)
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
        public string MenuTitle => "Templates";

        /// <inheritdoc/>
        public IReadOnlyList<string> AssetTypes => m_types;

        /// <inheritdoc/>
        public IAssetWindow Create(VisualTreeAsset uxml, IManipulatorSettings settings)
        {
            // Same order as s_templateTypes.
            var panes = new List<IAssetPane>
            {
                new AcknexPane<WallTemplate>(s_templateTypes[0], typeof(Segment), m_wallRegistry, m_wallResolver,
                    WallTemplateLayout.Groups, "segment", BaseObjectTemplateRow.BuildCompact),
                new AcknexPane<RegionTemplate>(s_templateTypes[1], typeof(Region), m_regionRegistry, m_regionResolver,
                    RegionTemplateLayout.Groups, "region", RegionTemplateRow.BuildCompact),
                new AcknexPane<ThingTemplate>(s_templateTypes[2], typeof(MapObject), m_thingRegistry, m_thingResolver,
                    ThingTemplateLayout.Groups, ObjectNoun, BaseObjectTemplateRow.BuildCompact, null,
                    typeId => typeId != (int)AcknexObjectType.Actor && typeId != (int)AcknexObjectType.Player),
                new AcknexPane<ActorTemplate>(s_templateTypes[3], typeof(MapObject), m_actorRegistry, m_actorResolver,
                    ActorTemplateLayout.Groups, ObjectNoun, BaseObjectTemplateRow.BuildCompact, null,
                    typeId => typeId == (int)AcknexObjectType.Actor),
                new AcknexPane<WayTemplate>(s_templateTypes[4], typeof(Way), m_wayRegistry, m_wayResolver,
                    Array.Empty<AcknexPropertyGroup>(), "way", BuildWayRow),
                new AcknexPane<TextureTemplate>(s_templateTypes[5], null, m_textureRegistry, m_textureResolver,
                    TextureTemplateLayout.Groups, "map item", TextureTemplateRow.BuildCompact, usageTracked: false),
            };

            if (m_assets != null)
            {
                // Same order as s_assetTypes.
                panes.Add(MediaPane(s_assetTypes[0], m_assets.Bmaps, MediaLayouts.Bitmap));
                panes.Add(MediaPane(s_assetTypes[1], m_assets.Ovlys, MediaLayouts.Bitmap));
                panes.Add(MediaPane(s_assetTypes[2], m_assets.Fonts, MediaLayouts.Font));
                panes.Add(MediaPane(s_assetTypes[3], m_assets.Flics, MediaLayouts.FileOnly));
                panes.Add(MediaPane(s_assetTypes[4], m_assets.Models, MediaLayouts.FileOnly));
                panes.Add(MediaPane(s_assetTypes[5], m_assets.Sounds, MediaLayouts.FileOnly));
                panes.Add(MediaPane(s_assetTypes[6], m_assets.Musics, MediaLayouts.FileOnly));
                panes.Add(MediaPane(s_assetTypes[7], m_assets.Palettes, MediaLayouts.Palette));
            }

            var window = new AssetWindow(uxml, settings, panes, "Template Manager", "Template");
            AcknexManipulatorStyles.ApplyTo(window);
            return window;
        }

        static string[] Concat(string[] first, string[] second)
        {
            var result = new string[first.Length + second.Length];
            first.CopyTo(result, 0);
            second.CopyTo(result, first.Length);
            return result;
        }

        // Assets are not used by name in the map, so no usage is tracked.
        static IAssetPane MediaPane<T>(string caption, NamedAssetRegistry<T> registry, IReadOnlyList<AcknexPropertyGroup> groups)
            where T : AcknexAsset
            => new AcknexPane<T>(caption, null, registry, null, groups, "map item", BuildNameRow, usageTracked: false);

        static VisualElement BuildWayRow(WayTemplate template) => new Label(template.Name);

        static VisualElement BuildNameRow(AcknexAsset template) => new Label(template.Name);
    }
}
