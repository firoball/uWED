using System;

namespace uWED.Runtime.Registry
{
    /// <summary>
    /// Type-independent view of a NamedAssetRegistry&lt;T&gt;: the change notifications and Reload, for hosts
    /// that don't know the asset type (e.g. the Inspector base class).
    /// </summary>
    public interface INamedAssetRegistry
    {
        /// <summary>Raised after an asset's values changed and were saved, or reported through NotifyChanged.</summary>
        event Action<NamedAsset> AssetChanged;

        /// <summary>Raised when assets were added, removed or renamed, so the registry's Choices changed.</summary>
        event Action ListChanged;

        /// <summary>Re-reads every asset of the type from storage and raises ListChanged.</summary>
        void Reload();

        /// <summary>Starts a batch: storage saves and change events are deferred until the outermost EndBatch.</summary>
        void BeginBatch();

        /// <summary>Ends a batch started by BeginBatch.</summary>
        void EndBatch();

        /// <summary>Reports that asset's values changed, without saving it. For a host that persists the
        /// asset by its own means.</summary>
        void NotifyChanged(NamedAsset asset);
    }
}
