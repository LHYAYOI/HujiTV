using UnityEngine;
using UnityEngine.Rendering;

namespace YasudaHaruto
{
    // 廊下のムード遷移は進めたまま、乗車カメラの描画中だけ平行光の色を差し替える。
    internal sealed class RideNeutralSun : MonoBehaviour
    {
        internal float Weight { get; set; } = 1f;
        private Light m_sun;
        private Camera m_camera;
        private Color m_original;

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            Restore();
        }

        private void Begin(ScriptableRenderContext context, Camera camera)
        {
            if (camera != Camera.main || m_camera || !RenderSettings.sun) return;
            m_camera = camera;
            m_sun = RenderSettings.sun;
            m_original = m_sun.color;
            m_sun.color = Color.Lerp(m_original, new Color(.55f, .55f, .55f), Weight);
        }

        private void End(ScriptableRenderContext context, Camera camera)
        {
            if (camera == m_camera) Restore();
        }

        private void Restore()
        {
            if (m_sun) m_sun.color = m_original;
            m_sun = null;
            m_camera = null;
        }
    }
}
