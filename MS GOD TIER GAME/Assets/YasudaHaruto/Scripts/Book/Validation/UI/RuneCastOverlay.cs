using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YasudaHaruto.BookValidation
{
    /// <summary>完成したルーンをつかんだ指を追跡し、照準中は本の上に暗幕を表示する。</summary>
    public sealed class RuneCastOverlay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        private RuneTraceController m_controller;
        private RunePageView m_view;
        private Func<Rect?> m_book;
        private Vector2 m_origin;
        private Vector2 m_grabOffset;
        private RuneCastGuideGraphic m_shadeGraphic;
        private Material m_shadeMaterial;
        private float m_radiusRatio, m_shadeOpacity;
        private int? m_pointer;
        private float m_aim;

        public Vector2 Center => m_book() is Rect book ? book.min + Vector2.Scale(book.size, m_origin) : Vector2.zero;
        public float Radius => (m_book()?.height ?? 0f) * m_radiusRatio;

        public void Configure(RuneTraceController controller, Func<Rect?> book, Vector2 origin,
            float radiusRatio, float shade, RunePageView view)
        {
            m_controller = controller;
            m_view = view;
            m_book = book;
            m_origin = origin;
            // The completed trace spans at most this fraction of book height.
            m_radiusRatio = Mathf.Max(radiusRatio, RuneSpellSettings.GlowHeightRatio * .91f * .75f * .71f);
            float transmission = 1f - Mathf.Clamp01(shade);
            m_shadeOpacity = 1f - transmission * transmission;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            gameObject.AddComponent<GraphicRaycaster>();
            m_shadeGraphic = new GameObject("Aim Shade", typeof(RectTransform), typeof(CanvasRenderer))
                .AddComponent<RuneCastGuideGraphic>();
            RectTransform shadeRect = m_shadeGraphic.rectTransform;
            shadeRect.SetParent(transform, false);
            shadeRect.anchorMin = Vector2.zero;
            shadeRect.anchorMax = Vector2.one;
            shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero;
            m_shadeGraphic.canvasRenderer.cullTransparentMesh = false;
            m_shadeGraphic.SetShade(0f);

            Shader shader = Resources.Load<Shader>("RuneSpell/RuneCastComposite");
            if (shader != null)
            {
                m_shadeMaterial = new Material(shader);
                m_shadeMaterial.EnableKeyword("RUNE_VIGNETTE");
                m_shadeGraphic.material = m_shadeMaterial;
            }
        }

        private void LateUpdate()
        {
            if (!(m_book() is Rect book) || book.width <= 0f || book.height <= 0f)
            {
                m_shadeGraphic.SetShade(0f);
                return;
            }

            RuneSpellEffect effect = m_view != null ? m_view.SpellEffect : null;
            float progress = effect != null && effect.IsVisible ? effect.GatherProgress : 1f;
            float fade = Mathf.SmoothStep(0f, 1f, (progress - 0.12f) / 0.65f);
            m_shadeGraphic.SetShade(m_shadeOpacity * fade);
            if (m_shadeMaterial == null)
                return;

            RectTransform shadeRect = m_shadeGraphic.rectTransform;
            Rect bounds = shadeRect.rect;
            if (bounds.width <= 0f || bounds.height <= 0f)
                return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(shadeRect, book.center, null, out Vector2 center);
            m_shadeMaterial.SetVector("_Vignette", new Vector4(
                (center.x - bounds.xMin) / bounds.width, (center.y - bounds.yMin) / bounds.height,
                book.width * 0.53f / bounds.width, book.height * 0.60f / bounds.height));
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (m_pointer.HasValue || data.button != PointerEventData.InputButton.Left ||
                Vector2.Distance(data.position, Center) > Radius || !m_controller.TryBeginCast()) return;
            m_pointer = data.pointerId;
            m_grabOffset = Center - data.position;
            Move(data.position, true);
        }

        private void Move(Vector2 pointer, bool force)
        {
            if (!(m_book() is Rect book) || book.width <= 0f || book.height <= 0f) return;
            Vector2 center = book.min + Vector2.Scale(book.size, m_origin);
            Vector2 position = pointer + m_grabOffset;
            position.x = m_controller.UsesThreeDirections ? Mathf.Clamp(position.x, book.xMin, book.xMax) : center.x;
            position.y = Mathf.Clamp(position.y, book.yMin, book.yMax);
            float aim = Mathf.InverseLerp(book.xMin, book.xMax, position.x);
            m_view?.SetSpellDrag(position - center);
            if (force || !Mathf.Approximately(aim, m_aim))
                m_controller.SetAimPosition(aim);
            m_aim = aim;
        }

        public void OnDrag(PointerEventData data)
        {
            if (m_pointer == data.pointerId) Move(data.position, false);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (m_pointer != data.pointerId) return;
            Move(data.position, false);
            m_pointer = null;
            // 既存の発射先にも互換の方向を渡す。PCが取得する照準値は丸めない。
            var direction = m_aim < 1f / 3f ? MAGIC_CAST_DIRECTION.LEFT :
                m_aim > 2f / 3f ? MAGIC_CAST_DIRECTION.RIGHT : MAGIC_CAST_DIRECTION.CENTER;
            m_controller.ConfirmCast(m_controller.UsesThreeDirections ? direction : MAGIC_CAST_DIRECTION.CENTER);
            Hide();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Cancel();
        }

        private void Cancel()
        {
            if (!m_pointer.HasValue) return;
            m_pointer = null;
            m_controller.CancelCastGesture();
            m_view?.CancelSpellDrag();
        }

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            if (m_shadeMaterial == null)
                return;
            if (Application.isPlaying)
                Destroy(m_shadeMaterial);
            else
                DestroyImmediate(m_shadeMaterial);
        }

        public void Hide()
        {
            Cancel();
            gameObject.SetActive(false);
        }
    }
}
