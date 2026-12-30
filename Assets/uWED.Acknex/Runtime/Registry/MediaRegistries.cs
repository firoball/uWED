using System;
using System.Collections.Generic;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Model.Assets;
using AssetFont = uWED.Acknex.Runtime.Model.Assets.Font;
using AssetModel = uWED.Acknex.Runtime.Model.Assets.Model;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Runtime.Registry
{
    /// <summary>
    /// The registries of the media asset types (file assets and Palettes), created over one storage. An asset is identified by its
    /// Name alone; several assets may use the same source file. All asset types share one name space, so
    /// a Name used by an asset of one type is reserved in the registries of the others.
    /// </summary>
    public sealed class MediaRegistries
    {
        readonly Func<string, bool>[] m_hasName;
        readonly INamedAssetRegistry[] m_all;

        /// <summary>Creates a registry for each asset type over storage.</summary>
        public MediaRegistries(IAssetStorageService storage)
        {
            Bmaps = new NamedAssetRegistry<Bmap>(storage);
            Ovlys = new NamedAssetRegistry<Ovly>(storage);
            Fonts = new NamedAssetRegistry<AssetFont>(storage);
            Flics = new NamedAssetRegistry<Flic>(storage);
            Models = new NamedAssetRegistry<AssetModel>(storage);
            Sounds = new NamedAssetRegistry<Sound>(storage);
            Musics = new NamedAssetRegistry<Music>(storage);
            Palettes = new NamedAssetRegistry<Palette>(storage);

            m_all = new INamedAssetRegistry[] { Bmaps, Ovlys, Fonts, Flics, Models, Sounds, Musics, Palettes };
            m_hasName = new Func<string, bool>[]
            {
                name => Bmaps.Get(name) != null,
                name => Ovlys.Get(name) != null,
                name => Fonts.Get(name) != null,
                name => Flics.Get(name) != null,
                name => Models.Get(name) != null,
                name => Sounds.Get(name) != null,
                name => Musics.Get(name) != null,
                name => Palettes.Get(name) != null,
            };

            Bmaps.NameReserved = name => UsedByOther(0, name);
            Ovlys.NameReserved = name => UsedByOther(1, name);
            Fonts.NameReserved = name => UsedByOther(2, name);
            Flics.NameReserved = name => UsedByOther(3, name);
            Models.NameReserved = name => UsedByOther(4, name);
            Sounds.NameReserved = name => UsedByOther(5, name);
            Musics.NameReserved = name => UsedByOther(6, name);
            Palettes.NameReserved = name => UsedByOther(7, name);

            Palettes.AssetChanged += OnPaletteChanged;
        }

        // Only one Palette is active: activating one deactivates the others.
        void OnPaletteChanged(NamedAsset changed)
        {
            if (!(changed is Palette active) || !active.Active)
                return;

            foreach (var other in new List<Palette>(Palettes.Choices))
            {
                if (other == null || other == active || !other.Active)
                    continue;

                other.Active = false;
                Palettes.MarkDirty(other);
            }
        }

        /// <summary>Bitmap images.</summary>
        public NamedAssetRegistry<Bmap> Bmaps { get; }
        /// <summary>Overlay images.</summary>
        public NamedAssetRegistry<Ovly> Ovlys { get; }
        /// <summary>Bitmap fonts.</summary>
        public NamedAssetRegistry<AssetFont> Fonts { get; }
        /// <summary>Flic animations.</summary>
        public NamedAssetRegistry<Flic> Flics { get; }
        /// <summary>3D models.</summary>
        public NamedAssetRegistry<AssetModel> Models { get; }
        /// <summary>Sound effects.</summary>
        public NamedAssetRegistry<Sound> Sounds { get; }
        /// <summary>Music tracks.</summary>
        public NamedAssetRegistry<Music> Musics { get; }
        /// <summary>Palettes.</summary>
        public NamedAssetRegistry<Palette> Palettes { get; }

        /// <summary>Re-reads every asset registry from storage.</summary>
        public void Reload()
        {
            foreach (var registry in m_all)
                registry.Reload();
        }

        /// <summary>Starts a batch on every registry (see NamedAssetRegistry.BeginBatch).</summary>
        public void BeginBatch()
        {
            foreach (var registry in m_all)
                registry.BeginBatch();
        }

        /// <summary>Ends a batch started by BeginBatch.</summary>
        public void EndBatch()
        {
            foreach (var registry in m_all)
                registry.EndBatch();
        }

        bool UsedByOther(int self, string name)
        {
            for (int i = 0; i < m_hasName.Length; i++)
            {
                if (i != self && m_hasName[i](name))
                    return true;
            }
            return false;
        }
    }
}
