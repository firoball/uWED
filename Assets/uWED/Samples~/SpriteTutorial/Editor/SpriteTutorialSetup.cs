using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Editor.Bootstrap;
using uWED.Editor.Platform;
using uWED.Runtime.Bitmaps;
using uWED.Runtime.Platform;
using uWED.Runtime.Registry;
using uWED.Runtime.UI.Manipulator;

/// <summary>Menu entries activating the sprite Manipulator sample.</summary>
public static class SpriteTutorialSetup
{
    class Provider : IMapObjectManipulatorProvider
    {
        readonly NamedAssetRegistry<SpriteType> m_registry;

        public Provider(NamedAssetRegistry<SpriteType> registry) => m_registry = registry;

        public MapObjectManipulator Create(VisualTreeAsset uxml, IManipulatorSettings settings)
            => new SpriteObjectManipulator(uxml, settings, m_registry);
    }

    [MenuItem("Window/uWED/Tutorial/Use sprite Manipulator")]
    static void Activate()
    {
        EditorBootstrap.EnsureInitialized();

        var storage = new EditorAssetStorageService("Assets/Map/SpriteTutorial");
        var registry = new NamedAssetRegistry<SpriteType>(storage);
        ServiceLocator.Register<IMapObjectManipulatorProvider>(new Provider(registry));
        Debug.Log("Sprite Manipulator registered. Close and reopen the uWED window.");
    }

    [MenuItem("Window/uWED/Tutorial/Choose image folder")]
    static void ChooseImageFolder()
    {
        EditorBootstrap.EnsureInitialized();

        var folder = EditorUtility.OpenFolderPanel("Folder with the 8-bit images", AssetFileResolver.RootFolder, "");
        if (!string.IsNullOrEmpty(folder))
            AssetFileResolver.RootFolder = folder;
    }
}
