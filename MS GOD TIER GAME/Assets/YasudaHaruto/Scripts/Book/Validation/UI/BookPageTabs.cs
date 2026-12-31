using System.Collections.Generic;
using System.Reflection;
using hatake;
using UnityEngine;
using UnityEngine.UI;

namespace YasudaHaruto.BookValidation
{
    internal sealed class BookPageTabs : MonoBehaviour
    {
        private Button m_catalogTab;
        private BookPageMenu m_menu;
        private Material m_tabLight;
        private bool m_lightingTabs;
        private static readonly int s_lightAmount = Shader.PropertyToID("_LightAmount");
        private BookTabPaperClip m_catalogClip;
        // The shared renderer exposes turn progress, but keeps the fold geometry private.
        // Read the same fold state its shader uses so manual drags and automatic turns agree.
        private const BindingFlags FoldFields = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo s_foldPoint = typeof(BookFlipView).GetField("m_foldPoint", FoldFields);
        private static readonly FieldInfo s_corner = typeof(BookFlipView).GetField("m_corner", FoldFields);
        private static readonly FieldInfo s_turnSide = typeof(BookFlipView).GetField("m_turnSide", FoldFields);
        private static readonly FieldInfo s_progressIndex = typeof(BookFlipView).GetField("m_progressIndex", FoldFields);
        private static readonly FieldInfo s_destinationCover = typeof(BookFlipView).GetField("m_destinationCover", FoldFields);
        private readonly List<Button> m_tabs = new List<Button>();
        private readonly List<Graphic> m_icons = new List<Graphic>();
        private readonly List<BookTabPaperClip> m_bodyClips = new List<BookTabPaperClip>();
        private BookGameController m_book;
        private BookGameDragInput m_input;
        private IReadOnlyList<PageInstance> m_pages;
        private RectTransform m_strip;
        private RectTransform m_coverClip;

        public void Initialize(BookGameController book, BookGameDragInput input, Font menuFont = null)
        {
            m_book = book;
            m_input = input;
            var canvas = new GameObject("Book Page Tabs", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 65;
            // 裏面が手前を向いている栞も、表面と同じようにタップできる。
            canvas.GetComponent<GraphicRaycaster>().ignoreReversedGraphics = false;
            m_coverClip = new GameObject("Cover Clip", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            m_coverClip.SetParent(canvas.transform, false);
            m_coverClip.anchorMin = Vector2.zero;
            m_coverClip.anchorMax = Vector2.one;
            m_coverClip.offsetMax = Vector2.zero;
            m_strip = new GameObject("Tabs", typeof(RectTransform)).GetComponent<RectTransform>();
            m_strip.SetParent(m_coverClip, false);
            m_strip.anchorMin = m_strip.anchorMax = m_strip.pivot = Vector2.zero;
            var switcher = new GameObject("Switch Catalog", typeof(RectTransform), typeof(Image), typeof(Button));
            switcher.transform.SetParent(m_strip, false);
            m_catalogTab = switcher.GetComponent<Button>();
            m_catalogClip = switcher.AddComponent<BookTabPaperClip>();
            m_catalogTab.targetGraphic = switcher.GetComponent<Image>();
            m_catalogTab.image.preserveAspect = true;
            m_catalogTab.image.rectTransform.anchorMin = m_catalogTab.image.rectTransform.anchorMax = Vector2.zero;
            m_catalogTab.image.rectTransform.pivot = new Vector2(0f, 0f);
            m_catalogTab.onClick.AddListener(m_book.SwitchCatalog);
            // 大全切り替えはどちらの表示でも同じ位置・動きにする。
            if (menuFont)
            {
                m_menu = canvas.AddComponent<BookPageMenu>();
                m_menu.Initialize(book, menuFont);
            }

            var shader = Resources.Load<Shader>("BookTabs/TabLight");
            if (shader) m_tabLight = new Material(shader);
        }

        private void LateUpdate()
        {
            if (m_strip == null)
                return;
            Rect? bookRect = m_input.GetBookScreenRect();
            var pages = m_book.Pages;
            bool visible = m_book.IsInitialized && pages != null && pages.Count > 0 && bookRect.HasValue &&
                m_book.BookView.DisplayImage.isActiveAndEnabled && bookRect.Value.width > 0f;
            m_strip.gameObject.SetActive(visible);
            if (!visible)
            {
                if (m_menu) m_menu.CloseAndHide();
                return;
            }

            if (!ReferenceEquals(pages, m_pages))
                Rebuild(pages);

            Rect rect = bookRect.Value;
            float left = Mathf.Clamp(rect.xMin, 6f, Screen.width - 6f);
            float right = Mathf.Clamp(rect.xMax, left, Screen.width - 6f);
            float spine = Mathf.Clamp(rect.center.x, left, right);
            // 11インチ端末でも見開きと同じ比率で拡大し、横幅は下で栞の枚数に合わせる。
            float size = Mathf.Max(32f, (right - left) * .036f);
            float spineGap = Mathf.Min(size * 0.15f, (right - left) * 0.05f);
            float inserted = (size - 2f) * .5f;
            float bottom = rect.yMax - inserted;
            float tabHeight = inserted + Mathf.Clamp(Screen.height - rect.yMax, 1f, size);
            float paperEdge = inserted / tabHeight;
            var view = m_book.BookView;
            var flip = view.FlipView;
            // 描画側はめくりの確定フレームで更新される。コントローラーの見開き番号はその後で変わる。
            int spread = s_progressIndex?.GetValue(flip) is int progress ? progress + view.FirstSpread : view.CurrentSpread;
            // The current spread's left page belongs to the stack of pages already turned.
            int leftCount = view.IsClosed
                ? (view.CoverState == BookCoverState.BackCover ? m_tabs.Count : 0)
                : Mathf.Clamp(spread, 0, m_tabs.Count);
            // A page keeps the same distance from the spine on either side.
            float catalogWidth = m_book.HasOtherCatalog ? Mathf.Min(size * 1.45f, (spine - left) * 0.30f) : 0f;
            float width = Mathf.Min(size, Mathf.Max(0f, Mathf.Min(spine - left - catalogWidth, right - spine) - spineGap) / m_tabs.Count);
            float coverAmount = view.IsClosed ? 1f : 0f;
            var nextCover = s_destinationCover?.GetValue(flip) is BookCoverState cover ? cover : flip.CoverState;
            if (flip.IsTurning && flip.CoverState != nextCover)
                coverAmount = flip.CoverState == BookCoverState.Open ? flip.TurnAmount : 1f - flip.TurnAmount;
            float coverEdge = rect.yMax + rect.width * 0.5f * 0.06f;
            float clipBottom = coverAmount > 0f
                ? Mathf.Clamp(Mathf.Lerp(bottom, Mathf.Min(coverEdge, bottom + tabHeight - 5f), coverAmount), 0f, Screen.height)
                : 0f;
            m_coverClip.offsetMin = new Vector2(0f, clipBottom);
            m_strip.anchoredPosition = new Vector2(spine, bottom - clipBottom);
            bool canSelect = m_book.CanSelectTab;
            m_catalogTab.gameObject.SetActive(m_book.HasOtherCatalog && coverAmount < 0.15f);
            m_catalogTab.interactable = m_book.CanSwitchCatalog;
            // Leave the smaller page tabs on the page edge and give the printed label a larger hit area.
            float catalogY = Mathf.Min(-size * 0.18f, Screen.height - bottom - catalogWidth);
            float catalogOffset = inserted - size * .16f;
            m_catalogTab.image.rectTransform.anchoredPosition = new Vector2(left - spine, Mathf.Min(catalogY + catalogOffset, Screen.height - bottom - catalogWidth));
            m_catalogTab.image.rectTransform.sizeDelta = new Vector2(catalogWidth, catalogWidth);

            // Use the same envelope as the page, keeping the transparent gaps between bookmarks.
            float light = view.CatalogLightAmount;
            var material = light > 0f ? m_tabLight : null;
            if (material) material.SetFloat(s_lightAmount, light);
            bool updateLight = light > 0f || m_lightingTabs;
            m_lightingTabs = light > 0f;
            if (updateLight) m_catalogTab.image.material = material;

            int turningIndex = -1;
            float turnSide = 0f;
            Vector2 foldMiddle = default, foldNormal = default;
            if (flip.IsTurning && flip.CoverState == BookCoverState.Open && nextCover == BookCoverState.Open &&
                s_foldPoint?.GetValue(flip) is Vector2 fold && s_corner?.GetValue(flip) is BookFlipCorner corner &&
                s_turnSide?.GetValue(flip) is float side)
            {
                var origin = new Vector2(1f, corner == BookFlipCorner.Top ? flip.PageAspect : 0f);
                turnSide = side;
                foldMiddle = (origin + fold) * 0.5f;
                foldNormal = (origin - fold).normalized;
                turningIndex = side > 0f ? spread : spread - 1;
            }

            // 大全切り替えの栞は最初の見開きの左端に固定し、次の紙がその根元を覆う。
            float catalogCovered = spread > 0 ? 1f : 0f;
            if (turningIndex == 0)
                catalogCovered = turnSide > 0f ? flip.TurnAmount : 1f - flip.TurnAmount;
            float catalogHidden = catalogCovered * Mathf.Clamp01(
                (inserted - m_catalogTab.image.rectTransform.anchoredPosition.y) / Mathf.Max(1f, catalogWidth));
            m_catalogClip.SetHiddenFraction(catalogHidden);
            m_catalogTab.image.raycastPadding = new Vector4(0f, catalogHidden * catalogWidth, 0f, 0f);

            if (m_menu)
            {
                m_menu.Refresh(rect);
                return;
            }

            for (int i = 0; i < m_tabs.Count; i++)
            {
                var button = m_tabs[i];
                if (updateLight)
                {
                    button.image.material = material;
                    m_icons[i].canvasRenderer.SetAlpha(1f - light);
                }
                var tab = (RectTransform)button.transform;
                bool onLeft = i < leftCount;
                float distance = spineGap + (i + 0.5f) * width;
                float x = onLeft ? -distance : distance;
                float y = 0f;
                float exposure = i == spread - 1 ? 1f : 0f;
                if (turningIndex >= 0)
                {
                    float destination = i == spread - 1 + (turnSide > 0f ? 1 : -1) ? 1f : 0f;
                    exposure = Mathf.Lerp(exposure, destination, flip.TurnAmount);
                }
                Quaternion rotation = Quaternion.identity;
                if (i == turningIndex && foldNormal != Vector2.zero)
                {
                    float scaleX = rect.width * .5f;
                    float scaleY = rect.height / flip.PageAspect;
                    // 紙の内側に差し込んだ栞の下端を、本文と同じ折り線で移動させる。
                    var anchor = new Vector2(distance / scaleX, (bottom - rect.yMin) / scaleY);
                    float creaseDistance = Vector2.Dot(anchor - foldMiddle, foldNormal);
                    Vector2 folded = anchor - 2f * Mathf.Max(0f, creaseDistance) * foldNormal;
                    x = folded.x * turnSide * scaleX;
                    y = (folded.y - anchor.y) * scaleY;

                    // 折り線が根元を通る間に栞を立て、通過後はマークごと裏面を見せる。
                    float bendWidth = Mathf.Min(width * .5f, distance * .8f) / scaleX;
                    float bend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-bendWidth, bendWidth, creaseDistance));
                    exposure = turnSide > 0f ? bend : 1f - bend;
                    var creaseAxis = new Vector3(-foldNormal.y * turnSide * scaleX, foldNormal.x * scaleY, 0f);
                    rotation = Quaternion.AngleAxis(180f * bend * turnSide, creaseAxis.normalized);
                }
                tab.anchoredPosition = new Vector2(x, y);
                tab.localRotation = rotation;
                tab.localScale = new Vector3(onLeft ? -1f : 1f, 1f, 1f);
                tab.sizeDelta = new Vector2(Mathf.Max(1f, width - 2f), tabHeight);
                // 奥の栞は紙から出ている上半分だけを描き、その部分だけでタップを受ける。
                float hidden = paperEdge * (1f - exposure * (1f - coverAmount));
                m_bodyClips[i].SetHiddenFraction(hidden);
                // 台紙のV字の切り欠きと紙面の間に、絵柄の縦横比を保って収める。
                var icon = m_icons[i];
                float iconBottom = inserted + (tabHeight - inserted) * .08f;
                float iconTop = Mathf.Max(iconBottom, tabHeight * .84f);
                float aspect = 1f; // 呪文画像とルーンの描画座標は正方形。
                if (icon is RawImage illustration && illustration.texture)
                    aspect = (illustration.texture.width * illustration.uvRect.width) /
                        (illustration.texture.height * illustration.uvRect.height);
                float iconWidth = Mathf.Min(tab.sizeDelta.x * .76f, (iconTop - iconBottom) * aspect);
                icon.rectTransform.sizeDelta = new Vector2(iconWidth, iconWidth / aspect);
                icon.rectTransform.anchoredPosition = new Vector2(0f, (iconTop + iconBottom) * .5f);
                button.image.raycastPadding = new Vector4(0f, hidden * tabHeight, 0f, 0f);
                // RuneLineGraphic uses a custom material, so hide the art
                // explicitly while the cover conceals the tab body.
                m_icons[i].gameObject.SetActive(coverAmount < 0.15f);
                bool current = !view.IsClosed && view.CurrentSpread == i + 1;
                button.interactable = canSelect && (!current || m_book.TurningToTab);
            }
        }

        private void OnDestroy()
        {
            if (m_tabLight) Destroy(m_tabLight);
        }

        private void Rebuild(IReadOnlyList<PageInstance> pages)
        {
            foreach (var button in m_tabs)
            {
                button.gameObject.SetActive(false);
                Destroy(button.gameObject);
            }
            m_tabs.Clear();
            m_icons.Clear();
            m_bodyClips.Clear();
            m_pages = pages;
            m_catalogTab.image.sprite = LoadArt(pages[0].Data.PageType == PAGE_TYPE.MAGIC ? "Obake" : "Jumon");
            if (m_menu)
            {
                m_menu.Rebuild(pages);
                return;
            }

            for (int i = 0; i < pages.Count; i++)
            {
                PageData page = pages[i].Data;
                int spread = i + 1;
                var tab = new GameObject(page.DisplayName, typeof(RectTransform), typeof(Image), typeof(Button));
                tab.transform.SetParent(m_strip, false);
                var rect = (RectTransform)tab.transform;
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.pivot = new Vector2(0.5f, 0f);
                var button = tab.GetComponent<Button>();
                button.targetGraphic = tab.GetComponent<Image>();
                button.image.sprite = LoadArt("Z");
                var colors = button.colors;
                colors.disabledColor = Color.white;
                colors.highlightedColor = new Color32(255, 255, 236, 255);
                colors.pressedColor = new Color32(211, 193, 161, 255);
                button.colors = colors;
                button.onClick.AddListener(() => m_book.NavigateToTab(spread));
                m_tabs.Add(button);

                Graphic icon = CreateIcon(page);
                icon.transform.SetParent(tab.transform, false);
                icon.raycastTarget = false;
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(.5f, 0f);
                m_icons.Add(icon);
                m_bodyClips.Add(tab.AddComponent<BookTabPaperClip>());
            }
        }
        // 栞と一覧で同じページに同じ絵を使う。アイコンのない呪文はルーンを描く。
        internal static Graphic CreateIcon(PageData page)
        {
            var rune = page.Interaction?.RuneData;
            Graphic icon;
            string art = page.PageId switch
            {
                1 => "Close", 2 => "Drop", 3 => "Fire", 4 => "SetBarrier",
                5 => "ThrowBall", 6 => "ThrowMakura",
                7 => "AI_Light", 8 => "AI_Open", 9 => "Coron-22",
                10 => "AI_Water", 11 => "AI_Dark", 12 => "AI_Take", 13 => "AI_Tooth",
                _ => null
            };
            if (art != null)
            {
                var image = new GameObject("Spell Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.sprite = LoadArt(art);
                image.preserveAspect = true;
                icon = image;
            }
            else if (page.PageType == PAGE_TYPE.MAGIC && rune != null)
            {
                var line = new GameObject("Rune", typeof(RectTransform), typeof(RuneLineGraphic)).GetComponent<RuneLineGraphic>();
                line.SetStrokes(rune.TraceData.Strokes);
                line.color = new Color32(89, 53, 43, 255);
                line.LineWidth = 3f;
                icon = line;
            }
            else
            {
                var image = new GameObject("Page Illustration", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                var illustrations = page.LeftVisualData?.Images;
                var sprite = page.TabIllustration ? page.TabIllustration : illustrations != null && illustrations.Count > 0 ? illustrations[0]?.Sprite : null;
                if (sprite != null)
                {
                    // The guide illustrations occupy the center of the printed page art.
                    var source = sprite.rect;
                    var texture = sprite.texture;
                    image.texture = texture;
                    image.uvRect = new Rect((source.x + source.width * 0.15f) / texture.width,
                        (source.y + source.height * 0.26f) / texture.height,
                        source.width * 0.70f / texture.width, source.height * 0.47f / texture.height);
                }
                image.enabled = sprite != null;
                icon = image;
            }
            return icon;
        }

        private static Sprite LoadArt(string name) => Resources.Load<Sprite>("BookTabs/Icon_" + name);
    }

    // 栞自身の座標で紙に隠れる部分を切る。台紙・画像・線で描くルーンすべてに同じ境界を使う。
    internal sealed class BookTabPaperClip : BaseMeshEffect
    {
        private readonly List<UIVertex> m_vertices = new List<UIVertex>();
        private readonly UIVertex[] m_polygon = new UIVertex[4];
        private float m_hiddenFraction;

        public void SetHiddenFraction(float fraction)
        {
            if (Mathf.Approximately(m_hiddenFraction, fraction)) return;
            m_hiddenFraction = fraction;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || m_hiddenFraction <= 0f) return;
            Rect rect = graphic.rectTransform.rect;
            float edge = Mathf.Lerp(rect.yMin, rect.yMax, m_hiddenFraction);
            m_vertices.Clear();
            mesh.GetUIVertexStream(m_vertices);
            mesh.Clear();
            for (int i = 0; i < m_vertices.Count; i += 3)
            {
                int count = 0;
                var previous = m_vertices[i + 2];
                for (int j = 0; j < 3; j++)
                {
                    var next = m_vertices[i + j];
                    if ((previous.position.y < edge) != (next.position.y < edge))
                    {
                        float t = (edge - previous.position.y) / (next.position.y - previous.position.y);
                        var cut = previous;
                        cut.position = Vector3.Lerp(previous.position, next.position, t);
                        cut.uv0 = Vector4.Lerp(previous.uv0, next.uv0, t);
                        cut.color = Color32.Lerp(previous.color, next.color, t);
                        m_polygon[count++] = cut;
                    }
                    if (next.position.y >= edge) m_polygon[count++] = next;
                    previous = next;
                }
                if (count < 3) continue;
                int start = mesh.currentVertCount;
                for (int j = 0; j < count; j++) mesh.AddVert(m_polygon[j]);
                mesh.AddTriangle(start, start + 1, start + 2);
                if (count == 4) mesh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
