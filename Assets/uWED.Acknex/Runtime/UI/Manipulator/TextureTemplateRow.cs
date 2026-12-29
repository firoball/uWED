using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;

namespace uWED.Acknex.Runtime.UI.Manipulator
{
    /// <summary>
    /// Plain list row of a Texture Template: the Name, and indicator icons for an animated Texture
    /// (more than one cycle) and a Texture with several sides.
    /// </summary>
    public static class TextureTemplateRow
    {
        static readonly Color s_animatedColor = new Color(1f, 0.6f, 0.2f);
        static readonly Color s_sidesColor = new Color(0.45f, 0.85f, 0.5f);

        /// <summary>Builds the row for template.</summary>
        public static VisualElement BuildCompact(TextureTemplate template)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, height = TemplateIndicatorIcons.ListRowHeight } };
            var nameLabel = new Label(template.Name) { style = { flexGrow = 1, unityTextAlign = TextAnchor.MiddleLeft } };
            nameLabel.AddToClassList(AcknexManipulatorStyles.PickerTemplateName);
            row.Add(nameLabel);

            if (template.Sides > 1)
                row.Add(BuildIcon("\u25EB", s_sidesColor, $"{template.Sides} sides"));
            if (template.Cycles > 1)
                row.Add(BuildIcon("\u25B6", s_animatedColor, $"Animated: {template.Cycles} cycles"));

            return row;
        }

        static Label BuildIcon(string glyph, Color color, string tooltip)
        {
            var icon = TemplateIndicatorIcons.BuildIcon(glyph, AcknexManipulatorStyles.PickerIconRow, tooltip);
            icon.RemoveFromClassList(AcknexManipulatorStyles.PickerIconRow);
            icon.style.color = color;
            icon.style.marginLeft = 6;
            TemplateIndicatorIcons.FitToListRow(icon);
            return icon;
        }
    }
}
