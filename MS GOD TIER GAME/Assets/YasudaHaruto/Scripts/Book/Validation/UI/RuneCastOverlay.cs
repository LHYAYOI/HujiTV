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
        private readonly Image[] m_arrows = new Image[3];
        private Sprite[] m_frames;
        private int m_selected = -1;
        private float m_selectedAt;

        // 判定には静止時の寸法を使う。強調表示の拡大で判定範囲が揺れないようにする。
        private static Vector2 ArrowCenter(Rect book, int index) =>
            book.min + Vector2.Scale(book.size, new Vector2(.22f + index * .28f, index == 1 ? .87f : .81f));

        private static float ArrowAngle(int index) => (1 - index) * 35f;
        private static float ArrowHeight(Rect book, bool selected = false) =>
            Mathf.Min(book.height * .36f, book.width * .345f) * (selected ? 1.25f : 1.12f);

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

            m_frames = Resources.LoadAll<Sprite>("RuneSpell/DirectionFrames");
            Array.Sort(m_frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            for (int i = 0; i < m_arrows.Length; i++)
            {
                var arrow = new GameObject(((MAGIC_CAST_DIRECTION)i).ToString(), typeof(RectTransform)).AddComponent<Image>();
                arrow.rectTransform.SetParent(transform, false);
                arrow.raycastTarget = false;
                arrow.preserveAspect = true;
                arrow.gameObject.SetActive(false);
                m_arrows[i] = arrow;
            }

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
            RefreshArrows(book, fade);
            if (m_shadeMaterial == null)
                return;

            RectTransform shadeRect = m_shadeGraphic.rectTransform;
            Rect bounds = shadeRect.rect;
            if (bounds.width <= 0f || bounds.height <= 0f)
                return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(shadeRect, Center, null, out Vector2 center);
            m_shadeMaterial.SetVector("_Vignette", new Vector4(
                (center.x - bounds.xMin) / bounds.width, (center.y - bounds.yMin) / bounds.height,
                book.height * 0.25f / bounds.width, book.height * 0.25f / bounds.height));
        }

        private bool HasArrow(int index) => m_controller.UsesThreeDirections ||
            (m_controller.CastsInPlace && index == (int)MAGIC_CAST_DIRECTION.CENTER);

        private void RefreshArrows(Rect book, float fade)
        {
            for (int i = 0; i < m_arrows.Length; i++)
            {
                var arrow = m_arrows[i];
                bool visible = HasArrow(i) && m_frames.Length > 0 && fade > 0f;
                arrow.gameObject.SetActive(visible);
                if (!visible) continue;
                bool selected = i == m_selected;
                int frame = selected ? Mathf.FloorToInt((Time.unscaledTime - m_selectedAt) * 24f) % m_frames.Length : 0;
                arrow.sprite = m_frames[frame];
                arrow.color = selected ? new Color(1f, .9f, .28f, fade) : new Color(1f, 1f, 1f, .8f * fade);
                var rect = arrow.rectTransform;
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, ArrowCenter(book, i), null, out var local);
                rect.anchoredPosition = local;
                float height = ArrowHeight(book, selected);
                rect.sizeDelta = new Vector2(height * arrow.sprite.rect.width / arrow.sprite.rect.height, height);
                rect.localRotation = Quaternion.Euler(0f, 0f, ArrowAngle(i));
            }
        }

        private void SelectAt(Rect book, Vector2 rune)
        {
            int hit = -1;
            float nearest = float.PositiveInfinity;
            if (m_frames.Length > 0)
            {
                float height = ArrowHeight(book);
                // 連番画像の透明な余白を除いた矢印と、移動中のルーンの円が重なるかを調べる。
                Vector2 half = new Vector2(height * .21f, height * .35f);
                for (int i = 0; i < m_arrows.Length; i++)
                {
                    if (!HasArrow(i)) continue;
                    Vector2 offset = Quaternion.Euler(0f, 0f, -ArrowAngle(i)) * (rune - ArrowCenter(book, i));
                    Vector2 outside = Vector2.Max(Vector2.zero, new Vector2(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) - half);
                    if (outside.sqrMagnitude > Radius * Radius || offset.sqrMagnitude >= nearest) continue;
                    hit = i;
                    nearest = offset.sqrMagnitude;
                }
            }
            if (hit != m_selected) m_selectedAt = Time.unscaledTime;
            m_selected = hit;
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
            position.x = (m_controller.UsesThreeDirections || m_controller.CastsInPlace) ? Mathf.Clamp(position.x, book.xMin, book.xMax) : center.x;
            position.y = Mathf.Clamp(position.y, book.yMin, book.yMax);
            SelectAt(book, position);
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
            if ((m_controller.UsesThreeDirections || m_controller.CastsInPlace) && m_selected < 0)
            {
                Cancel(animateReturn: true);
                return;
            }
            var direction = m_controller.UsesThreeDirections ? (MAGIC_CAST_DIRECTION)m_selected : MAGIC_CAST_DIRECTION.CENTER;
            m_pointer = null;
            m_controller.ConfirmCast(direction);
            Hide();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Cancel();
        }

        private void Cancel(bool animateReturn = false)
        {
            if (!m_pointer.HasValue) return;
            m_pointer = null;
            m_selected = -1;
            m_controller.SetAimPosition(.5f);
            m_controller.CancelCastGesture();
            m_view?.CancelSpellDrag(animateReturn);
        }

        private void OnDisable()
        {
            Cancel();
            m_selected = -1;
        }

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
