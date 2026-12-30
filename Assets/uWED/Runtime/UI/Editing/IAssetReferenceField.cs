using System;
using uWED.Runtime.Registry;

namespace uWED.Runtime.UI.Editing
{
    /// <summary>Type-erased access to an AssetReferenceField.</summary>
    public interface IAssetReferenceField
    {
        /// <summary>The referenced asset, or null.</summary>
        NamedAsset Value { get; }

        /// <summary>Raised when the user picked another asset or cleared the reference.</summary>
        event Action<NamedAsset> ValueChanged;

        /// <summary>Shows value without raising ValueChanged.</summary>
        void SetValue(NamedAsset value);

        /// <summary>Removes asset from the choices. Null lifts the exclusion.</summary>
        void SetExcluded(NamedAsset asset);
    }
}
