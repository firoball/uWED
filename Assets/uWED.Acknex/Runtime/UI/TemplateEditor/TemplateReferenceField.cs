using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using BitmapAsset = uWED.Acknex.Runtime.Model.Assets.Bitmap;
using uWED.Acknex.Runtime.Registry;
using uWED.Acknex.Runtime.UI.Manipulator;
using uWED.Runtime.Platform;
using uWED.Runtime.UI.Editing;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// AssetReferenceField over the TemplateRegistry of T in the ServiceLocator, with detail rows showing
    /// image and info of Textures and Bitmaps.
    /// </summary>
    /// <typeparam name="T">The referenced Template type.</typeparam>
    internal class TemplateReferenceField<T> : AssetReferenceField<T> where T : TemplateAsset
    {
        const string FieldClass = "acknex-reference-field";

        /// <summary>Creates the field over the registry of T.</summary>
        public TemplateReferenceField() : base(ServiceLocator.TryGet<TemplateRegistry<T>>(out var registry) ? registry : null)
        {
            AddToClassList(FieldClass);
            ClearButton.AddToClassList(AcknexManipulatorStyles.TemplateBarButton);
        }

        /// <inheritdoc/>
        protected override VisualElement BuildDetailRow(T template)
        {
            if (template is TextureTemplate texture)
                return TextureReferenceDetailView.BuildDetailRow(texture);
            if (template is BitmapAsset bitmap)
                return BitmapThumbnail.BuildDetailRow(bitmap);

            return base.BuildDetailRow(template);
        }
    }
}
