using System;
using UnityEditor;
using UnityEngine;
using uWED.Acknex.Runtime.Model.Assets;
using uWED.Acknex.Runtime.Model.Templates;
using AssetFont = uWED.Acknex.Runtime.Model.Assets.Font;
using AssetModel = uWED.Acknex.Runtime.Model.Assets.Model;

namespace uWED.Acknex.Editor.AssetMenu
{
    /// <summary>
    /// "Assets/Create/uWED/Acknex" menu: creates Templates and classic assets through their registry (so
    /// the file lands in the type's folder and open pickers update) and copies the selected Template or
    /// asset; the copy entry is enabled only while one is selected. The gap between the create and copy priorities makes
    /// Unity draw a separator.
    /// </summary>
    public static class TemplateAssetMenu
    {
        const string MenuRoot = "Assets/Create/uWED/Acknex/";
        const int CreatePriority = 1000;
        const int CopyPriority = 1020;

        [MenuItem(MenuRoot + "Wall Template", false, CreatePriority)]
        static void CreateWall() => Create(typeof(WallTemplate), "newwall");

        [MenuItem(MenuRoot + "Region Template", false, CreatePriority + 1)]
        static void CreateRegion() => Create(typeof(RegionTemplate), "newregion");

        [MenuItem(MenuRoot + "Thing Template", false, CreatePriority + 2)]
        static void CreateThing() => Create(typeof(ThingTemplate), "newthing");

        [MenuItem(MenuRoot + "Actor Template", false, CreatePriority + 3)]
        static void CreateActor() => Create(typeof(ActorTemplate), "newactor");

        [MenuItem(MenuRoot + "Way Template", false, CreatePriority + 4)]
        static void CreateWay() => Create(typeof(WayTemplate), "newway");

        [MenuItem(MenuRoot + "Texture Template", false, CreatePriority + 5)]
        static void CreateTexture() => Create(typeof(TextureTemplate), "newtexture");

        [MenuItem(MenuRoot + "Assets/Bmap", false, CreatePriority + 10)]
        static void CreateBmap() => Create(typeof(Bmap), "newbmap");

        [MenuItem(MenuRoot + "Assets/Ovly", false, CreatePriority + 11)]
        static void CreateOvly() => Create(typeof(Ovly), "newovly");

        [MenuItem(MenuRoot + "Assets/Font", false, CreatePriority + 12)]
        static void CreateFont() => Create(typeof(AssetFont), "newfont");

        [MenuItem(MenuRoot + "Assets/Flic", false, CreatePriority + 13)]
        static void CreateFlic() => Create(typeof(Flic), "newflic");

        [MenuItem(MenuRoot + "Assets/Model", false, CreatePriority + 14)]
        static void CreateModel() => Create(typeof(AssetModel), "newmodel");

        [MenuItem(MenuRoot + "Assets/Sound", false, CreatePriority + 15)]
        static void CreateSound() => Create(typeof(Sound), "newsound");

        [MenuItem(MenuRoot + "Assets/Music", false, CreatePriority + 16)]
        static void CreateMusic() => Create(typeof(Music), "newmusic");

        [MenuItem(MenuRoot + "Assets/Palette", false, CreatePriority + 17)]
        static void CreatePalette() => Create(typeof(Palette), "newpalette");

        [MenuItem(MenuRoot + "Copy of Selected Template", true, CopyPriority)]
        static bool ValidateCopy() => Selection.activeObject is TemplateAsset selected && TemplateTypes.Find(selected.GetType()) != null;

        [MenuItem(MenuRoot + "Copy of Selected Template", false, CopyPriority)]
        static void CopySelected()
        {
            var source = (TemplateAsset)Selection.activeObject;
            Show(TemplateTypes.Find(source.GetType()).Copy(source));
        }

        static void Create(Type assetType, string baseName) => Show(TemplateTypes.Find(assetType).Create(baseName));

        static void Show(TemplateAsset template)
        {
            if (template == null)
            {
                Debug.LogWarning("Template not created: the uWED.Acknex Template registries are not available.");
                return;
            }

            Selection.activeObject = template;
            EditorGUIUtility.PingObject(template);
        }
    }
}
