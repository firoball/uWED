using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Editor.Bootstrap;

/// <summary>Unity Inspector of a SpriteType, built from the tabs of the sprite Manipulator.</summary>
[CustomEditor(typeof(SpriteType))]
public class SpriteTypeInspector : UnityEditor.Editor
{
    const float FloatStep = 0.1f;

    SpriteTabSet m_tabs;

    public override VisualElement CreateInspectorGUI()
    {
        EditorBootstrap.EnsureInitialized();

        var root = new VisualElement();
        // Row layout of the fields, which a Manipulator window brings along itself.
        var style = Resources.Load<StyleSheet>("ManipulatorBase");
        if (style != null)
            root.styleSheets.Add(style);

        m_tabs?.Dispose();
        m_tabs = new SpriteTabSet(SpriteTutorialSetup.Registry);

        var tabView = new TabView();
        tabView.AddToClassList("manip-tabview");
        tabView.Add(m_tabs.Settings);
        tabView.Add(m_tabs.Image);
        root.Add(tabView);

        var type = (SpriteType)target;
        m_tabs.Bind(type, type.Name, FloatStep);
        return root;
    }

    void OnDisable()
    {
        m_tabs?.Dispose();
        m_tabs = null;
    }
}
