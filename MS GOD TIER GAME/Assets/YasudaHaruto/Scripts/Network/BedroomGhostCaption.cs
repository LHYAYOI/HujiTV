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
        [SerializeField] private StoryTextController m_template;
        [SerializeField, Range(-25, 25)] private float m_angle = 10;
        [SerializeField] private Vector2 m_offset = new Vector2(55, 35);
        [SerializeField] private Vector2 m_leftSpeakerOffset = new Vector2(126, 28);

        private StoryTextController m_story;
        private RectTransform m_label;
        private Canvas m_canvas;
        private Text m_text;
        private Transform m_speaker;

        private void Awake()
        {
            // TextEffectController.Start が待機状態に戻すので会話開始前に生成する。
            if (m_template)
            {
                CreateCaption();
                m_canvas.enabled = false;
            }
        }

        public IEnumerator Reveal(Transform speaker, string line, System.Action onComplete = null)
        {
            if (!m_canvas) CreateCaption();
            m_speaker = speaker;
            m_canvas.enabled = true;
            if (m_story)
            {
                var text = m_story.GetComponentInChildren<TMPro.TMP_Text>();
                text.text = line;
                m_label.sizeDelta = new Vector2(text.preferredWidth + 12, 52);
                m_story.SetCharTimingOverride(.15f, m_secondsPerCharacter);
                m_story.Appear();
                yield return new WaitForSeconds((line.Length - 1) * m_secondsPerCharacter + .15f);
                onComplete?.Invoke();
                yield break;
            }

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

            if (m_template)
            {
                m_story = Instantiate(m_template, root.transform, false);
                m_label = (RectTransform)m_story.transform;
                m_label.localScale = Vector3.one;
                m_label.pivot = new Vector2(.5f, .5f);
                var text = m_story.GetComponentInChildren<TMPro.TMP_Text>();
                text.rectTransform.localScale = Vector3.one;
                text.rectTransform.localRotation = Quaternion.identity;
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
                text.alignment = TMPro.TextAlignmentOptions.Center;
                text.fontSize = 30;
                text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                text.raycastTarget = false;
                text.text = "";
                return;
            }

            var label = new GameObject("Speaker line", typeof(RectTransform), typeof(Text), typeof(Outline));
            label.transform.SetParent(root.transform, false);
            m_text = label.GetComponent<Text>();
            m_label = m_text.rectTransform;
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
            float side = pos.x < Screen.width * .5f ? -1 : 1;
            var offset = side < 0 ? m_leftSpeakerOffset : m_offset;
            float scale = m_canvas.scaleFactor;
            m_label.localRotation = Quaternion.Euler(0, 0, side * m_angle);
            // 傾けた長文の下端が話者にかからないよう、回転分も上に逃がす。
            float lift = Mathf.Abs(Mathf.Sin(m_angle * Mathf.Deg2Rad)) * m_label.rect.width * .5f;
            float x = Mathf.Min(Screen.width * .5f, (m_label.rect.width * .5f + 10) * scale);
            float y = Mathf.Min(Screen.height * .5f, (lift + 26) * scale);
            m_label.position = new Vector3(
                Mathf.Clamp(pos.x + offset.x * scale, x, Screen.width - x),
                Mathf.Clamp(pos.y + (lift + offset.y) * scale, y, Screen.height - y), 0);
        }
    }
}
