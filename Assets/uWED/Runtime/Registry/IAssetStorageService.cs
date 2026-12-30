using System.Collections.Generic;

namespace uWED.Runtime.Registry
{
    /// <summary>
    /// Platform abstraction for named asset storage - Editor implementation
    /// backs onto AssetDatabase; a future Standalone implementation would use
    /// its own file I/O instead. NamedAssetRegistry&lt;T&gt; is the only consumer.
    /// </summary>
    public interface IAssetStorageService
    {
        /// <summary>Creates and persists a new T with the given Name, returning the created asset.</summary>
        T Create<T>(string name) where T : NamedAsset;

        /// <summary>Loads every persisted T.</summary>
        IReadOnlyList<T> LoadAll<T>() where T : NamedAsset;

        /// <summary>Renames an existing asset's Name (and its backing storage entry, where applicable).</summary>
        void Rename<T>(T asset, string newName) where T : NamedAsset;

        /// <summary>Duplicates source as a new persisted asset named newName, returning the copy.</summary>
        T Clone<T>(T source, string newName) where T : NamedAsset;

        /// <summary>Marks an asset whose values were changed in memory as modified and persists the change
        /// (immediately, or at the end of the current batch).</summary>
        void MarkDirty<T>(T asset) where T : NamedAsset;

        /// <summary>Permanently removes an asset from storage.</summary>
        void Delete<T>(T asset) where T : NamedAsset;
    }
}
