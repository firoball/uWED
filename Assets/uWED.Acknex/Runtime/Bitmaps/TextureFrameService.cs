using System.Collections.Generic;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Runtime.Bitmaps;
using uWED.Runtime.UI.Textures;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Runtime.Bitmaps
{
    /// <summary>
    /// Supplies the frames of Textures: the image of each cycle's first side (all sides side by side for
    /// a Sky Texture), taken from the Bmaps the Texture lists. Frames are rebuilt when the Texture, a Bmap or a
    /// Palette changes.
    /// </summary>
    public sealed class TextureFrameService
    {
        readonly NamedAssetRegistry<TextureTemplate> m_textures;
        readonly Dictionary<TextureTemplate, List<TextureFrame>> m_owned = new Dictionary<TextureTemplate, List<TextureFrame>>();

        /// <summary>Starts supplying frames for the Textures of textures, depending on the assets.</summary>
        public TextureFrameService(NamedAssetRegistry<TextureTemplate> textures, MediaRegistries assets)
        {
            m_textures = textures;
            TextureTemplate.FrameBuilder = Build;

            Watch(textures, texture =>
            {
                texture.InvalidateFrames();
                TextureFrames.RaiseInvalidated();
            });
            Watch(assets.Bmaps, null);
            Watch(assets.Palettes, null);
        }

        // Reacts to changes of registry: each change at once, those of a batch together once the batch is
        // flushed. single handles the change of one Template, null invalidates everything.
        void Watch<T>(NamedAssetRegistry<T> registry, System.Action<T> single) where T : AcknexAsset
        {
            bool pending = false;
            registry.AssetChanged += template =>
            {
                if (registry.IsFlushing)
                    pending = true;
                else if (single != null && template is T typed)
                    single(typed);
                else
                    InvalidateAll();
            };
            registry.ListChanged += () =>
            {
                if (registry.IsFlushing)
                    pending = true;
                else
                    InvalidateAll();
            };
            registry.BatchFlushed += () =>
            {
                if (!pending)
                    return;

                pending = false;
                InvalidateAll();
            };
        }

        void InvalidateAll()
        {
            BitmapCutouts.Invalidate();
            TextureFrames.RaiseInvalidated();
            foreach (var texture in new List<TextureTemplate>(m_textures.Choices))
                texture?.InvalidateFrames();
        }

        IList<TextureFrame> Build(TextureTemplate texture)
        {
            if (m_owned.TryGetValue(texture, out var previous))
            {
                foreach (var frame in previous)
                    SourceImages.Release(frame.Image);
                previous.Clear();
            }

            var frames = TextureFrames.Create(texture, 0);
            m_owned[texture] = frames;
            return frames;
        }
    }
}
