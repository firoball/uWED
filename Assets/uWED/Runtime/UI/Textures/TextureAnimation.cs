using System;
using System.Collections.Generic;
using UnityEngine;

namespace uWED.Runtime.UI.Textures
{
    /// <summary>
    /// Plays a list of frames in a loop while DisplayTextureChanged has subscribers. It does not own the
    /// images: whoever created them releases them.
    /// </summary>
    public sealed class TextureAnimation : ITextureSource
    {
        readonly List<TextureFrame> m_frames = new List<TextureFrame>();
        int m_index = -1;
        double m_nextFrameTime;
        Action m_changed;

        /// <inheritdoc/>
        public Texture2D DisplayTexture => m_index >= 0 && m_index < m_frames.Count ? m_frames[m_index].Image : null;

        /// <summary>True while DisplayTextureChanged has subscribers.</summary>
        public bool IsWatched => m_changed != null;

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

        /// <summary>Replaces the frames, in playback order, and starts at the frame with index start. null
        /// shows nothing.</summary>
        public void SetFrames(IEnumerable<TextureFrame> frames, int start = 0)
        {
            m_frames.Clear();
            if (frames != null)
                m_frames.AddRange(frames);

            m_index = m_frames.Count == 0 ? -1 : Mathf.Clamp(start, 0, m_frames.Count - 1);
            m_nextFrameTime = 0d;
            m_changed?.Invoke();
        }

        /// <summary>Moves to the next frame if its time has come.</summary>
        internal void Advance(double now)
        {
            if (m_frames.Count < 2)
                return;

            if (m_nextFrameTime <= 0d)
            {
                m_nextFrameTime = now + m_frames[m_index].Seconds;
                return;
            }

            if (now < m_nextFrameTime)
                return;

            m_index = (m_index + 1) % m_frames.Count;
            m_nextFrameTime = now + m_frames[m_index].Seconds;
            m_changed?.Invoke();
        }
    }
}
