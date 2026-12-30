using System;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Acknex.Runtime.Bitmaps;
using uWED.Runtime.Platform;
using uWED.Runtime.Bitmaps;
using uWED.Runtime.UI.Textures;
using AssetFont = uWED.Acknex.Runtime.Model.Assets.Font;
using AssetOvly = uWED.Acknex.Runtime.Model.Assets.Ovly;
using BitmapAsset = uWED.Acknex.Runtime.Model.Assets.Bitmap;

namespace uWED.Acknex.Runtime.UI.TemplateEditor
{
    /// <summary>
    /// Shows the source image of a Bitmap asset in the palette the asset selects. For a Bmap or Ovly the
    /// region (X, Y, Dx, Dy) is marked and can be dragged while the session is editing, and Preview shows
    /// the cutout. For a Font the cell grid of the font is drawn over the image and checked against the
    /// image size. Reads and writes the session's Current Template.
    /// </summary>
    internal sealed class BitmapRegionField : VisualElement
    {
        const float ViewHeight = 280f;
        const float PreviewBox = 128f;
        // Cell layouts a Font image can have: columns x rows.
        static readonly (int Columns, int Rows)[] FontLayouts = { (32, 4), (11, 1) };
        const string GridKey = "uWED.Acknex::BitmapRegionField::grid";
        const string GridSizeKey = "uWED.Acknex::BitmapRegionField::gridSize";
        const string ResolutionKey = "uWED.Acknex::BitmapRegionField::ovlyResolution";

        // Screen resolutions an Ovly was made for; the preview is stretched to the aspect they imply.
        static readonly (int Width, int Height)[] OvlyResolutions = { (320, 200), (320, 240), (320, 400), (640, 480), (800, 600) };
        const float StandardAspect = 0.75f;
        const string Pow2Key = "uWED.Acknex::BitmapRegionField::pow2";

        readonly Func<TemplateEditSession> m_session;
        readonly Action m_refreshHost;
        readonly BitmapRegionView m_view = new BitmapRegionView();
        readonly Label m_status = new Label();
        readonly Label m_zoom = new Label();
        readonly VisualElement m_previewHost = new VisualElement();
        readonly VisualElement m_previewBox = new VisualElement();
        readonly DropdownField m_resolution;
        readonly VisualElement m_fontRow = new VisualElement();
        RectInt m_lastRegion;
        bool m_isOvly;
        readonly Image m_previewImage = new Image();
        readonly Button m_regionButton;
        readonly Toggle m_pow2;
        readonly Button[] m_fromImage = new Button[FontLayouts.Length];
        Texture2D m_texture;
        string m_key;
        string m_imageStatus = string.Empty;
        string m_cutout = string.Empty;
        string m_error;

        /// <summary>session gives the session to edit (null while unbound); refreshHost reloads the host's
        /// fields after the region was changed by dragging.</summary>
        public BitmapRegionField(Func<TemplateEditSession> session, Action refreshHost)
        {
            m_session = session;
            m_refreshHost = refreshHost;

            style.marginTop = 6;
            style.width = Length.Percent(100);

            m_previewBox.style.width = PreviewBox;
            m_previewBox.style.height = PreviewBox;
            m_previewBox.style.flexShrink = 0;
            m_previewBox.style.alignItems = Align.Center;
            m_previewBox.style.justifyContent = Justify.Center;
            m_previewBox.style.backgroundColor = new Color(0.12f, 0.12f, 0.12f, 1f);
            m_previewImage.scaleMode = ScaleMode.StretchToFill;
            m_previewBox.Add(m_previewImage);

            var resolutionNames = new System.Collections.Generic.List<string>();
            foreach (var resolution in OvlyResolutions)
                resolutionNames.Add($"{resolution.Width} x {resolution.Height}");
            int resolutionIndex = Mathf.Clamp((int)GetFloat(ResolutionKey, 1f), 0, OvlyResolutions.Length - 1);
            m_resolution = new DropdownField(resolutionNames, resolutionIndex) { tooltip = "Screen resolution the Ovly was made for; stretches the preview to its aspect" };
            m_resolution.style.width = PreviewBox;
            m_resolution.style.marginLeft = 0;
            m_resolution.style.marginTop = 2;
            m_resolution.RegisterValueChangedCallback(_ =>
            {
                SetFloat(ResolutionKey, m_resolution.index);
                UpdateCutout(m_lastRegion);
            });
            m_previewHost.style.flexShrink = 0;
            m_previewHost.Add(m_previewBox);
            m_previewHost.Add(m_resolution);

            m_status.style.whiteSpace = WhiteSpace.Normal;
            m_status.style.marginBottom = 2;
            Add(m_status);

            var bar = new VisualElement();
            bar.style.flexDirection = FlexDirection.Row;
            bar.style.flexWrap = Wrap.Wrap;
            bar.style.alignItems = Align.Center;
            bar.style.marginBottom = 2;
            m_zoom.style.marginRight = 12;
            bar.Add(m_zoom);
            bar.Add(new Button(() => m_view.Fit()) { text = "Fit" });
            m_regionButton = new Button(() => m_view.FitRegion()) { text = "Region" };
            bar.Add(m_regionButton);
            bar.Add(new Button(() => m_view.SetZoom(1f)) { text = "1:1" });
            var reload = new Button(Reload) { text = "Reload" };
            reload.style.marginRight = 12;
            bar.Add(reload);

            var grid = new Toggle { text = "Grid", value = GetBool(GridKey, false) };
            var gridSize = new IntegerField { value = Mathf.Max(1, (int)GetFloat(GridSizeKey, 64f)), isDelayed = true };
            gridSize.style.width = 44;
            grid.RegisterValueChangedCallback(evt => { SetBool(GridKey, evt.newValue); ApplyGrid(grid.value, gridSize.value); });
            gridSize.RegisterValueChangedCallback(evt =>
            {
                int size = Mathf.Max(1, evt.newValue);
                gridSize.SetValueWithoutNotify(size);
                SetFloat(GridSizeKey, size);
                ApplyGrid(grid.value, size);
            });
            bar.Add(grid);
            gridSize.style.marginRight = 12;
            bar.Add(gridSize);

            m_pow2 = new Toggle { text = "Pow2", value = GetBool(Pow2Key, false), tooltip = "Snap the size of the region to powers of two while dragging" };
            m_pow2.RegisterValueChangedCallback(evt =>
            {
                SetBool(Pow2Key, evt.newValue);
                m_view.SnapPow2 = evt.newValue;
            });
            bar.Add(m_pow2);

            m_fontRow.style.flexDirection = FlexDirection.Row;
            m_fontRow.style.flexShrink = 0;
            m_fontRow.style.alignItems = Align.Center;
            m_fontRow.Add(new Label("Auto size:") { style = { marginRight = 4, flexShrink = 0 } });
            for (int i = 0; i < FontLayouts.Length; i++)
            {
                var layout = FontLayouts[i];
                m_fromImage[i] = new Button(() => SetFontSizeFromImage(layout))
                {
                    text = $"{layout.Columns}x{layout.Rows}",
                    tooltip = $"Set the cell size from the image size, for {layout.Columns} x {layout.Rows} cells",
                };
                m_fromImage[i].style.flexShrink = 0;
                m_fontRow.Add(m_fromImage[i]);
            }
            bar.Add(m_fontRow);
            Add(bar);

            ApplyGrid(grid.value, gridSize.value);
            m_view.SnapPow2 = m_pow2.value;
            m_view.style.height = ViewHeight;
            m_view.RegionChanged += OnRegionChanged;
            m_view.RegionPreview += region => UpdateCutout(region);
            m_view.ZoomChanged += () => m_zoom.text = $"{m_view.Zoom * 100f:0}%";
            Add(m_view);

            RegisterCallback<DetachFromPanelEvent>(_ => ReleaseTexture());
        }

        /// <summary>The cutout preview, to be placed by the host.</summary>
        public VisualElement Preview => m_previewHost;

        /// <summary>Updates the image, the palette, the region or font grid and whether it is editable from the session.</summary>
        public void Refresh()
        {
            var session = m_session();
            var asset = session?.Current as BitmapAsset;
            if (asset == null)
            {
                Show(null, string.Empty, string.Empty);
                return;
            }

            string key = asset.File + "\n" + asset.Palette;
            if (key != m_key)
            {
                m_key = key;
                Load(asset);
            }

            bool isFont = asset is AssetFont;
            m_isOvly = asset is AssetOvly;
            m_previewHost.style.display = isFont ? DisplayStyle.None : DisplayStyle.Flex;
            m_resolution.style.display = m_isOvly ? DisplayStyle.Flex : DisplayStyle.None;
            m_regionButton.style.display = isFont ? DisplayStyle.None : DisplayStyle.Flex;
            m_pow2.style.display = isFont ? DisplayStyle.None : DisplayStyle.Flex;
            m_fontRow.style.display = isFont ? DisplayStyle.Flex : DisplayStyle.None;

            m_view.SetRegionVisible(!isFont);
            m_view.SetEditable(!isFont && session.IsEditing);
            m_error = null;
            if (isFont)
            {
                RefreshFont((AssetFont)asset, session);
            }
            else
            {
                m_view.ClearCellGrid();
                m_view.SetRegion(asset.X, asset.Y, asset.Dx, asset.Dy);
                UpdateCutout(EffectiveRegion(asset.X, asset.Y, asset.Dx, asset.Dy));
            }

            UpdateStatus();
        }

        static bool Divisible((int Columns, int Rows) layout, int width, int height)
            => width % layout.Columns == 0 && height % layout.Rows == 0;

        static string LayoutNames()
        {
            var names = new string[FontLayouts.Length];
            for (int i = 0; i < names.Length; i++)
                names[i] = $"{FontLayouts[i].Columns} x {FontLayouts[i].Rows}";
            return string.Join(" or ", names);
        }

        void RefreshFont(AssetFont font, TemplateEditSession session)
        {
            m_cutout = string.Empty;
            foreach (var button in m_fromImage)
                button.SetEnabled(false);
            if (m_texture == null)
            {
                m_view.ClearCellGrid();
                return;
            }

            int width = m_texture.width;
            int height = m_texture.height;

            // The layout the font's cell size fits, else the first the image can be divided into.
            int chosen = -1;
            int fallback = -1;
            for (int i = 0; i < FontLayouts.Length; i++)
            {
                var layout = FontLayouts[i];
                bool divisible = Divisible(layout, width, height);
                m_fromImage[i].SetEnabled(divisible && session.IsEditing);
                if (divisible && fallback < 0)
                    fallback = i;
                if (divisible && font.Width * layout.Columns == width && font.Height * layout.Rows == height)
                {
                    chosen = i;
                    break;
                }
            }

            if (chosen >= 0)
            {
                var layout = FontLayouts[chosen];
                m_view.SetCellGrid(font.Width, font.Height, layout.Columns, layout.Rows, true);
                m_cutout = $"{layout.Columns} x {layout.Rows} cells of {font.Width} x {font.Height}";
                return;
            }

            if (fallback < 0)
            {
                m_view.SetCellGrid(font.Width, font.Height, FontLayouts[0].Columns, FontLayouts[0].Rows, false);
                m_error = $"image {width} x {height} is not a multiple of {LayoutNames()}";
                return;
            }

            var shown = FontLayouts[fallback];
            m_view.SetCellGrid(font.Width, font.Height, shown.Columns, shown.Rows, false);
            m_error = $"cell size {font.Width} x {font.Height} does not fit the image: {LayoutNames()} cells expected, e.g. {shown.Columns} x {shown.Rows} cells of {width / shown.Columns} x {height / shown.Rows}";
        }

        void Reload()
        {
            AssetFileResolver.Invalidate();
            BitmapSheets.Clear();
            m_key = null;
            Refresh();
        }

        void Load(BitmapAsset asset)
        {
            var sheet = BitmapSheets.Get(asset.File, out var reason);
            if (sheet == null)
            {
                Show(null, reason ?? "no image", string.Empty);
                return;
            }

            if (asset is AssetFont && !Divisible(FontLayouts[0], sheet.Width, sheet.Height) && !Divisible(FontLayouts[1], sheet.Width, sheet.Height))
                Debug.LogWarning($"Font '{asset.Name}': image {sheet.Width} x {sheet.Height} is not a multiple of {LayoutNames()}.", asset);

            var palette = AcknexPalettes.ResolvePalette(asset.Palette, sheet, out var note);
            Show(BitmapSheets.CreateTexture(sheet, palette), $"{sheet.Width} x {sheet.Height}", note);
        }

        void Show(Texture2D texture, string status, string note)
        {
            ReleaseTexture();
            m_texture = texture;
            m_view.SetTexture(texture);
            m_previewImage.image = texture;
            m_previewImage.style.display = texture == null ? DisplayStyle.None : DisplayStyle.Flex;
            m_imageStatus = string.IsNullOrEmpty(note) ? status : $"{status} - {note}";
            m_cutout = string.Empty;
            m_error = null;
            if (texture == null)
            {
                m_key = null;
                m_view.ClearCellGrid();
            }

            UpdateStatus();
        }

        void ReleaseTexture()
        {
            if (m_texture == null)
                return;

            m_view.SetTexture(null);
            m_previewImage.image = null;
            BitmapSheets.Release(m_texture);
            m_texture = null;
        }

        void UpdateStatus()
        {
            string text = m_imageStatus;
            if (!string.IsNullOrEmpty(m_cutout))
                text += " - " + m_cutout;
            if (!string.IsNullOrEmpty(m_error))
                text += " - ERROR: " + m_error;

            m_status.text = text;
            m_status.style.color = string.IsNullOrEmpty(m_error) ? new StyleColor(StyleKeyword.Null) : new StyleColor(new Color(1f, 0.35f, 0.35f));
        }

        // The region as stored: a size of 0 or less extends to the edge of the image.
        RectInt EffectiveRegion(int x, int y, int dx, int dy)
        {
            if (m_texture == null)
                return new RectInt(x, y, dx, dy);

            x = Mathf.Clamp(x, 0, m_texture.width - 1);
            y = Mathf.Clamp(y, 0, m_texture.height - 1);
            int width = dx > 0 ? dx : m_texture.width - x;
            int height = dy > 0 ? dy : m_texture.height - y;
            return new RectInt(x, y, Mathf.Min(width, m_texture.width - x), Mathf.Min(height, m_texture.height - y));
        }

        // Shows region in the preview, enlarged in whole steps where it fits the preview box.
        void UpdateCutout(RectInt region)
        {
            m_lastRegion = region;
            if (m_texture == null || region.width <= 0 || region.height <= 0)
            {
                m_previewImage.style.display = DisplayStyle.None;
                m_cutout = string.Empty;
                UpdateStatus();
                return;
            }

            float width = m_texture.width;
            float height = m_texture.height;
            m_previewImage.uv = new Rect(region.x / width, 1f - (region.y + region.height) / height, region.width / width, region.height / height);

            // An Ovly is drawn at screen resolution, so its height is stretched to the aspect of that resolution.
            float stretch = 1f;
            if (m_isOvly)
            {
                var resolution = OvlyResolutions[Mathf.Clamp(m_resolution.index, 0, OvlyResolutions.Length - 1)];
                stretch = StandardAspect * resolution.Width / resolution.Height;
            }

            float shownHeight = region.height * stretch;
            float longest = Mathf.Max(region.width, shownHeight);
            float scale = longest <= PreviewBox ? Mathf.Floor(PreviewBox / longest) : PreviewBox / longest;
            m_previewImage.style.width = region.width * scale;
            m_previewImage.style.height = shownHeight * scale;
            m_previewImage.style.display = DisplayStyle.Flex;

            m_cutout = $"{region.width} x {region.height} at {region.x}, {region.y}";
            UpdateStatus();
        }

        void ApplyGrid(bool on, int size) => m_view.GridSize = on ? size : 0;

        void OnRegionChanged(RectInt region)
        {
            var session = m_session();
            if (session == null || !session.IsEditing || !(session.Current is BitmapAsset bitmap))
                return;

            session.NotifyEditing();
            bitmap.X = region.x;
            bitmap.Y = region.y;
            bitmap.Dx = region.width;
            bitmap.Dy = region.height;
            session.NotifyEdited();
            m_refreshHost();
        }

        void SetFontSizeFromImage((int Columns, int Rows) layout)
        {
            var session = m_session();
            if (m_texture == null || session == null || !session.IsEditing || !(session.Current is AssetFont font))
                return;

            session.NotifyEditing();
            font.Width = m_texture.width / layout.Columns;
            font.Height = m_texture.height / layout.Rows;
            session.NotifyEdited();
            m_refreshHost();
        }

        static bool GetBool(string key, bool fallback) => ServiceLocator.TryGet<IPrefsProvider>(out var prefs) ? prefs.GetBool(key, fallback) : fallback;

        static float GetFloat(string key, float fallback) => ServiceLocator.TryGet<IPrefsProvider>(out var prefs) ? prefs.GetFloat(key, fallback) : fallback;

        static void SetBool(string key, bool value)
        {
            if (ServiceLocator.TryGet<IPrefsProvider>(out var prefs))
                prefs.SetBool(key, value);
        }

        static void SetFloat(string key, float value)
        {
            if (ServiceLocator.TryGet<IPrefsProvider>(out var prefs))
                prefs.SetFloat(key, value);
        }
    }
}
