using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;

namespace uWED.Acknex.Runtime.UI.Manipulator
{
    /// <summary>
    /// Detail row of a Region Template, shown by the Template picker and the Template list: the Name on
    /// its own top row, below it the Floor and Ceiling thumbnails side by side followed by their compact
    /// info lines (each prefixed "Floor"/"Ceil", with the Template's default height), and the indicator
    /// icons centered against the whole row.
    /// </summary>
    public static class RegionTemplateRow
    {
        /// <summary>Builds the plain list row for template: the Name and the indicator icons.</summary>
        public static VisualElement BuildCompact(RegionTemplate template)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, height = TemplateIndicatorIcons.ListRowHeight } };
            var nameLabel = new Label(template.Name) { style = { flexGrow = 1, unityTextAlign = UnityEngine.TextAnchor.MiddleLeft } };
            nameLabel.AddToClassList(AcknexManipulatorStyles.PickerTemplateName);
            row.Add(nameLabel);

            var icons = BuildIndicatorIcons(template);
            if (icons != null)
            {
                foreach (var child in icons.Children())
                {
                    if (!(child is Label icon))
                        continue;

                    TemplateIndicatorIcons.FitToListRow(icon);
                    if (icon.ClassListContains(AcknexManipulatorStyles.PickerStackedIcon))
                        icon.style.fontSize = 22;
                }
                row.Add(icons);
            }

            return row;
        }

        /// <summary>Builds the row for template. The heights shown are the Template's own defaults, not the
        /// values of any individual Region.</summary>
        public static VisualElement Build(RegionTemplate template)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };
            row.AddToClassList(AcknexManipulatorStyles.PickerDetailRow);

            var stack = new VisualElement { style = { flexDirection = FlexDirection.Column, flexGrow = 1 } };

            var nameLabel = new Label(template.Name) { style = { unityTextAlign = UnityEngine.TextAnchor.MiddleLeft } };
            nameLabel.AddToClassList(AcknexManipulatorStyles.PickerTemplateName);
            stack.Add(nameLabel);

            var contentRow = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, marginTop = 2 } };
            contentRow.Add(TextureReferenceDetailView.BuildThumbnail(template.Floor_tex, size: 40));
            contentRow.Add(TextureReferenceDetailView.BuildThumbnail(template.Ceil_tex, size: 40));

            var statColumn = new VisualElement { style = { flexDirection = FlexDirection.Column, marginLeft = 6 } };
            var floorInfoLabel = TextureReferenceDetailView.BuildCompactInfoLabel("Floor", template.Floor_tex, $"Default Hgt {template.Floor_hgt:0.###}");
            floorInfoLabel.AddToClassList(AcknexManipulatorStyles.PickerTextureInfo);
            statColumn.Add(floorInfoLabel);
            var ceilInfoLabel = TextureReferenceDetailView.BuildCompactInfoLabel("Ceil", template.Ceil_tex, $"Default Hgt {template.Ceil_hgt:0.###}");
            ceilInfoLabel.AddToClassList(AcknexManipulatorStyles.PickerTextureInfo);
            statColumn.Add(ceilInfoLabel);
            contentRow.Add(statColumn);

            stack.Add(contentRow);
            row.Add(stack);

            var icons = BuildIndicatorIcons(template);
            if (icons != null)
                row.Add(icons);

            return row;
        }

        /// <summary>Horizontal icon list: lightning when any WDL callback is set, stacked when Below is
        /// assigned. Null when neither applies.</summary>
        static VisualElement BuildIndicatorIcons(RegionTemplate template)
        {
            if (!template.HasActionProperties && !template.IsStacked)
                return null;

            var icons = new VisualElement();
            icons.AddToClassList(AcknexManipulatorStyles.PickerIconRow);

            if (template.HasActionProperties)
                icons.Add(TemplateIndicatorIcons.BuildActionIcon(template));
            if (template.IsStacked)
                icons.Add(TemplateIndicatorIcons.BuildIcon("≡", AcknexManipulatorStyles.PickerStackedIcon, $"Stacked: Below is '{template.Below.Name}'"));

            return icons;
        }
    }
}
