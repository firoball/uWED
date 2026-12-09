using UnityEngine;
using UnityEngine.UIElements;

namespace uWED.Acknex.Runtime.UI.Manipulator
{
    /// <summary>
    /// Loads and caches uWED.Acknex's own Manipulator stylesheet (Resources/AcknexManipulator.uss,
    /// alongside this class) - separate from uWED core's, since these USS classes (Template picker
    /// detail rows, the action-indicator icon) are Acknex-specific and core has no reason to carry
    /// them. Shared by every Acknex-extended Manipulator (Wall/Thing/Actor/Region), loaded once and
    /// applied per instance via ApplyTo.
    /// </summary>
    public static class AcknexManipulatorStyles
    {
        const string ResourcePath = "AcknexManipulator";

        /// <summary>A Template picker's detail-mode row (thumbnail + info + action icon).</summary>
        public const string PickerDetailRow = "acknex-picker-detail-row";
        /// <summary>The info column (Template Name + Texture-info line) next to a detail row's thumbnail.</summary>
        public const string PickerDetailInfo = "acknex-picker-detail-info";
        /// <summary>The Template's own Name label within a detail row's info column - full-weight, to stand
        /// apart from the muted Texture-info line below it (see PickerTextureInfo).</summary>
        public const string PickerTemplateName = "acknex-picker-template-name";
        /// <summary>The compact Texture Name/Size/Scale line within a detail row's info column - muted, so
        /// it doesn't compete with the Template's own Name above it (see PickerTemplateName).</summary>
        public const string PickerTextureInfo = "acknex-picker-texture-info";
        /// <summary>The action-indicator icon shown when a Template has a WDL callback set.</summary>
        public const string PickerActionIcon = "acknex-picker-action-icon";
        /// <summary>The stacked-indicator icon shown when a Region Template has Below assigned.</summary>
        public const string PickerStackedIcon = "acknex-picker-stacked-icon";
        /// <summary>Horizontal container for a detail row's indicator icons - grows rightward as more apply.</summary>
        public const string PickerIconRow = "acknex-picker-icon-row";

        /// <summary>Row of per-field Template-default hints below an instance-value field.</summary>
        public const string DefaultsRow = "acknex-defaults-row";
        /// <summary>One Template-default hint within a DefaultsRow.</summary>
        public const string DefaultsHint = "acknex-defaults-hint";
        /// <summary>Button resetting instance values to the defaults their Template presets.</summary>
        public const string DefaultsResetButton = "acknex-defaults-reset-button";

        /// <summary>Header box of a Template tab (usage text, note, Edit/Apply/Discard buttons).</summary>
        public const string TemplateBar = "acknex-template-bar";
        /// <summary>Row of a TemplateBar holding the name/usage text and the buttons beside it.</summary>
        public const string TemplateBarHeader = "acknex-template-bar-header";
        /// <summary>"name · used by N ..." text of a TemplateBar.</summary>
        public const string TemplateBarUsage = "acknex-template-bar-usage";
        /// <summary>Muted note line of a TemplateBar.</summary>
        public const string TemplateBarNote = "acknex-template-bar-note";
        /// <summary>Row holding the buttons of a TemplateBar.</summary>
        public const string TemplateBarButtons = "acknex-template-bar-buttons";
        /// <summary>A button of a TemplateBar.</summary>
        public const string TemplateBarButton = "acknex-template-bar-button";
        /// <summary>Modifier of a TemplateBarButton that marks a toggled-on state (pressed look).</summary>
        public const string TemplateBarButtonActive = "acknex-template-bar-button--active";

        /// <summary>Panel of the Template window, wider than a Manipulator panel.</summary>
        public const string TemplateWindowPanel = "acknex-template-window";
        /// <summary>Split view of the Template window holding the list and the editor.</summary>
        public const string TemplateWindowSplit = "acknex-template-window-split";
        /// <summary>Pane of the Template window's split view.</summary>
        public const string TemplateWindowPane = "acknex-template-window-pane";
        /// <summary>Title of the Template window's detail side.</summary>
        public const string TemplateTitle = "acknex-template-title";
        /// <summary>Detail side of the Template window (Name row, note, step bar, tabs).</summary>
        public const string TemplateDetail = "acknex-template-detail";
        /// <summary>Row of the Template window holding a text field and its button.</summary>
        public const string TemplateFieldRow = "acknex-template-field-row";
        /// <summary>Modifier of a Template row whose Template no instance in the open map uses.</summary>
        public const string TemplateRowUnused = "acknex-template-row-unused";
        /// <summary>Status line of the Template window.</summary>
        public const string TemplateWindowStatus = "acknex-template-window-status";
        /// <summary>Overlay covering the Template window content while a confirmation is shown.</summary>
        public const string TemplateConfirm = "acknex-template-confirm";
        /// <summary>Box with the message and buttons of a TemplateConfirm overlay.</summary>
        public const string TemplateConfirmBox = "acknex-template-confirm-box";
        /// <summary>Button row of a TemplateConfirmBox.</summary>
        public const string TemplateConfirmButtons = "acknex-template-confirm-buttons";

        static StyleSheet s_styleSheet;

        /// <summary>Adds this stylesheet to target's styleSheets, loading and caching it from Resources on
        /// first use. Safe to call once per Manipulator instance - re-adding the same cached StyleSheet is
        /// explicitly guarded against.</summary>
        public static void ApplyTo(VisualElement target)
        {
            s_styleSheet ??= Resources.Load<StyleSheet>(ResourcePath);
            if (s_styleSheet == null)
            {
                Debug.LogWarning($"AcknexManipulatorStyles: could not load '{ResourcePath}' from a Resources folder.");
                return;
            }

            if (!target.styleSheets.Contains(s_styleSheet))
                target.styleSheets.Add(s_styleSheet);
        }
    }
}
