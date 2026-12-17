using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace YasudaHaruto
{
    internal sealed class GuideResultPaper : MonoBehaviour
    {
        [SerializeField] private string m_pageSeId = "Page_SE";
        [SerializeField, Min(0f)] private float m_pageSeDelay = 0.16f;

        private Camera m_camera;
        private Transform m_cart;
        private RectTransform m_sheet;
        private Image m_stamp;
        private readonly CanvasGroup[] m_completed = new CanvasGroup[2];
        private readonly Image[][] m_layers = new Image[4][];

        private RectTransform m_screen;
        private Vector2 m_slot;
        private float m_focus;
        private float m_widthFraction;
        private float m_heightFraction;

        internal void Initialize(Camera camera, Transform cart, RectTransform screen,
            GuideResultCatalog.Entry entry, int index, int count)
        {
            m_camera = camera;
            m_cart = cart;
            m_screen = screen;
            m_sheet = (RectTransform)transform;
            m_sheet.sizeDelta = new Vector2(620, 360);
            int columns = Mathf.CeilToInt(count / (count > 3 ? 2f : 1f));
            int rows = Mathf.CeilToInt((float)count / columns);
            int row = index / columns;
            int rowCount = Mathf.Min(columns, count - row * columns);
            m_slot = new Vector2(.5f + (index % columns - (rowCount - 1) * .5f) * .92f / columns,
                .69f + ((rows - 1) * .5f - row) * .54f / rows);
            m_widthFraction = .88f / columns;
            m_heightFraction = .50f / rows;
            for (int i = 0; i < m_layers.Length; i++)
            {
                bool complete = i >= 2;
                var layer = Rect(complete ? "解放した紙面" : "未解放の紙面", m_sheet);
                layer.sizeDelta = new Vector2(310,360);
                layer.anchoredPosition = new Vector2(i % 2 == 0 ? -155 : 155,0);
                if (complete) m_completed[i - 2] = layer.gameObject.AddComponent<CanvasGroup>();
                m_layers[i] = new Image[0];
            }
            Draw(0, entry.hidden.LeftVisualData);
            Draw(1, entry.hidden.RightVisualData);
            Draw(2, entry.complete.LeftVisualData);
            Draw(3, entry.complete.RightVisualData);
            if (entry.stamp)
            {
                m_stamp = System.Array.Find(m_layers[3], image => image.sprite == entry.stamp);
                if (m_stamp)
                {
                    var rect = m_stamp.rectTransform;
                    rect.pivot = new Vector2(.5f, .5f);
                    rect.anchoredPosition += Vector2.Scale(rect.sizeDelta, new Vector2(.5f, -.5f));
                    m_stamp.enabled = false;
                }
            }
            foreach (var layer in m_completed) layer.alpha = 0;
            Position(0);
        }

        private static RectTransform Rect(string label, Transform parent)
        {
            var r = (RectTransform)new GameObject(label, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            return r;
        }

        private void Draw(int layerIndex, BookPageData data)
        {
            var paper = m_sheet.GetChild(layerIndex).gameObject.AddComponent<Image>();
            paper.color = data.BackgroundColor;
            paper.raycastTarget = false;
            var images = m_layers[layerIndex];
            int old = images.Length;
            if (old < data.Images.Count)
            {
                System.Array.Resize(ref images, data.Images.Count);
                m_layers[layerIndex] = images;
                for (int i = old; i < images.Length; i++)
                {
                    var r = Rect("印刷", m_sheet.GetChild(layerIndex));
                    r.anchorMin = r.anchorMax = r.pivot = new Vector2(0,1);
                    images[i] = r.gameObject.AddComponent<Image>();
                    images[i].raycastTarget = false;
                }
            }
            for (int i = 0; i < images.Length; i++)
            {
                images[i].enabled = i < data.Images.Count;
                if (!images[i].enabled) continue;
                var art = data.Images[i];
                images[i].sprite = art.Sprite;
                // Match the book's concealed text and reset the material when this layer is reused.
                images[i].material = art.Material;
                images[i].rectTransform.anchoredPosition = new Vector2(art.Position.x,-art.Position.y);
                images[i].rectTransform.sizeDelta = art.Size;
            }
        }

        internal const float RevealSeconds = 1.65f;
        internal const float FlightSeconds = .72f;

        private void PressStamp(float time)
        {
            if (!m_stamp || time < 1.17f) return;
            m_stamp.enabled = true;
            float t = Mathf.Clamp01((time - 1.17f) / .26f);
            float scale = t < .65f ? Mathf.Lerp(1.48f, .91f, t / .65f)
                : Mathf.SmoothStep(.91f, 1f, (t - .65f) / .35f);
            m_stamp.color = new Color(1, 1, 1, Mathf.Clamp01(t * 3f));
            m_stamp.rectTransform.localScale = Vector3.one * scale;
        }

        internal IEnumerator Reveal()
        {
            m_sheet.SetAsLastSibling();
            if (AudioManager.Instance != null && !string.IsNullOrEmpty(m_pageSeId))
            {
                Vector3 sePosition = m_cart != null ? m_cart.position : transform.position;
                AudioManager.Instance.PlaySE(m_pageSeId, sePosition, m_pageSeDelay);
            }
            // Use the book acquisition shader on both halves of this spread.
            var settings = hatake.BookPageState.AcquireSettings.Default;
            var shader = Resources.Load<Shader>("BookPageOverlay");
            var lights = new RawImage[2];
            for (int i = 0; i < lights.Length; i++)
            {
                var rect = Rect("取得の光", m_sheet);
                rect.sizeDelta = new Vector2(310, 360);
                rect.anchoredPosition = new Vector2(i == 0 ? -155 : 155, 0);
                var light = rect.gameObject.AddComponent<RawImage>();
                light.raycastTarget = false;
                var material = new Material(shader);
                material.SetFloat("_Side", i);
                material.SetColor("_FillColor", settings.Color);
                material.SetVector("_Glow", new Vector4(settings.Glow, settings.RimGlow, settings.Flash, settings.Whiten));
                light.material = material;
                lights[i] = light;
            }
            for (float t = 0; t < RevealSeconds; t += Time.deltaTime)
            {
                m_focus = Mathf.SmoothStep(0f, 1f, t / .22f) *
                    (1f - Mathf.SmoothStep(0f, 1f, (t - 1.43f) / .22f));
                float fill = Mathf.Clamp01((t - .16f) / .48f);
                float fade = Mathf.SmoothStep(0, 1, (t - .76f) / .55f);
                if (t >= .64f) foreach (var layer in m_completed) layer.alpha = 1;
                PressStamp(t);
                foreach (var light in lights)
                {
                    var material = light.material;
                    material.SetFloat("_Fill", fill);
                    material.SetFloat("_FillAlpha", 1f - fade);
                    material.SetVector("_Edge", new Vector4(settings.EdgeWidth, settings.NoiseScale,
                        Mathf.Clamp01((t - .64f) / .12f) * (1f - fade), 0));
                }
                yield return null;
            }
            m_focus = 0f;
            PressStamp(RevealSeconds);
            foreach (var layer in m_completed) layer.alpha = 1;
            foreach (var light in lights)
            {
                Destroy(light.material);
                Destroy(light.gameObject);
            }
        }

        private void Position(float flight)
        {
            var anchor = Vector2.Lerp(m_slot, new Vector2(.5f, .68f), m_focus);
            if (flight > 0)
            {
                var seat = m_camera.WorldToViewportPoint(m_cart.TransformPoint(new Vector3(0,.45f,1.6f)));
                anchor = Vector2.Lerp(m_slot, new Vector2(Mathf.Clamp(seat.x,.25f,.75f),
                    Mathf.Clamp(seat.y,.02f,.28f)), flight);
            }
            m_sheet.anchorMin = m_sheet.anchorMax = anchor;
            m_sheet.anchoredPosition = Vector2.zero;
            float fit = Mathf.Min(m_screen.rect.width * m_widthFraction / 620f,
                m_screen.rect.height * m_heightFraction / 360f);
            float focusedFit = Mathf.Min(m_screen.rect.width * .78f / 620f, m_screen.rect.height * .56f / 360f);
            m_sheet.localScale = Vector3.one * (Mathf.Lerp(fit, focusedFit, m_focus) * (1f - flight));
            m_sheet.localRotation = Quaternion.Euler(0, 0, flight * 13f);
        }

        private void LateUpdate()
        {
            if (m_screen) Position(m_flight);
        }

        private float m_flight;

        internal IEnumerator FlyToCart(byte pageId)
        {
            bool notified = false;
            for (float t = 0; t < FlightSeconds; t += Time.deltaTime)
            {
                // Allow for server flush, client update and book capture before the sheet disappears.
                if (!notified && FlightSeconds - t <= Mathf.Min(.22f, 3f * Time.deltaTime) && BookNetworkServer.Instance)
                {
                    BookNetworkServer.Instance.RevealGuide(pageId);
                    notified = true;
                }
                m_flight = Mathf.SmoothStep(0, 1, t / FlightSeconds);
                yield return null;
            }
            if (!notified && BookNetworkServer.Instance) BookNetworkServer.Instance.RevealGuide(pageId);
            gameObject.SetActive(false);
        }
    }
}
