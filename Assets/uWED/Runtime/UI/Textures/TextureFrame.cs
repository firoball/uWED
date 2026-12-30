using System;
using UnityEngine;

namespace uWED.Runtime.UI.Textures
{
    /// <summary>One image of a TextureAnimation and how long it is shown.</summary>
    public readonly struct TextureFrame
    {
        /// <summary>Display time of a frame without a duration of its own, in seconds.</summary>
        public const float DefaultSeconds = 0.25f;

        readonly Func<float> m_seconds;

        /// <summary>The image of the frame. It is owned by whoever created the frame.</summary>
        public Texture2D Image { get; }

        /// <summary>Display time in seconds, DefaultSeconds if no positive duration is given.</summary>
        public float Seconds
        {
            get
            {
                float seconds = m_seconds?.Invoke() ?? 0f;
                return seconds > 0f ? seconds : DefaultSeconds;
            }
        }

        /// <summary>seconds is optional and asked every time the frame is shown.</summary>
        public TextureFrame(Texture2D image, Func<float> seconds = null)
        {
            Image = image;
            m_seconds = seconds;
        }
    }
}
