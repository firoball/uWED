using System;

namespace uWED.Runtime.Editing
{
    /// <summary>
    /// Marks a string property holding a file path or file name. Its editor accepts the text as typed
    /// instead of reducing it to an identifier.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class PropertyFileAttribute : Attribute
    {
    }
}
