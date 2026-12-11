using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace YasudaHaruto
{
    /// <summary>話者の頭上に日本語の字幕を表示する。カメラの補間中も同じ話者を追従する。</summary>
    public sealed class BedroomGhostCaption : MonoBehaviour
    {
        [SerializeField] private Font m_font;
        [SerializeField, Min(.01f)] private float m_secondsPerCharacter = .085f;
        [SerializeField] private float m_headHeight = 1.15f;
        private Canvas m_canvas;
        private Text m_text;
        private Transform m_speaker;

        public IEnumerator Reveal(Transform speaker, string line, System.Action onComplete = null)
        {
            if (!m_canvas) CreateCaption();
            m_speaker = speaker;
            m_canvas.enabled = true;
            // 文字数が増えても先頭の位置が動かないよう全文の幅を先に確保する。
            m_text.text = line;
            m_text.rectTransform.sizeDelta = new Vector2(m_text.preferredWidth + 8, 44);
            float elapsed = 0;
            int shown = 0;
            while (shown < line.Length)
            {
                shown = Mathf.Min(line.Length, 1 + (int)(elapsed / m_secondsPerCharacter));
                m_text.text = line.Substring(0, shown);
                if (shown == line.Length)
                {
                    onComplete?.Invoke();
                    yield break;
                }
                yield return null;
                elapsed += Time.deltaTime;
            }
        }

        public void Hide()
        {
            m_speaker = null;
            if (m_canvas) m_canvas.enabled = false;
        }

        private void CreateCaption()
        {
            var root = new GameObject("Bedroom conversation", typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            m_canvas = root.GetComponent<Canvas>();
            m_canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            m_canvas.sortingOrder = 5;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;

            var label = new GameObject("Speaker line", typeof(RectTransform), typeof(Text), typeof(Outline));
            label.transform.SetParent(root.transform, false);
            m_text = label.GetComponent<Text>();
            m_text.font = m_font;
            m_text.fontSize = 28;
            m_text.alignment = TextAnchor.MiddleLeft;
            m_text.horizontalOverflow = HorizontalWrapMode.Overflow;
            m_text.raycastTarget = false;
            label.GetComponent<Outline>().effectColor = new Color(0, 0, 0, .95f);
        }

        private void LateUpdate()
        {
            var camera = Camera.main;
            if (!m_speaker || !camera) return;
            var pos = camera.WorldToScreenPoint(m_speaker.position + Vector3.up * m_headHeight);
            m_canvas.enabled = pos.z > 0;
            float margin = Mathf.Min(Screen.width * .5f, m_text.rectTransform.rect.width * m_canvas.scaleFactor * .5f + 8);
            m_text.rectTransform.position = new Vector3(Mathf.Clamp(pos.x, margin, Screen.width-margin),
                Mathf.Clamp(pos.y, 24, Screen.height-24), 0);
        }
    }
}
