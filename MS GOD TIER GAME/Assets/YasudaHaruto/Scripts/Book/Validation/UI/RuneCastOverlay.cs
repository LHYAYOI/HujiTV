using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YasudaHaruto.BookValidation
{
    /// <summary>完成したルーンをつかんだ指だけを追跡する。透明な入力面で下の本への誤操作を防ぐ。</summary>
    public sealed class RuneCastOverlay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        private RuneTraceController m_controller;
        private RunePageView m_view;
        private Func<Rect?> m_book;
        private Vector2 m_origin;
        private float m_radiusRatio, m_grabOffset;
        private int? m_pointer;
        private float m_aim;

        public Vector2 Center => m_book() is Rect book ? book.min + Vector2.Scale(book.size, m_origin) : Vector2.zero;
        public float Radius => (m_book()?.height ?? 0f) * m_radiusRatio;

        public void Configure(RuneTraceController controller, Func<Rect?> book, Vector2 origin,
            float radiusRatio, RunePageView view)
        {
            m_controller = controller;
            m_view = view;
            m_book = book;
            m_origin = origin;
            // The completed trace spans at most this fraction of book height.
            m_radiusRatio = Mathf.Max(radiusRatio, RuneSpellSettings.GlowHeightRatio * .91f * .75f * .71f);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            gameObject.AddComponent<GraphicRaycaster>();
            var surface = gameObject.AddComponent<Image>();
            surface.color = Color.clear;
            surface.canvasRenderer.cullTransparentMesh = false;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (m_pointer.HasValue || data.button != PointerEventData.InputButton.Left ||
                Vector2.Distance(data.position, Center) > Radius || !m_controller.TryBeginCast()) return;
            m_pointer = data.pointerId;
            m_grabOffset = Center.x - data.position.x;
            Move(data.position.x, true);
        }

        private void Move(float pointerX, bool force)
        {
            if (!(m_book() is Rect book) || book.width <= 0f) return;
            float x = m_controller.UsesThreeDirections ? Mathf.Clamp(pointerX + m_grabOffset, book.xMin, book.xMax) : Center.x;
            float aim = Mathf.InverseLerp(book.xMin, book.xMax, x);
            m_view?.SetSpellDrag(Vector2.right * (x - Center.x));
            if (force || !Mathf.Approximately(aim, m_aim))
                m_controller.SetAimPosition(aim);
            m_aim = aim;
        }

        public void OnDrag(PointerEventData data)
        {
            if (m_pointer == data.pointerId) Move(data.position.x, false);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (m_pointer != data.pointerId) return;
            Move(data.position.x, false);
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

        public void Hide()
        {
            Cancel();
            gameObject.SetActive(false);
        }
    }
}
