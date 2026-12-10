using System;

namespace uWED.Runtime.UI.Manipulator
{
    /// <summary>
    /// Generic texture reference: a name plus a direct Unity texture and its
    /// dimensions. Not Acknex-specific - a plain convenience slot, independent of
    /// any Acknex-specific texture data.
    /// </summary>
    [Serializable]
    public class Texture
    {
        /// <summary>Display/lookup name.</summary>
        public string Name;
        /// <summary>Texture height in pixels.</summary>
        public int Height;
        /// <summary>Texture width in pixels.</summary>
        public int Width;
        /// <summary>The actual image data - Texture2D/RenderTexture/etc., or null if none assigned.</summary>
        public UnityEngine.Texture Value;
    }
}
