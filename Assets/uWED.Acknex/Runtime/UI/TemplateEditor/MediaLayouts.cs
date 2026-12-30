using System.Collections.Generic;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// Which properties of the media asset types (Bmap, Ovly, Font, Flic, Model, Sound, Music, Palette)
    /// are shown. Shared by every host of the asset fields (Template window, Inspector).
    /// </summary>
    public static class MediaLayouts
    {
        /// <summary>Bmap and Ovly: the source file and the region of it used.</summary>
        public static readonly IReadOnlyList<AcknexPropertyGroup> Bitmap = new[]
        {
            new AcknexPropertyGroup("Properties", new[] { "File", "Palette", "X", "Y", "Dx", "Dy" }, showBitmap: true, plainIntegers: true),
        };

        /// <summary>Font: the source file and the size of a glyph cell.</summary>
        public static readonly IReadOnlyList<AcknexPropertyGroup> Font = new[]
        {
            new AcknexPropertyGroup("Properties", new[] { "File", "Palette", "Width", "Height" }, showBitmap: true, plainIntegers: true),
        };

        /// <summary>Flic, Model, Sound and Music: the source file only.</summary>
        public static readonly IReadOnlyList<AcknexPropertyGroup> FileOnly = new[]
        {
            new AcknexPropertyGroup("Properties", new[] { "File" }),
        };

        /// <summary>Palette: its files, color cycling and flags.</summary>
        public static readonly IReadOnlyList<AcknexPropertyGroup> Palette = new[]
        {
            new AcknexPropertyGroup("Properties", new[] { "Palfile", "Anifile", "Cycle", "Active", "Range", "Anicolor" }, showPalette: true, plainIntegers: true),
            new AcknexPropertyGroup("Flags", new[] { "Hard", "Autorange", "Blur" }, columns: 3),
        };
    }
}
