using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;

namespace uWED.Acknex.Runtime.UI.Manipulator
{
    /// <summary>
    /// Detail row of a Wall, Thing or Actor Template, shown by the Template pickers and the Template list:
    /// the Name on its own top row, below it the Texture thumbnail beside a compact texture-info line, and
    /// the action indicator icon centered against the whole row.
    /// </summary>
    public static class BaseObjectTemplateRow
    {
        /// <summary>Builds the plain list row for template: the Name and the action indicator icon.</summary>
        public static VisualElement BuildCompact(BaseObjectTemplate template)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, height = TemplateIndicatorIcons.ListRowHeight } };
            var nameLabel = new Label(template.Name) { style = { flexGrow = 1, unityTextAlign = UnityEngine.TextAnchor.MiddleLeft } };
            nameLabel.AddToClassList(AcknexManipulatorStyles.PickerTemplateName);
            row.Add(nameLabel);

            if (template.HasActionProperties)
            {
                var icon = TemplateIndicatorIcons.BuildActionIcon(template);
                TemplateIndicatorIcons.FitToListRow(icon);
                row.Add(icon);
            }

            return row;
        }

        /// <summary>Builds the row for template.</summary>
        public static VisualElement Build(BaseObjectTemplate template)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };
            row.AddToClassList(AcknexManipulatorStyles.PickerDetailRow);

            var stack = new VisualElement { style = { flexDirection = FlexDirection.Column, flexGrow = 1 } };

            var nameLabel = new Label(template.Name) { style = { unityTextAlign = UnityEngine.TextAnchor.MiddleLeft } };
            nameLabel.AddToClassList(AcknexManipulatorStyles.PickerTemplateName);
            stack.Add(nameLabel);

            var contentRow = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, marginTop = 2 } };
            contentRow.Add(TextureReferenceDetailView.BuildThumbnail(template.Texture, size: 40));
            var textureInfoLabel = TextureReferenceDetailView.BuildCompactInfoLabel(template.Texture);
            textureInfoLabel.AddToClassList(AcknexManipulatorStyles.PickerTextureInfo);
            textureInfoLabel.style.marginLeft = 6;
            contentRow.Add(textureInfoLabel);
            stack.Add(contentRow);

            row.Add(stack);

            if (template.HasActionProperties)
                row.Add(TemplateIndicatorIcons.BuildActionIcon(template));

            return row;
        }
    }
}
