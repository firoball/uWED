using System;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.Editing;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>The EditSession of one Template.</summary>
    public class TemplateEditSession : EditSession<TemplateAsset>
    {
        /// <summary>Creates a session on original; markDirty persists the original after Apply, or after
        /// every edit if direct is set.</summary>
        public TemplateEditSession(TemplateAsset original, Action<TemplateAsset> markDirty, bool direct = false)
            : base(original, markDirty, direct)
        {
        }
    }
}
