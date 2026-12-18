using TMPro;
using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    [CreateAssetMenu(menuName = "Yasuda/Text Effects/Sticky")]
    public sealed class StickyTextEffect : TextEffect
    {
        [SerializeField, Range(0f, .6f)] private float m_stretch = .34f;
        [SerializeField, Min(.1f)] private float m_period = 1.35f;
        [SerializeField, Min(.5f)] private float m_duration = 5f;

        public override float GetDuration(int characterCount) => characterCount > 0 ? m_duration : 0f;

        public override void Apply(TMP_TextInfo info, int characterIndex, int localIndex, float elapsedTime)
        {
            var glyph = info.characterInfo[characterIndex];
            if (!glyph.isVisible || elapsedTime >= m_duration) return;

            // Follow the existing reveal scale. The upper edge stays almost fixed
            // while the lower corners stretch down and pull back at different times.
            var vertices = info.meshInfo[glyph.materialReferenceIndex].vertices;
            int i = glyph.vertexIndex;
            float height = vertices[i + 1].y - vertices[i].y;
            float phase = elapsedTime * (2f * Mathf.PI / m_period) - localIndex * 1.36f;
            float envelope = Mathf.SmoothStep(0f, 1f, elapsedTime / .28f)
                           * Mathf.SmoothStep(0f, 1f, (m_duration - elapsedTime) / .35f);
            float pull = height * envelope * m_stretch;
            float left = .5f - .5f * Mathf.Cos(phase);
            float right = .5f - .5f * Mathf.Cos(phase - .82f);
            float sway = .15f * Mathf.Sin(phase * .5f);
            vertices[i] += new Vector3(sway + .12f * left, -left * left, 0f) * pull;
            vertices[i + 3] += new Vector3(sway - .12f * right, -right * right, 0f) * pull;
            Vector3 sag = Vector3.down * (.08f * pull * left);
            vertices[i + 1] += sag;
            vertices[i + 2] += sag;
        }
    }
}
