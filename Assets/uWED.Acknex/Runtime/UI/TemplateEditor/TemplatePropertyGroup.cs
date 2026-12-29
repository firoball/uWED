using System.Collections.Generic;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// A titled group of Template property names shown together (a Manipulator tab, or a section of an
    /// Inspector). Properties are listed by name in display order and resolved by TemplatePropertyPanel.
    /// </summary>
    public class TemplatePropertyGroup
    {
        /// <summary>Title of the group, e.g. a tab caption.</summary>
        public string Title { get; }

        /// <summary>Names of the Template properties in display order.</summary>
        public IReadOnlyList<string> Properties { get; }

        /// <summary>Number of columns the fields of the group flow in.</summary>
        public int Columns { get; }

        /// <summary>True if the group offers a button clearing all its bool properties.</summary>
        public bool ClearAllButton { get; }

        /// <summary>Names of properties not editable yet; shown as disabled rows after the fields.</summary>
        public IReadOnlyList<string> Placeholders { get; }

        /// <summary>Short explanatory text shown below the fields, or null.</summary>
        public string Note { get; }

        /// <summary>Captions replacing a property's name, keyed by property name; null if every property is
        /// captioned with its own name.</summary>
        public IReadOnlyDictionary<string, string> Labels { get; }

        /// <summary>True if the group shows the Template's preview image (see ITextureSource) above the fields.</summary>
        public bool ShowPreview { get; }

        /// <summary>Lines of the texture preview cards, each listing the Texture reference properties shown
        /// side by side on that line; null puts all cards on one line.</summary>
        public IReadOnlyList<IReadOnlyList<string>> PreviewRows { get; }

        /// <summary>True if the group shows the bitmap of a Bitmap asset with its region (see BitmapRegionField).</summary>
        public bool ShowBitmap { get; }

        /// <summary>True if the group shows the colors of a Palette asset.</summary>
        public bool ShowPalette { get; }

        /// <summary>True if int properties are plain integer fields without step buttons.</summary>
        public bool PlainIntegers { get; }

        /// <summary>Creates a group of properties, laid out in columns columns; clearAllButton adds a button
        /// that sets every bool property of the group to false. placeholders lists properties shown as
        /// disabled rows, note is shown below the fields, labels replaces the captions of the properties it
        /// names, showPreview adds the Template's preview image above the fields, previewRows sets which
        /// preview cards share a line, showBitmap and showPalette add the bitmap view and the palette colors, plainIntegers shows int properties as plain integer fields.</summary>
        public TemplatePropertyGroup(string title, IReadOnlyList<string> properties, int columns = 1, bool clearAllButton = false,
            IReadOnlyList<string> placeholders = null, string note = null, IReadOnlyDictionary<string, string> labels = null, bool showPreview = false,
            IReadOnlyList<IReadOnlyList<string>> previewRows = null, bool showBitmap = false, bool showPalette = false, bool plainIntegers = false)
        {
            PlainIntegers = plainIntegers;
            ShowBitmap = showBitmap;
            ShowPalette = showPalette;
            PreviewRows = previewRows;
            ShowPreview = showPreview;
            Title = title;
            Properties = properties;
            Columns = columns;
            ClearAllButton = clearAllButton;
            Placeholders = placeholders;
            Note = note;
            Labels = labels;
        }
    }
}
