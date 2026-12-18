using UnityEngine;
using UnityEngine.Rendering;

namespace YasudaHaruto
{
    // 廊下のムード遷移は進めたまま、乗車カメラの描画中だけ平行光の色を差し替える。
    internal sealed class RideNeutralSun : MonoBehaviour
    {
        // ターミナルでは従来の無彩色。屋内では呼び出し側が直射光だけを遮る。
        internal Color TargetColor { get; set; } = new Color(.55f, .55f, .55f);
        internal float Weight { get; set; } = 1f;
        internal Light ExcludedSpot { get; set; }
        private Light m_spot;
        private float m_originalIntensity;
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
            m_sun.color = Color.Lerp(m_original, TargetColor, Weight);

            // 隣接ルートのスポットに付いた光芒も、乗車画面の描画中だけ抑える。
            m_spot = ExcludedSpot;
            if (m_spot)
            {
                m_originalIntensity = m_spot.intensity;
                m_spot.intensity = Mathf.Lerp(m_originalIntensity, 0f, Weight);
            }
        }

        private void End(ScriptableRenderContext context, Camera camera)
        {
            if (camera == m_camera) Restore();
        }

        private void Restore()
        {
            if (m_spot) m_spot.intensity = m_originalIntensity;
            m_spot = null;
            if (m_sun) m_sun.color = m_original;
            m_sun = null;
            m_camera = null;
        }
    }
}
