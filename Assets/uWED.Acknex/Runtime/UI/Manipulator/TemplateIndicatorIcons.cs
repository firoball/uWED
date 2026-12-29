using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;

namespace uWED.Acknex.Runtime.UI.Manipulator
{
    /// <summary>
    /// Indicator icons shown on a Template picker's detail row (action callbacks, stacked Region).
    /// Shared by the Wall, Region and Thing/Actor pickers.
    /// </summary>
    public static class TemplateIndicatorIcons
    {
        /// <summary>Lightning icon for a Template with at least one callback set; its tooltip lists the
        /// populated callback properties (see MapObjectTemplate.PopulatedActionProperties).</summary>
        public static Label BuildActionIcon(MapObjectTemplate template)
        {
            string tooltip = "WDL action callbacks set:\n" + string.Join("\n", template.PopulatedActionProperties);
            return BuildIcon("⚡", AcknexManipulatorStyles.PickerActionIcon, tooltip);
        }

        /// <summary>Row height of a plain list entry, the same with or without icons.</summary>
        public const float ListRowHeight = 22f;

        /// <summary>Sizes icon to fit a plain list row, so an entry with icons is as high as one without.</summary>
        public static void FitToListRow(Label icon)
        {
            icon.style.fontSize = 14;
            icon.style.height = ListRowHeight;
            icon.style.overflow = Overflow.Hidden;
            icon.style.marginTop = 0;
            icon.style.marginBottom = 0;
            icon.style.paddingTop = 0;
            icon.style.paddingBottom = 0;
        }

        /// <summary>Glyph label with the given USS class and tooltip. Explicit alignSelf/unityTextAlign,
        /// rather than relying on the parent's alignItems, keeps the glyph centered regardless of how tall
        /// its container ends up next to a Name label's shorter line height.</summary>
        public static Label BuildIcon(string glyph, string className, string tooltip)
        {
            var icon = new Label(glyph) { style = { alignSelf = Align.Center, unityTextAlign = TextAnchor.MiddleCenter } };
            icon.AddToClassList(className);
            icon.tooltip = tooltip;
            return icon;
        }
    }
}
