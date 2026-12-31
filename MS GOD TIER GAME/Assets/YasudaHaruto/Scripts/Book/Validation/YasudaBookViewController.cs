// Dedicated fork; provenance recorded in PROJECT_STATUS.md.
using hatake;
using System.Collections;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Presentation only: inventory changes are supplied by BookGameController.
namespace YasudaHaruto.BookValidation
{
    public sealed class YasudaBookViewController : MonoBehaviour
    {

        [Header("ページ表示")]
        [SerializeField] private BookPageView m_leftPageView;
        [SerializeField] private BookPageView m_rightPageView;
        [SerializeField] private Font m_pageNumberFont;

        [Header("撮影")]
        [SerializeField] private Camera m_captureCamera;
        [SerializeField] private RenderTexture m_textureA;
        [SerializeField] private RenderTexture m_textureB;

        [Header("画面表示")]
        [SerializeField] private RawImage m_displayImage;

        [Header("3D表示（未設定なら従来の2D表示）")]
        [SerializeField] private BookModelView m_modelView;

        [Header("シェーダー合成のめくり表示（設定するとこちらを優先）")]
        [SerializeField] private BookFlipView m_flipView;

        [Header("表紙（Flip View のみ）")]
        [Tooltip("最初の見開きの前に表紙、最後の見開きの後に裏表紙を置き、閉じた本にめくれるようにする")]
        [SerializeField] private bool m_useCovers = true;
        [Tooltip("表紙を閉じた状態で始める")]
        [SerializeField] private bool m_startClosed = true;
        [Tooltip("最初の見開きの左を表紙の内側にする（データの最初のページは右から始まる）。最後の見開きの右が空なら裏表紙の内側にする")]
        [SerializeField] private bool m_coverInsides = true;
        [Tooltip("ON：最初の見開きで「前へ」、最後で「次へ」をすると閉じる。OFF（既定）：閉じるのは CloseBook だけ")]
        [SerializeField] private bool m_autoCloseAtEnds;

        [Tooltip("表紙と裏表紙の内側にある固定見開きを飛ばし、本文だけをめくります")]
        [SerializeField] private bool m_skipFixedSpreads;

        [Header("めくり中のページ更新")]
        [Tooltip("めくり・燃焼・復活の間も、元の見開き（持っているページ）を撮影し続ける。撮影Cameraと撮影用Canvasを実行時に複製する")]
        [SerializeField] private bool m_liveTurningPages = true;

        private int m_spreadIndex;
        private bool m_captureFlag;
        private RenderTexture m_currentTexture;
        private RenderTexture m_previousTexture;


        public RenderTexture CurrentTexture => m_currentTexture;

        public RenderTexture PreviousTexture => m_previousTexture;

        public RawImage DisplayImage => m_displayImage;

        public BookModelView ModelView => m_flipView != null ? null : m_modelView;

        public BookFlipView FlipView => m_flipView;

        public int SpreadCount => Mathf.Max(1, (PageCount + 1) / 2);

        // 栞・ルーン・リザルトが使う本文の見開き番号は1始まりのまま保つ。
        private int EdgeOffset(int count) => m_skipFixedSpreads && count > 2 ? 1 : 0;
        internal int FirstSpread => EdgeOffset(SpreadCount);
        private int LastSpread => SpreadCount - 1 - FirstSpread;

        private void UpdateReadingProgress(int spread)
        {
            m_flipView.SetReadingProgress(spread - FirstSpread, LastSpread - FirstSpread + 1);
        }

        public bool CoversEnabled => m_useCovers && m_flipView != null;

        public BookCoverState CoverState => m_coverState;

        public bool IsClosed => m_coverState != BookCoverState.Open;
        /// <summary>表紙の開閉が終わったとき</summary>
        public event Action<BookCoverState> CoverChanged;

        public bool CanTurnForward => !IsBusy && (m_coverState == BookCoverState.FrontCover ||
            (m_coverState == BookCoverState.Open && (m_spreadIndex < LastSpread || (CoversEnabled && m_autoCloseAtEnds))));

        public bool CanTurnBackward => !IsBusy && (m_coverState == BookCoverState.BackCover ||
            (m_coverState == BookCoverState.Open && (m_spreadIndex > FirstSpread || (CoversEnabled && m_autoCloseAtEnds))));

        public bool AutoCloseAtEnds
        {
            get => m_autoCloseAtEnds; set => m_autoCloseAtEnds = value;
        }

        public int CurrentSpread => m_spreadIndex;

        public bool IsBusy => m_captureFlag;

        public bool IsReady => m_inventoryInitialized && isActiveAndEnabled && !IsBusy &&
            m_flipView != null && !m_flipView.IsTurning;
        private bool m_inventoryInitialized;

        public int PageCount => m_runtimePages.Count;
        public event Action<int> SpreadShown;
        private Action<int, BookPageView, BookPageView, Camera> m_pageDecoration;
        private int m_captureSpread;


        internal void SetPageDecoration(Action<int, BookPageView, BookPageView, Camera> decoration)
        {
            m_pageDecoration = decoration;
            if (decoration != null)
                PreparePageDecoration(m_captureSpread, m_leftPageView, m_rightPageView, m_captureCamera);
        }

        private Text m_leftPageNumber;
        private Text m_rightPageNumber;
        private Text m_liveLeftPageNumber;
        private Text m_liveRightPageNumber;


        private void PreparePageDecoration(int spread, BookPageView left, BookPageView right, Camera camera,
            int? pageCount = null)
        {
            if (camera == m_captureCamera)
                m_captureSpread = spread;
            m_pageDecoration?.Invoke(spread, left, right, camera);
            UpdateGhostHint(right);

            int count = pageCount ?? PageCount;
            int leftIndex = spread * 2;
            if (camera == m_liveCamera)
            {
                SetPageNumber(ref m_liveLeftPageNumber, left, leftIndex, count, true);
                SetPageNumber(ref m_liveRightPageNumber, right, leftIndex + 1, count, false);
            }
            else
            {
                SetPageNumber(ref m_leftPageNumber, left, leftIndex, count, true);
                SetPageNumber(ref m_rightPageNumber, right, leftIndex + 1, count, false);
            }
        }


        private Image m_liveGhostHint;
        private Image m_captureGhostHint;

        // 右ページの旧色名とふりがなは原画に含まれるため、帯の中央だけを差し替える。
        // めくり用の撮影と通常表示で別のUIを使い、他のページに残さない。
        private void UpdateGhostHint(BookPageView page)
        {
            if (!page) return;
            ref Image band = ref (page == m_rightPageView ? ref m_captureGhostHint : ref m_liveGhostHint);
            string pageName = page.PageData ? page.PageData.PageName : null;
            bool visible = pageName == "MiniGhostHiddenNotes" || pageName == "PV_Obake_MiniGhost_R";
            if (band) band.gameObject.SetActive(visible);
            if (!visible || band || !m_pageNumberFont) return;

            // 見開きの片側は310×360。既存の紫の帯に合わせる。
            var backing = new GameObject("Orange Ghost Hint", typeof(RectTransform), typeof(Image));
            backing.layer = page.gameObject.layer;
            backing.transform.SetParent(page.transform, false);
            band = backing.GetComponent<Image>();
            band.color = new Color32(186, 125, 197, 255);
            band.raycastTarget = false;
            band.rectTransform.sizeDelta = new Vector2(84f, 17.5f);
            band.rectTransform.anchoredPosition = new Vector2(72f, 86.5f);

            var title = new GameObject("Label", typeof(RectTransform), typeof(Text));
            title.layer = backing.layer;
            title.transform.SetParent(backing.transform, false);
            var label = title.GetComponent<Text>();
            label.raycastTarget = false;
            label.font = m_pageNumberFont;
            label.fontSize = 40;
            label.rectTransform.localScale = Vector3.one * .25f;
            label.rectTransform.sizeDelta = new Vector2(336f, 70f);
            label.alignment = TextAnchor.MiddleCenter;
            label.alignByGeometry = true;
            label.text = "オレンジのヤツ";
        }

        private void SetPageNumber(ref Text label, BookPageView page, int index, int count, bool left)
        {
            if (page == null || IsCoverInside(index) || index >= count)
            {
                if (label != null)
                    label.enabled = false;
                return;
            }

            if (label == null)
            {
                var number = new GameObject("Page Number", typeof(RectTransform), typeof(Text), typeof(Shadow));
                number.layer = page.gameObject.layer;
                number.transform.SetParent(page.transform, false);
                label = number.GetComponent<Text>();
                label.font = m_pageNumberFont;
                label.fontSize = 13;
                label.color = Color.white;
                label.alignment = TextAnchor.MiddleCenter;
                label.alignByGeometry = true;
                label.raycastTarget = false;
                var shadow = number.GetComponent<Shadow>();
                shadow.effectColor = new Color32(151, 75, 18, 110);
                shadow.effectDistance = new Vector2(1f, -1f);

                var rect = label.rectTransform;
                Vector2 corner = new Vector2(left ? 0f : 1f, 0f);
                rect.anchorMin = corner;
                rect.anchorMax = corner;
                // Center one- and two-digit labels in the printed corner on a 310 x 360 page.
                rect.pivot = new Vector2(.5f, .5f);
                rect.anchoredPosition = new Vector2(left ? 13f : -13f, 12f);
                rect.sizeDelta = new Vector2(26f, 24f);
            }

            label.transform.SetAsLastSibling();
            int numberOnPaper = m_frontInsideSlot ? index : index + 1;
            label.text = numberOnPaper.ToString(System.Globalization.CultureInfo.InvariantCulture);
            label.enabled = true;
        }
        private readonly List<BookPageData> m_runtimePages = new List<BookPageData>();
        private Action<bool> m_inventoryCompletion;


        public bool TryBeginPageDrag(Vector2 point, BookFlipCorner? corner, bool closeAtEnds)
        {
            bool forward = point.x >= 0f;
            if (!IsReady || !(closeAtEnds ? CanFlick(forward) : forward ? CanTurnForward : CanTurnBackward))
                return false;
            m_flipView.BeginDrag(point, corner);
            if (closeAtEnds)
                Flick(forward);
            else if (forward)
                ShowNextSpread();
            else
                ShowPreviousSpread();
            if (IsBusy)
                return true;
            m_flipView.CancelDrag();
            return false;
        }


        public void UpdatePageDrag(Vector2 point) => m_flipView?.UpdateDrag(point);

        public void EndPageDrag() => m_flipView?.EndDrag();


        // The inventory owner supplies a complete candidate; no partial pair edits escape.
        internal bool TryApplyInventory(IReadOnlyList<BookPageData> pages, int targetSpread, bool present, Action<bool> completed,
            bool openAtTarget = false, bool catalogGlow = false)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || IsBusy || (present && IsClosed) ||
                m_currentTexture == null || m_flipView == null || m_flipView.IsTurning ||
                pages == null || pages.Count < 3 || (pages.Count & 1) == 0 ||
                targetSpread < 0 || targetSpread >= (pages.Count + 1) / 2 ||
                pages[0] != null || pages[1] != GetPage(1) ||
                pages[pages.Count - 1] != GetPage(PageCount - 1))
                return false;
            for (int i = 1; i < pages.Count; i++)
                if (pages[i] == null)
                    return false;
            var candidate = new List<BookPageData>(pages.Count);
            for (int i = 0; i < pages.Count; i++)
                candidate.Add(pages[i]);
            m_inventoryCompletion = completed;
            int count = (candidate.Count + 1) / 2;
            int edge = EdgeOffset(count);
            targetSpread = Mathf.Clamp(targetSpread, edge, count - 1 - edge);
            StartCoroutine(ApplyInventory(candidate, targetSpread, present, openAtTarget, catalogGlow));
            return true;
        }


        private IEnumerator ApplyInventory(List<BookPageData> candidate, int targetSpread, bool present, bool openAtTarget, bool catalogGlow)
        {
            m_captureFlag = true;
            if (catalogGlow)
                yield return FadeCatalogLight(true);
            RenderTexture target = m_currentTexture == m_textureA ? m_textureB : m_textureA;
            int left = targetSpread * 2;
            var leftPage = candidate[left];
            var rightPage = left + 1 < candidate.Count ? candidate[left + 1] : null;
            if (present)
            {
                m_acquiringLeft = leftPage;
                m_acquiringRight = rightPage;
                BookPageState.SetAcquired(leftPage, false);
                BookPageState.SetAcquired(rightPage, false);
            }
            m_leftPageView.ShowPage(leftPage);
            m_rightPageView.ShowPage(rightPage);
            PreparePageDecoration(targetSpread, m_leftPageView, m_rightPageView, m_captureCamera, candidate.Count);
            m_captureCamera.targetTexture = target;
            m_captureCamera.enabled = true;
            Canvas.ForceUpdateCanvases();
            yield return WaitForCameraFrame(m_captureCamera);
            TagCoverInsides(target, targetSpread, candidate.Count);

            if (present)
            {
                PrepareFlipDisplay();
                yield return m_flipView.PlayTurn(m_currentTexture, target, targetSpread > m_spreadIndex);
                m_flipView.ShowSpread(target);
                yield return RevealAcquiredSpread(leftPage, rightPage, BookPageState.AcquireSettings.Default);
            }

            // Commit both display inventory and logical inventory without a yield between them.
            m_runtimePages.Clear();
            m_runtimePages.AddRange(candidate);
            m_previousTexture = m_currentTexture;
            m_currentTexture = target;
            m_spreadIndex = targetSpread;
            m_flipView.SetDisplay(m_displayImage);
            if (openAtTarget)
            {
                SetCoverState(BookCoverState.Open);
                StartCoroutine(DrawSpreadImmediately());
            }
            if (!IsClosed)
                m_flipView.ShowSpread(target);
            UpdateReadingProgress(targetSpread);
            m_displayImage.texture = m_flipView.OutputTexture;
            m_displayImage.enabled = true;
            var completion = m_inventoryCompletion;
            m_inventoryCompletion = null;
            // Keep IsBusy true while the owner commits; prevent reentrant edits.
            completion?.Invoke(true);
            if (catalogGlow)
            {
                // Switch both tabs and paper at peak brightness. Keep input locked until the light fades.
                yield return DrawSpreadImmediately();
                yield return FadeCatalogLight(false);
            }
            m_captureFlag = false;
            SpreadShown?.Invoke(targetSpread);
            ResumePendingSpread();
        }
        // The shared renderer exposes its mobile strip count as a serialized setting.
        // Save the authored value and draw this spread in a single LateUpdate.
        [Serializable]
        private sealed class GuideRenderSettings
        {
            public int m_progressiveStepsMobile;
        }

        private string m_savedGuideRenderSettings;

        private IEnumerator DrawSpreadImmediately()
        {
            if (!m_flipView.UsesMobileSettings || m_savedGuideRenderSettings != null) yield break;
            var authored = JsonUtility.FromJson<GuideRenderSettings>(JsonUtility.ToJson(m_flipView));
            if (authored.m_progressiveStepsMobile <= 1) yield break;
            m_savedGuideRenderSettings = JsonUtility.ToJson(authored);
            JsonUtility.FromJsonOverwrite("{\"m_progressiveStepsMobile\":1}", m_flipView);
            int renderCount = m_flipView.RenderCount;
            m_flipView.MarkDirty();
            while (m_flipView.RenderCount == renderCount) yield return null;
            RestoreGuideRenderSettings();
        }

        private void RestoreGuideRenderSettings()
        {
            if (m_savedGuideRenderSettings == null) return;
            if (m_flipView) JsonUtility.FromJsonOverwrite(m_savedGuideRenderSettings, m_flipView);
            m_savedGuideRenderSettings = null;
        }
        private BookPageData m_acquiringLeft;
        private BookPageData m_acquiringRight;


        private IEnumerator RevealAcquiredSpread(BookPageData left, BookPageData right, BookPageState.AcquireSettings settings)
        {
            var origin = new Vector2(0.5f, 0.5f);
            // A game reward adds both sides of the spread. Reveal each using the same origin.
            BookPageState.PlayAcquire(left, null, false, origin, settings);
            if (right != left)
                BookPageState.PlayAcquire(right, null, true, origin, settings);

            while (BookPageState.IsAcquiring(left) || BookPageState.IsAcquiring(right))
            {
                yield return WaitForCameraFrame(m_captureCamera);
                m_flipView.MarkDirty();
                yield return null;
            }
            FinishAcquisition();
            yield return WaitForCameraFrame(m_captureCamera);
            m_flipView.MarkDirty();
        }


        private void FinishAcquisition()
        {
            BookPageState.SetAcquired(m_acquiringLeft, true);
            if (m_acquiringRight != m_acquiringLeft)
                BookPageState.SetAcquired(m_acquiringRight, true);
            m_acquiringLeft = null;
            m_acquiringRight = null;
        }

        private BookCoverState m_coverState;
        // 最初の見開きの左（index 0）に置いた、表紙の内側の枠（ページではない）
        private bool m_frontInsideSlot;
        private Camera m_liveCamera;
        private GameObject m_liveCanvas;
        private BookPageView m_liveLeftView;
        private BookPageView m_liveRightView;
        private int m_pendingSpread = -1;
        private int m_pendingPage = -1;
        private bool m_pendingInstant;

        internal bool RuneOnRight { get; private set; }

        // 紙面の座標系を維持したまま、記入領域とその子の筆跡を同じ側に移す。
        internal void PlaceRune(bool right, BookPageAreaDetector detector)
        {
            RuneOnRight = right;
            detector.PlaceRune(right, (right ? m_rightPageView : m_leftPageView).transform);
        }

        public Image GetCurrentRuneImage(int imageIndex)
        {
            BookPageData page = GetPage(m_spreadIndex * 2 + (RuneOnRight ? 1 : 0));
            if (page == null || m_leftPageView == null || page.Images.Count == 0)
                return null;
            int index = imageIndex < 0 ? page.Images.Count - 1 : imageIndex;
            if (index >= page.Images.Count)
                return null;
            BookImageData data = page.Images[index];
            if (data == null || data.Sprite == null)
                return null;
            Image result = null;
            foreach (Image image in (RuneOnRight ? m_rightPageView : m_leftPageView).GetComponentsInChildren<Image>())
            {
                if (image.sprite != data.Sprite)
                    continue;
                Vector2 expected = new Vector2(data.Position.x, -data.Position.y);
                if ((image.rectTransform.anchoredPosition - expected).sqrMagnitude < 0.01f &&
                    (image.rectTransform.sizeDelta - data.Size).sqrMagnitude < 0.01f)
                    result = image;
            }
            return result;
        }


        private void Awake()
        {
            if (m_startClosed && CoversEnabled)
                m_coverState = BookCoverState.FrontCover;
            if (m_liveTurningPages && Application.isPlaying)
                CreateLiveRig();
        }


        // Called before the first capture; the game inventory is the only authoring source.
        internal bool InitializeInventory(IReadOnlyList<BookPageData> pages)
        {
            if (m_inventoryInitialized || !isActiveAndEnabled || !CoversEnabled || !m_coverInsides ||
                m_leftPageView == null || m_rightPageView == null || m_captureCamera == null ||
                !m_captureCamera.gameObject.activeInHierarchy || m_displayImage == null ||
                m_textureA == null || m_textureB == null || m_textureA == m_textureB ||
                pages == null || pages.Count < 3 || pages.Count % 2 == 0 || pages[0] != null ||
                !m_flipView.Initialize())
                return false;
            for (int i = 1; i < pages.Count; i++)
                if (pages[i] == null)
                    return false;
            m_runtimePages.Clear();
            for (int i = 0; i < pages.Count; i++)
                m_runtimePages.Add(pages[i]);
            m_frontInsideSlot = true;
            m_inventoryInitialized = true;
            m_spreadIndex = FirstSpread;
            ShowSpread(m_spreadIndex);
            return true;
        }


        public BookPageData GetPage(int index) => index >= 0 && index < PageCount ? m_runtimePages[index] : null;


        /// <summary>index が表紙の内側の枠（最初の見開きの左）か。ページではないので燃焼・挿入・削除できない</summary>
        public bool IsCoverInside(int pageIndex) => m_frontInsideSlot && pageIndex == 0;


        /// <summary>データ上のページ番号（BookData の順、0始まり）→ 本の中の番号</summary>
        public int ToBookIndex(int dataIndex) => dataIndex + (m_frontInsideSlot ? 1 : 0);


        // 撮影した見開きの左右が表紙・裏表紙の内側かを Flip View に伝える
        private void TagCoverInsides(RenderTexture texture, int spreadIndex, int pageCount)
        {
            if (m_flipView == null)
                return;
            int spreadCount = Mathf.Max(1, (pageCount + 1) / 2);
            bool left = m_frontInsideSlot && spreadIndex == 0;
            bool right = CoversEnabled && m_coverInsides && spreadIndex == spreadCount - 1 && spreadIndex * 2 + 1 >= pageCount;
            m_flipView.SetCoverInsides(texture, left, right);
        }


        private void ResumePendingSpread()
        {
            if (m_pendingSpread < 0)
                return;
            int pending = m_pendingSpread;
            bool instant = m_pendingInstant;
            m_pendingSpread = -1;
            m_pendingPage = -1;
            ShowSpreadInternal(pending, instant);
        }


        public void ShowPage(int index, bool instant = false)
        {
            if (index < 0 || index >= PageCount)
                return;
            if (IsBusy)
            {
                m_pendingSpread = index / 2;
                m_pendingPage = index;
                m_pendingInstant = instant;
                return;
            }
            ShowSpreadInternal(index / 2, instant);
        }


        private void OnEnable()
        {
            if (m_displayImage != null)
                m_displayImage.enabled = false;
            ShowSpread(m_spreadIndex);
        }


        public void ShowSpread(int spreadIndex)
        {
            ShowSpreadInternal(spreadIndex, false);
        }


        internal void ShowTabStep(int spreadIndex, float turnSeconds)
        {
            if (IsReady && !IsClosed && Mathf.Abs(spreadIndex - m_spreadIndex) == 1)
                ShowSpreadInternal(spreadIndex, false, turnSeconds);
        }


        private void ShowSpreadInternal(int spreadIndex, bool instant, float tabTurnSeconds = 0)
        {
            if (!isActiveAndEnabled || !m_inventoryInitialized)
                return;
            if (spreadIndex < FirstSpread || spreadIndex > LastSpread)
                return;
            if (IsBusy)
            {
                m_pendingSpread = spreadIndex;
                m_pendingPage = spreadIndex * 2;
                m_pendingInstant = instant;
                return;
            }
            if (m_leftPageView == null ||
                m_rightPageView == null || m_captureCamera == null ||
                m_displayImage == null || m_textureA == null || m_textureB == null)
            {
                Debug.LogWarning("BookControllerの参照をすべて設定", this);
                return;
            }
            if (m_textureA == m_textureB)
            {
                Debug.LogError("Texture_A/Bには別々のRenderTextureが必要", this);
                return;
            }
            if (!m_captureCamera.gameObject.activeInHierarchy)
            {
                Debug.LogError("撮影CameraのGameObjectを有効に", this);
                return;
            }
            if (IsClosed && m_currentTexture != null)
            {
                // 閉じた本：その見開きを撮影してから表紙を開く（栞のジャンプなど）
                StartCoroutine(OpenRoutine(spreadIndex));
                return;
            }
            BookPageData leftPage = GetPage(spreadIndex * 2);
            BookPageData rightPage = GetPage(spreadIndex * 2 + 1);
            if (m_flipView != null)
            {
                if (!m_flipView.Initialize())
                    return;
            }
            else if (m_modelView != null && !m_modelView.Initialize())
                return;
            StartCoroutine(CaptureSpread(spreadIndex, leftPage, rightPage, instant, tabTurnSeconds));
        }


        /// <summary>次へ。表紙を閉じていれば開く。最後の見開きでは Auto Close At Ends のときだけ裏表紙を閉じる</summary>
        public void ShowNextSpread()
        {
            if (CoversEnabled && !IsBusy)
            {
                if (m_coverState == BookCoverState.FrontCover)
                {
                    OpenBook();
                    return;
                }
                if (m_coverState == BookCoverState.BackCover)
                    return;
                if (m_spreadIndex >= LastSpread)
                {
                    if (m_autoCloseAtEnds)
                        CloseBook(false);
                    return;
                }
            }
            ShowSpread(m_spreadIndex + 1);
        }


        /// <summary>前へ。裏表紙を閉じていれば開く。最初の見開きでは Auto Close At Ends のときだけ表紙を閉じる</summary>
        public void ShowPreviousSpread()
        {
            if (CoversEnabled && !IsBusy)
            {
                if (m_coverState == BookCoverState.BackCover)
                {
                    OpenBook();
                    return;
                }
                if (m_coverState == BookCoverState.FrontCover)
                    return;
                if (m_spreadIndex <= FirstSpread)
                {
                    if (m_autoCloseAtEnds)
                        CloseBook(true);
                    return;
                }
            }
            ShowSpread(m_spreadIndex - 1);
        }


        /// <summary>
        /// ドラッグ・フリック用：forward（右をつかむ）でめくれるか。端の見開きでは、表紙・裏表紙を閉じるめくりも含める
        /// （Auto Close At Ends に関係なく、手でめくれば閉じられる）
        /// </summary>
        public bool CanFlick(bool forward)
        {
            if (IsBusy)
                return false;
            if (m_coverState == BookCoverState.FrontCover)
                return forward;
            if (m_coverState == BookCoverState.BackCover)
                return !forward;
            return forward ? (m_spreadIndex < LastSpread || CoversEnabled) : (m_spreadIndex > FirstSpread || CoversEnabled);
        }


        /// <summary>ドラッグ・フリックでめくる。端の見開きでは本を閉じる</summary>
        public void Flick(bool forward)
        {
            if (!CanFlick(forward))
                return;
            if (m_coverState != BookCoverState.Open)
            {
                OpenBook();
                return;
            }
            if (forward && m_spreadIndex >= LastSpread)
            {
                CloseBook(false);
                return;
            }
            if (!forward && m_spreadIndex <= FirstSpread)
            {
                CloseBook(true);
                return;
            }
            ShowSpread(m_spreadIndex + (forward ? 1 : -1));
        }


        /// <summary>閉じた本を開く（閉じる前の見開き）。戻り値は受付</summary>
        public bool OpenBook() => OpenBook(-1);


        /// <summary>閉じた本を targetSpread の見開きで開く（負なら閉じる前の見開き）。見えないところで撮影してから開く</summary>
        public bool OpenBook(int targetSpread)
        {
            if (!CoversEnabled || !IsClosed || IsBusy || m_currentTexture == null || !isActiveAndEnabled)
                return false;
            int target = targetSpread < 0 ? m_spreadIndex : Mathf.Clamp(targetSpread, FirstSpread, LastSpread);
            StartCoroutine(OpenRoutine(target));
            return true;
        }


        /// <summary>
        /// 本を完全に閉じる。front = true で表紙、false で裏表紙が上になる。
        /// 閉じた後、次に開く見開き（表紙なら最初、裏表紙なら最後）を見えないところで撮影しておく
        /// </summary>
        public bool CloseBook(bool front = true)
        {
            if (!CoversEnabled || IsClosed || IsBusy || m_currentTexture == null || !isActiveAndEnabled)
                return false;
            StartCoroutine(CloseRoutine(front));
            return true;
        }


        /// <summary>旧名。OpenBook() と同じ</summary>
        public bool OpenCover() => OpenBook();


        /// <summary>旧名。CloseBook(front) と同じ</summary>
        public bool CloseCover(bool front) => CloseBook(front);


        private IEnumerator OpenRoutine(int target)
        {
            m_captureFlag = true;
            if (target != m_spreadIndex)
                yield return CaptureHidden(target);
            PrepareFlipDisplay();
            BookCoverState cover = m_coverState;
            yield return m_flipView.PlayCoverTurn(m_currentTexture, cover, true);
            if (m_flipView.LastTurnCommitted)
                SetCoverState(BookCoverState.Open);
            m_captureFlag = false;
            if (!IsClosed)
                SpreadShown?.Invoke(m_spreadIndex);
            ResumePendingSpread();
        }


        private IEnumerator CloseRoutine(bool front)
        {
            m_captureFlag = true;
            PrepareFlipDisplay();
            BookCoverState cover = front ? BookCoverState.FrontCover : BookCoverState.BackCover;
            yield return m_flipView.PlayCoverTurn(m_currentTexture, cover, false);
            if (m_flipView.LastTurnCommitted)
            {
                SetCoverState(cover);
                int edge = front ? FirstSpread : LastSpread;
                if (m_spreadIndex != edge)
                    yield return CaptureHidden(edge);
            }
            m_captureFlag = false;
            ResumePendingSpread();
        }


        private void PrepareFlipDisplay()
        {
            m_flipView.SetDisplay(m_displayImage);
            m_displayImage.texture = m_flipView.OutputTexture;
            m_displayImage.enabled = true;
        }


        // 閉じている間に別の見開きを撮影して差し替える（画面は閉じた本のまま）
        private IEnumerator CaptureHidden(int spreadIndex)
        {
            RenderTexture targetTexture = m_currentTexture == m_textureA ? m_textureB : m_textureA;
            m_captureCamera.targetTexture = targetTexture;
            m_leftPageView.ShowPage(GetPage(spreadIndex * 2));
            m_rightPageView.ShowPage(GetPage(spreadIndex * 2 + 1));
            PreparePageDecoration(spreadIndex, m_leftPageView, m_rightPageView, m_captureCamera);
            Canvas.ForceUpdateCanvases();
            m_captureCamera.enabled = true;
            yield return WaitForCameraFrame(m_captureCamera);
            TagCoverInsides(targetTexture, spreadIndex, PageCount);
            m_previousTexture = m_currentTexture;
            m_currentTexture = targetTexture;
            m_spreadIndex = spreadIndex;
            if (m_flipView != null)
            {
                if (IsClosed)
                    m_flipView.ShowClosed(targetTexture, m_coverState == BookCoverState.FrontCover);
                else
                    m_flipView.ShowSpread(targetTexture);
                UpdateReadingProgress(m_spreadIndex);
            }
        }


        private void SetCoverState(BookCoverState state)
        {
            if (m_coverState == state)
                return;
            m_coverState = state;
            CoverChanged?.Invoke(state);
        }

        // ------------------------------------------------------------------
        // めくり中も元の見開きを撮影する（撮影Cameraと撮影用Canvasの複製）
        // 複製は遠くへずらし、元のCameraと互いに映らないようにする
        // ------------------------------------------------------------------
        private static readonly Vector3 s_liveOffset = new Vector3(10000f, 0f, 0f);


        private void CreateLiveRig()
        {
            if (m_leftPageView == null || m_rightPageView == null || m_captureCamera == null)
                return;
            Canvas leftCanvas = m_leftPageView.GetComponentInParent<Canvas>();
            Canvas rightCanvas = m_rightPageView.GetComponentInParent<Canvas>();
            if (leftCanvas == null || rightCanvas == null || leftCanvas.rootCanvas != rightCanvas.rootCanvas)
                return;
            Canvas canvas = leftCanvas.rootCanvas;
            Transform canvasRoot = canvas.transform;
            bool cameraInside = m_captureCamera.transform.IsChildOf(canvasRoot);

            m_liveCanvas = Instantiate(canvas.gameObject, canvasRoot.parent);
            m_liveCanvas.name = canvas.name + " (Live Turn)";
            if (cameraInside)
            {
                m_liveCamera = FindCopy(canvasRoot, m_liveCanvas.transform, m_captureCamera.transform).GetComponent<Camera>();
            }
            else
            {
                GameObject cameraCopy = Instantiate(m_captureCamera.gameObject, m_captureCamera.transform.parent);
                cameraCopy.name = m_captureCamera.name + " (Live Turn)";
                m_liveCamera = cameraCopy.GetComponent<Camera>();
            }
            if (m_liveCamera.TryGetComponent(out AudioListener listener))
                Destroy(listener);
            m_liveCamera.transform.position += s_liveOffset;
            m_liveCamera.targetTexture = null;
            m_liveCamera.enabled = false;

            Canvas canvasCopy = m_liveCanvas.GetComponent<Canvas>();
            canvasCopy.worldCamera = m_liveCamera;
            if (canvasCopy.renderMode == RenderMode.WorldSpace)
                m_liveCanvas.transform.position += s_liveOffset;
            if (m_liveCanvas.TryGetComponent(out GraphicRaycaster raycaster))
                raycaster.enabled = false;
            m_liveLeftView = FindCopy(canvasRoot, m_liveCanvas.transform, m_leftPageView.transform).GetComponent<BookPageView>();
            m_liveRightView = FindCopy(canvasRoot, m_liveCanvas.transform, m_rightPageView.transform).GetComponent<BookPageView>();
        }


        private static Transform FindCopy(Transform originalRoot, Transform copyRoot, Transform original)
        {
            var path = new List<int>();
            for (Transform t = original; t != originalRoot; t = t.parent)
                path.Insert(0, t.GetSiblingIndex());
            Transform result = copyRoot;
            foreach (int index in path)
                result = result.GetChild(index);
            return result;
        }


        private void BeginLiveCurrent()
        {
            if (m_liveCamera == null || m_liveLeftView == null || m_liveRightView == null || m_currentTexture == null)
                return;
            m_liveLeftView.ShowPage(GetPage(m_spreadIndex * 2));
            m_liveRightView.ShowPage(GetPage(m_spreadIndex * 2 + 1));
            PreparePageDecoration(m_spreadIndex, m_liveLeftView, m_liveRightView, m_liveCamera);
            Canvas.ForceUpdateCanvases();
            m_liveCamera.targetTexture = m_currentTexture;
            m_liveCamera.enabled = true;
        }


        private void EndLiveCurrent()
        {
            if (m_liveCamera == null)
                return;
            m_liveCamera.enabled = false;
            m_liveCamera.targetTexture = null;
        }


        private void OnDestroy()
        {
            if (m_catalogLight) Destroy(m_catalogLight.gameObject);
            if (m_lightTexture) Destroy(m_lightTexture);
            if (m_liveCanvas != null)
                Destroy(m_liveCanvas);
            if (m_liveCamera != null && m_liveCamera.gameObject != m_liveCanvas)
                Destroy(m_liveCamera.gameObject);
        }


        private IEnumerator CaptureSpread(
            int spreadIndex, BookPageData leftPage, BookPageData rightPage, bool instant, float tabTurnSeconds)
        {
            m_captureFlag = true;
            bool advanceFlag = spreadIndex > m_spreadIndex;
            bool turnFlag = !instant && m_currentTexture != null && spreadIndex != m_spreadIndex;
            RenderTexture targetTexture = m_currentTexture == m_textureA ? m_textureB : m_textureA;
            // 持っているページ（元の見開き）は複製した撮影で更新し続ける
            if (turnFlag)
                BeginLiveCurrent();

            m_captureCamera.targetTexture = targetTexture;
            m_leftPageView.ShowPage(leftPage);
            m_rightPageView.ShowPage(rightPage);
            PreparePageDecoration(spreadIndex, m_leftPageView, m_rightPageView, m_captureCamera);

            Canvas.ForceUpdateCanvases();

            m_captureCamera.enabled = true;
            yield return WaitForCameraFrame(m_captureCamera);
            TagCoverInsides(targetTexture, spreadIndex, PageCount);

            // Keep the source camera live for animated page materials.

            if (m_flipView != null)
            {
                m_flipView.SetDisplay(m_displayImage);
                m_displayImage.texture = m_flipView.OutputTexture;
                UpdateReadingProgress(m_spreadIndex);
                if (turnFlag)
                {
                    if (tabTurnSeconds > 0)
                        yield return PlayTabTurn(targetTexture, advanceFlag, tabTurnSeconds);
                    else
                        yield return m_flipView.PlayTurn(m_currentTexture, targetTexture, advanceFlag);
                    EndLiveCurrent();
                    if (!m_flipView.LastTurnCommitted)
                    {
                        // ドラッグを戻した：撮影を元の見開きへ戻し、ページ番号は変えない
                        m_captureCamera.targetTexture = m_currentTexture;
                        m_leftPageView.ShowPage(GetPage(m_spreadIndex * 2));
                        m_rightPageView.ShowPage(GetPage(m_spreadIndex * 2 + 1));
                        PreparePageDecoration(m_spreadIndex, m_leftPageView, m_rightPageView, m_captureCamera);
                        Canvas.ForceUpdateCanvases();
                        m_captureFlag = false;
                        ResumePendingSpread();
                        yield break;
                    }
                }
                else if (IsClosed)
                {
                    m_flipView.ShowClosed(targetTexture, m_coverState == BookCoverState.FrontCover);
                }
                else
                {
                    m_flipView.ShowSpread(targetTexture);
                }
                UpdateReadingProgress(spreadIndex);
                yield return null;
            }
            else if (m_modelView != null)
            {
                m_displayImage.texture = m_modelView.OutputTexture;
                if (turnFlag)
                {
                    // 入力ロックは撮影だけでなく、めくり終了まで維持
                    yield return m_modelView.PlayTurn(m_currentTexture, targetTexture, advanceFlag);
                    EndLiveCurrent();
                }
                else
                {
                    m_modelView.ShowSpread(targetTexture);
                }
                // 撮影終了はフレーム末,
                // 次フレームで3DCameraを描画
                yield return null;
                yield return WaitForCameraFrame(m_modelView.ModelCamera);
            }
            else
            {
                m_displayImage.texture = targetTexture;
            }
            EndLiveCurrent();
            m_previousTexture = m_currentTexture;
            m_currentTexture = targetTexture;
            m_spreadIndex = spreadIndex;
            m_displayImage.enabled = true;
            m_captureFlag = false;
            SpreadShown?.Invoke(spreadIndex);
            ResumePendingSpread();
        }


        private IEnumerator PlayTabTurn(Texture target, bool forward, float seconds)
        {
            // Drive one leaf along the fold using the same input path as a finger.
            float side = forward ? 1f : -1f;
            float top = m_flipView.PageAspect;
            m_flipView.BeginDrag(new Vector2(side, top), BookFlipCorner.Top);
            var turn = m_flipView.PlayTurn(m_currentTexture, target, forward, 1);
            float progress = 0f;
            while (turn.MoveNext())
            {
                yield return turn.Current;
                if (progress >= 1f) continue;

                // Even at low FPS, present the intermediate folds instead of skipping to the end.
                progress = Mathf.Min(1f, progress + Mathf.Min(Time.unscaledDeltaTime / seconds, 1f / 3f));
                float angle = Mathf.PI * progress;
                m_flipView.UpdateDrag(new Vector2(side * Mathf.Cos(angle), top - .22f * Mathf.Sin(angle)));
                if (progress >= 1f) m_flipView.EndDrag();
            }
        }


        private static IEnumerator WaitForCameraFrame(Camera camera)
        {
            // Editor batch mode does not issue WaitForEndOfFrame callbacks.
            if (Application.isBatchMode)
            {
                camera.Render();
                yield return null;
            }
            else
                yield return new WaitForEndOfFrame();
        }


        internal float CatalogLightAmount => m_catalogLight && m_catalogLight.enabled
            ? m_catalogLight.canvasRenderer.GetAlpha() : 0f;
        private RawImage m_catalogLight;
        private Texture2D m_lightTexture;

        private IEnumerator FadeCatalogLight(bool brighten)
        {
            if (!m_catalogLight)
            {
                var go = new GameObject("Catalog Light", typeof(RectTransform), typeof(RawImage));
                go.layer = m_displayImage.gameObject.layer;
                go.transform.SetParent(m_displayImage.transform, false);
                m_catalogLight = go.GetComponent<RawImage>();
                m_catalogLight.raycastTarget = false;
                // Small reusable gradient. Only UI opacity changes during the transition.
                m_lightTexture = new Texture2D(64, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float radius = new Vector2(x / 31.5f - 1f, y / 15.5f - 1f).sqrMagnitude;
                        m_lightTexture.SetPixel(x, y, Color.Lerp(Color.white, new Color(1f, .86f, .55f), radius * .65f));
                    }
                m_lightTexture.Apply(false, true);
                m_catalogLight.texture = m_lightTexture;
            }
            var rect = m_catalogLight.rectTransform;
            Vector2 lo = m_flipView.UvToBook(Vector2.zero);
            Vector2 hi = m_flipView.UvToBook(Vector2.one);
            rect.anchorMin = new Vector2(Mathf.InverseLerp(lo.x, hi.x, -1f), Mathf.InverseLerp(lo.y, hi.y, 0f));
            rect.anchorMax = new Vector2(Mathf.InverseLerp(lo.x, hi.x, 1f), Mathf.InverseLerp(lo.y, hi.y, m_flipView.PageAspect));

            rect.offsetMin = rect.offsetMax = Vector2.zero;
            m_catalogLight.enabled = true;
            float duration = brighten ? .30f : .38f;
            for (float t = 0f; t < 1f; t += Mathf.Min(Time.unscaledDeltaTime / duration, .125f))
            {
                m_catalogLight.canvasRenderer.SetAlpha(Mathf.SmoothStep(0f, 1f, brighten ? t : 1f - t));
                yield return null;
            }
            m_catalogLight.canvasRenderer.SetAlpha(brighten ? 1f : 0f);
            m_catalogLight.enabled = brighten;
        }

        private void OnDisable()
        {
            if (m_catalogLight) m_catalogLight.enabled = false;
            RestoreGuideRenderSettings();
            FinishAcquisition();
            StopAllCoroutines();
            var completion = m_inventoryCompletion;
            m_inventoryCompletion = null;
            completion?.Invoke(false);
            m_pendingSpread = -1;
            m_pendingPage = -1;
            m_captureFlag = false;
            EndLiveCurrent();
            if (m_captureCamera != null)
                m_captureCamera.enabled = false;
            if (m_modelView != null)
                m_modelView.StopDisplay();
            if (m_flipView != null)
                m_flipView.StopDisplay();
            if (m_displayImage != null)
            {
                m_displayImage.enabled = false;
                m_displayImage.texture = null;
            }
            m_currentTexture = null;
            m_previousTexture = null;
        }
    }
}
