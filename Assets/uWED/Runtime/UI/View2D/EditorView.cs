using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.Platform;
using uWED.Runtime.UI.EventBus;

namespace uWED.Runtime.UI.View2D
{
    public class EditorView : GridView
    {
        const float c_pixelsPerUnit = 1f;
        const bool c_invertYPosition = true;

        private readonly GridManipulator m_gridManipulator;
        private readonly EditorManipulator m_editorManipulator;
        private readonly EditorInterface m_interface;
        private float m_lockAngle = 15.0f; //in deg
        private bool m_enableSnapping;

        public EditorInterface Interface => m_interface;

        /// <summary>The open map's name usage and selection.</summary>
        public uWED.Runtime.UI.Manipulator.IMapUsageProvider MapUsage => m_editorManipulator;

        public EditorView()
        {
            m_enableSnapping = true;
            GridBackground grid = new GridBackground();
            m_gridManipulator = new GridManipulator(grid);
            m_editorManipulator = new EditorManipulator();
            m_interface = new EditorInterface(this, m_gridManipulator, m_editorManipulator);
            name = "EditorView";
            this.StretchToParentSize();
            this.AddManipulator(m_gridManipulator); //must be added before Zoomer setup
            SetupZoom(ContentZoomer.DefaultMinScale * 0.1f, ContentZoomer.DefaultMaxScale * 4.0f);
            m_gridManipulator.RegisterCallbacksLate(); //must be registered after Zoomer setup
            Add(grid);
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new ContentKeyPanner());
            this.AddManipulator(m_editorManipulator);

            //TODO: don't load transform prefs when map is new or has changed
 
            contentViewContainer.BringToFront();
            //TODO: only perform schedule.Execute when prefs were not found/loaded (e.g. new map)
            //TODO: use fit to view here if an actual map is loaded
            //schedule.Execute(() =>
            //{
            //    contentViewContainer.style.translate = parent.worldBound.size / 2f;
                //TODO: don't load transform prefs when map is new or has changed
            //});
            
            EditorEventBus.Instance.FitViewToWindow.Subscribe(OnFitViewToWindow);
            EditorEventBus.Instance.CenterView.Subscribe(OnCenterView);
            EditorEventBus.Instance.LoadPrefs.Subscribe(OnLoadPrefs);
            EditorEventBus.Instance.SavePrefs.Subscribe(OnSavePrefs);
        }

        public Matrix4x4 WorldToContentMatrix()
        {
            //layout offset - this is already in screen coordinates
            Vector3 layoutTranslate =
                new Vector3(contentViewContainer.layout.position.x, contentViewContainer.layout.position.y);
            //invert y if configured
            Vector3 s = new Vector3(1, 1, 1);
            if (c_invertYPosition)
                s.y = -s.y;
            //configured pixel resolution
            Vector3 pixelScale = new Vector3(c_pixelsPerUnit, c_pixelsPerUnit);
            //build actual world to content matrix
            return Matrix4x4.Translate(layoutTranslate) * Matrix4x4.Scale(s) * Matrix4x4.Scale(pixelScale);
        }
        
        public Vector2 WorldToContentSpace(Vector2 pos)
        {
            return WorldToContentMatrix().MultiplyPoint3x4(pos);
        }

        public Matrix4x4 WorldToScreenMatrix()
        {
            return GetViewContainerMatrix() * WorldToContentMatrix();
        }

        public Vector2 WorldToScreenSpace(Vector2 pos)
        {
            var position = TransformScreenPos(pos * c_pixelsPerUnit - contentViewContainer.layout.position);
            return GetViewContainerMatrix().MultiplyPoint3x4(position);
        }

        public Vector2 TransformScreenPos(Vector2 pos)
        {
            if (c_invertYPosition)
                pos.y = -pos.y;
            return pos;
        }

        public Vector2 ScreenToWorldSpace(Vector2 pos)
        {
            Vector2 position = TransformScreenPos(GetViewContainerMatrix().inverse.MultiplyPoint3x4(pos));
            return (position + contentViewContainer.layout.position) / c_pixelsPerUnit;
        }

        public float ScaleScreenToWorld(float length)
        {
            return length / contentViewContainer.resolvedStyle.scale.value.x / c_pixelsPerUnit;
        }

        public Vector2 SnapWorldPos(Vector2 pos)
        {
            if (m_enableSnapping)
            {
                Vector2 fac = pos / m_gridManipulator.GridSpacing;
                int snapX = (fac.x < 0) ? (int)(fac.x - 0.5f) : (int)(fac.x + 0.5f);
                int snapY = (fac.y < 0) ? (int)(fac.y - 0.5f) : (int)(fac.y + 0.5f);
                Vector2 intfac = new Vector2(snapX, snapY);
                return intfac * m_gridManipulator.GridSpacing;
            }
            else
            {
                return pos;
            }
        }

        public Vector2 SnapScreenPos(Vector2 pos)
        {
            if (m_enableSnapping)
            {
                Vector2 worldPos = ScreenToWorldSpace(pos);
                Vector2 snappedPos = SnapWorldPos(worldPos);
                return WorldToScreenSpace(snappedPos);
            }
            else
            {
                return pos;
            }
        }

        public float SnapAngle(float angle) //angle in rad
        {
            if (m_enableSnapping)
            {
                float degrees = angle * 180 / Mathf.PI; //angle in deg
                int snapped;
                if (degrees > 0.0f)
                    snapped = (int)((degrees + 0.5f * m_lockAngle) / m_lockAngle);
                else
                    snapped = (int)((degrees - 0.5f * m_lockAngle) / m_lockAngle);
                angle = snapped * m_lockAngle;
                if (angle <= -180f) angle = 180f; //edge case: -180 deg -> 180 deg
                return (angle / 180) * Mathf.PI; //angle in rad
            }
            else
            {
                return angle; //angle in rad
            }
        }

        public void ToggleSnapping(bool enable)
        {
            m_enableSnapping = enable;
            EditorEventBus.Instance.ToggleSnapping.Raise(m_enableSnapping);
        }

        public void LockAngle(float angle)
        {
            m_lockAngle = angle;
            EditorEventBus.Instance.LockAngle.Raise(m_lockAngle);
        }

        private void OnFitViewToWindow()
        {
            Vector2 minTrans = WorldToContentSpace(m_editorManipulator.GetMapMin());
            Vector2 maxTrans = WorldToContentSpace(m_editorManipulator.GetMapMax());
            
            Vector2 min = Vector2.Min(minTrans, maxTrans);
            Vector2 max = Vector2.Max(minTrans, maxTrans);
            Zoomer.FrameToFit(min, max, 0.95f);
        }

        private void OnCenterView()
        {
            Vector2 minTrans = WorldToContentSpace(m_editorManipulator.GetMapMin());
            Vector2 maxTrans = WorldToContentSpace(m_editorManipulator.GetMapMax());
            
            Vector2 min = Vector2.Min(minTrans, maxTrans);
            Vector2 max = Vector2.Max(minTrans, maxTrans);
            Zoomer.ApplyFrame(min, max);
        }
        
        private void OnSavePrefs(IPrefsProvider prefsProvider)
        {
            if (prefsProvider == null)
            {
                Debug.LogWarning("EditorView.OnSavePrefs: no IPrefsProvider set, skipping save.");
                return;
            }

            prefsProvider.SetBool("uWED::EditorView::enableSnapping", m_enableSnapping);
            prefsProvider.SetFloat("uWED::EditorView::lockAngle", m_lockAngle);
            prefsProvider.SetFloat("uWED::EditorView::transform.position.x",
                contentViewContainer.resolvedStyle.translate.x);
            prefsProvider.SetFloat("uWED::EditorView::transform.position.y",
                contentViewContainer.resolvedStyle.translate.y);
            prefsProvider.SetFloat("uWED::EditorView::transform.scale.x",
                contentViewContainer.resolvedStyle.scale.value.x);
            prefsProvider.SetFloat("uWED::EditorView::transform.scale.y",
                contentViewContainer.resolvedStyle.scale.value.y);
        }

        private void OnLoadPrefs(IPrefsProvider prefsProvider)
        {
            if (prefsProvider == null)
            {
                Debug.LogWarning("EditorView.OnLoadPrefs: no IPrefsProvider set, skipping load.");
                return;
            }

            bool enableSnapping = prefsProvider.GetBool("uWED::EditorView::enableSnapping", m_enableSnapping);
            ToggleSnapping(enableSnapping);
            float lockAngle = prefsProvider.GetFloat("uWED::EditorView::lockAngle", m_lockAngle);
            LockAngle(lockAngle);

            Vector3 pos = contentViewContainer.resolvedStyle.translate;
            pos.x = prefsProvider.GetFloat("uWED::EditorView::transform.position.x", pos.x);
            pos.y = prefsProvider.GetFloat("uWED::EditorView::transform.position.y", pos.y);
            contentViewContainer.style.translate = pos;

            Vector3 scale = contentViewContainer.resolvedStyle.scale.value;
            scale.x = prefsProvider.GetFloat("uWED::EditorView::transform.scale.x", scale.x);
            scale.y = prefsProvider.GetFloat("uWED::EditorView::transform.scale.y", scale.y);
            contentViewContainer.style.scale = scale;
            
            // EditorView is loaded after all children - force grid update after contentViewContainer value update
            m_gridManipulator.UpdateBackground();
        }

        private Matrix4x4 GetViewContainerMatrix()
        {
            Vector3 t = contentViewContainer.resolvedStyle.translate;
            Quaternion r = Quaternion.Euler(contentViewContainer.resolvedStyle.rotate.angle.ToDegrees(), 0, 0);
            Vector3 s = contentViewContainer.resolvedStyle.scale.value;

            //build actual world to screen matrix
            return Matrix4x4.TRS(t, r, s);
        }
    }
}