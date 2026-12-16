using UnityEngine;
using UnityEngine.UI;
using YasudaHaruto.BookValidation;

namespace YasudaHaruto
{
    /// <summary>本の矩形に追従する視覚効果。入力用コンポーネントを持たず、ページの状態を書き換えない。</summary>
    public sealed class BookDrippingInk : MonoBehaviour
    {
        [SerializeField] private PlayerController m_damageSource;
        [SerializeField, Min(.1f)] private float m_damageInkSeconds = 5f;
        [Header("汚れ付着 SE 設定")]
        [SerializeField] private string m_paintSeId = "GhostPaint_SE";
        [SerializeField, Min(0f)] private float m_paintSeDelay = 0.05f;
        [SerializeField, Min(0f)] private float m_paintSeMinInterval = 0.08f;
        private static float g_lastPaintSeTime = -999f;
        private BookGameDragInput book;
        private BookNetworkClient client;
        private Canvas canvas;
        private RectTransform spread;
        private Material ink;
        private float elapsed, duration;

        private void OnEnable()
        {
            if (m_damageSource) m_damageSource.DamageTaken += ShowDamageInk;
        }

        private void OnDisable()
        {
            if (m_damageSource) m_damageSource.DamageTaken -= ShowDamageInk;
        }

        private void ShowDamageInk()
        {
            Show(m_damageInkSeconds);
            if (BookNetworkServer.Instance) BookNetworkServer.Instance.SendTemporaryInk(m_damageInkSeconds);
        }

        public void Bind(BookNetworkClient source, BookGameDragInput input)
        {
            book = input;
            client = source;
            if (client)
            {
                client.TemporaryInkReceived += Show;
                client.TintedInkReceived += ShowTinted;
            }
        }

        public void Show(float seconds) => ShowInk(seconds, null);
        public void ShowTinted(float seconds, Color32 color) => ShowInk(seconds, color);

        private void ShowInk(float seconds, Color32? tint)
        {
            if (!canvas)
            {
                var layer = new GameObject("Dripping ink", typeof(RectTransform), typeof(Canvas));
                layer.transform.SetParent(transform, false);
                canvas = layer.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 31500;
                spread = new GameObject("Damage ink area", typeof(RectTransform)).GetComponent<RectTransform>();
                spread.SetParent(layer.transform, false);
                spread.anchorMin = spread.anchorMax = spread.pivot = Vector2.zero;
                ink = new Material(Resources.Load<Shader>("BookObstacles/DrippingInk"));

                // 通常の4段階目と同じ8枚を、同じ順番・見開き座標で重ねる。
                var art = Resources.Load<ObstacleData>("BookObstacles/Rub");
                for (int slot = 0; slot < PageObstacleState.SLOT_COUNT; slot++)
                    AddPatch(art, slot, 0);
                for (int part = 1; part <= art.ExtraPartCount; part++)
                    AddPatch(art, PageObstacleState.SLOT_COUNT - 1, part);
            }
            ink.SetFloat("_WaxAmount", tint.HasValue ? 1f : 0f);
            if (tint.HasValue) ink.SetColor("_WaxTint", tint.Value);
            elapsed = 0f;
            duration = Mathf.Max(.1f, seconds);
            UpdateInkMotion();
            canvas.enabled = true;
            TryPlayPaintSe();
        }

        private void TryPlayPaintSe()
        {
            if (string.IsNullOrEmpty(m_paintSeId) || AudioManager.Instance == null)
            {
                return;
            }

            if (m_paintSeMinInterval > 0f && Time.unscaledTime - g_lastPaintSeTime < m_paintSeMinInterval)
            {
                return;
            }

            g_lastPaintSeTime = Time.unscaledTime;
            AudioManager.Instance.PlaySE(m_paintSeId, transform.position, m_paintSeDelay);
        }

        private void AddPatch(ObstacleData art, int slot, int part)
        {
            Rect placement = art.GetPartPlacement(slot, part);
            var image = new GameObject("Ink patch", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(spread, false);
            image.texture = art.GetPartTexture(slot, part);
            image.color = art.Color;
            image.material = ink;
            image.raycastTarget = false;

            // 着弾時の広がりと下に垂れる部分の余白。紙面の境界だけで切り取る。
            Vector2 margin = placement.size * .1f;
            Vector2 min = Vector2.Max(Vector2.zero, placement.min - margin - Vector2.up * placement.height * 1.6f);
            Vector2 max = Vector2.Min(Vector2.one, placement.max + margin);
            image.rectTransform.anchorMin = min;
            image.rectTransform.anchorMax = max;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.uvRect = new Rect((min.x - placement.x) / placement.width, (min.y - placement.y) / placement.height,
                (max.x - min.x) / placement.width, (max.y - min.y) / placement.height);
        }

        private void LateUpdate()
        {
            if (!canvas || !canvas.enabled) return;
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= duration) { canvas.enabled = false; return; }
            // 本は紙面に追従し、乗車画面では同じ演出を画面全体に重ねる。
            Rect? rect = book ? book.GetBookScreenRect() : canvas.pixelRect;
            spread.gameObject.SetActive(rect.HasValue);
            if (!rect.HasValue) return;
            spread.anchoredPosition = rect.Value.min / canvas.scaleFactor;
            spread.sizeDelta = rect.Value.size / canvas.scaleFactor;
            UpdateInkMotion();
        }

        private void UpdateInkMotion()
        {
            // 着弾は短い一拍。表示時間を調整しても、通常は同じ速さで紙面に広がる。
            float impact = Mathf.Clamp01(elapsed / Mathf.Min(.32f, duration * .35f));
            ink.SetFloat("_Impact", impact);
            ink.SetFloat("_Progress", elapsed / duration);
        }

        private void OnDestroy()
        {
            if (client)
            {
                client.TemporaryInkReceived -= Show;
                client.TintedInkReceived -= ShowTinted;
            }
            if (ink) Destroy(ink);
        }
    }
}
