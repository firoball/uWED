using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.UI.Manipulator;
using uWED.Runtime.UI.Textures;

namespace uWED.Acknex.Runtime.UI.Manipulator
{
    /// <summary>
    /// Display of a referenced TextureTemplate, shared by every Template picker's DetailViewBuilder, the
    /// Template list rows, the Texture reference fields and the Manipulators' texture slots. Everything is
    /// drawn from the TextureTemplate itself: its current image (animated by the Template), name, size and
    /// scale. Pure UnityEngine.UIElements, no UnityEditor dependency.
    /// </summary>
    public static class TextureReferenceDetailView
    {
        const string EmptyLabelClass = "manip-texture-preview-label";

        static readonly ConditionalWeakTable<VisualElement, TextureDisplayBinding> s_slotBindings = new();

        /// <summary>Square image box of texture, sized to size pixels; it shows "No preview" for a null
        /// texture or one without an image.</summary>
        public static VisualElement BuildThumbnail(TextureTemplate texture, float size = 64)
        {
            var view = new TemplateTextureView(size);
            view.Show(texture);
            return view;
        }

        /// <summary>Texture name, size and scale on one line, "-" for a null texture. Meant to carry a
        /// muted style wherever it sits next to another Name of its own, so the two read as a Template's
        /// Name and its Texture's info.</summary>
        public static Label BuildCompactInfoLabel(TextureTemplate texture) => new TextureInfoLabel(texture);

        /// <summary>Same as BuildCompactInfoLabel(TextureTemplate), with a short label ("Floor"/"Ceil")
        /// prepended - for a detail row that shows more than one Texture at once. suffix, if given, is
        /// appended as one more "·"-separated segment.</summary>
        public static Label BuildCompactInfoLabel(string prefix, TextureTemplate texture, string suffix = null)
            => new TextureInfoLabel(texture, prefix, suffix);

        /// <summary>Row of a Texture in a list or picker: the name above, the image beside the info line.</summary>
        public static VisualElement BuildDetailRow(TextureTemplate texture)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, flexGrow = 1 } };
            row.AddToClassList(AcknexManipulatorStyles.PickerDetailRow);

            var stack = new VisualElement { style = { flexDirection = FlexDirection.Column, flexGrow = 1 } };
            row.Add(stack);

            var name = new Label(texture != null ? texture.Name : "-") { style = { unityTextAlign = TextAnchor.MiddleLeft } };
            name.AddToClassList(AcknexManipulatorStyles.PickerTemplateName);
            stack.Add(name);

            var content = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, marginTop = 2 } };
            content.Add(BuildThumbnail(texture, size: 40));

            var info = BuildCompactInfoLabel(texture);
            info.AddToClassList(AcknexManipulatorStyles.PickerTextureInfo);
            info.style.marginLeft = 6;
            content.Add(info);
            stack.Add(content);
            return row;
        }

        /// <summary>Shows texture in a Manipulator's texture slot: its image, name and scale. A null
        /// texture shows the slot's empty state.</summary>
        public static void ShowInSlot(NameTextureSlot slot, TextureTemplate texture)
        {
            if (!s_slotBindings.TryGetValue(slot.TexturePreview, out var binding))
            {
                var emptyLabel = slot.TexturePreview.Q<Label>(className: EmptyLabelClass);
                binding = new TextureDisplayBinding(slot.TexturePreview, emptyLabel);
                s_slotBindings.Add(slot.TexturePreview, binding);
            }

            binding.Show(texture);
            slot.TextureNameValue.text = texture != null ? texture.Name : "-";
            slot.ScaleValue.text = texture != null
                ? $"Scale X/Y: {texture.Scale_x:0.###} / {texture.Scale_y:0.###}"
                : "Scale X/Y: -";
        }
    }
}
