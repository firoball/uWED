using System.Collections.Generic;
using UnityEditor;
using uWED.Acknex.Runtime.Model.Assets;
using uWED.Acknex.Runtime.UI.TemplateEditor;
using AssetFont = uWED.Acknex.Runtime.Model.Assets.Font;
using AssetModel = uWED.Acknex.Runtime.Model.Assets.Model;

namespace uWED.Acknex.Editor.AssetInspector
{
    /// <summary>Unity Inspector for a Bmap, showing the groups of ClassicAssetLayouts.Bitmap.</summary>
    [CustomEditor(typeof(Bmap))]
    public class BmapInspector : TemplateInspector<Bmap>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<TemplatePropertyGroup> Groups => ClassicAssetLayouts.Bitmap;
    }

    /// <summary>Unity Inspector for an Ovly, showing the groups of ClassicAssetLayouts.Bitmap.</summary>
    [CustomEditor(typeof(Ovly))]
    public class OvlyInspector : TemplateInspector<Ovly>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<TemplatePropertyGroup> Groups => ClassicAssetLayouts.Bitmap;
    }

    /// <summary>Unity Inspector for a Font, showing the groups of ClassicAssetLayouts.Font.</summary>
    [CustomEditor(typeof(AssetFont))]
    public class FontInspector : TemplateInspector<AssetFont>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<TemplatePropertyGroup> Groups => ClassicAssetLayouts.Font;
    }

    /// <summary>Unity Inspector for a Flic, showing the groups of ClassicAssetLayouts.FileOnly.</summary>
    [CustomEditor(typeof(Flic))]
    public class FlicInspector : TemplateInspector<Flic>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<TemplatePropertyGroup> Groups => ClassicAssetLayouts.FileOnly;
    }

    /// <summary>Unity Inspector for a Model, showing the groups of ClassicAssetLayouts.FileOnly.</summary>
    [CustomEditor(typeof(AssetModel))]
    public class ModelInspector : TemplateInspector<AssetModel>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<TemplatePropertyGroup> Groups => ClassicAssetLayouts.FileOnly;
    }

    /// <summary>Unity Inspector for a Sound, showing the groups of ClassicAssetLayouts.FileOnly.</summary>
    [CustomEditor(typeof(Sound))]
    public class SoundInspector : TemplateInspector<Sound>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<TemplatePropertyGroup> Groups => ClassicAssetLayouts.FileOnly;
    }

    /// <summary>Unity Inspector for a Music track, showing the groups of ClassicAssetLayouts.FileOnly.</summary>
    [CustomEditor(typeof(Music))]
    public class MusicInspector : TemplateInspector<Music>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<TemplatePropertyGroup> Groups => ClassicAssetLayouts.FileOnly;
    }

    /// <summary>Unity Inspector for a Palette, showing the groups of ClassicAssetLayouts.Palette.</summary>
    [CustomEditor(typeof(Palette))]
    public class PaletteInspector : TemplateInspector<Palette>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<TemplatePropertyGroup> Groups => ClassicAssetLayouts.Palette;
    }
}
