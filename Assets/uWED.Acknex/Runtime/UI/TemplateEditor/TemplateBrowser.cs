using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Acknex.Runtime.Registry;
using uWED.Acknex.Runtime.UI.Manipulator;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// A filterable list of the Templates of one registry. The text field filters the list by name prefix
    /// and gives the name for a new Template; "New" requests a new empty Template under that name. The list
    /// shows the Templates as rows built by the owner, and selects on click and on arrow keys. Left and
    /// Right in the list return to the filter field. Creating is left to the owner, which refreshes the
    /// browser afterwards.
    /// </summary>
    /// <typeparam name="T">The Template type.</typeparam>
    internal class TemplateBrowser<T> : VisualElement where T : TemplateAsset
    {
        const string BarClass = "acknex-template-browser-bar";
        const string ButtonClass = "acknex-template-browser-button";

        readonly TemplateRegistry<T> m_registry;
        readonly List<T> m_shown = new();
        readonly TextField m_filter;
        readonly Button m_addButton;
        readonly ListView m_list;

        T m_selected;
        bool m_syncingSelection;

        /// <summary>The selected Template, or null.</summary>
        public T Selected => m_selected;

        /// <summary>Raised with the Template the user selected (null if the selection was cleared).</summary>
        public event Action<T> SelectionChanged;

        /// <summary>Raised with the sanitized name when the user presses "New".</summary>
        public event Action<string> AddRequested;

        /// <summary>Builds the browser for registry. rowBuilder builds the row of a Template.</summary>
        public TemplateBrowser(TemplateRegistry<T> registry, Func<T, VisualElement> rowBuilder)
        {
            m_registry = registry;
            style.flexGrow = 1;
            style.minHeight = 0;

            var bar = new VisualElement();
            bar.AddToClassList(BarClass);

            m_filter = new TextField { tooltip = "Filter by name. To create a Template, type its name and press New" };
            m_filter.style.flexGrow = 1;
            m_filter.RegisterValueChangedCallback(OnFilterChanged);
            m_filter.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.DownArrow)
                    return;

                m_list.Focus();
                evt.StopPropagation();
            }, TrickleDown.TrickleDown);
            bar.Add(m_filter);

            m_addButton = new Button(OnAddClicked) { text = "New", tooltip = "Create a new empty Template with the typed name" };
            m_addButton.AddToClassList(ButtonClass);
            bar.Add(m_addButton);

            Add(bar);

            m_list = new ListView
            {
                itemsSource = m_shown,
                selectionType = SelectionType.Single,
                virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight,
                makeItem = () => new VisualElement(),
                bindItem = (element, index) =>
                {
                    element.Clear();
                    if (index < m_shown.Count)
                        element.Add(rowBuilder(m_shown[index]));
                },
                style = { flexGrow = 1, minHeight = 0 },
            };
            m_list.selectionChanged += OnListSelectionChanged;
            m_list.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.LeftArrow && evt.keyCode != KeyCode.RightArrow)
                    return;

                m_filter.schedule.Execute(() =>
                {
                    m_filter.Focus();
                    m_filter.SelectAll();
                });
                evt.StopPropagation();
            }, TrickleDown.TrickleDown);
            Add(m_list);

            UpdateButtons();
        }

        /// <summary>Rebuilds the list from the registry with the current filter and keeps the selection if
        /// it is still listed. Does not raise SelectionChanged.</summary>
        public void Refresh()
        {
            m_shown.Clear();
            string prefix = m_filter.value ?? string.Empty;
            foreach (var template in m_registry.Choices)
            {
                if (template != null && template.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    m_shown.Add(template);
            }

            m_list.Rebuild();
            SelectInList(m_selected);
            UpdateButtons();
        }

        /// <summary>Selects template (clearing the filter if it hides it) and scrolls it into view. Does
        /// not raise SelectionChanged. Null clears the selection.</summary>
        public void Select(T template)
        {
            m_selected = template;
            if (template != null && !m_shown.Contains(template))
                m_filter.SetValueWithoutNotify(string.Empty);

            Refresh();
        }

        /// <summary>Empties the filter field.</summary>
        public void ClearFilter()
        {
            m_filter.SetValueWithoutNotify(string.Empty);
            Refresh();
        }

        /// <summary>Re-evaluates whether "New" is enabled.</summary>
        public void UpdateButtons()
        {
            string name = NameSanitizer.Sanitize(m_filter.value);
            m_addButton.SetEnabled(!string.IsNullOrEmpty(name) && !m_registry.ByName.ContainsKey(name));
        }

        void SelectInList(T template)
        {
            m_syncingSelection = true;
            int index = template != null ? m_shown.IndexOf(template) : -1;
            if (index >= 0)
            {
                m_list.SetSelectionWithoutNotify(new[] { index });
                m_list.ScrollToItem(index);
            }
            else
            {
                m_list.ClearSelection();
            }

            m_syncingSelection = false;
        }

        void OnListSelectionChanged(IEnumerable<object> selection)
        {
            if (m_syncingSelection)
                return;

            m_selected = m_list.selectedItem as T;
            UpdateButtons();
            SelectionChanged?.Invoke(m_selected);
        }

        void OnFilterChanged(ChangeEvent<string> evt)
        {
            string sanitized = NameSanitizer.Sanitize(evt.newValue);
            if (sanitized != evt.newValue)
                m_filter.SetValueWithoutNotify(sanitized);

            Refresh();
        }

        void OnAddClicked()
        {
            string name = NameSanitizer.Sanitize(m_filter.value);
            if (!string.IsNullOrEmpty(name))
                AddRequested?.Invoke(name);
        }
    }
}
