using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.UI.TemplateEditor;
using uWED.Runtime.Editing;
using uWED.Runtime.UI.Editing;
using uWED.Runtime.UI.Manipulator;

namespace uWED.Acknex.Runtime.UI.Manipulator
{
    /// <summary>One Manipulator tab showing a group of a Template's properties in a
    /// TemplatePropertyPanel. Besides Edit its bar offers "Clone &amp; Edit", for changing only the selected
    /// instance.</summary>
    public class TemplateTab : EditTab
    {
        readonly TemplatePropertyPanel m_panel;

        /// <summary>Raised when "Clone &amp; Edit" is pressed. The host creates the copy and starts editing
        /// it.</summary>
        public event Action CloneRequested;

        /// <summary>Creates a tab titled like group showing its properties of templateType.</summary>
        public TemplateTab(Type templateType, TemplatePropertyGroup group)
            : base(group.Title, new TemplatePropertyPanel(templateType, group))
        {
            m_panel = (TemplatePropertyPanel)Content;
            Bar.Note = "Changes apply to all instances. Use Clone & Edit to change only this one.";
            Bar.AddStartAction("Clone & Edit", () => CloneRequested?.Invoke());
        }

        /// <summary>The steppers of the tab's int properties (see TemplatePropertyPanel.IntegerSteppers).</summary>
        public IReadOnlyList<NumberStepperField> IntegerSteppers => m_panel.IntegerSteppers;

        /// <summary>Sets the step of the tab's float fields (see TemplatePropertyPanel.SetStep).</summary>
        public override void SetStep(float step) => m_panel.SetStep(step);

        /// <summary>Reloads the tab's fields from the bound Template.</summary>
        public override void Refresh() => m_panel.Refresh();

        /// <inheritdoc/>
        protected override void BindContent(IEditSession session) => m_panel.Bind((TemplateEditSession)session);
    }
}
