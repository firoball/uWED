using UnityEngine;
using UnityEngine.UIElements;

namespace uWED.Runtime.UI.Manipulator
{
    /// <summary>Attaches the style sheet of the reusable controls (UwedControls.uss).</summary>
    internal static class UwedControlStyles
    {
        static StyleSheet s_sheet;

        public static void ApplyTo(VisualElement element)
        {
            if (s_sheet == null)
                s_sheet = Resources.Load<StyleSheet>("UwedControls");
            if (s_sheet != null)
                element.styleSheets.Add(s_sheet);
        }
    }
}
