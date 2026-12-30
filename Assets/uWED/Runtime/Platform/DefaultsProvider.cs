using UnityEngine;

namespace uWED.Runtime.Platform
{
    /// <summary>The default materials of the map view, built from shaders shipped with uWED.</summary>
    public class DefaultsProvider : IDefaultsProvider
    {
        const string SurfaceShaderPath = "uWED/RegionSurface";

        private readonly Material m_wireMaterial;
        private Material m_polyMaterial;

        public Material GetWireMaterial() => m_wireMaterial;

        public Material GetPolyMaterial()
        {
            if (m_polyMaterial == null)
            {
                m_polyMaterial = new Material(Resources.Load<Shader>(SurfaceShaderPath));
                m_polyMaterial.hideFlags = HideFlags.HideAndDontSave;
            }
            return m_polyMaterial;
        }

        public DefaultsProvider()
        {
            var shader = Shader.Find("Hidden/Internal-Colored");
            m_wireMaterial = new Material(shader);
            m_wireMaterial.hideFlags = HideFlags.HideAndDontSave;
            m_wireMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m_wireMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m_wireMaterial.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            m_wireMaterial.SetInt("_ZWrite", 0);
        }
    }
}
