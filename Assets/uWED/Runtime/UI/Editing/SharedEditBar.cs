using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using uWED.Runtime.Editing;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Runtime.UI.Editing
{
    /// <summary>
    /// Header for editing a shared asset: a title, an optional note and buttons that guard editing. "Edit"
    /// starts the session; while editing the bar offers Apply (enabled once a field changed) and Discard.
    /// Hosts add further ways to start editing with AddStartAction.
    /// </summary>
    [UxmlElement]
    public partial class SharedEditBar : VisualElement
    {
        /// <summary>Style class of the element holding the buttons.</summary>
        public const string ButtonRowClass = "manip-edit-bar-buttons";

        readonly Label m_title = new Label();
        readonly Label m_note = new Label();
        readonly VisualElement m_buttons = new VisualElement();
        readonly List<Button> m_startActions = new List<Button>();
        readonly Button m_edit;
        readonly Button m_apply;
        readonly Button m_discard;
        IEditSession m_session;

        /// <summary>Text beside the buttons.</summary>
        [UxmlAttribute]
        public string Title { get => m_title.text; set => m_title.text = value ?? string.Empty; }

        /// <summary>Text below the title.</summary>
        [UxmlAttribute]
        public string Note
        {
            get => m_note.text;
            set
            {
                m_note.text = value ?? string.Empty;
                m_note.EnableInClassList("manip-edit-bar-note--empty", m_note.text.Length == 0);
            }
        }

        /// <summary>Creates a bar without a session; call Bind to attach one.</summary>
        public SharedEditBar()
        {
            UwedControlStyles.ApplyTo(this);
            AddToClassList("manip-edit-bar");

            var header = new VisualElement();
            header.AddToClassList("manip-edit-bar-header");

            m_title.AddToClassList("manip-edit-bar-title");
            header.Add(m_title);

            m_buttons.AddToClassList(ButtonRowClass);
            m_edit = BuildButton("Edit", () => m_session?.BeginEdit());
            m_apply = BuildButton("Apply", () => m_session?.Apply());
            m_discard = BuildButton("Discard", () => m_session?.Discard());
            header.Add(m_buttons);
            Add(header);

            m_note.AddToClassList("manip-edit-bar-note");
            Note = string.Empty;
            Add(m_note);

            UpdateButtons();
        }

        /// <summary>Adds a button before "Edit" that, like it, is offered while not editing.</summary>
        public void AddStartAction(string text, Action onClick)
        {
            var button = BuildButton(text, onClick);
            button.PlaceBehind(m_edit);
            m_startActions.Add(button);
            UpdateButtons();
        }

        /// <summary>Shows title and drives session; null disables the buttons.</summary>
        public void Bind(IEditSession session, string title)
        {
            if (m_session != null)
            {
                m_session.StateChanged -= UpdateButtons;
                m_session.Edited -= UpdateButtons;
            }

            m_session = session;
            Title = title;

            if (m_session != null)
            {
                m_session.StateChanged += UpdateButtons;
                m_session.Edited += UpdateButtons;
            }

            UpdateButtons();
        }

        void UpdateButtons()
        {
            bool hasSession = m_session != null;
            bool editing = hasSession && m_session.IsEditing;

            foreach (var button in m_startActions)
            {
                button.style.display = editing ? DisplayStyle.None : DisplayStyle.Flex;
                button.SetEnabled(hasSession);
            }

            m_edit.style.display = editing ? DisplayStyle.None : DisplayStyle.Flex;
            m_edit.SetEnabled(hasSession);
            m_apply.style.display = editing ? DisplayStyle.Flex : DisplayStyle.None;
            m_apply.SetEnabled(editing && m_session.IsDirty);
            m_discard.style.display = editing ? DisplayStyle.Flex : DisplayStyle.None;
        }

        Button BuildButton(string text, Action onClick)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("manip-edit-bar-button");
            m_buttons.Add(button);
            return button;
        }
    }
}
