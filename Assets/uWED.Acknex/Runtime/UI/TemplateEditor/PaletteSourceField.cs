using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Assets;
using uWED.Acknex.Runtime.Registry;
using uWED.Runtime.Platform;
using uWED.Runtime.Registry;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// Choice of where a bitmap takes its colors from: the active palette, the palette of its own file, or
    /// one of the Palette assets. The list follows the Palette registry.
    /// </summary>
    internal sealed class PaletteSourceField : VisualElement
    {
        const string DefaultCaption = "(default)";
        const string OwnCaption = "Own";

        readonly DropdownField m_dropdown = new DropdownField();
        readonly List<string> m_values = new List<string>();
        NamedAssetRegistry<Palette> m_registry;
        string m_value = string.Empty;
        bool m_updating;

        /// <summary>Raised when the user picks a source; "" is the default, BitmapPaletteSource.Own the file's own palette.</summary>
        public event Action<string> ValueChanged;

        public PaletteSourceField()
        {
            m_dropdown.style.flexGrow = 1;
            m_dropdown.RegisterValueChangedCallback(_ =>
            {
                if (m_updating)
                    return;

                int index = m_dropdown.index;
                if (index < 0 || index >= m_values.Count)
                    return;

                m_value = m_values[index];
                ValueChanged?.Invoke(m_value);
            });
            Add(m_dropdown);

            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                if (ServiceLocator.TryGet<MediaRegistries>(out var registries))
                {
                    m_registry = registries.Palettes;
                    m_registry.ListChanged += Rebuild;
                }
                Rebuild();
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (m_registry != null)
                    m_registry.ListChanged -= Rebuild;
                m_registry = null;
            });
        }

        /// <summary>Shows value without raising ValueChanged.</summary>
        public void SetValue(string value)
        {
            m_value = value ?? string.Empty;
            Rebuild();
        }

        void Rebuild()
        {
            var captions = new List<string> { DefaultCaption, OwnCaption };
            m_values.Clear();
            m_values.Add(string.Empty);
            m_values.Add(BitmapPaletteSource.Own);

            if (m_registry != null)
            {
                foreach (var palette in m_registry.Choices)
                {
                    if (palette == null)
                        continue;
                    captions.Add(palette.Name);
                    m_values.Add(palette.Name);
                }
            }

            if (m_value.Length > 0 && !m_values.Contains(m_value))
            {
                captions.Add(m_value + " (missing)");
                m_values.Add(m_value);
            }

            m_updating = true;
            m_dropdown.choices = captions;
            m_dropdown.index = Math.Max(0, m_values.IndexOf(m_value));
            m_updating = false;
        }
    }
}
