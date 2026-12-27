using UnityEngine;

namespace uWED.Acknex.Runtime.Model.Templates
{
    /// <summary>
    /// Common base for every Acknex Template asset (WallTemplate, ThingTemplate,
    /// ActorTemplate, RegionTemplate, TextureTemplate, ...). Name is the WDL
    /// identifier and the key TemplateRegistry indexes by - distinct from the
    /// backing .asset's Unity filename, which is kept in sync separately
    /// (rename triggers AssetDatabase.RenameAsset, the Name field stays
    /// authoritative). Not the same as the .asset filename or Unity's own
    /// Object.name.
    /// </summary>
    public abstract class TemplateAsset : ScriptableObject
    {
        [SerializeField] string m_name;
        [SerializeField] bool m_generated;

        /// <summary>The WDL identifier and TemplateRegistry key - not the .asset's Unity filename.</summary>
        public string Name
        {
            get => m_name;
            set => m_name = value;
        }

        /// <summary>True while the Template is a blank placeholder created automatically for a name found in a
        /// map. Cleared as soon as the Template is saved through its registry (MarkDirty) or filled from a script.
        /// Placeholders may be overwritten by a script import without asking.</summary>
        public bool IsGenerated
        {
            get => m_generated;
            set => m_generated = value;
        }

        /// <summary>Returns Name - every GenericComboBoxField&lt;T&gt; search/match/display and
        /// TemplateRegistry lookup keys off ToString(), not a direct field access, so every Template
        /// type needs this override to appear as its Name rather than its class name.</summary>
        public override string ToString() => Name;
    }
}
