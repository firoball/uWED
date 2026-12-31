using UnityEngine;
using uWED.Runtime.Platform;

namespace uWED.Runtime.Core.Drawers
{
    /// <summary>Sets up the surface material for the next mesh drawn with it.</summary>
    internal sealed class RegionSurfaceMaterial
    {
        static readonly int s_mainTex = Shader.PropertyToID("_MainTex");
        static readonly int s_uvRowU = Shader.PropertyToID("_UvRowU");
        static readonly int s_uvRowV = Shader.PropertyToID("_UvRowV");
        static readonly int s_brightness = Shader.PropertyToID("_Brightness");
        static readonly int s_color = Shader.PropertyToID("_Color");
        static readonly int s_alpha = Shader.PropertyToID("_Alpha");

        readonly Material m_material;

        public RegionSurfaceMaterial(Material material)
        {
            m_material = material;
        }

        /// <summary>Activates the material for image, multiplied by color.</summary>
        public void Apply(Texture2D image, in RegionSurfaceParameters parameters, Color color)
        {
            Set(image, parameters.UvRowU, parameters.UvRowV, parameters.Brightness, color, 1f);
        }

        /// <summary>Activates the material for a single color with the given opacity.</summary>
        public void ApplyFlat(Color color, float alpha)
        {
            Set(Texture2D.whiteTexture, Vector3.zero, Vector3.zero, 1f, color, alpha);
        }

        void Set(Texture2D image, Vector3 uvRowU, Vector3 uvRowV, float brightness, Color color, float alpha)
        {
            m_material.SetTexture(s_mainTex, image);
            m_material.SetVector(s_uvRowU, uvRowU);
            m_material.SetVector(s_uvRowV, uvRowV);
            m_material.SetFloat(s_brightness, brightness);
            m_material.SetVector(s_color, color);
            m_material.SetFloat(s_alpha, alpha);
            m_material.SetPass(0);
        }
    }
}
