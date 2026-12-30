using System;
using UnityEditor;
using UnityEditor.TerrainTools;
using UnityEditor.UIElements;
using UnityEngine;
using uWED.Editor.Platform;
using uWED.Runtime.Bootstrap;
using uWED.Runtime.UI.EventBus;

namespace uWED.Editor.Bootstrap
{
    // EditorWindow shell. Holds only what genuinely requires UnityEditor;
    // all UI construction/wiring lives in UwedBootstrap (Runtime, engine-only).
    public class EditorEntryPoint : EditorWindow
    {
        private const string c_defaultAsset = "assets/DefaultMapAsset.asset";

        private UwedBootstrap m_bootstrap;

        /// <summary>True while a window has a built editor.</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>Raised after the editor has been built in its window, also after a script reload.
        /// EditorEventBus is replaced at that point, so bus subscriptions are made from here.</summary>
        public static event Action Opened;

        /// <summary>Raised after the editor window has been closed.</summary>
        public static event Action Closed;

        [MenuItem("Window/uWED/Map Editor")]
        public static void OpenWindow()
        {
            EditorEntryPoint wnd = GetWindow<EditorEntryPoint>();
            wnd.titleContent = new GUIContent("uWED");
        }

        // Editor-only: relies on the Unity asset database (MapAssetLoader), no standalone equivalent.
        public static void OpenMap(string assetName)
        {
            EditorEventBus.Instance.LoadMap.Raise(new MapAssetLoader(), assetName);
            EditorEventBus.Instance.FitViewToWindow.Raise();
        }

        public static void HighlightObjects(Type mapObjectType, Func<string, int, bool> matcher)
        {
            EditorEventBus.Instance.HighlightObjects.Raise(mapObjectType, matcher);
            
        }

        public static void ClearHighlights()
        {
            EditorEventBus.Instance.ClearHighlights.Raise();
        }

        public void CreateGUI()
        {
            m_bootstrap = new UwedBootstrap(rootVisualElement, Close);
            AssemblyReloadEvents.beforeAssemblyReload += m_bootstrap.SavePrefs;

            IsOpen = true;
            Opened?.Invoke();
        }

        public void OnEnable()
        {
            this.SetAntiAliasing(4);
        }

        public void OnDestroy()
        {
            try
            {
                AssemblyReloadEvents.beforeAssemblyReload -= m_bootstrap.SavePrefs;
            }
            catch (Exception)
            {
                // ignored
            }

            m_bootstrap?.SavePrefs();
            m_bootstrap?.Dispose();

            if (IsOpen)
            {
                IsOpen = false;
                Closed?.Invoke();
            }
        }
    }
}
