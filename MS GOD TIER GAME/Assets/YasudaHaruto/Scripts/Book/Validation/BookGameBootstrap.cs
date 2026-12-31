//-----------------------------------------------
// BookGameBootstrap.cs
// 制作日：2026/10/21
// 制作者：安田晴人
// 概要： 本の初期化と管理
//-----------------------------------------------
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YasudaHaruto.BookValidation
{
    public class BookGameBootstrap : MonoBehaviour
    {

        [Header("Book")]
        [SerializeField] private BookGameController m_gameController;


        [Header("Rune")]
        [SerializeField] private RunePageView m_runeTraceView;


        [Header("Input")]
        [SerializeField] private BookGameDragInput m_gameDragInput;
        [SerializeField] private bool m_showPageTabs;
        [Tooltip("有効なら右上に一覧を表示。無効にすると従来の上辺の栞に戻ります。再生前に変更してください。")]
        [SerializeField] private bool m_usePageMenu;
        [SerializeField] private Font m_pageMenuFont;


        private RuneTraceController m_runeTraceController;
        [SerializeField] private PageDatabase m_pageDatabase;
        private BookNetworkClient m_networkClient;
        private bool? m_pendingCastSelection;
        private byte m_selectionMagicId;
        private bool m_isReloadingSession;
        private GuideResultCatalog m_resultCatalog;

        public BookGameController GameController => m_gameController;



        private void Start()
        {
            if (m_gameController == null || m_runeTraceView == null || m_gameDragInput == null)
            {
                Debug.LogError("BookGameBootstrap : 本・ルーン表示・入力の参照を設定してください", this);
                return;
            }
            BookInputController inputController = new BookInputController();

            m_runeTraceController = new RuneTraceController(m_runeTraceView);
            m_runeTraceController.AimPositionChanged += OnAimPositionChanged;
            m_runeTraceController.CastSelectionChanged += OnCastSelectionChanged;
            m_runeTraceController.CastConfirmed += OnCastConfirmed;

            m_runeTraceView.ConfigureScreenProjection(m_gameDragInput.GetRuneScreenRect, m_gameDragInput.GetGraphicScreenRect);
            m_runeTraceView.ConfigureTraceOverlay(() => m_gameController.BookView != null &&
                m_gameController.BookView.IsReady && !m_gameController.BookView.IsClosed);
            var captureRefresh = gameObject.AddComponent<BookRuneCaptureRefresh>();
            captureRefresh.Configure(m_runeTraceView, m_gameController.BookView);
            m_gameDragInput.SetInventoryOwner(m_gameController);
            m_gameDragInput.ConfigureSpellPresentation(m_runeTraceView);

            BookNetworkClient networkClient = BookNetworkClient.Instance;
            BookNetworkService networkService = networkClient != null ? new BookNetworkService(networkClient) : null;

            bool training = networkClient != null && networkClient.LessonStep != 0;
            bool practice = training && Tutorial.PracticeLesson.IsPractice(networkClient.LessonStep);
            var lesson = training && !practice ? Tutorial.RideLesson.Load() : null;
            var course = practice ? Tutorial.PracticeLesson.Load() : null;
            bool cave = practice && Tutorial.PracticeLesson.IsCave(networkClient.LessonStep);
            var initialPages = course && !cave ? new[] { course.Ball } : m_pageDatabase.GetInitialPages();
            if (m_showPageTabs && (!training || cave))
            {
                m_resultCatalog = GuideResultCatalog.Load();
                m_resultCatalog.PrepareHiddenPages(initialPages);
            }
            PageFactory pageFactory = new PageFactory(m_runeTraceController, inputController, networkService) { PracticeAiming = cave };

            if (m_gameController == null || !m_gameController.Initialize(pageFactory,
                () => !m_gameDragInput.IsGestureActive && inputController.State == BOOK_INPUT_STATE.NORMAL &&
                    (m_runeTraceController.State == RUNE_TRACE_STATE.INACTIVE ||
                     m_runeTraceController.State == RUNE_TRACE_STATE.WAITING_STROKE), initialPages,
                separateCatalogs: m_showPageTabs && (!training || cave)))
            {
                Debug.LogError("BookGameBootstrap : 初期化失敗", this);
                return;
            }

            m_gameDragInput.Initialize(m_runeTraceController, inputController);
            if (practice || (m_showPageTabs && (!training || cave)))
                gameObject.AddComponent<BookPageTabs>().Initialize(m_gameController, m_gameDragInput,
                    (cave || m_usePageMenu) ? m_pageMenuFont : null);
            Debug.Log("BookGameBootstrap : 初期化完了");
            m_networkClient = networkClient;
            gameObject.AddComponent<BookDrippingInk>().Bind(m_networkClient, m_gameDragInput);
            if (m_networkClient != null)
            {
                if (cave)
                    gameObject.AddComponent<Tutorial.CaveTablet>().Bind(m_gameController, m_gameDragInput,
                        m_runeTraceController, networkClient, course, pageFactory, initialPages, m_pageMenuFont,
                        () => StartCoroutine(FinishPractice(pageFactory)));
                else if (course)
                    gameObject.AddComponent<Tutorial.PracticeTablet>().Bind(m_gameController, pageFactory,
                        m_runeTraceController, networkClient, course, () => StartCoroutine(FinishPractice(pageFactory)));
                else
                    gameObject.AddComponent<Tutorial.LessonTablet>().Bind(m_gameController, m_gameDragInput,
                        m_runeTraceController, networkClient, lesson, ReloadBookForNewSession);
                m_networkClient.GameSessionChanged += ReloadBookForNewSession;
                gameObject.AddComponent<BookConnectionStatusView>().Initialize(m_networkClient);
            }
        }


        private void Update()
        {
            if (m_isReloadingSession)
                return;
            if (m_resultCatalog && m_networkClient && m_networkClient.RevealedGuideMask != 0)
                m_gameController.PresentNextGuide(m_resultCatalog, m_networkClient.RevealedGuideMask, m_networkClient.GuideOrder);
            if (m_pendingCastSelection.HasValue && m_networkClient != null &&
                m_networkClient.SendCastSelection(m_pendingCastSelection.Value, m_selectionMagicId))
                m_pendingCastSelection = null;
        }


        private void OnAimPositionChanged(float position) => m_networkClient?.SendCastAim(position);

        private void OnCastSelectionChanged(bool active)
        {
            m_selectionMagicId = m_gameController.CurrentPage?.Data?.Action?.MagicData?.MagicId ?? 0;
            m_pendingCastSelection = active;
            if (m_networkClient != null && m_networkClient.SendCastSelection(active, m_selectionMagicId))
                m_pendingCastSelection = null;
        }


        private void OnCastConfirmed(MAGIC_CAST_DIRECTION direction)
        {
            // The existing cast message terminates the selection, including an unsent start.
            m_pendingCastSelection = null;
        }


        // 通常のゲームセッションは継続中。シーン、描画用カメラ、接続を残し、表紙の裏で中身を入れ替える。
        private System.Collections.IEnumerator FinishPractice(PageFactory factory)
        {
            factory.PracticeAiming = false;
            var pages = m_pageDatabase.GetInitialPages();
            m_resultCatalog = GuideResultCatalog.Load();
            m_resultCatalog.PrepareHiddenPages(pages);
            bool restored = false;
            yield return m_gameController.RestoreCatalogs(factory, pages, ok => restored = ok);
            if (!restored)
            {
                ReloadBookForNewSession();
                yield break;
            }
            while (m_networkClient && (m_networkClient.LessonStep == (byte)Tutorial.PRACTICE_STEP.EXIT || m_networkClient.LessonStep == (byte)Tutorial.PRACTICE_STEP.STORY))
                yield return null;
            if (m_isReloadingSession || !m_networkClient) yield break;

            // 後続のセッション変更には通常の本と同じ購読だけを残す。
            if (TryGetComponent<Tutorial.PracticeTablet>(out var legacy)) Destroy(legacy);
            if (TryGetComponent<Tutorial.CaveTablet>(out var cave)) Destroy(cave);
            gameObject.AddComponent<Tutorial.LessonTablet>().Bind(m_gameController, m_gameDragInput,
                m_runeTraceController, m_networkClient, null, ReloadBookForNewSession);
        }

        private void ReloadBookForNewSession()
        {
            if (m_isReloadingSession)
                return;

            var scene = gameObject.scene;
            try
            {
                var parameters = new LoadSceneParameters(LoadSceneMode.Single);
#if UNITY_EDITOR
                if (scene.buildIndex < 0 && !string.IsNullOrEmpty(scene.path))
                    m_isReloadingSession = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                        scene.path, parameters) != null;
                else
#endif
                    m_isReloadingSession = scene.buildIndex >= 0 && SceneManager.LoadSceneAsync(scene.buildIndex, parameters) != null;
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, this);
            }
            if (!m_isReloadingSession)
            {
                Debug.LogError("The current book scene could not be reloaded. Include it in the tablet Build Profile.", this);
                return;
            }
            m_pendingCastSelection = null;
        }


        private void OnDestroy()
        {
            if (m_networkClient != null)
            {
                m_networkClient.GameSessionChanged -= ReloadBookForNewSession;
            }
            if (m_gameController != null)
            {
                m_gameController.Shutdown();
            }
            if (m_runeTraceController != null)
            {
                m_runeTraceController.AimPositionChanged -= OnAimPositionChanged;
                m_runeTraceController.CastSelectionChanged -= OnCastSelectionChanged;
                m_runeTraceController.CastConfirmed -= OnCastConfirmed;
            }
        }
    }

}
