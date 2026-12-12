using UnityEngine;
using UnityEngine.UI;

namespace YasudaHaruto
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public sealed class SoftEdgePulse : MonoBehaviour
    {
        [SerializeField] private Shader m_shader;
        [SerializeField, Range(0f, 1f)] private float m_opacity = .65f;
        [SerializeField, Range(.1f, .85f)] private float m_reach = .36f;
        [SerializeField, Min(.05f)] private float m_riseSeconds = .85f;

        private Material m_material;
        private RawImage m_image;
        private float m_riseProgress;

        public void Configure(Camera camera, Shader shader)
        {
            m_shader = shader;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + .1f;
            canvas.sortingOrder = 10;
        }

        [ContextMenu("Play soft edge pulse")]
        public void Play()
        {
            if (!Application.isPlaying || !m_shader) return;
            if (!m_image)
            {
                var panel = new GameObject("Soft edge", typeof(RectTransform), typeof(RawImage));
                panel.transform.SetParent(transform, false);
                m_image = panel.GetComponent<RawImage>();
                var rect = m_image.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                m_image.raycastTarget = false;
                m_material = new Material(m_shader);
                m_image.material = m_material;
            }
            m_image.enabled = true;
        }

        [ContextMenu("Clear soft edge pulse")]
        public void Clear()
        {
            m_riseProgress = 0f;
            if (m_material) m_material.SetFloat("_Pulse", 0f);
            if (m_image) m_image.enabled = false;
        }

        private void Update()
        {
            if (!m_image || !m_image.enabled) return;
            m_riseProgress = Mathf.MoveTowards(m_riseProgress, 1f, Time.deltaTime / m_riseSeconds);
            m_material.SetFloat("_Pulse", Mathf.SmoothStep(0f, 1f, m_riseProgress));
            m_material.SetFloat("_Phase", Time.time);
            m_material.SetFloat("_Reach", m_reach);
            m_material.SetFloat("_Opacity", m_opacity);
        }

        private void OnDestroy()
        {
            if (m_material) Destroy(m_material);
        }
    }
}
