using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Bitmaps;
using BitmapAsset = uWED.Acknex.Runtime.Model.Assets.Bitmap;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>Square box showing the image of a Bitmap asset, enlarged in whole steps where it fits. It
    /// follows changes of the bitmaps and palettes while it is shown.</summary>
    internal sealed class BitmapThumbnail : VisualElement
    {
        readonly float m_size;
        readonly Image m_image = new Image();
        BitmapAsset m_bitmap;
        bool m_mirror;

        public BitmapThumbnail(float size)
        {
            m_size = size;
            style.width = size;
            style.height = size;
            style.flexShrink = 0;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            style.backgroundColor = new Color(0.12f, 0.12f, 0.12f, 1f);
            m_image.scaleMode = ScaleMode.StretchToFill;
            Add(m_image);

            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                BitmapCutouts.Changed += Update;
                Update();
            });
            RegisterCallback<DetachFromPanelEvent>(_ => BitmapCutouts.Changed -= Update);
        }

        /// <summary>Shows the image of bitmap; null shows an empty box.</summary>
        public void SetBitmap(BitmapAsset bitmap)
        {
            m_bitmap = bitmap;
            Update();
        }

        /// <summary>Shows the image flipped horizontally if mirror is set.</summary>
        public void SetMirror(bool mirror)
        {
            m_mirror = mirror;
            m_image.uv = m_mirror ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f);
        }

        void Update()
        {
            var texture = m_bitmap == null ? null : BitmapCutouts.Get(m_bitmap);
            if (texture == null)
            {
                m_image.image = null;
                m_image.style.display = DisplayStyle.None;
                return;
            }

            int longest = Mathf.Max(texture.width, texture.height);
            float scale = longest <= m_size ? Mathf.Floor(m_size / longest) : m_size / longest;
            m_image.image = texture;
            m_image.style.width = texture.width * scale;
            m_image.style.height = texture.height * scale;
            m_image.style.display = DisplayStyle.Flex;
        }

        /// <summary>Row of a bitmap in a picker list: the image beside the name.</summary>
        public static VisualElement BuildDetailRow(BitmapAsset bitmap)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, flexGrow = 1 } };
            var thumbnail = new BitmapThumbnail(40f);
            thumbnail.SetBitmap(bitmap);
            row.Add(thumbnail);

            var name = new Label(bitmap != null ? bitmap.Name : "-") { style = { marginLeft = 6, unityTextAlign = TextAnchor.MiddleLeft } };
            row.Add(name);
            return row;
        }
    }
}
