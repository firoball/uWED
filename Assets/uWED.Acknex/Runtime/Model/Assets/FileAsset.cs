using UnityEngine;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.Editing;

namespace uWED.Acknex.Runtime.Model.Assets
{
    /// <summary>
    /// Common base for the Acknex file asset types (Bmap, Font, Ovly, Flic, Model, Music, Sound) -
    /// mirrors AcknexCSApi's abstract Asset (Name + File).
    /// </summary>
    public abstract class FileAsset : AcknexAsset
    {
        [SerializeField] string m_file;

        /// <summary>Source file path/reference this asset is imported from.</summary>
        [PropertyFile]
        public string File { get => m_file; set => m_file = value; }
    }
}
