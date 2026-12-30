using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.UI.Editing;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// Editor of an Actor's Target: a Kind dropdown, and below it the control that fits the Kind - a
    /// mode dropdown, or a picker over the Template registry of that Kind. Changing the Kind clears
    /// the Template.
    /// </summary>
    internal sealed class ActorTargetField : VisualElement
    {
        readonly DropdownField m_kind;
        readonly EnumField m_mode;
        readonly Dictionary<ActorTargetKind, IAssetReferenceField> m_references = new();
        readonly Dictionary<ActorTargetKind, VisualElement> m_referenceElements = new();
        ActorTargetKind m_currentKind;
        ActorTargetMode m_currentMode;

        /// <summary>Raised with a new Target when the user changes anything.</summary>
        public event Action<ActorTargetRef> ValueChanged;

        public ActorTargetField()
        {
            style.flexDirection = FlexDirection.Column;
            style.flexGrow = 1;

            m_kind = new DropdownField(new List<string>(Enum.GetNames(typeof(ActorTargetKind))), 0);
            m_kind.RegisterValueChangedCallback(evt =>
            {
                m_currentKind = (ActorTargetKind)m_kind.index;
                ShowEditorOf(m_currentKind);
                Emit(null);
            });
            Add(m_kind);

            m_mode = new EnumField(ActorTargetMode.Null);
            m_mode.RegisterValueChangedCallback(evt =>
            {
                m_currentMode = (ActorTargetMode)evt.newValue;
                Emit(null);
            });
            Add(m_mode);

            AddReference<WayTemplate>(ActorTargetKind.Way);
            AddReference<WallTemplate>(ActorTargetKind.Wall);
            AddReference<ThingTemplate>(ActorTargetKind.Thing);
            AddReference<ActorTemplate>(ActorTargetKind.Actor);

            m_currentMode = ActorTargetMode.Null;
            ShowEditorOf(ActorTargetKind.Mode);
        }

        void AddReference<T>(ActorTargetKind kind) where T : TemplateAsset
        {
            var field = new TemplateReferenceField<T>();
            field.ValueChanged += template => Emit(template);
            m_references[kind] = field;
            m_referenceElements[kind] = field;
            Add(field);
        }

        /// <summary>Shows target without raising ValueChanged. No Target is shown as the mode Null.</summary>
        public void SetValue(ActorTargetRef target)
        {
            m_currentKind = target?.Kind ?? ActorTargetKind.Mode;
            m_currentMode = target?.Mode ?? ActorTargetMode.Null;

            m_kind.SetValueWithoutNotify(m_currentKind.ToString());
            m_mode.SetValueWithoutNotify(m_currentMode);
            ShowEditorOf(m_currentKind);

            foreach (var pair in m_references)
                pair.Value.SetValue(pair.Key == m_currentKind ? target?.Template : null);
        }

        void ShowEditorOf(ActorTargetKind kind)
        {
            m_mode.style.display = kind == ActorTargetKind.Mode ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var pair in m_referenceElements)
                pair.Value.style.display = pair.Key == kind ? DisplayStyle.Flex : DisplayStyle.None;

            if (kind != ActorTargetKind.Mode)
            {
                foreach (var pair in m_references)
                    pair.Value.SetValue(null);
            }
        }

        void Emit(TemplateAsset template)
        {
            if (m_currentKind != ActorTargetKind.Mode && template == null && m_references.TryGetValue(m_currentKind, out var field))
                template = field.Value as TemplateAsset;

            ValueChanged?.Invoke(new ActorTargetRef
            {
                Kind = m_currentKind,
                Mode = m_currentMode,
                Template = m_currentKind == ActorTargetKind.Mode ? null : template,
            });
        }
    }
}
