using System;

namespace uWED.Acknex.Runtime.Model.Templates
{
    /// <summary>
    /// Marks a list property of a Template whose entries are laid out as a grid. The grid's rows and
    /// columns are the values of two other int properties of the same Template, named by Rows and Columns;
    /// a null name stands for a single row or column. Entry index = row * columns + column.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class TemplateGridAttribute : Attribute
    {
        /// <summary>Name of the int property giving the number of rows, or null for one row.</summary>
        public string Rows { get; }

        /// <summary>Name of the int property giving the number of columns, or null for one column.</summary>
        public string Columns { get; }

        /// <summary>Creates the attribute for a grid with the given rows and columns properties.</summary>
        public TemplateGridAttribute(string rows, string columns)
        {
            Rows = rows;
            Columns = columns;
        }
    }
}
