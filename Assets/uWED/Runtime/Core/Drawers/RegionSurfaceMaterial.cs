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
        static readonly int s_tintColor = Shader.PropertyToID("_TintColor");
        static readonly int s_tintFactor = Shader.PropertyToID("_TintFactor");
        static readonly int s_alpha = Shader.PropertyToID("_Alpha");

        readonly Material m_material;

        public RegionSurfaceMaterial(Material material)
        {
            m_material = material;
        }

        /// <summary>Activates the material for image, blended towards tint by tintFactor (0..1).</summary>
        public void Apply(Texture2D image, in RegionSurfaceParameters parameters, Color tint, float tintFactor)
        {
            Set(image, parameters.UvRowU, parameters.UvRowV, parameters.Brightness, tint, tintFactor, 1f);
        }

        /// <summary>Activates the material for a single color with the given opacity.</summary>
        public void ApplyFlat(Color color, float alpha)
        {
            Set(Texture2D.whiteTexture, Vector3.zero, Vector3.zero, 1f, color, 1f, alpha);
        }

        void Set(Texture2D image, Vector3 uvRowU, Vector3 uvRowV, float brightness, Color tint,
            float tintFactor, float alpha)
        {
            m_material.SetTexture(s_mainTex, image);
            m_material.SetVector(s_uvRowU, uvRowU);
            m_material.SetVector(s_uvRowV, uvRowV);
            m_material.SetFloat(s_brightness, brightness);
            m_material.SetVector(s_tintColor, tint);
            m_material.SetFloat(s_tintFactor, tintFactor);
            m_material.SetFloat(s_alpha, alpha);
            m_material.SetPass(0);
        }
    }
}
