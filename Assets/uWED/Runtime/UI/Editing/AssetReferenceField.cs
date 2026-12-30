using System;
using System.Collections.Generic;
using UI.Controls;
using UnityEngine.UIElements;
using uWED.Runtime.Registry;

namespace uWED.Runtime.UI.Editing
{
    /// <summary>
    /// Field referencing a named asset of type T: a search combo over the assets of a registry, with a
    /// button clearing the reference beside it. The combo's list can show a detail row per asset
    /// (BuildDetailRow). Assets are chosen, not created, here. Without a registry the field is disabled
    /// and empty.
    /// </summary>
    /// <typeparam name="T">The referenced asset type.</typeparam>
    public class AssetReferenceField<T> : VisualElement, IAssetReferenceField where T : NamedAsset
    {
        const string FieldClass = "manip-reference-field";

        readonly NamedAssetRegistry<T> m_registry;
        readonly List<T> m_choices = new();
        readonly GenericComboBoxField<T> m_combo;
        T m_excluded;
        int m_builtVersion = -1;

        Action<NamedAsset> m_assetPicked;

        /// <summary>The button clearing the reference.</summary>
        protected Button ClearButton { get; }

        /// <summary>The referenced asset, or null.</summary>
        public T Value => m_combo.value;

        /// <summary>Raised when the user picked another asset or cleared the reference.</summary>
        public event Action<T> ValueChanged;

        /// <summary>Creates the field over registry.</summary>
        public AssetReferenceField(NamedAssetRegistry<T> registry)
        {
            m_registry = registry;

            AddToClassList(FieldClass);
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.FlexStart;

            m_combo = new GenericComboBoxField<T>
            {
                Choices = m_choices,
                AllowAdd = false,
                AllowDelete = false,
                AllowDetailMode = true,
                DetailViewBuilder = BuildDetailRow,
                VisibleRowCount = 6,
                DetailVisibleRowCount = 3,
            };
            m_combo.style.flexGrow = 1;
            m_combo.RegisterValueChangedCallback(evt =>
            {
                ValueChanged?.Invoke(evt.newValue);
                m_assetPicked?.Invoke(evt.newValue);
            });
            Add(m_combo);

            ClearButton = new Button(() => m_combo.value = null) { text = "✕", tooltip = "Remove the reference" };
            Add(ClearButton);

            if (m_registry == null)
            {
                SetEnabled(false);
                return;
            }

            RebuildChoices();
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                m_registry.ListChanged += OnRegistryChanged;
                m_registry.AssetChanged += OnAssetChanged;
                if (m_registry.ListVersion != m_builtVersion)
                    OnRegistryChanged();
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                m_registry.ListChanged -= OnRegistryChanged;
                m_registry.AssetChanged -= OnAssetChanged;
            });
        }

        /// <summary>Shows value without raising ValueChanged.</summary>
        public void SetValue(T value) => m_combo.SetValueWithoutNotify(value);

        /// <summary>Removes asset from the choices, e.g. the asset being edited, which must not reference
        /// itself. Null lifts the exclusion.</summary>
        public void SetExcluded(T asset)
        {
            if (asset == m_excluded)
                return;

            m_excluded = asset;
            OnRegistryChanged();
        }

        NamedAsset IAssetReferenceField.Value => Value;

        event Action<NamedAsset> IAssetReferenceField.ValueChanged
        {
            add => m_assetPicked += value;
            remove => m_assetPicked -= value;
        }

        void IAssetReferenceField.SetValue(NamedAsset value) => SetValue(value as T);

        void IAssetReferenceField.SetExcluded(NamedAsset asset) => SetExcluded(asset as T);

        /// <summary>The row of asset in the detail list.</summary>
        protected virtual VisualElement BuildDetailRow(T asset) => new Label(asset != null ? asset.Name : "-");

        void OnRegistryChanged()
        {
            RebuildChoices();
            m_combo.Refresh();
        }

        void OnAssetChanged(NamedAsset _) => m_combo.Refresh();

        void RebuildChoices()
        {
            m_choices.Clear();
            if (m_registry == null)
                return;

            m_builtVersion = m_registry.ListVersion;
            foreach (var asset in m_registry.Choices)
            {
                if (asset != null && asset != m_excluded)
                    m_choices.Add(asset);
            }
        }
    }
}
