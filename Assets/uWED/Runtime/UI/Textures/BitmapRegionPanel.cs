using System;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.Platform;

namespace uWED.Runtime.UI.Textures
{
    /// <summary>
    /// A BitmapRegionView below a toolbar with zoom display, Fit, Region, 1:1, Reload, a helper grid and
    /// power-of-two snapping. Grid and snapping settings are saved under PrefsKey. The host sets the
    /// texture and region on View and loads the image again on ReloadRequested.
    /// </summary>
    [UxmlElement]
    public sealed partial class BitmapRegionPanel : VisualElement
    {
        const float ViewHeight = 280f;
        const int DefaultGridSize = 64;

        readonly Label m_zoom = new Label();
        readonly VisualElement m_bar = new VisualElement();
        readonly Button m_regionButton;
        readonly Toggle m_grid = new Toggle { text = "Grid" };
        readonly IntegerField m_gridSize = new IntegerField { isDelayed = true };
        readonly Toggle m_pow2 = new Toggle { text = "Pow2", tooltip = "Snap the size of the region to powers of two while dragging" };
        string m_prefsKey = "uWED::BitmapRegionPanel";
        bool m_showRegion = true;

        /// <summary>The view below the toolbar.</summary>
        public BitmapRegionView View { get; } = new BitmapRegionView();

        /// <summary>Raised when "Reload" is pressed.</summary>
        public event Action ReloadRequested;

        /// <summary>Prefix of the preference keys of the toolbar settings.</summary>
        [UxmlAttribute]
        public string PrefsKey
        {
            get => m_prefsKey;
            set
            {
                m_prefsKey = value;
                LoadSettings();
            }
        }

        /// <summary>Whether the region is marked and the tools acting on it are offered.</summary>
        [UxmlAttribute]
        public bool ShowRegion
        {
            get => m_showRegion;
            set
            {
                m_showRegion = value;
                m_regionButton.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                m_pow2.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                View.SetRegionVisible(value);
            }
        }

        public BitmapRegionPanel()
        {
            m_bar.style.flexDirection = FlexDirection.Row;
            m_bar.style.flexWrap = Wrap.Wrap;
            m_bar.style.alignItems = Align.Center;
            m_bar.style.marginBottom = 2;

            m_zoom.text = "100%";
            m_zoom.style.marginRight = 12;
            m_bar.Add(m_zoom);
            m_bar.Add(new Button(() => View.Fit()) { text = "Fit" });
            m_regionButton = new Button(() => View.FitRegion()) { text = "Region" };
            m_bar.Add(m_regionButton);
            m_bar.Add(new Button(() => View.SetZoom(1f)) { text = "1:1" });
            var reload = new Button(() => ReloadRequested?.Invoke()) { text = "Reload" };
            reload.style.marginRight = 12;
            m_bar.Add(reload);

            m_grid.RegisterValueChangedCallback(evt =>
            {
                SetBool("grid", evt.newValue);
                ApplyGrid();
            });
            m_bar.Add(m_grid);
            m_gridSize.style.width = 44;
            m_gridSize.style.marginRight = 12;
            m_gridSize.RegisterValueChangedCallback(evt =>
            {
                int size = Mathf.Max(1, evt.newValue);
                m_gridSize.SetValueWithoutNotify(size);
                SetFloat("gridSize", size);
                ApplyGrid();
            });
            m_bar.Add(m_gridSize);

            m_pow2.RegisterValueChangedCallback(evt =>
            {
                SetBool("pow2", evt.newValue);
                View.SnapPow2 = evt.newValue;
            });
            m_bar.Add(m_pow2);
            Add(m_bar);

            View.style.height = ViewHeight;
            View.ZoomChanged += () => m_zoom.text = $"{View.Zoom * 100f:0}%";
            Add(View);

            LoadSettings();
        }

        /// <summary>Appends item to the toolbar.</summary>
        public void AddToolbarItem(VisualElement item) => m_bar.Add(item);

        void LoadSettings()
        {
            m_grid.SetValueWithoutNotify(GetBool("grid", false));
            m_gridSize.SetValueWithoutNotify(Mathf.Max(1, (int)GetFloat("gridSize", DefaultGridSize)));
            m_pow2.SetValueWithoutNotify(GetBool("pow2", false));
            View.SnapPow2 = m_pow2.value;
            ApplyGrid();
        }

        void ApplyGrid() => View.GridSize = m_grid.value ? m_gridSize.value : 0;

        string Key(string name) => $"{m_prefsKey}::{name}";

        bool GetBool(string name, bool fallback) => ServiceLocator.TryGet<IPrefsProvider>(out var prefs) ? prefs.GetBool(Key(name), fallback) : fallback;

        float GetFloat(string name, float fallback) => ServiceLocator.TryGet<IPrefsProvider>(out var prefs) ? prefs.GetFloat(Key(name), fallback) : fallback;

        void SetBool(string name, bool value)
        {
            if (ServiceLocator.TryGet<IPrefsProvider>(out var prefs))
                prefs.SetBool(Key(name), value);
        }

        void SetFloat(string name, float value)
        {
            if (ServiceLocator.TryGet<IPrefsProvider>(out var prefs))
                prefs.SetFloat(Key(name), value);
        }
    }
}
