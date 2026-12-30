using System;

namespace uWED.Runtime.Editing
{
    /// <summary>
    /// Marks a list property whose entries are laid out as a grid. The grid's rows and columns are the
    /// values of two other int properties of the same object, named by Rows and Columns; a null name
    /// stands for a single row or column. Entry index = row * columns + column.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class PropertyGridAttribute : Attribute
    {
        /// <summary>Name of the int property giving the number of rows, or null for one row.</summary>
        public string Rows { get; }

        /// <summary>Name of the int property giving the number of columns, or null for one column.</summary>
        public string Columns { get; }

        /// <summary>Creates the attribute for a grid with the given rows and columns properties.</summary>
        public PropertyGridAttribute(string rows, string columns)
        {
            Rows = rows;
            Columns = columns;
        }
    }
}
