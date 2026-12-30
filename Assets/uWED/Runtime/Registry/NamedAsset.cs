using UnityEngine;

namespace uWED.Runtime.Registry
{
    /// <summary>
    /// Base of assets identified by a name. Name is the key a NamedAssetRegistry indexes by; it is
    /// independent of the .asset file name and Object.name, which the storage keeps in step on renaming.
    /// </summary>
    public abstract class NamedAsset : ScriptableObject
    {
        [SerializeField] string m_name;
        [SerializeField] bool m_generated;

        /// <summary>The name the asset is referred to by.</summary>
        public string Name
        {
            get => m_name;
            set => m_name = value;
        }

        /// <summary>True while the asset is a blank placeholder created automatically for a name found in a
        /// map. Cleared as soon as it is saved through its registry (MarkDirty).</summary>
        public bool IsGenerated
        {
            get => m_generated;
            set => m_generated = value;
        }

        /// <summary>Returns Name, which pickers search and display.</summary>
        public override string ToString() => Name;
    }
}
