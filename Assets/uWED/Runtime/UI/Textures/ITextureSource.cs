using System;
using UnityEngine;

namespace uWED.Runtime.UI.Textures
{
    /// <summary>
    /// An image the editor can display, possibly animated. The source swaps DisplayTexture over time and
    /// raises DisplayTextureChanged, so a display only shows the current texture and needs no timing of
    /// its own.
    /// </summary>
    public interface ITextureSource
    {
        /// <summary>The image to show now, or null if there is none.</summary>
        Texture2D DisplayTexture { get; }

        /// <summary>Raised when DisplayTexture changed. Subscribers may keep the source animating, so a
        /// display unsubscribes when it is no longer shown.</summary>
        event Action DisplayTextureChanged;
    }
}
