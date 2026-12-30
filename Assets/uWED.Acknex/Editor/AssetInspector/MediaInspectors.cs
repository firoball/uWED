using System.Collections.Generic;
using UnityEditor;
using uWED.Acknex.Runtime.Model.Assets;
using uWED.Acknex.Runtime.UI.TemplateEditor;
using AssetFont = uWED.Acknex.Runtime.Model.Assets.Font;
using AssetModel = uWED.Acknex.Runtime.Model.Assets.Model;

namespace uWED.Acknex.Editor.AssetInspector
{
    /// <summary>Unity Inspector for a Bmap, showing the groups of MediaLayouts.Bitmap.</summary>
    [CustomEditor(typeof(Bmap))]
    public class BmapInspector : AcknexInspector<Bmap>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<AcknexPropertyGroup> Groups => MediaLayouts.Bitmap;
    }

    /// <summary>Unity Inspector for an Ovly, showing the groups of MediaLayouts.Bitmap.</summary>
    [CustomEditor(typeof(Ovly))]
    public class OvlyInspector : AcknexInspector<Ovly>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<AcknexPropertyGroup> Groups => MediaLayouts.Bitmap;
    }

    /// <summary>Unity Inspector for a Font, showing the groups of MediaLayouts.Font.</summary>
    [CustomEditor(typeof(AssetFont))]
    public class FontInspector : AcknexInspector<AssetFont>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<AcknexPropertyGroup> Groups => MediaLayouts.Font;
    }

    /// <summary>Unity Inspector for a Flic, showing the groups of MediaLayouts.FileOnly.</summary>
    [CustomEditor(typeof(Flic))]
    public class FlicInspector : AcknexInspector<Flic>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<AcknexPropertyGroup> Groups => MediaLayouts.FileOnly;
    }

    /// <summary>Unity Inspector for a Model, showing the groups of MediaLayouts.FileOnly.</summary>
    [CustomEditor(typeof(AssetModel))]
    public class ModelInspector : AcknexInspector<AssetModel>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<AcknexPropertyGroup> Groups => MediaLayouts.FileOnly;
    }

    /// <summary>Unity Inspector for a Sound, showing the groups of MediaLayouts.FileOnly.</summary>
    [CustomEditor(typeof(Sound))]
    public class SoundInspector : AcknexInspector<Sound>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<AcknexPropertyGroup> Groups => MediaLayouts.FileOnly;
    }

    /// <summary>Unity Inspector for a Music track, showing the groups of MediaLayouts.FileOnly.</summary>
    [CustomEditor(typeof(Music))]
    public class MusicInspector : AcknexInspector<Music>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<AcknexPropertyGroup> Groups => MediaLayouts.FileOnly;
    }

    /// <summary>Unity Inspector for a Palette, showing the groups of MediaLayouts.Palette.</summary>
    [CustomEditor(typeof(Palette))]
    public class PaletteInspector : AcknexInspector<Palette>
    {
        /// <summary>The layout shared with the Template window.</summary>
        protected override IReadOnlyList<AcknexPropertyGroup> Groups => MediaLayouts.Palette;
    }
}
