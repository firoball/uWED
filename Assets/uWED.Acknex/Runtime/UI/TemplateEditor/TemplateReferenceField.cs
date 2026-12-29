using System;
using System.Collections.Generic;
using UI.Controls;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using BitmapAsset = uWED.Acknex.Runtime.Model.Assets.Bitmap;
using uWED.Acknex.Runtime.Registry;
using uWED.Acknex.Runtime.UI.Manipulator;
using uWED.Runtime.Platform;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>Type-erased access to a TemplateReferenceField, for hosts that build it by reflection.</summary>
    internal interface ITemplateReferenceField
    {
        /// <summary>The referenced Template, or null.</summary>
        TemplateAsset Value { get; }

        /// <summary>Raised when the user picked another Template or cleared the reference.</summary>
        event Action<TemplateAsset> ValueChanged;

        /// <summary>Shows value without raising ValueChanged.</summary>
        void SetValue(TemplateAsset value);

        /// <summary>Removes template from the choices, e.g. the Template being edited, which must not
        /// reference itself. Null lifts the exclusion.</summary>
        void SetExcluded(TemplateAsset template);
    }

    /// <summary>
    /// Field referencing a Template of type T: a search combo over the Templates of T's registry, with a
    /// button clearing the reference beside it. The combo's list can
    /// show a detail row per Template (name, image, info). Templates are chosen, not created, here. Needs
    /// a TemplateRegistry of T in the ServiceLocator; without one the field is disabled and empty.
    /// </summary>
    /// <typeparam name="T">The referenced Template type.</typeparam>
    internal class TemplateReferenceField<T> : VisualElement, ITemplateReferenceField where T : TemplateAsset
    {
        const string FieldClass = "acknex-reference-field";

        readonly TemplateRegistry<T> m_registry;
        readonly List<T> m_choices = new();
        readonly GenericComboBoxField<T> m_combo;
        readonly Button m_clearButton;
        T m_excluded;
        int m_builtVersion = -1;

        /// <inheritdoc/>
        public TemplateAsset Value => m_combo.value;

        /// <inheritdoc/>
        public event Action<TemplateAsset> ValueChanged;

        /// <summary>Creates the field over the registry of T.</summary>
        public TemplateReferenceField()
        {
            ServiceLocator.TryGet(out m_registry);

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
            m_combo.RegisterValueChangedCallback(evt => ValueChanged?.Invoke(evt.newValue));
            Add(m_combo);

            m_clearButton = new Button(() => m_combo.value = null) { text = "✕", tooltip = "Remove the reference" };
            m_clearButton.AddToClassList(AcknexManipulatorStyles.TemplateBarButton);
            Add(m_clearButton);

            if (m_registry == null)
            {
                SetEnabled(false);
                return;
            }

            RebuildChoices();
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                m_registry.ListChanged += OnRegistryChanged;
                m_registry.TemplateChanged += OnTemplateChanged;
                if (m_registry.ListVersion != m_builtVersion)
                    OnRegistryChanged();
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                m_registry.ListChanged -= OnRegistryChanged;
                m_registry.TemplateChanged -= OnTemplateChanged;
            });
        }

        /// <inheritdoc/>
        public void SetValue(TemplateAsset value)
        {
            m_combo.SetValueWithoutNotify(value as T);
        }

        /// <inheritdoc/>
        public void SetExcluded(TemplateAsset template)
        {
            var excluded = template as T;
            if (excluded == m_excluded)
                return;

            m_excluded = excluded;
            OnRegistryChanged();
        }

        void OnRegistryChanged()
        {
            RebuildChoices();
            m_combo.Refresh();
        }

        void OnTemplateChanged(TemplateAsset _) => m_combo.Refresh();

        void RebuildChoices()
        {
            m_choices.Clear();
            if (m_registry == null)
                return;

            m_builtVersion = m_registry.ListVersion;
            foreach (var template in m_registry.Choices)
            {
                if (template != null && template != m_excluded)
                    m_choices.Add(template);
            }
        }

        static VisualElement BuildDetailRow(T template)
        {
            if (template is TextureTemplate texture)
                return TextureReferenceDetailView.BuildDetailRow(texture);
            if (template is BitmapAsset bitmap)
                return BitmapThumbnail.BuildDetailRow(bitmap);

            return new Label(template != null ? template.Name : "-");
        }
    }
}
