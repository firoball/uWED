using System;
using System.Collections.Generic;
using UnityEngine;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.UI.Textures;

namespace uWED.Acknex.Runtime.Bitmaps
{
    /// <summary>
    /// Shows the animation of one side of a Texture, for a display that lets the user pick the side. It
    /// owns its frames, rebuilds them when the frames of Textures become stale and animates with the
    /// Texture's frame time. Nothing is stored in the Texture. Call Unbind when the display goes away.
    /// </summary>
    public sealed class TextureSideSource : ITextureSource
    {
        readonly List<Texture2D> m_frames = new List<Texture2D>();
        TextureTemplate m_texture;
        int m_side;
        int m_index = -1;
        double m_nextFrameTime;
        Action m_changed;

        /// <inheritdoc/>
        public Texture2D DisplayTexture => m_index >= 0 && m_index < m_frames.Count ? m_frames[m_index] : null;

        /// <inheritdoc/>
        public event Action DisplayTextureChanged
        {
            add
            {
                m_changed += value;
                TextureAnimationClock.Register(this);
            }
            remove
            {
                m_changed -= value;
                if (m_changed == null)
                    TextureAnimationClock.Unregister(this);
            }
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
            {
                TextureFrames.Invalidated -= Rebuild;
                Release();
                return;
            }

            Rebuild();
        }

        /// <summary>Releases the frames and stops following the Texture.</summary>
        public void Unbind() => Bind(null, 0);

        void Release()
        {
            foreach (var frame in m_frames)
                BitmapSheets.Release(frame);

            m_frames.Clear();
            m_index = -1;
            m_nextFrameTime = 0d;
        }

        void Rebuild()
        {
            Release();
            if (m_texture != null)
            {
                m_frames.AddRange(TextureFrames.Create(m_texture, m_side));
                m_index = m_frames.Count == 0 ? -1 : 0;
            }

            m_changed?.Invoke();
        }

        internal void Advance(double now)
        {
            if (m_frames.Count < 2)
                return;

            if (m_nextFrameTime <= 0d)
            {
                m_nextFrameTime = now + m_texture.FrameSeconds;
                return;
            }

            if (now < m_nextFrameTime)
                return;

            m_index = (m_index + 1) % m_frames.Count;
            m_nextFrameTime = now + m_texture.FrameSeconds;
            m_changed?.Invoke();
        }
    }
}
