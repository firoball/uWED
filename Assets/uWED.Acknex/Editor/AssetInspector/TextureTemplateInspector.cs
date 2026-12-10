using System.Collections.Generic;
using UnityEditor;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.UI.TemplateEditor;

namespace uWED.Acknex.Editor.AssetInspector
{
    /// <summary>Unity Inspector for a TextureTemplate, showing the groups of TextureTemplateLayout. No map
    /// highlight: the map holds no Texture references by name yet.</summary>
    [CustomEditor(typeof(TextureTemplate))]
    public class TextureTemplateInspector : TemplateInspector<TextureTemplate>
    {
        /// <summary>The Texture layout shared with the Template window.</summary>
        protected override IReadOnlyList<TemplatePropertyGroup> Groups => TextureTemplateLayout.Groups;
    }
}
