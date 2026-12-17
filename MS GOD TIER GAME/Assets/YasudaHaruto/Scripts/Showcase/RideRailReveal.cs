using UnityEngine;

namespace YasudaHaruto
{
    // 通常走行用の線路だけに適用。共有のFBX材質や走行スプラインは変更しない。
    [DefaultExecutionOrder(100)]
    public sealed class RideRailReveal : MonoBehaviour
    {
        [SerializeField] private CartController m_wagon;
        [SerializeField] private MeshRenderer[] m_rails;
        [SerializeField] private Shader m_shader;
        [SerializeField, Min(.1f), Tooltip("ワゴンから線路が消えるまでの距離（m）")]
        private float m_visibleDistance = 3.7f;
        [SerializeField, Min(.01f), Tooltip("線路が徐々に現れる区間の長さ（m）")]
        private float m_fadeLength = 1.6f;

        [SerializeField, Range(0f, 1f), Tooltip("霊体の透けと発光の強さ。0で距離フェードのみ")]
        private float m_spirit = .78f;
        private static readonly int s_spirit = Shader.PropertyToID("_Spirit");
        private static readonly int s_center = Shader.PropertyToID("_RevealCenter");
        private static readonly int s_range = Shader.PropertyToID("_RevealRange");
        private Material m_material;
        private Material[] m_originals;

        private void OnEnable()
        {
            if (!m_wagon || !m_shader || m_rails == null) return;
            m_originals = new Material[m_rails.Length];
            for (int i = 0; i < m_rails.Length; i++)
            {
                var rail = m_rails[i];
                if (!rail || !rail.sharedMaterial) continue;
                var source = rail.sharedMaterial;
                if (!m_material)
                {
                    m_material = new Material(m_shader);
                    m_material.SetTexture("_BaseMap", source.GetTexture("_BASE_COLOR_MAP"));
                }
                m_originals[i] = source;
                rail.sharedMaterial = m_material;
            }
        }

        private void LateUpdate()
        {
            if (!m_material || !m_wagon) return;
            float end = Mathf.Max(.1f, m_visibleDistance);
            float start = end - Mathf.Clamp(m_fadeLength, .01f, end);
            m_material.SetFloat(s_spirit, m_spirit);
            m_material.SetVector(s_center, m_wagon.transform.position);
            m_material.SetVector(s_range, new Vector4(start, end, 0, 0));
        }

        private void OnDisable()
        {
            if (!m_material) return;
            for (int i = 0; i < m_originals.Length; i++)
                if (m_rails[i] && m_rails[i].sharedMaterial == m_material)
                    m_rails[i].sharedMaterial = m_originals[i];
            Destroy(m_material);
            m_material = null;
        }
    }
}
