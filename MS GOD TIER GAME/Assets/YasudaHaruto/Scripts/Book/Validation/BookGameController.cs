//-----------------------------------------------
// BookGameController.cs
// 制作日：2026/10/21
// 制作者：安田晴人
// 概要：本の見開きページの管理
//-----------------------------------------------
using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

namespace YasudaHaruto.BookValidation
{
    public class BookGameController : MonoBehaviour
    {

        [Header("Book")]
        [SerializeField] private YasudaBookViewController m_bookController;


        [Header("Fixed Pages")]
        [SerializeField] private BookPageData m_firstFixedPage;
        [SerializeField] private BookPageData m_lastFixedPage;


        [Header("Game Pages")]
        [SerializeField] private PageData[] m_initialPages;

        [SerializeField] private BookInventorySettings m_inventorySettings;
        private BookInventory m_inventory;
        private BookInventory m_otherCatalog;
        // 練習で大全を読んでいる間は、裏側の呪文一覧だけ更新する。
        // 表示中の本は通常の編集APIに任せ、キャプチャ中なら次のフレームで再試行する。
        internal bool UnlockPracticePages(PageFactory factory, Tutorial.PracticeLesson lesson, Tutorial.PRACTICE_STEP step)
        {
            if (step < Tutorial.PRACTICE_STEP.GUIDE) return true;
            if (!CanNavigate || BookView.IsBusy) return false;
            m_otherCatalog ??= new BookInventory(factory, new[] { lesson.Ghost },
                m_firstFixedPage, m_lastFixedPage, MaxPageCount);
            if (step < Tutorial.PRACTICE_STEP.WEAKNESS) return true;

            var spells = m_inventory.Contains(lesson.Ball.PageId) ? m_inventory : m_otherCatalog;
            if (!Ensure(lesson.Smell)) return false;
            return step < Tutorial.PRACTICE_STEP.DOOR || Ensure(lesson.Open);

            bool Ensure(PageData data)
            {
                if (spells.Contains(data.PageId)) return true;
                if (spells == m_inventory)
                {
                    RequestAdd(data, false);
                    return false;
                }
                var current = spells.GetPageAtSpread(m_otherSpread);
                var next = spells.Add(data, out _);
                spells.Commit(next);
                if (current != null) m_otherSpread = next.IndexOf(current) + 1;
                return true;
            }
        }

        /// <summary>練習終了時は既存の表紙を閉じ、通常の見開きが描き終わってから操作を戻す。</summary>
        internal IEnumerator RestoreCatalogs(PageFactory factory, PageData[] pages, Action<bool> completed)
        {
            while (!CanNavigate || !BookView.IsReady || BookView.IsBusy) yield return null;
            m_editing = true;
            EndCurrentInteraction();
            if (!BookView.IsClosed && BookView.CloseBook())
                while (BookView.IsBusy) yield return null;

            var spells = new BookInventory(factory, Array.FindAll(pages, p => p && p.PageType == PAGE_TYPE.MAGIC),
                m_firstFixedPage, m_lastFixedPage, MaxPageCount);
            var guides = new BookInventory(factory, Array.FindAll(pages, p => p && p.PageType == PAGE_TYPE.GUIDE),
                m_firstFixedPage, m_lastFixedPage, MaxPageCount);
            m_captureCandidate = spells.Pages;
            var visuals = spells.BuildVisualPages(spells.Pages);
            bool? applied = null;
            while (BookView.IsBusy) yield return null;
            if (BookView.TryApplyInventory(visuals, 1, false, success => applied = success))
                while (!applied.HasValue) yield return null;

            m_captureCandidate = null;
            if (applied == true)
            {
                m_inventory = spells;
                m_otherCatalog = guides;
                m_otherSpread = 1;
                m_presentedGuideMask = 0;
            }
            else Debug.LogError("通常の本への切り替えに失敗しました。", this);
            m_editing = false;
            if (!BookView.IsClosed) ActivateSpread(BookView.CurrentSpread);
            completed(applied == true);
        }

        private int m_otherSpread = 1;
        internal bool HasOtherCatalog => m_otherCatalog != null;
        internal bool CanSwitchCatalog => HasOtherCatalog && !m_turningToTab && CanSelectTab && !BookView.IsClosed;

        // Both inventories stay on the same client. Switching only replaces the rendered spreads,
        // retaining page instances (and their state) while the other catalog is open.
        internal void SwitchCatalog()
        {
            if (!CanSwitchCatalog)
                return;
            var next = m_otherCatalog;
            int leaving = BookView.CurrentSpread;
            int destination = Mathf.Clamp(m_otherSpread, 1, next.Pages.Count);
            m_editing = true;
            EndCurrentInteraction();
            m_captureCandidate = next.Pages;
            if (!BookView.TryApplyInventory(next.BuildVisualPages(next.Pages), destination, false, success =>
            {
                if (success)
                {
                    m_otherCatalog = m_inventory;
                    m_inventory = next;
                    m_otherSpread = leaving;
                }
                m_captureCandidate = null;
                m_editing = false;
            }, catalogGlow: true))
            {
                m_captureCandidate = null;
                m_editing = false;
                ActivateSpread(BookView.CurrentSpread);
            }
        }
        private IReadOnlyList<PageInstance> m_captureCandidate;


        internal PageInstance GetPageForCapture(int spread, bool live)
        {
            var pages = !live && m_captureCandidate != null ? m_captureCandidate : Pages;
            return pages != null && spread > 0 && spread <= pages.Count ? pages[spread - 1] : null;
        }
        private bool m_editing;
        private Coroutine m_tabNavigation;
        private bool m_turningToTab;
        private int m_tabTarget;
        internal PageData MenuSelection { get; set; }
        internal bool TurningToTab => m_turningToTab;
        private Func<bool> m_canEdit;
        private int m_maxPageCount;

        public IReadOnlyList<PageInstance> Pages => m_inventory?.Pages;

        public bool IsInputBlocked => !m_initialized || m_editing;

        public bool IsInitialized => m_initialized;

        public bool CanNavigate => CanContinueTabNavigation && !m_turningToTab;

        private bool CanContinueTabNavigation => m_initialized && isActiveAndEnabled && !IsInputBlocked &&
            m_bookController != null && m_bookController.IsReady;

        internal bool CanSelectTab => m_turningToTab
            ? isActiveAndEnabled && !IsInputBlocked
            : CanNavigate && !m_bookController.FlipView.TurnLocked &&
            (m_canEdit == null || m_canEdit());

        internal void NavigateToTab(int targetSpread)
        {
            if (!CanSelectTab || targetSpread < 1 || targetSpread > Pages.Count ||
                (!m_turningToTab && !m_bookController.IsClosed && targetSpread == m_bookController.CurrentSpread))
                return;

            // めくり中は現在の一枚が確定したところで最新の行き先へ向き直る。
            m_tabTarget = targetSpread;
            if (m_turningToTab) return;
            m_turningToTab = true;
            m_tabNavigation = StartCoroutine(TurnToTab());
        }

        private IEnumerator TurnToTab()
        {
            // Start on the next frame so the initiating pointer release can finish.
            yield return null;
            if (CanContinueTabNavigation && !m_bookController.FlipView.TurnLocked &&
                m_bookController.IsClosed && m_bookController.OpenBook())
                while (m_bookController.IsBusy)
                    yield return null;

            float turnSeconds = .38f;
            while (CanContinueTabNavigation && !m_bookController.FlipView.TurnLocked && !m_bookController.IsClosed &&
                m_bookController.CurrentSpread != m_tabTarget)
            {
                int current = m_bookController.CurrentSpread;
                int next = current + (m_tabTarget > current ? 1 : -1);
                m_bookController.ShowTabStep(next, turnSeconds);
                while (m_bookController.IsBusy)
                    yield return null;
                if (m_bookController.CurrentSpread != next)
                    break;
                turnSeconds = Mathf.Max(.105f, turnSeconds * .78f);
            }
            m_turningToTab = false;
            m_tabNavigation = null;
        }

        public bool IsEditing => m_editing;

        public PageData PendingPage => null;

        public int MaxPageCount => m_maxPageCount;
        public event Action ReplacementRequested { add { } remove { } }
        public event Action ReplacementDismissed { add { } remove { } }
        public event Action<bool> InventoryEditFinished;
        private PageInstance m_currentPage;
        private bool m_initialized;


        public PageInstance CurrentPage => m_currentPage;

        public YasudaBookViewController BookView => m_bookController;

        public UnityEngine.UI.Image GetCurrentRuneImage() => m_currentPage?.Data.Interaction == null ? null :
            m_bookController.GetCurrentRuneImage(m_currentPage.Data.Interaction.RuneImageIndex);


        public bool Initialize(PageFactory pageFactory, Func<bool> canEdit = null, PageData[] sessionPages = null,
            bool separateCatalogs = false)
        {
            if (m_initialized)
            {
                return true;
            }

            var initialPages = sessionPages ?? m_initialPages;
            m_maxPageCount = m_inventorySettings != null ? m_inventorySettings.MaxGamePageCount : 0;

            if (m_bookController == null || pageFactory == null || initialPages == null ||
                m_inventorySettings == null || initialPages.Length > MaxPageCount)
            {
                Debug.LogError("BookGameController : 初期化に必要な参照がありません", this);
                return false;
            }

            try
            {
                m_otherCatalog = null;
                m_otherSpread = 1;
                if (separateCatalogs)
                {
                    var spells = Array.FindAll(initialPages, page => page != null && page.PageType == PAGE_TYPE.MAGIC);
                    var guides = Array.FindAll(initialPages, page => page != null && page.PageType == PAGE_TYPE.GUIDE);
                    if (spells.Length > 0 && guides.Length > 0)
                    {
                        m_otherCatalog = new BookInventory(pageFactory, guides, m_firstFixedPage, m_lastFixedPage, MaxPageCount);
                        initialPages = spells;
                    }
                }
                m_inventory = new BookInventory(pageFactory, initialPages,
                    m_firstFixedPage, m_lastFixedPage, MaxPageCount);
            }
            catch (ArgumentException exception)
            {
                Debug.LogError("BookGameController : " + exception.Message, this);
                return false;
            }
            m_presentedGuideMask = 0;
            m_canEdit = canEdit;

            m_bookController.SpreadShown += OnSpreadShown;
            m_bookController.CoverChanged += OnCoverChanged;
            m_initialized = true;
            if (!m_bookController.InitializeInventory(m_inventory.BuildVisualPages(Pages)))
            {
                Shutdown();
                Debug.LogError("BookGameController : 表示の初期化に失敗しました", this);
                return false;
            }

            // 初回のSpreadShownが購読前に発生していても現在位置を反映する
            if (!m_bookController.IsBusy)
            {
                ActivateSpread(m_bookController.CurrentSpread);
            }

            return true;
        }


        private void OnSpreadShown(int spreadIndex)
        {
            ActivateSpread(spreadIndex);
        }


        private void OnCoverChanged(hatake.BookCoverState coverState)
        {
            if (coverState != hatake.BookCoverState.Open)
            {
                EndCurrentInteraction();
            }
        }


        private void ActivateSpread(int spreadIndex)
        {
            if (!m_initialized || m_bookController.IsClosed)
                return;

            if (IsInputBlocked || m_bookController.IsBusy)
                return;
            PageInstance nextPage = m_inventory.GetPageAtSpread(spreadIndex);

            if (ReferenceEquals(m_currentPage, nextPage))
            {
                return;
            }

            EndCurrentInteraction();
            m_currentPage = nextPage;
            m_currentPage?.BeginInteraction();

            Debug.Log($"BookGameController : Spread={spreadIndex}, Page={m_currentPage?.Data.DisplayName ?? "Fixed"}");
        }


        private void EndCurrentInteraction()
        {
            m_currentPage?.EndInteraction();
            m_currentPage = null;
        }


        public void Shutdown()
        {
            if (!m_initialized)
            {
                return;
            }

            m_bookController.SpreadShown -= OnSpreadShown;
            m_bookController.CoverChanged -= OnCoverChanged;

            EndCurrentInteraction();
            m_editing = false;
            m_captureCandidate = null;
            m_initialized = false;
        }




        private int m_presentedGuideMask;

        internal void PresentNextGuide(GuideResultCatalog catalog, int received, IReadOnlyList<byte> order)
        {
            if ((received & ~m_presentedGuideMask) == 0 || !m_initialized || m_turningToTab ||
                m_editing || !BookView.IsReady) return;
            foreach (byte pageId in order)
            {
                if ((m_presentedGuideMask & (1 << (pageId - 20))) != 0) continue;
                var entry = Array.Find(catalog.Entries, item => item.complete.PageId == pageId);
                if (entry == null) continue;
                var guides = m_inventory.Contains(entry.complete.PageId) ? m_inventory : m_otherCatalog;
                if (guides == null) return;
                int index = 0;
                while (index < guides.Pages.Count && guides.Pages[index].Data != entry.hidden) index++;
                if (index == guides.Pages.Count) return;
                var candidate = guides.Replace(index, entry.complete);
                int leaving = BookView.CurrentSpread;
                EndCurrentInteraction();
                m_editing = true;
                m_captureCandidate = candidate;
                if (!BookView.TryApplyInventory(guides.BuildVisualPages(candidate), index + 1, false, success =>
                {
                    if (success)
                    {
                        guides.Commit(candidate);
                        if (guides != m_inventory)
                        {
                            m_otherSpread = leaving;
                            m_otherCatalog = m_inventory;
                            m_inventory = guides;
                        }
                        m_presentedGuideMask |= entry.Bit;
                    }
                    m_captureCandidate = null;
                    m_editing = false;
                }, openAtTarget: true))
                {
                    m_captureCandidate = null;
                    m_editing = false;
                    ActivateSpread(BookView.CurrentSpread);
                }
                return;
            }
        }

        public PAGE_ADD_RESULT RequestAdd(PageData data, bool present = true)
        {
            if (!BookInventory.CanAdd(data))
                return PAGE_ADD_RESULT.INVALID;
            if (!m_initialized)
                return PAGE_ADD_RESULT.BUSY;
            if (m_inventory.Contains(data.PageId) || (m_otherCatalog?.Contains(data.PageId) ?? false))
                return PAGE_ADD_RESULT.INVALID;
            if (m_editing || m_turningToTab || !m_bookController.IsReady || (m_canEdit != null && !m_canEdit()))
                return PAGE_ADD_RESULT.BUSY;
            if (present && m_bookController.IsClosed)
            {
                m_bookController.OpenBook();
                return PAGE_ADD_RESULT.BUSY;
            }

            var candidate = m_inventory.Add(data, out PageInstance added);
            var visuals = m_inventory.BuildVisualPages(candidate);
            int currentSpread = m_bookController.CurrentSpread;
            int spread = present ? candidate.IndexOf(added) + 1 :
                m_currentPage != null ? candidate.IndexOf(m_currentPage) + 1 :
                currentSpread == 0 ? 0 : currentSpread + 1;
            m_editing = true;
            EndCurrentInteraction();
            // 表示用キャプチャは候補ページを参照する。表示更新が成功するまで所持データは確定しない。
            m_captureCandidate = candidate;
            bool accepted = m_bookController.TryApplyInventory(visuals, spread, present, success =>
            {
                if (success)
                    m_inventory.Commit(candidate);
                m_captureCandidate = null;
                m_editing = false;
                if (isActiveAndEnabled && m_initialized && m_bookController.IsReady && !m_bookController.IsClosed)
                    ActivateSpread(m_bookController.CurrentSpread);
                InventoryEditFinished?.Invoke(success);
            });
            if (!accepted)
            {
                m_captureCandidate = null;
                m_editing = false;
                ActivateSpread(m_bookController.CurrentSpread);
            }
            return accepted ? PAGE_ADD_RESULT.ACCEPTED : PAGE_ADD_RESULT.BUSY;
        }


        // Compatibility for the legacy validation scene and its panel.
        public bool ReplacePending(PageInstance selected) => false;

        public bool DeclinePending() => false;

        public bool Remove(PageInstance selected) => false;


        private void OnDestroy()
        {
            Shutdown();
        }


        private void OnDisable()
        {
            if (m_tabNavigation != null)
                StopCoroutine(m_tabNavigation);
            m_tabNavigation = null;
            m_turningToTab = false;
            EndCurrentInteraction();
        }

        private void OnEnable()
        {
            if (m_initialized)
                ActivateSpread(m_bookController.CurrentSpread);
        }
    }

}
