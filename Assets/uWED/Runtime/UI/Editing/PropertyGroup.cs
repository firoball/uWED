using System.Collections.Generic;

namespace uWED.Runtime.UI.Editing
{
    /// <summary>
    /// A titled group of property names shown together, e.g. a tab or a section of an Inspector.
    /// Properties are listed by name in display order and resolved by PropertyPanel.
    /// </summary>
    public class PropertyGroup
    {
        /// <summary>Title of the group, e.g. a tab caption.</summary>
        public string Title { get; }

        /// <summary>Names of the properties in display order.</summary>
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

        /// <summary>True if int properties are plain integer fields without step buttons.</summary>
        public bool PlainIntegers { get; }

        /// <summary>Creates a group of properties laid out in columns columns.</summary>
        public PropertyGroup(string title, IReadOnlyList<string> properties, int columns = 1, bool clearAllButton = false,
            IReadOnlyList<string> placeholders = null, string note = null, IReadOnlyDictionary<string, string> labels = null,
            bool plainIntegers = false)
        {
            Title = title;
            Properties = properties;
            Columns = columns;
            ClearAllButton = clearAllButton;
            Placeholders = placeholders;
            Note = note;
            Labels = labels;
            PlainIntegers = plainIntegers;
        }
    }
}
