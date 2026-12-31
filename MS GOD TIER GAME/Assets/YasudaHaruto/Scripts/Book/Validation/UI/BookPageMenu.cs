using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YasudaHaruto.BookValidation
{
    /// <summary>
    /// 右ページの目次。移動先の番号だけを渡し、めくりやルーンの状態は本側で管理する。
    /// 座標は見開きの右上基準。画面の余白や解像度が変わっても本から離れない。
    /// </summary>
    internal sealed class BookPageMenu : MonoBehaviour
    {
        private const float RowHeight = 65f;
        private readonly List<Image> m_rows = new();
        private BookGameController m_book;
        private Font m_font;
        private Button m_toggle;
        private Image m_outside;
        private RectTransform m_origin;
        private RectTransform m_card;
        private CanvasGroup m_fade;
        private Sprite m_round;
        private bool m_open;
        private float m_progress;

        public void Initialize(BookGameController book, Font font)
        {
            m_book = book;
            m_font = font;
            m_round = CreateRoundSprite();

            // 左上の大全切り替えだけは外側タップの判定より前面に残す。
            m_outside = Box(transform, "Dismiss", 0, 0, 0, 0, Color.clear);
            var rect = m_outside.rectTransform;
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            AsButton(m_outside).onClick.AddListener(Close);
            m_origin = new GameObject("Page Index", typeof(RectTransform)).GetComponent<RectTransform>();
            m_origin.SetParent(transform, false);
            m_origin.anchorMin = m_origin.anchorMax = Vector2.zero;
            m_origin.sizeDelta = Vector2.zero;
            CloseAndHide();
        }

        public void Rebuild(IReadOnlyList<PageInstance> pages)
        {
            CloseAndHide();
            foreach (Transform child in m_origin)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            m_rows.Clear();
            bool spell = pages[0].Data.PageType == PAGE_TYPE.MAGIC;
            Color accent = spell ? new Color32(255, 151, 45, 255) : new Color32(149, 88, 166, 255);
            var button = Box(m_origin, "Menu", -78, -80, 94, 94, accent, 36);
            m_toggle = AsButton(button);
            m_toggle.onClick.AddListener(Open);
            for (int i = -1; i <= 1; i++)
                Box(button.transform, "Line", 0, 18 * i - 2, 38, 10, Color.white, 5);
            Ribbon(button.transform, 27, 29, 30);

            float height = 106 + pages.Count * RowHeight;
            float width = spell ? 304 : 354;
            m_card = new GameObject("Menu Card", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            m_card.SetParent(m_origin, false);
            m_card.sizeDelta = Vector2.zero;
            m_card.anchoredPosition = new Vector2(-20, -26);
            m_fade = m_card.GetComponent<CanvasGroup>();
            var border = Box(m_card, "Border", -width / 2, -height / 2, width, height, Color.white, 34);
            border.raycastTarget = true;
            var shadow = border.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.2f, .09f, .04f, .24f);
            shadow.effectDistance = new Vector2(5, -7);
            Box(border.transform, "Trim", 0, 0, width - 6, height - 6, accent, 31);
            Box(border.transform, "Paper", 0, 0, width - 34, height - 34, Color.white, 17);
            Ribbon(m_card, -width / 2, -38, 74);

            var close = Box(m_card, "Close", -51, -47, 64, 60, Color.clear);
            AsButton(close).onClick.AddListener(Close);
            foreach (int angle in new[] { -45, 45 })
                Box(close.transform, "Line", 0, 0, 28, 5, accent, 2).transform.localRotation = Quaternion.Euler(0, 0, angle);

            // 使えるページの並びをそのまま使う。チュートリアルの未解放ページは含めない。
            for (int i = 0; i < pages.Count; i++)
                AddRow(pages[i].Data, i + 1, width);

            m_card.gameObject.SetActive(false);
        }

        private void AddRow(PageData page, int spread, float width)
        {
            var row = Box(m_card, "Page " + spread, -width / 2, -80 - (spread - .5f) * RowHeight,
                width - 44, RowHeight, Color.clear);
            var button = AsButton(row);
            // 現在のページは黄色のまま。カーソルや指が重なったときだけ手前の帯を着色する。
            m_rows.Add(Box(row.transform, "Selected", 0, 0, width - 54, 54, new Color32(255, 220, 124, 255), 17));
            button.targetGraphic = Box(row.transform, "Hover", 0, 0, width - 54, 54, Color.white, 17);
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = colors.disabledColor = Color.clear;
            colors.highlightedColor = colors.pressedColor = new Color32(237, 136, 46, 255);
            colors.fadeDuration = 0f;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                Close();
                if (!m_book.CanSelectTab) return;
                m_book.MenuSelection = page;
                m_book.NavigateToTab(spread);
            });

            var icon = BookPageTabs.CreateIcon(page);
            icon.transform.SetParent(row.transform, false);
            icon.raycastTarget = false;
            icon.rectTransform.sizeDelta = new Vector2(47, 47);
            icon.rectTransform.anchoredPosition = new Vector2(60 - width / 2, 0);
            if (icon is RawImage raw && raw.texture)
            {
                float aspect = raw.uvRect.width * raw.texture.width / (raw.uvRect.height * raw.texture.height);
                raw.rectTransform.sizeDelta = new Vector2(48 * Mathf.Min(aspect, 1), 48 / Mathf.Max(aspect, 1));
            }

            var label = new GameObject("Title", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(row.transform, false);
            label.raycastTarget = false;
            label.rectTransform.sizeDelta = new Vector2(width - 123, 50);
            label.rectTransform.anchoredPosition = new Vector2(31, 0);
            label.font = m_font;
            label.fontSize = 26;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = 26;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.color = new Color32(62, 54, 54, 255);
            label.text = Title(page);
        }

        private static string Title(PageData page) => page.PageId switch
        {
            1 => "閉める", 2 => "落とす", 3 => "火をつける", 4 => "バリアを張る",
            5 => "ボールを投げる", 6 => "枕を投げる", 7 => "明かりをつける", 8 => "開ける",
            9 => "臭いをかぐ", 10 => "水をかける", 11 => "明かりを消す", 12 => "捕まえる",
            13 => "歯をみがく", 20 => "ゴースト", 21 => "ダンスのマエストロ",
            22 => "ミニゴーストのむれ", 23 => "くらやみのクモ",
            _ => page.DisplayName
        };

        public void Refresh(Rect rect)
        {
            var view = m_book.BookView;
            if (view.IsClosed || view.FlipView.IsTurning || !m_book.CanSelectTab || m_book.TurningToTab)
            {
                CloseAndHide();
                return;
            }

            m_origin.gameObject.SetActive(true);
            m_origin.anchoredPosition = new Vector2(Mathf.Min(Screen.width, rect.xMax), Mathf.Min(Screen.height, rect.yMax));
            float scale = Mathf.Min(rect.width / 1660f, rect.height / 1024f);
            m_origin.localScale = Vector3.one * scale;
            m_toggle.gameObject.SetActive(!m_open && m_progress == 0);
            if (!m_open && m_progress == 0) return;

            m_progress = Mathf.MoveTowards(m_progress, m_open ? 1 : 0, Time.unscaledDeltaTime * 7);
            m_card.localScale = Vector3.one * Mathf.SmoothStep(.82f, 1f, m_progress);
            m_fade.alpha = m_progress;
            if (m_progress <= 0)
            {
                m_card.gameObject.SetActive(false);
                m_outside.gameObject.SetActive(false);
                m_toggle.gameObject.SetActive(true);
            }
        }

        private void Open()
        {
            if (!m_book.CanSelectTab || m_book.BookView.IsClosed) return;
            int current = m_book.BookView.CurrentSpread;
            for (int i = 0; i < m_rows.Count; i++)
                m_rows[i].enabled = i + 1 == current;
            m_fade.blocksRaycasts = true;
            m_fade.alpha = 0;
            m_open = true;
            m_outside.gameObject.SetActive(true);
            m_toggle.gameObject.SetActive(false);
            m_card.gameObject.SetActive(true);
        }

        private void Close()
        {
            m_open = false;
            if (m_fade) m_fade.blocksRaycasts = false;
        }

        public void CloseAndHide()
        {
            Close();
            m_progress = 0;
            m_outside.gameObject.SetActive(false);
            if (m_card) m_card.gameObject.SetActive(false);
            m_origin.gameObject.SetActive(false);
        }

        private void Ribbon(Transform parent, float x, float y, float length)
        {
            Box(parent, "Eyelet", x, y, 23, 23, new Color32(221, 203, 171, 255), 11);
            var strap = Box(parent, "Ribbon", x, y, 17, length, new Color32(244, 99, 46, 255), 5);
            strap.rectTransform.pivot = new Vector2(.5f, 0);
            strap.rectTransform.anchoredPosition = new Vector2(x, y);
            strap.transform.localRotation = Quaternion.Euler(0, 0, length > 40 ? 14 : -38);
        }

        private static Button AsButton(Image image)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private Image Box(Transform parent, string name, float x, float y, float w, float h, Color color, float radius = 0)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
            image.color = color;
            image.raycastTarget = false;
            if (radius > 0)
            {
                image.sprite = m_round;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 32 / radius;
            }
            return image;
        }

        // 枠、見出し、ボタンに同じ角丸の9スライスを共有する。
        private static Sprite CreateRoundSprite()
        {
            var texture = new Texture2D(66, 66, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 66; y++)
            for (int x = 0; x < 66; x++)
            {
                var delta = new Vector2(Mathf.Max(0, Mathf.Abs(x - 32.5f) - 1), Mathf.Max(0, Mathf.Abs(y - 32.5f) - 1));
                texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(32.5f - delta.magnitude)));
            }
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, 66, 66), Vector2.one * .5f, 100, 0,
                SpriteMeshType.FullRect, Vector4.one * 32);
        }

        private void OnDestroy()
        {
            if (!m_round) return;
            Destroy(m_round.texture);
            Destroy(m_round);
        }
    }
}
