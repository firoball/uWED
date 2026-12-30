using System;
using System.Collections.Generic;
using UnityEngine;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.UI.Textures;
using uWED.Runtime.Bitmaps;

namespace uWED.Acknex.Runtime.Bitmaps
{
    /// <summary>
    /// Shows the animation of one side of a Texture, which may be an unsaved working copy. It owns its
    /// frames and rebuilds them when the frames of Textures become stale or Rebuild is called. Nothing is
    /// stored in the Texture. Call Unbind when the display goes away.
    /// </summary>
    public sealed class TextureSideSource : ITextureSource
    {
        readonly List<TextureFrame> m_frames = new List<TextureFrame>();
        readonly TextureAnimation m_animation = new TextureAnimation();
        TextureTemplate m_texture;
        int m_side;

        /// <inheritdoc/>
        public Texture2D DisplayTexture => m_animation.DisplayTexture;

        /// <inheritdoc/>
        public event Action DisplayTextureChanged
        {
            add => m_animation.DisplayTextureChanged += value;
            remove => m_animation.DisplayTextureChanged -= value;
        }

        /// <summary>Shows side of texture (null releases everything).</summary>
        public void Bind(TextureTemplate texture, int side)
        {
            if (texture == m_texture && side == m_side)
                return;

            if (m_texture == null)
                TextureFrames.Invalidated += Rebuild;

            m_texture = texture;
            m_side = side;
            if (m_texture == null)
                TextureFrames.Invalidated -= Rebuild;

            Rebuild();
        }

        /// <summary>Releases the frames and stops following the Texture.</summary>
        public void Unbind() => Bind(null, 0);

        /// <summary>Creates the frames again, e.g. after the Texture was changed.</summary>
        public void Rebuild()
        {
            foreach (var frame in m_frames)
                SourceImages.Release(frame.Image);

            m_frames.Clear();
            if (m_texture != null)
                m_frames.AddRange(TextureFrames.Create(m_texture, m_side));

            m_animation.SetFrames(m_frames, m_texture != null ? m_texture.Frame - 1 : 0);
        }
    }
}
