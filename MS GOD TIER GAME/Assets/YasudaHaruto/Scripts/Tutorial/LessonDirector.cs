using UnityEngine;
using UnityEngine.SceneManagement;

namespace YasudaHaruto.Tutorial
{
    /// <summary>PC authority. A bit in the mask corresponds to one registered tablet.
    /// Book actions acknowledge a specific step; combat advances only on projectile arrival.</summary>
    public sealed class LessonDirector : MonoBehaviour
    {
        [SerializeField] private bool m_boardingScene;
        [SerializeField] private string m_nextScene;
        [SerializeField] private LessonRideView m_view;
        private RideLesson m_content;
        private BookNetworkServer m_server;
        private LESSON_STEP m_step;
        private int m_done;
        private float m_started;
        private bool m_loading;
        private bool m_waitingForRiders;
        private string m_error;

        private void Start()
        {
            m_content = RideLesson.Load();
            m_server = BookNetworkServer.Instance;
            if (!m_server) m_server = new GameObject("Book Network Server").AddComponent<BookNetworkServer>();
            m_server.LessonAction += OnBookAction;
            m_server.CastMagicReceived += OnCast;
            m_view.Prepare(m_content);
            m_waitingForRiders = m_boardingScene;
            Enter(m_boardingScene ? LESSON_STEP.BOARD : LESSON_STEP.TURN_RIGHT);
        }

        private void Enter(LESSON_STEP next)
        {
            m_step = next;
            m_done = 0;
            m_started = Time.time;
            m_view.Enter(next);
            m_server.SetLessonState((byte)next, m_done);
        }

        private void Update()
        {
            if (m_loading || !m_server) return;
            if (!m_server.IsGameStarted && m_server.IsListening) m_server.BeginGame();
            if (m_waitingForRiders)
            {
                m_started = Time.time;
                m_view.Present(LESSON_STEP.BOARD, 0);
                m_waitingForRiders = !m_server.IsPlayerConnected(PLAYER_SLOT.PLAYER1) ||
                    !m_server.IsPlayerConnected(PLAYER_SLOT.PLAYER2);
                if (m_waitingForRiders) return;
            }
            float age = Time.time - m_started;
            m_view.Present(m_step, age / m_content.Duration(m_step));
            bool finished = age >= m_content.Duration(m_step);
            switch (m_step)
            {
                case LESSON_STEP.BOARD: if (finished) Enter(LESSON_STEP.APPROACH); break;
                case LESSON_STEP.APPROACH: if (finished) LoadNext(); break;
                case LESSON_STEP.ENCOUNTER: if (finished) Enter(LESSON_STEP.BALL_PAGE); break;
                case LESSON_STEP.SECOND_ENCOUNTER: if (finished) Enter(LESSON_STEP.IMMUNE); break;
                case LESSON_STEP.GUIDE_PAGE:
                    if (m_done != 0 && finished) Enter(LESSON_STEP.FIRE_PAGE);
                    break;
                case LESSON_STEP.ENTER_BOOK: if (finished) LoadNext(); break;
            }
        }

        // 同じ端末が繰り返し成功しても、二人分の達成には数えない。
        private void Mark(PLAYER_SLOT player)
        {
            if (player != PLAYER_SLOT.PLAYER1 && player != PLAYER_SLOT.PLAYER2) return;
            m_done |= 1 << ((int)player - 1);
            m_server.SetLessonState((byte)m_step, m_done);
        }

        private void OnBookAction(PLAYER_SLOT player, byte step)
        {
            if (m_loading || step != (byte)m_step || !RideLesson.IsResponsible(m_step, player)) return;
            switch (m_step)
            {
                case LESSON_STEP.TURN_RIGHT:
                case LESSON_STEP.TURN_LEFT:
                case LESSON_STEP.BALL_PAGE:
                case LESSON_STEP.GUIDE_PAGE:
                case LESSON_STEP.FIRE_PAGE:
                    Mark(player);
                    break;
                default: return;
            }
            if ((m_step == LESSON_STEP.TURN_RIGHT || m_step == LESSON_STEP.TURN_LEFT) && m_done != 3) return;
            switch (m_step)
            {
                case LESSON_STEP.TURN_RIGHT: Enter(LESSON_STEP.TURN_LEFT); break;
                case LESSON_STEP.TURN_LEFT: Enter(LESSON_STEP.ENCOUNTER); break;
                case LESSON_STEP.BALL_PAGE: Enter(LESSON_STEP.BALL_CAST); break;
                case LESSON_STEP.GUIDE_PAGE: m_started = Time.time; break;
                case LESSON_STEP.FIRE_PAGE: Enter(LESSON_STEP.FIRE_CAST); break;
            }
        }

        // 通常の本が送った魔法IDと方向を使う。段階と照合するのは着弾の瞬間。
        private void OnCast(PLAYER_SLOT player, byte magic, MAGIC_CAST_DIRECTION direction)
        {
            if (!BookRoles.IsSpell(player)) return;
            var firedDuring = m_step;
            if (firedDuring != LESSON_STEP.BALL_CAST && firedDuring != LESSON_STEP.IMMUNE &&
                firedDuring != LESSON_STEP.FIRE_CAST) return;
            bool fire = magic == m_content.Fire.Action.MagicData.MagicId;
            bool ball = magic == m_content.Ball.Action.MagicData.MagicId;
            if (!fire && !ball) return;
            bool aimed = direction == MAGIC_CAST_DIRECTION.CENTER;
            bool effective = aimed && ((firedDuring == LESSON_STEP.BALL_CAST && ball) ||
                (firedDuring == LESSON_STEP.FIRE_CAST && fire));
            m_view.Shoot(direction, fire, effective, () =>
            {
                // Two spells can be in flight together. Ignore hits from the previous encounter.
                if (m_step != firedDuring || !aimed || m_loading) return;
                if (m_step == LESSON_STEP.IMMUNE && ball) Enter(LESSON_STEP.GUIDE_PAGE);
                else if (m_step == LESSON_STEP.BALL_CAST && effective)
                {
                    Mark(player);
                    Enter(LESSON_STEP.SECOND_ENCOUNTER);
                }
                else if (m_step == LESSON_STEP.FIRE_CAST && effective) Enter(LESSON_STEP.ENTER_BOOK);
            });
        }

        private void LoadNext()
        {
            m_loading = true;
            try
            {
                AsyncOperation operation;
                var parameters = new LoadSceneParameters(LoadSceneMode.Single);
#if UNITY_EDITOR
                if (!Application.CanStreamedLevelBeLoaded(m_nextScene))
                    operation = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(m_nextScene, parameters);
                else
#endif
                operation = SceneManager.LoadSceneAsync(m_nextScene, parameters);
                if (operation == null) throw new System.InvalidOperationException(m_nextScene);
                if (m_step == LESSON_STEP.ENTER_BOOK) m_server.SetLessonState(0, 0);
            }
            catch (System.Exception ex)
            {
                m_error = "シーンを読み込めません。PCのビルド対象を確認してください。 " + m_nextScene;
                Debug.LogException(ex, this);
            }
        }

        private void OnGUI()
        {
            if (!m_content) return;
            string status = m_waitingForRiders ? "1P・2Pのタブレット接続を待っています。" : m_content.Caption(m_step);
            if (m_step == LESSON_STEP.BALL_CAST || m_step == LESSON_STEP.TURN_LEFT ||
                m_step == LESSON_STEP.TURN_RIGHT || m_step == LESSON_STEP.BALL_PAGE ||
                m_step == LESSON_STEP.GUIDE_PAGE || m_step == LESSON_STEP.FIRE_PAGE)
                status += $"   1P {SlotStatus(PLAYER_SLOT.PLAYER1)}   2P {SlotStatus(PLAYER_SLOT.PLAYER2)}";
            LessonCaption.Draw(m_error ?? status);
        }

        private string SlotStatus(PLAYER_SLOT slot) => !RideLesson.IsResponsible(m_step, slot) ? "見守り" : (m_done & (1 << ((int)slot - 1))) != 0
            ? "✓" : m_server.IsPlayerConnected(slot) ? "練習中" : "接続待ち";

        private void OnDestroy()
        {
            if (!m_server) return;
            m_server.LessonAction -= OnBookAction;
            m_server.CastMagicReceived -= OnCast;
        }
    }
}
