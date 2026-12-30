using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using uWED.Acknex.Runtime.Model.Assets;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Runtime.Platform;
using AssetFont = uWED.Acknex.Runtime.Model.Assets.Font;
using AssetModel = uWED.Acknex.Runtime.Model.Assets.Model;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Editor.AssetMenu
{
    /// <summary>Operations on the assets of one asset type, resolved through the type's
    /// registry in the ServiceLocator. All do nothing (or return null) while no registry is registered.</summary>
    internal interface IAcknexAssetTypeHandler
    {
        /// <summary>The asset type handled.</summary>
        Type AssetType { get; }

        /// <summary>Re-reads the type's registry from storage.</summary>
        void Reload();

        /// <summary>Enforces the Name rules for an imported or moved Template asset: a registered Template
        /// gets back the Name it is registered under and its file is named after it; an unregistered one
        /// gets a unique Name if another Template of the type already uses its Name.</summary>
        void EnforceName(AcknexAsset template);

        /// <summary>Creates a new Template whose Name is baseName made unique, or null without a registry.</summary>
        AcknexAsset Create(string baseName);

        /// <summary>Creates a copy of source under a generated unique Name, or null without a registry.</summary>
        AcknexAsset Copy(AcknexAsset source);
    }

    /// <summary>The asset types that have a registry, with their handlers.</summary>
    internal static class AcknexAssetTypes
    {
        static readonly IAcknexAssetTypeHandler[] s_all =
        {
            new AcknexAssetTypeHandler<WallTemplate>(),
            new AcknexAssetTypeHandler<RegionTemplate>(),
            new AcknexAssetTypeHandler<ThingTemplate>(),
            new AcknexAssetTypeHandler<ActorTemplate>(),
            new AcknexAssetTypeHandler<WayTemplate>(),
            new AcknexAssetTypeHandler<TextureTemplate>(),
            new AcknexAssetTypeHandler<Bmap>(),
            new AcknexAssetTypeHandler<Ovly>(),
            new AcknexAssetTypeHandler<AssetFont>(),
            new AcknexAssetTypeHandler<Flic>(),
            new AcknexAssetTypeHandler<AssetModel>(),
            new AcknexAssetTypeHandler<Sound>(),
            new AcknexAssetTypeHandler<Music>(),
            new AcknexAssetTypeHandler<Palette>(),
        };

        /// <summary>Every handler.</summary>
        public static IReadOnlyList<IAcknexAssetTypeHandler> All => s_all;

        /// <summary>The handler of exactly the given Template type, or null if the type has none.</summary>
        public static IAcknexAssetTypeHandler Find(Type assetType)
        {
            foreach (var handler in s_all)
            {
                if (handler.AssetType == assetType)
                    return handler;
            }
            return null;
        }
    }

    internal sealed class AcknexAssetTypeHandler<T> : IAcknexAssetTypeHandler where T : AcknexAsset
    {
        public Type AssetType => typeof(T);

        public void Reload()
        {
            if (ServiceLocator.TryGet<NamedAssetRegistry<T>>(out var registry))
                registry.Reload();
        }

        public void EnforceName(AcknexAsset template)
        {
            if (template is not T typed || !ServiceLocator.TryGet<NamedAssetRegistry<T>>(out var registry))
                return;

            if (registry.TryGetRegisteredName(typed, out var registeredName))
            {
                if (typed.Name != registeredName)
                {
                    Debug.LogWarning($"Template '{typed.name}': the Name links map objects to it and can't be changed on the asset; restored '{registeredName}'.", typed);
                    typed.Name = registeredName;
                    EditorUtility.SetDirty(typed);
                    AssetDatabase.SaveAssetIfDirty(typed);
                }

                RenameFileToName(typed);
            }
            else if (registry.ByName.TryGetValue(typed.Name, out var other) && other != null)
            {
                registry.Rename(typed, registry.UniqueName($"{typed.Name}__copy"));
            }
        }

        static void RenameFileToName(T template)
        {
            string path = AssetDatabase.GetAssetPath(template);
            if (Path.GetFileNameWithoutExtension(path) == template.Name)
                return;

            string error = AssetDatabase.RenameAsset(path, template.Name);
            if (!string.IsNullOrEmpty(error))
                Debug.LogWarning($"Template file '{path}' could not be renamed to '{template.Name}': {error}", template);
        }

        public AcknexAsset Create(string baseName)
            => ServiceLocator.TryGet<NamedAssetRegistry<T>>(out var registry) ? registry.Create(registry.UniqueName(baseName)) : null;

        public AcknexAsset Copy(AcknexAsset source)
            => source is T typed && ServiceLocator.TryGet<NamedAssetRegistry<T>>(out var registry) ? registry.Clone(typed, null) : null;
    }
}
