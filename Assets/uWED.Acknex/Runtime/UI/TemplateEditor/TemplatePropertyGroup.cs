using System.Collections.Generic;
using uWED.Runtime.UI.Editing;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>A PropertyGroup of Template properties, which can add the Template's preview, bitmap or
    /// palette views.</summary>
    public class TemplatePropertyGroup : PropertyGroup
    {
        /// <summary>True if the group shows the Template's preview image (see ITextureSource) above the fields.</summary>
        public bool ShowPreview { get; }

        /// <summary>Lines of the texture preview cards, each listing the Texture reference properties shown
        /// side by side on that line; null puts all cards on one line.</summary>
        public IReadOnlyList<IReadOnlyList<string>> PreviewRows { get; }

        /// <summary>True if the group shows the bitmap of a Bitmap asset with its region (see BitmapRegionField).</summary>
        public bool ShowBitmap { get; }

        /// <summary>True if the group shows the colors of a Palette asset.</summary>
        public bool ShowPalette { get; }

        /// <summary>Creates a group (see PropertyGroup). showPreview adds the Template's preview image above the
        /// fields, previewRows sets which preview cards share a line, showBitmap and showPalette add the
        /// bitmap view and the palette colors.</summary>
        public TemplatePropertyGroup(string title, IReadOnlyList<string> properties, int columns = 1, bool clearAllButton = false,
            IReadOnlyList<string> placeholders = null, string note = null, IReadOnlyDictionary<string, string> labels = null, bool showPreview = false,
            IReadOnlyList<IReadOnlyList<string>> previewRows = null, bool showBitmap = false, bool showPalette = false, bool plainIntegers = false)
            : base(title, properties, columns, clearAllButton, placeholders, note, labels, plainIntegers)
        {
            ShowPreview = showPreview;
            PreviewRows = previewRows;
            ShowBitmap = showBitmap;
            ShowPalette = showPalette;
        }
    }
}
