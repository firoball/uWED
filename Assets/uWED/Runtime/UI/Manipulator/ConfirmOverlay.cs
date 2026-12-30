using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace uWED.Runtime.UI.Manipulator
{
    /// <summary>One choice of a ConfirmOverlay: its button label and what choosing it does.</summary>
    public readonly struct ConfirmOption
    {
        /// <summary>Caption of the choice's button.</summary>
        public string Label { get; }

        /// <summary>Called after the overlay closed because this choice was picked. May be null.</summary>
        public Action OnChosen { get; }

        /// <summary>Creates a choice labelled label that runs onChosen when picked.</summary>
        public ConfirmOption(string label, Action onChosen)
        {
            Label = label;
            OnChosen = onChosen;
        }
    }

    /// <summary>
    /// Overlay covering its parent with a message and a row of choice buttons. Show opens it and focuses
    /// the first choice; choosing or Escape closes it and gives the focus back. Until the first Show it
    /// holds OK and Cancel buttons that only close it.
    /// </summary>
    [UxmlElement]
    public partial class ConfirmOverlay : VisualElement
    {
        readonly Label m_message = new Label();
        readonly VisualElement m_buttons = new VisualElement();
        readonly List<VisualElement> m_blocked = new List<VisualElement>();
        VisualElement m_previousFocus;

        /// <summary>True while the overlay is displayed.</summary>
        public bool IsOpen => style.display == DisplayStyle.Flex;

        /// <summary>Focused on closing if the previously focused element can't take the focus.</summary>
        public VisualElement FallbackFocus { get; set; }

        /// <summary>Raised after the overlay closed, before the focus moves back.</summary>
        public event Action Closed;

        /// <summary>Text above the buttons.</summary>
        [UxmlAttribute]
        public string Message { get => m_message.text; set => m_message.text = value ?? string.Empty; }

        /// <summary>Displays or hides the overlay without any focus handling, e.g. to lay it out in
        /// UI Builder.</summary>
        [UxmlAttribute]
        public bool Shown
        {
            get => IsOpen;
            set => style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Creates a closed overlay.</summary>
        public ConfirmOverlay()
        {
            UwedControlStyles.ApplyTo(this);
            AddToClassList("manip-confirm");
            Shown = false;

            var box = new VisualElement();
            box.AddToClassList("manip-confirm-box");
            box.Add(m_message);
            m_buttons.AddToClassList("manip-confirm-buttons");
            box.Add(m_buttons);
            Add(box);
            m_buttons.Add(new Button(Close) { text = "OK" });
            m_buttons.Add(new Button(Close) { text = "Cancel" });

            RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Escape)
                    return;

                Close();
                evt.StopPropagation();
            });
        }

        /// <summary>Sets the elements that are disabled while the overlay is open.</summary>
        public void Block(params VisualElement[] elements)
        {
            m_blocked.Clear();
            m_blocked.AddRange(elements);
        }

        /// <summary>Opens the overlay with message and one button per option. At least one option is
        /// required.</summary>
        public void Show(string message, IReadOnlyList<ConfirmOption> options)
        {
            if (!IsOpen)
                m_previousFocus = panel?.focusController.focusedElement as VisualElement;

            Message = message;
            m_buttons.Clear();
            foreach (var option in options)
            {
                var chosen = option;
                m_buttons.Add(new Button(() =>
                {
                    Close();
                    chosen.OnChosen?.Invoke();
                }) { text = chosen.Label });
            }

            Shown = true;
            foreach (var element in m_blocked)
                element.SetEnabled(false);
            m_buttons[0].Focus();
        }

        /// <summary>Closes the overlay without choosing. Does nothing if it is closed.</summary>
        public void Close()
        {
            if (!IsOpen)
                return;

            Shown = false;
            foreach (var element in m_blocked)
                element.SetEnabled(true);
            Closed?.Invoke();

            if (m_previousFocus != null && m_previousFocus.canGrabFocus)
                m_previousFocus.Focus();
            else
                FallbackFocus?.Focus();
            m_previousFocus = null;
        }
    }
}
