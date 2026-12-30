using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Model.Templates;
using uWED.Runtime.Editing;
using uWED.Runtime.UI.Editing;
using BitmapAsset = uWED.Acknex.Runtime.Model.Assets.Bitmap;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// GridField of an Acknex asset. Rows of Bitmaps are foldable sides with thumbnails and, for a Texture, a
    /// Mirror toggle per side.
    /// </summary>
    internal class TemplateGridField : GridField
    {
        const float ThumbnailSize = 96f;
        const float SummarySize = 24f;

        readonly bool m_hasSides;
        readonly Dictionary<int, bool> m_open = new();
        readonly Dictionary<int, BitmapThumbnail> m_summaries = new();
        readonly Dictionary<int, BitmapThumbnail> m_thumbnails = new();
        readonly Dictionary<int, Action<bool>> m_mirrorSetters = new();

        /// <summary>Creates the editor of property (see GridField).</summary>
        public TemplateGridField(PropertyInfo property, PropertyGridAttribute grid, string caption,
            Func<IEditSession> session, Func<bool> isRefreshing, Func<Type, IAssetReferenceField> createReference)
            : base(property, grid, caption, session, isRefreshing, createReference)
        {
            var type = property.PropertyType;
            m_hasSides = type.IsGenericType && typeof(BitmapAsset).IsAssignableFrom(type.GetGenericArguments()[0]);
        }

        // The sides' Mirror toggles write Mirror, which has no field of its own in the panel.
        public override void TrackProperties(IEditSession session)
        {
            if (m_hasSides && session.OriginalAsset is TextureTemplate)
                session.Track(typeof(TextureTemplate).GetProperty(nameof(TextureTemplate.Mirror)));
        }

        protected override void OnClearing()
        {
            m_mirrorSetters.Clear();
            m_summaries.Clear();
            m_thumbnails.Clear();
        }

        protected override void OnRefreshed()
        {
            if (m_mirrorSetters.Count > 0 && Session.CurrentAsset is TextureTemplate texture)
            {
                foreach (var setter in m_mirrorSetters)
                    setter.Value(setter.Key < texture.Mirror.Count && texture.Mirror[setter.Key]);
            }
        }

        protected override VisualElement BuildRow(IList list, Type itemType, int row)
            => typeof(BitmapAsset).IsAssignableFrom(itemType) ? BuildSide(list, itemType, row) : base.BuildRow(list, itemType, row);

        protected override VisualElement BuildEditor(IList list, Type itemType, int index, out float width)
        {
            var editor = base.BuildEditor(list, itemType, index, out width);
            if (index >= list.Count || !typeof(BitmapAsset).IsAssignableFrom(itemType))
                return editor;

            var thumbnail = new BitmapThumbnail(ThumbnailSize) { style = { marginBottom = 2 } };
            m_thumbnails[index] = thumbnail;
            thumbnail.SetBitmap(list[index] as BitmapAsset);
            AddDisplay(index, value => thumbnail.SetBitmap(value as BitmapAsset));

            var column = new VisualElement();
            column.Add(new Label($"Cycle {index % Mathf.Max(1, Columns) + 1}") { style = { marginBottom = 2 } });
            column.Add(thumbnail);
            column.Add(editor);
            return column;
        }

        // One row of bitmaps as a foldable section: folded it shows a strip of small images, unfolded the
        // cells with large images.
        VisualElement BuildSide(IList list, Type itemType, int row)
        {
            var section = new VisualElement { style = { marginBottom = 2 } };

            var header = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, minHeight = 28, paddingLeft = 4 } };
            header.style.backgroundColor = new Color(1f, 1f, 1f, 0.06f);
            var arrow = new Label { style = { width = 14 } };
            header.Add(arrow);
            header.Add(new Label($"Side {row + 1}") { style = { unityFontStyleAndWeight = FontStyle.Bold, minWidth = 56 } });

            var summary = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, flexWrap = Wrap.Wrap } };
            var content = new VisualElement { style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap, marginTop = 4 } };
            for (int column = 0; column < Columns; column++)
            {
                int index = row * Columns + column;
                var small = new BitmapThumbnail(SummarySize) { style = { marginRight = 2 } };
                if (index < list.Count)
                    small.SetBitmap(list[index] as BitmapAsset);
                m_summaries[index] = small;
                AddDisplay(index, value => small.SetBitmap(value as BitmapAsset));
                summary.Add(small);
            }
            header.Add(summary);

            // The cells of a side are built when it is first unfolded; all sides start folded.
            bool mirrored = false;
            bool built = false;

            void ApplyMirror(bool mirror)
            {
                mirrored = mirror;
                for (int column = 0; column < Columns; column++)
                {
                    int index = row * Columns + column;
                    if (m_summaries.TryGetValue(index, out var small))
                        small.SetMirror(mirror);
                    if (m_thumbnails.TryGetValue(index, out var large))
                        large.SetMirror(mirror);
                }
            }

            void BuildContent()
            {
                if (built)
                    return;

                built = true;
                var current = CurrentList;
                for (int column = 0; column < Columns; column++)
                    content.Add(BuildCell(current, itemType, row * Columns + column));

                ApplyMirror(mirrored);
            }

            var texture = Session?.CurrentAsset as TextureTemplate;
            if (texture != null)
            {
                var mirrorToggle = new Toggle { text = "Mirror", style = { marginLeft = 8, marginRight = 4 } };
                mirrorToggle.style.flexShrink = 0;
                mirrorToggle.SetValueWithoutNotify(row < texture.Mirror.Count && texture.Mirror[row]);
                mirrorToggle.RegisterCallback<ClickEvent>(evt => evt.StopPropagation());
                mirrorToggle.RegisterValueChangedCallback(evt =>
                {
                    ApplyMirror(evt.newValue);
                    WriteMirror(row, evt.newValue);
                });
                header.Insert(2, mirrorToggle);
                ApplyMirror(mirrorToggle.value);
                m_mirrorSetters[row] = mirror =>
                {
                    mirrorToggle.SetValueWithoutNotify(mirror);
                    ApplyMirror(mirror);
                };
            }

            bool open = m_open.TryGetValue(row, out var stored) && stored;
            if (open)
                BuildContent();

            void Apply()
            {
                if (open)
                    BuildContent();

                arrow.text = open ? "\u25BC" : "\u25B6";
                content.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
                summary.style.display = open ? DisplayStyle.None : DisplayStyle.Flex;
            }

            header.RegisterCallback<ClickEvent>(_ =>
            {
                open = !open;
                m_open[row] = open;
                Apply();
            });
            Apply();

            section.Add(header);
            section.Add(content);
            return section;
        }

        void WriteMirror(int side, bool value)
        {
            var session = Session;
            if (IsRefreshing || session == null || !session.IsEditing)
                return;

            var texture = session.CurrentAsset as TextureTemplate;
            if (texture == null || side >= texture.Mirror.Count || texture.Mirror[side] == value)
                return;

            session.NotifyEditing();
            texture.Mirror[side] = value;
            session.NotifyEdited();
        }
    }
}
