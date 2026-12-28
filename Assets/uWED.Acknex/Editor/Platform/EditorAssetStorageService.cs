using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;

namespace uWED.Acknex.Editor.Platform
{
    /// <summary>
    /// AssetDatabase-backed IAssetStorageService. Each Template type gets its
    /// own subfolder under templatesRoot, named after the type
    /// (&lt;templatesRoot&gt;/&lt;TypeName&gt;/&lt;name&gt;.asset) - keeps names unique
    /// per type without needing one global namespace.
    ///
    /// templatesRoot is a constructor parameter, not a constant, so a future
    /// per-map/per-resource layout (e.g. &lt;templatesRoot&gt;/&lt;mapName&gt;/&lt;TypeName&gt;)
    /// can be introduced by passing a different root - or, if it needs to vary
    /// per-type-per-call rather than just once at construction, by replacing
    /// FolderFor&lt;T&gt;() with an injected resolver. No such need yet.
    /// </summary>
    public class EditorAssetStorageService : IAssetStorageService, IBatchableAssetStorage
    {
        const string DefaultTemplatesRoot = "Assets/Map/Templates";

        readonly string m_templatesRoot;
        readonly HashSet<string> m_knownFolders = new();
        readonly HashSet<string> m_createdPaths = new();
        int m_batchDepth;

        /// <summary>Storage rooted at templatesRoot (defaults to DefaultTemplatesRoot).</summary>
        public EditorAssetStorageService(string templatesRoot = DefaultTemplatesRoot)
        {
            m_templatesRoot = templatesRoot;
        }

        /// <summary>Starts deferring SaveAssets (this call and every Create/Rename/Clone until the matching
        /// EndBatch save once, together, instead of once each) and suppresses AssetDatabase's automatic
        /// import/refresh between operations. Nesting-safe.</summary>
        public long LastBatchMilliseconds { get; private set; }

        public void BeginBatch()
        {
            if (m_batchDepth++ == 0)
            {
                m_knownFolders.Clear();
                m_createdPaths.Clear();
                AssetDatabase.StartAssetEditing();
            }
        }

        /// <summary>Ends a batch started by BeginBatch, resuming normal import/refresh and flushing the
        /// deferred save.</summary>
        public void EndBatch()
        {
            if (--m_batchDepth == 0)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
                LastBatchMilliseconds = watch.ElapsedMilliseconds;
                m_knownFolders.Clear();
                m_createdPaths.Clear();
            }
        }

        /// <summary>Creates a new T asset named name in its type's subfolder under templatesRoot. The file is
        /// named after name unless that path is taken, in which case Unity picks a unique one.</summary>
        public T Create<T>(string name) where T : TemplateAsset
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.Name = name;

            string folder = FolderFor<T>();
            EnsureFolder(folder);

            string path = $"{folder}/{name}.asset";
            if (m_createdPaths.Contains(path) || System.IO.File.Exists(path))
                path = AssetDatabase.GenerateUniqueAssetPath(path);
            AssetDatabase.CreateAsset(asset, path);
            if (m_batchDepth > 0)
                m_createdPaths.Add(path);
            SaveAssetsUnlessBatching();
            return asset;
        }

        /// <summary>Loads every T asset under its type's subfolder, or an empty list if that folder doesn't exist.</summary>
        public IReadOnlyList<T> LoadAll<T>() where T : TemplateAsset
        {
            string folder = FolderFor<T>();
            if (!AssetDatabase.IsValidFolder(folder))
                return new List<T>();

            // Filtering by the type's name would be ambiguous for names shared with Unity types (Model, Font).
            var guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { folder });
            var result = new List<T>(guids.Length);
            foreach (var guid in guids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                    result.Add(asset);
            }
            return result;
        }

        /// <summary>Sets asset's Name and renames its backing .asset file to match.</summary>
        public void Rename<T>(T asset, string newName) where T : TemplateAsset
        {
            asset.Name = newName;
            EditorUtility.SetDirty(asset);

            string error = AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(asset), newName);
            if (!string.IsNullOrEmpty(error))
                Debug.LogWarning($"EditorAssetStorageService.Rename: {error}");

            SaveAssetsUnlessBatching();
        }

        /// <summary>Copies source's backing .asset to a new file named newName and returns the copy.</summary>
        public T Clone<T>(T source, string newName) where T : TemplateAsset
        {
            string folder = FolderFor<T>();
            EnsureFolder(folder);

            string destPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{newName}.asset");
            if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), destPath))
            {
                Debug.LogError($"EditorAssetStorageService.Clone: failed to copy to {destPath}");
                return null;
            }

            var clone = AssetDatabase.LoadAssetAtPath<T>(destPath);
            clone.Name = newName;
            EditorUtility.SetDirty(clone);
            SaveAssetsUnlessBatching();
            return clone;
        }

        /// <summary>Flags asset as modified and saves it unless a batch is in progress.</summary>
        public void MarkDirty<T>(T asset) where T : TemplateAsset
        {
            EditorUtility.SetDirty(asset);
            SaveAssetsUnlessBatching();
        }

        /// <summary>Deletes an asset's backing .asset file.</summary>
        public void Delete<T>(T asset) where T : TemplateAsset
            => AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(asset));

        /// <summary>Defers to the batch's own final SaveAssets (see EndBatch) while one is in progress.</summary>
        void SaveAssetsUnlessBatching()
        {
            if (m_batchDepth == 0)
                AssetDatabase.SaveAssets();
        }

        /// <summary>The subfolder T's assets live in, under templatesRoot.</summary>
        string FolderFor<T>() => $"{m_templatesRoot}/{typeof(T).Name}";

        /// <summary>AssetDatabase has no recursive "mkdir -p" - builds the path one folder at a time. While a
        /// batch is in progress (see BeginBatch) the import that makes a just-created folder visible is
        /// deferred, so AssetDatabase.IsValidFolder still says "no" for it; the folders created by the
        /// batch are therefore remembered in m_knownFolders. Outside a batch the AssetDatabase is asked
        /// every time, so folders removed in the meantime are created again.</summary>
        void EnsureFolder(string folder)
        {
            bool batching = m_batchDepth > 0;
            if (batching && m_knownFolders.Contains(folder))
                return;

            string[] parts = folder.Split('/');
            string current = parts[0]; // "Assets"
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!(batching && m_knownFolders.Contains(next)) && !AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                if (batching)
                    m_knownFolders.Add(next);
                current = next;
            }
        }
    }
}
