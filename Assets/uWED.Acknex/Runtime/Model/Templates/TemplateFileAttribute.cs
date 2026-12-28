using System;

namespace uWED.Acknex.Runtime.Model.Templates
{
    /// <summary>
    /// Marks a string property of a Template holding a file path or file name. Its editor accepts the
    /// text as typed instead of reducing it to an identifier.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class TemplateFileAttribute : Attribute
    {
    }
}
