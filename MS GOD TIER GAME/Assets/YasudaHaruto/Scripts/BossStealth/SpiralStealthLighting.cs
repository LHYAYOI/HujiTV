using Hatake.ScreenFx;
using UnityEngine;
using UnityEngine.UI;

namespace YasudaHaruto
{
    /// <summary>ステルス中の乗車画面の明暗と、接近・被弾を知らせる灰色の縁を管理する。</summary>
    internal sealed class SpiralStealthLighting : MonoBehaviour
    {
        private ScreenEdgeFx m_edge;
        private Image m_shade;
        private Color m_originalColor;
        private float m_originalWeight;
        private float m_damagePulse;
        private Light m_lantern;
        private float m_fullIntensity, m_lampLevel;
        private const float LampFadeSeconds = .65f;

        public void Begin(ScreenEffectManager damageScreen, Light lantern)
        {
            m_lantern = lantern;
            m_fullIntensity = lantern.intensity;
            m_lampLevel = 1f;
            lantern.enabled = true;
            // ダメージ演出と同じ縁の模様を使い、後半戦へ渡す前に元の設定へ戻す。
            if (damageScreen && damageScreen.TryGetComponent(out m_edge)) SaveEdge();

            var overlay = new GameObject("Stealth lamp shade", typeof(RectTransform), typeof(Canvas));
            overlay.transform.SetParent(transform, false);
            overlay.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var panel = new GameObject("Darkness", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(overlay.transform, false);
            m_shade = panel.GetComponent<Image>();
            m_shade.rectTransform.anchorMin = Vector2.zero;
            m_shade.rectTransform.anchorMax = Vector2.one;
            m_shade.rectTransform.offsetMin = m_shade.rectTransform.offsetMax = Vector2.zero;
            m_shade.raycastTarget = false;
            m_shade.color = Color.clear;
        }

        public void ShowDamage() => m_damagePulse = 1f;

        public void UpdateFeedback(bool lit, float proximity, float dt)
        {
            // 物理ライトの届かない壁でも消灯が伝わるよう、乗車画面全体を短くフェードする。
            m_lampLevel = Mathf.MoveTowards(m_lampLevel, lit ? 1f : 0f, dt / LampFadeSeconds);
            float brightness = Mathf.SmoothStep(0f, 1f, m_lampLevel);
            m_lantern.intensity = m_fullIntensity * brightness;
            m_lantern.enabled = m_lampLevel > 0f;
            float alpha = .37f * (1f - brightness);
            m_shade.color = new Color(0f, 0f, 0f, alpha);
            if (!m_edge) return;
            m_edge.Grunge.color = new Color(.50f, .50f, .50f, 1f);
            m_edge.GrungeWeight = proximity * .065f + m_damagePulse * .075f;
            m_damagePulse = Mathf.MoveTowards(m_damagePulse, 0f, dt / 1.2f);
        }

        private void OnEnable()
        {
            if (m_edge) SaveEdge();
            if (m_shade) m_shade.enabled = true;
        }

        private void SaveEdge()
        {
            m_originalColor = m_edge.Grunge.color;
            m_originalWeight = m_edge.GrungeWeight;
        }

        private void OnDisable()
        {
            if (m_shade) m_shade.enabled = false;
            if (!m_edge) return;
            m_edge.Grunge.color = m_originalColor;
            m_edge.GrungeWeight = m_originalWeight;
        }
    }
}
