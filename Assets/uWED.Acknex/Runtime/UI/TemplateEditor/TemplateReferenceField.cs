using System;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using BitmapAsset = uWED.Acknex.Runtime.Model.Assets.Bitmap;
using uWED.Acknex.Runtime.Registry;
using uWED.Acknex.Runtime.UI.Manipulator;
using uWED.Runtime.Platform;
using uWED.Runtime.UI.Editing;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>Type-erased access to a TemplateReferenceField, for hosts that build it by reflection.</summary>
    internal interface ITemplateReferenceField
    {
        /// <summary>The referenced Template, or null.</summary>
        TemplateAsset Value { get; }

        /// <summary>Raised when the user picked another Template or cleared the reference.</summary>
        event Action<TemplateAsset> ValueChanged;

        /// <summary>Shows value without raising ValueChanged.</summary>
        void SetValue(TemplateAsset value);

        /// <summary>Removes template from the choices, e.g. the Template being edited, which must not
        /// reference itself. Null lifts the exclusion.</summary>
        void SetExcluded(TemplateAsset template);
    }

    /// <summary>
    /// AssetReferenceField over the TemplateRegistry of T in the ServiceLocator, with detail rows showing
    /// image and info of Textures and Bitmaps.
    /// </summary>
    /// <typeparam name="T">The referenced Template type.</typeparam>
    internal class TemplateReferenceField<T> : AssetReferenceField<T>, ITemplateReferenceField where T : TemplateAsset
    {
        const string FieldClass = "acknex-reference-field";

        TemplateAsset ITemplateReferenceField.Value => Value;

        event Action<TemplateAsset> ITemplateReferenceField.ValueChanged
        {
            add => m_valueChanged += value;
            remove => m_valueChanged -= value;
        }

        Action<TemplateAsset> m_valueChanged;

        /// <summary>Creates the field over the registry of T.</summary>
        public TemplateReferenceField() : base(ServiceLocator.TryGet<TemplateRegistry<T>>(out var registry) ? registry : null)
        {
            AddToClassList(FieldClass);
            ClearButton.AddToClassList(AcknexManipulatorStyles.TemplateBarButton);
            ValueChanged += template => m_valueChanged?.Invoke(template);
        }

        void ITemplateReferenceField.SetValue(TemplateAsset value) => SetValue(value as T);

        void ITemplateReferenceField.SetExcluded(TemplateAsset template) => SetExcluded(template as T);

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
