using UnityEngine.UIElements;
using uWED.Runtime.Core.Model;
using uWED.Runtime.Core.Utilities;
using uWED.Runtime.UI.EventBus;

namespace uWED.Runtime.UI.View2D
{
    /// <summary>
    /// Translates UIElements ChangeEvent callbacks from the editor menu into
    /// calls on the relevant editor components.
    /// </summary>
    public class EditorInterface
    {
        private EditorView m_ev;
        private GridManipulator m_gm;
        private EditorManipulator m_em;

        public EditorInterface(EditorView ev, GridManipulator gm, EditorManipulator em)
        {
            m_ev = ev;
            m_gm = gm;
            m_em = em;
        }

        public void OnToggleSnapping(ChangeEvent<bool> evt)
        {
            m_ev?.ToggleSnapping(evt.newValue);
        }

        public void OnSetMode(ChangeEvent<string> evt)
        {
            if (evt.target is PopupField<string> field && field.index >= 0 && field.index < (int)EditorStatus.Mode.Count)
            {
                EditorStatus.Mode mode = (EditorStatus.Mode)field.index;
                m_em?.SetMode(mode);
            }
        }

        public void OnSetView(EditorStatus.View view)
        {
            EditorEventBus.Instance.ViewChanged.Raise(view);
        }

        public void OnSetBrightness(ChangeEvent<float> evt)
        {
            EditorEventBus.Instance.BrightnessChanged.Raise(evt.newValue);
        }

        public void OnScaleGrid(ChangeEvent<int> evt)
        {
            m_gm?.ScaleGrid((float)evt.newValue);
        }

        public void OnLockAngle(ChangeEvent<int> evt)
        {
            float angle = LockAngleUtility.IndexToDegrees(evt.newValue);
            m_ev?.LockAngle(angle);
        }

        public void OnToggleGrid(ChangeEvent<bool> evt)
        {
            m_gm?.ToggleGrid(evt.newValue);
        }

    }
}
