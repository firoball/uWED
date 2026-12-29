using System;

namespace uWED.Acknex.Runtime.Model.Templates
{
    /// <summary>
    /// Marks a string property that selects a palette source: the default (the active Palette asset),
    /// the palette of the bitmap's own file, or a Palette asset by name.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class TemplatePaletteSourceAttribute : Attribute
    {
    }
}
