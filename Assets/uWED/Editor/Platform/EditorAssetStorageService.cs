using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using uWED.Runtime.Registry;

namespace uWED.Editor.Platform
{
    /// <summary>
    /// AssetDatabase-backed IAssetStorageService. Each asset type gets its own subfolder under the root
    /// folder, named after the type (&lt;root&gt;/&lt;TypeName&gt;/&lt;name&gt;.asset), so names only
    /// need to be unique per type.
    /// </summary>
    public class EditorAssetStorageService : IAssetStorageService, IBatchableAssetStorage
    {
        readonly string m_rootFolder;
        readonly HashSet<string> m_knownFolders = new();
        readonly HashSet<string> m_createdPaths = new();
        int m_batchDepth;

        /// <summary>Storage rooted at rootFolder, a project path starting with "Assets".</summary>
        public EditorAssetStorageService(string rootFolder)
        {
            m_rootFolder = rootFolder;
        }

        /// <summary>Duration of the last batch's import and save.</summary>
        public long LastBatchMilliseconds { get; private set; }

        /// <summary>Starts deferring SaveAssets (this call and every Create/Rename/Clone until the matching
        /// EndBatch save once, together, instead of once each) and suppresses AssetDatabase's automatic
        /// import/refresh between operations. Nesting-safe.</summary>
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

        /// <summary>Creates a new T asset named name in its type's subfolder. The file is
        /// named after name unless that path is taken, in which case Unity picks a unique one.</summary>
        public T Create<T>(string name) where T : NamedAsset
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.Name = name;

            string folder = FolderFor<T>();
            EnsureFolder(folder);

            string path = $"{folder}/{FileName(name)}.asset";
            if (m_createdPaths.Contains(path) || System.IO.File.Exists(path))
                path = AssetDatabase.GenerateUniqueAssetPath(path);
            AssetDatabase.CreateAsset(asset, path);
            if (m_batchDepth > 0)
                m_createdPaths.Add(path);
            SaveAssetsUnlessBatching();
            return asset;
        }

        /// <summary>Loads every T asset under its type's subfolder, or an empty list if that folder doesn't exist.</summary>
        public IReadOnlyList<T> LoadAll<T>() where T : NamedAsset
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

        /// <summary>File name of the asset called name, without extension. '?' is allowed in names, but not
        /// in file names.</summary>
        static string FileName(string name) => name.Replace("?", string.Empty);

        /// <summary>Renames asset's backing .asset file to match its Name, numbered ("name 1") if another file
        /// already has that name. A file which already matches is kept.</summary>
        public static void RenameFile(NamedAsset asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            string current = System.IO.Path.GetFileNameWithoutExtension(path);
            string file = FileName(asset.Name);
            if (current == file || (current.StartsWith(file + " ") && int.TryParse(current.Substring(file.Length + 1), out _)))
                return;

            string folder = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string target = $"{folder}/{file}.asset";
            if (System.IO.File.Exists(target))
                target = AssetDatabase.GenerateUniqueAssetPath(target);

            string error = AssetDatabase.RenameAsset(path, System.IO.Path.GetFileNameWithoutExtension(target));
            if (!string.IsNullOrEmpty(error))
                Debug.LogWarning($"Asset file '{path}' could not be renamed to '{target}': {error}", asset);
        }

        /// <summary>Sets asset's Name and renames its backing .asset file to match.</summary>
        public void Rename<T>(T asset, string newName) where T : NamedAsset
        {
            asset.Name = newName;
            EditorUtility.SetDirty(asset);

            RenameFile(asset);

            SaveAssetsUnlessBatching();
        }

        /// <summary>Copies source's backing .asset to a new file named newName and returns the copy.</summary>
        public T Clone<T>(T source, string newName) where T : NamedAsset
        {
            string folder = FolderFor<T>();
            EnsureFolder(folder);

            string destPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{FileName(newName)}.asset");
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
        public void MarkDirty<T>(T asset) where T : NamedAsset
        {
            EditorUtility.SetDirty(asset);
            SaveAssetsUnlessBatching();
        }

        /// <summary>Deletes an asset's backing .asset file.</summary>
        public void Delete<T>(T asset) where T : NamedAsset
            => AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(asset));

        /// <summary>Defers to the batch's own final SaveAssets (see EndBatch) while one is in progress.</summary>
        void SaveAssetsUnlessBatching()
        {
            if (m_batchDepth == 0)
                AssetDatabase.SaveAssets();
        }

        /// <summary>The subfolder T's assets live in, under the root folder.</summary>
        string FolderFor<T>() => $"{m_rootFolder}/{typeof(T).Name}";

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
