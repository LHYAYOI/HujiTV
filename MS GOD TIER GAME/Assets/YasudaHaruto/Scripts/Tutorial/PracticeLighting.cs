using System.Collections.Generic;
using UnityEngine;

namespace YasudaHaruto.Tutorial
{
    /// <summary>本・看板・扉だけを暗がりに溶かす。照準やストーリー文字の色には触れない。</summary>
    internal sealed class PracticeLighting
    {
        private readonly List<(Renderer part, Color color)> m_parts = new();
        private readonly MaterialPropertyBlock m_block = new();
        private static readonly int s_tint = Shader.PropertyToID("_BaseColor");

        public PracticeLighting(Transform stage)
        {
            foreach (var part in stage.GetComponentsInChildren<Renderer>(true))
            {
                var material = part.sharedMaterial;
                if (material && material.HasProperty(s_tint) && !part.GetComponentInParent<Canvas>())
                    m_parts.Add((part, material.GetColor(s_tint)));
            }
        }

        public void Set(float light)
        {
            foreach (var (part, color) in m_parts)
            {
                part.GetPropertyBlock(m_block);
                m_block.SetColor(s_tint, new Color(color.r * light, color.g * light, color.b * light, color.a));
                part.SetPropertyBlock(m_block);
            }
        }

        public void Restore()
        {
            foreach (var (part, _) in m_parts)
                if (part) part.SetPropertyBlock(null);
        }
    }
}
