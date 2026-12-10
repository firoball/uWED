using System;
using UnityEngine;

namespace uWED.Acknex.Runtime.Model.Templates
{
    /// <summary>A Template that provides an image for display in the editor. The image may animate: the
    /// source swaps DisplayTexture over time and raises DisplayTextureChanged, so a display only shows the
    /// current texture and needs no timing of its own.</summary>
    public interface IPreviewSource
    {
        /// <summary>The image to show now, or null if there is none.</summary>
        Texture2D DisplayTexture { get; }

        /// <summary>Raised when DisplayTexture changed. Subscribers keep the source animating, so a display
        /// unsubscribes when it is no longer shown.</summary>
        event Action DisplayTextureChanged;
    }
}
