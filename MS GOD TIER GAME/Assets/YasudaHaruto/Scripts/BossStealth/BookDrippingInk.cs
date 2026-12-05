using UnityEngine;
using UnityEngine.UI;
using YasudaHaruto.BookValidation;

namespace YasudaHaruto
{
    /// <summary>本の矩形に追従する視覚効果。入力用コンポーネントを持たず、ページの状態を書き換えない。</summary>
    public sealed class BookDrippingInk : MonoBehaviour
    {
        private BookGameDragInput book;
        private BookNetworkClient client;
        private Canvas canvas;
        private RawImage image;
        private Material ink;
        private float elapsed, duration;

        public void Bind(BookNetworkClient source, BookGameDragInput input)
        {
            book = input;
            client = source;
            client.TemporaryInkReceived += Show;
        }

        public void Show(float seconds)
        {
            if (!canvas)
            {
                var layer = new GameObject("Dripping ink", typeof(RectTransform), typeof(Canvas));
                layer.transform.SetParent(transform, false);
                canvas = layer.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 31500;
                image = new GameObject("Page splashes", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                image.transform.SetParent(layer.transform, false);
                image.raycastTarget = false;
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.zero;
                image.rectTransform.pivot = Vector2.zero;
                ink = new Material(Resources.Load<Shader>("BookObstacles/DrippingInk"));
                image.material = ink;
            }
            elapsed = 0f;
            duration = Mathf.Max(.1f, seconds);
            ink.SetFloat("_Progress", 0f);
            canvas.enabled = true;
        }

        private void LateUpdate()
        {
            if (!canvas || !canvas.enabled) return;
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= duration) { canvas.enabled = false; return; }
            Rect? rect = book.GetBookScreenRect();
            image.enabled = rect.HasValue;
            if (!rect.HasValue) return;
            image.rectTransform.anchoredPosition = rect.Value.min / canvas.scaleFactor;
            image.rectTransform.sizeDelta = rect.Value.size / canvas.scaleFactor;
            ink.SetFloat("_Progress", elapsed / duration);
        }

        private void OnDestroy()
        {
            if (client) client.TemporaryInkReceived -= Show;
            if (ink) Destroy(ink);
        }
    }
}
