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


        [Header("Obstacles")]
        [SerializeField] private ObstacleData m_obstacleSettings;
        [SerializeField] private Rect m_rightObstacleArea = new Rect(0.1f, 0.15f, 0.8f, 0.7f);
        private BookObstacleController m_obstacleController;
        private RuneTraceController m_runeTraceController;
        [SerializeField] private PageDatabase m_pageDatabase;
        private BookNetworkClient m_networkClient;
        private bool? m_pendingCastSelection;
        private BookPageRequestQueue m_pageRequests;
        private bool m_isReloadingSession;

        public BookGameController GameController => m_gameController;

        public BookObstacleController ObstacleController => m_obstacleController;


        private void Start()
        {
            if (m_gameController == null || m_runeTraceView == null || m_gameDragInput == null)
            {
                Debug.LogError("BookGameBootstrap : 本・ルーン表示・入力の参照を設定してください", this);
                return;
            }
            BookInputController inputController = new BookInputController();

            m_runeTraceController = new RuneTraceController(m_runeTraceView);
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
            var lesson = training ? Tutorial.RideLesson.Load() : null;
            PageData[] practicePages = training ? new[] { lesson.Fire, lesson.Ball, lesson.Guide } : null;
            PageFactory pageFactory = new PageFactory(m_runeTraceController, inputController, networkService);

            if (m_gameController == null || !m_gameController.Initialize(pageFactory,
                () => !m_gameDragInput.IsGestureActive && inputController.State == BOOK_INPUT_STATE.NORMAL &&
                    (m_runeTraceController.State == RUNE_TRACE_STATE.INACTIVE ||
                     m_runeTraceController.State == RUNE_TRACE_STATE.WAITING_STROKE), practicePages))
            {
                Debug.LogError("BookGameBootstrap : 初期化失敗", this);
                return;
            }

            m_gameDragInput.Initialize(m_runeTraceController, inputController);
            if (m_showPageTabs && !training)
                gameObject.AddComponent<BookPageTabs>().Initialize(m_gameController, m_gameDragInput);
            m_pageRequests = new BookPageRequestQueue(m_pageDatabase, m_gameController);
            Debug.Log("BookGameBootstrap : 初期化完了");
            m_obstacleController = gameObject.AddComponent<BookObstacleController>();
            m_obstacleController.Initialize(m_gameController, m_gameDragInput, m_obstacleSettings, m_rightObstacleArea);
            m_networkClient = networkClient;
            if (m_networkClient != null)
            {
                gameObject.AddComponent<Tutorial.LessonTablet>().Bind(m_gameController, m_gameDragInput,
                    m_runeTraceController, networkClient, lesson, ReloadBookForNewSession);
                m_networkClient.AddPageReceived += m_pageRequests.Receive;
                m_networkClient.AcquiredPageReceived += m_pageRequests.ReceiveAcquired;
                foreach (byte pageId in m_networkClient.AcquiredPageIds)
                    m_pageRequests.ReceiveAcquired(pageId, false);
                m_networkClient.ObstacleReceived += m_obstacleController.Receive;
                m_networkClient.GameSessionChanged += ReloadBookForNewSession;
                m_networkClient.OnConnectionStateChanged += OnConnectionStateChanged;
                OnConnectionStateChanged(m_networkClient.ConnectionState);
                gameObject.AddComponent<BookConnectionStatusView>().Initialize(m_networkClient);
            }
        }


        private void Update()
        {
            if (m_isReloadingSession)
                return;
            m_pageRequests?.Tick();
            if (m_pendingCastSelection.HasValue && m_networkClient != null &&
                m_networkClient.SendCastSelection(m_pendingCastSelection.Value))
                m_pendingCastSelection = null;
        }


        private void OnCastSelectionChanged(bool active)
        {
            m_pendingCastSelection = active;
            if (m_networkClient != null && m_networkClient.SendCastSelection(active))
                m_pendingCastSelection = null;
        }


        private void OnCastConfirmed(MAGIC_CAST_DIRECTION direction)
        {
            // The existing cast message terminates the selection, including an unsent start.
            m_pendingCastSelection = null;
        }


        private void OnConnectionStateChanged(BOOK_CONNECTION_STATE state)
        {
            m_obstacleController.SetConnected(!m_isReloadingSession && state == BOOK_CONNECTION_STATE.CONNECTED);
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
            m_pageRequests.Clear();
            OnConnectionStateChanged(m_networkClient.ConnectionState);
            m_pendingCastSelection = null;
        }


        private void OnDestroy()
        {
            if (m_networkClient != null)
            {
                if (m_pageRequests != null)
                {
                    m_networkClient.AddPageReceived -= m_pageRequests.Receive;
                    m_networkClient.AcquiredPageReceived -= m_pageRequests.ReceiveAcquired;
                }
                if (m_obstacleController != null)
                    m_networkClient.ObstacleReceived -= m_obstacleController.Receive;
                m_networkClient.GameSessionChanged -= ReloadBookForNewSession;
                m_networkClient.OnConnectionStateChanged -= OnConnectionStateChanged;
            }
            m_pageRequests?.Clear();
            if (m_gameController != null)
            {
                m_gameController.Shutdown();
            }
            if (m_runeTraceController != null)
            {
                m_runeTraceController.CastSelectionChanged -= OnCastSelectionChanged;
                m_runeTraceController.CastConfirmed -= OnCastConfirmed;
            }
        }
    }

}
