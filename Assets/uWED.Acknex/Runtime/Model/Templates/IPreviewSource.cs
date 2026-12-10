using System.Collections.Generic;
using UnityEngine;

namespace uWED.Acknex.Runtime.Model.Templates
{
    /// <summary>A Template that can show a preview image, possibly animated, in the editor.</summary>
    public interface IPreviewSource
    {
        /// <summary>The preview frames in playback order. Empty if there is no preview.</summary>
        IReadOnlyList<Texture2D> PreviewFrames { get; }

        /// <summary>Time each preview frame is shown, in seconds.</summary>
        float PreviewFrameSeconds { get; }
    }
}
