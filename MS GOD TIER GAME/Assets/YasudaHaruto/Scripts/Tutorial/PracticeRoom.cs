using System.Collections;
using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto.Tutorial
{
    /// <summary>出発中だけ有効な練習室。完了状態はPCが持ち、各端末に現在の段階と本人の達成を同期する。</summary>
    public sealed class PracticeRoom : MonoBehaviour
    {
        public PracticeLane Left, Right;
        public Transform Door, Hinge, DoorCenter;
        public SplineContainer Rail;
        public PracticeLesson Lesson;
        public PracticeRide Ride;
        public CaveStory Story;
        public PRACTICE_STEP StartStep => Story ? PRACTICE_STEP.CAVE : PRACTICE_STEP.READY;
        public bool Shooting => Step == PRACTICE_STEP.TARGET || Step == PRACTICE_STEP.HIT;
        internal PRACTICE_STEP LessonAt(int stop) => stop switch
        {
            1 => PRACTICE_STEP.HAND,
            2 => PRACTICE_STEP.COVER,
            3 => PRACTICE_STEP.MENU,
            4 => PRACTICE_STEP.TARGET,
            _ => PRACTICE_STEP.READ
        };
        public PracticeEffects Effects;
        [Tooltip("駅の乗車位置からの補正。手前に引くと車体の縁が見える。")]
        public Vector3 EyeOffset = new Vector3(0, -.025f, -.09f);
        internal Camera View { get; private set; }
        public PRACTICE_STEP Step { get; private set; }
        public int Completed { get; private set; }
        public int Players { get; private set; }
        private BookNetworkServer m_server;
        private bool m_cancel;
        private float m_readyAt;
        private Quaternion m_closed;

        public bool Cancelled => m_cancel;
        public void Cancel() => m_cancel = true;

        internal void Preview(int stop)
        {
            var step = Story ? LessonAt(stop) : stop == 1 ? PRACTICE_STEP.BALL : stop == 2 ? PRACTICE_STEP.RESIST : PRACTICE_STEP.DOOR;

            Left.Show(step);
            Right.Show(step);
            Door.gameObject.SetActive(!Story && stop == 3);
        }

        private void Enter(PRACTICE_STEP step)
        {
            // 直前の段階で飛んだ弾は、次の的を倒せない。
            StopAllCoroutines();
            Step = step;
            Completed = 0;
            m_readyAt = float.PositiveInfinity;

            Left.Show(step);
            Right.Show(step);
            Door.gameObject.SetActive(!Story && step >= PRACTICE_STEP.DOOR);
            Effects.Show(step);
            m_server.SetLessonState((byte)step, 0);
        }

        public IEnumerator Run(BookNetworkServer server, Transform cart, Camera view, int players)
        {
            m_server = server;
            Players = players;
            m_cancel = false;
            m_closed = Hinge.localRotation;
            gameObject.SetActive(true);
            Left.gameObject.SetActive((players & 1) != 0);
            Right.gameObject.SetActive((players & 2) != 0);
            View = view;
            var localEye = Quaternion.Inverse(cart.rotation) * (view.transform.position - cart.position) + EyeOffset;
            var start = (Vector3)Rail.EvaluatePosition(0);
            var heading = Quaternion.LookRotation((Vector3)Rail.EvaluateTangent(0), Rail.transform.up);
            cart.SetPositionAndRotation(start, heading);
            view.transform.SetParent(null, true);
            view.transform.SetPositionAndRotation(start + heading * localEye, heading);
            view.backgroundColor = Color.black;
            // 本編の弾、発射光、着弾光も撮影する。離れた本編ステージは描画範囲外。
            view.cullingMask |= (1 << 10) | 1;
            view.farClipPlane = 18;
            view.enabled = true;
            Ride.Begin(cart, view.transform);
            Effects.Bind(this, server);
            server.BeginGame();
            server.PracticeCast += Cast;
            server.LessonAction += Read;
            try
            {
                if (Story)
                {
                    yield return RunCave();
                    yield break;
                }
                Enter(PRACTICE_STEP.READY);
                float welcomeEnd = Time.time + Lesson.IntroSeconds;
                yield return Ride.Travel(this, 1);
                m_readyAt = welcomeEnd;
                while (!m_cancel && Step != PRACTICE_STEP.EXIT)
                {
                    if (Time.time >= m_readyAt)
                    {
                        var next = (PRACTICE_STEP)((byte)Step + 1);
                        if (next == PRACTICE_STEP.RESIST || next == PRACTICE_STEP.DOOR)
                        {
                            yield return Ride.Travel(this, next == PRACTICE_STEP.RESIST ? 2 : 3);
                            if (m_cancel) break;
                        }
                        Enter(next);
                    }
                    yield return null;
                }

                if (!m_cancel)
                {
                    for (float t = 0; t < 3.8f && !m_cancel; t += Time.deltaTime)
                    {
                        Hinge.localRotation = m_closed * Quaternion.Euler(0, -104 * Mathf.SmoothStep(0, 1, t / 1.15f), 0);
                        float u = Mathf.Clamp01(t / 3.8f);
                        Ride.Exit(u);
                        yield return null;
                    }
                    yield return new WaitForEndOfFrame();
                }
            }
            finally
            {
                server.PracticeCast -= Cast;
                server.LessonAction -= Read;
                server.SetLessonState(0, 0);
                StopAllCoroutines();
                Hinge.localRotation = m_closed;
                View = null;
                view.enabled = false;
                gameObject.SetActive(false);
            }
        }

        // 課題を始めるのは停車後。移動中に届いた前の段階の通知は受け付けない。
        private IEnumerator RunCave()
        {
            Enter(PRACTICE_STEP.CAVE);
            Story.ResetStage();
            int first = 1;
#if UNITY_EDITOR
            if (RideSceneFlow.Instance) first = Mathf.Clamp(RideSceneFlow.Instance.PracticeStart, 1, 6);
            if (first > 1) Ride.Seek(first - 1);
#endif
            for (int stop = first; stop <= 5; stop++)
            {
                yield return Ride.Travel(this, stop);
                if (m_cancel) yield break;
                Enter(LessonAt(stop));
                while (!m_cancel && Time.time < m_readyAt) yield return null;
                if (m_cancel) yield break;
            }
            if (first <= 5)
            {
                Enter(PRACTICE_STEP.HIT);
                while (!m_cancel && Time.time < m_readyAt) yield return null;
            }
            if (m_cancel) yield break;
            Enter(PRACTICE_STEP.STORY);
            yield return Story.Play(this);
        }

        private void Read(PLAYER_SLOT player, byte step)
        {
            if ((byte)Step != step || Ride.Moving) return;
            if (Step == PRACTICE_STEP.GUIDE || Step == PRACTICE_STEP.HAND ||
                Step == PRACTICE_STEP.COVER || Step == PRACTICE_STEP.MENU || Step == PRACTICE_STEP.READ)
                Mark(player);
        }

        private void Mark(PLAYER_SLOT player)
        {
            int bit = (int)player;
            if ((Players & bit) == 0 || (Completed & bit) != 0) return;
            Completed |= bit;
            var lane = bit == 1 ? Left : Right;
            lane.Celebrate();
            m_server.SetLessonState((byte)Step, Completed);
            if (Completed == Players || Step == PRACTICE_STEP.DOOR)
                m_readyAt = Time.time + ((Step == PRACTICE_STEP.GUIDE || Step == PRACTICE_STEP.READ) ? Lesson.ReadSeconds : .85f);
        }

        private void Cast(PLAYER_SLOT player, byte magic, MAGIC_CAST_DIRECTION direction)
        {
            if (Story && (!Shooting || Ride.Moving)) return;
            if (direction == MAGIC_CAST_DIRECTION.NONE || Step == PRACTICE_STEP.READY || Step == PRACTICE_STEP.GUIDE || Step == PRACTICE_STEP.EXIT ||
                (Players & (int)player) == 0 || (Completed & (int)player) != 0 || !float.IsPositiveInfinity(m_readyAt)) return;
            var lane = player == PLAYER_SLOT.PLAYER1 ? Left : Right;
            if (!lane.Flying) StartCoroutine(Resolve(lane, player, magic, direction));
        }

        private IEnumerator Resolve(PracticeLane lane, PLAYER_SLOT player, byte magic, MAGIC_CAST_DIRECTION direction)
        {
            bool door = Step == PRACTICE_STEP.DOOR;
            var expected = door ? MAGIC_CAST_DIRECTION.CENTER :
                lane == Left ? MAGIC_CAST_DIRECTION.LEFT : MAGIC_CAST_DIRECTION.RIGHT;
            bool hit = direction == expected;
            var page = door ? Lesson.Open : (Step == PRACTICE_STEP.WEAKNESS || Step == PRACTICE_STEP.HIT) ? Lesson.Smell : Lesson.Ball;
            bool correct = Step == PRACTICE_STEP.TARGET || magic == page.Action.MagicData.MagicId;
            var point = door ? DoorCenter : lane.Target;
            Vector3 end = point.position;
            if (!hit)
            {
                float x = direction == MAGIC_CAST_DIRECTION.LEFT ? -1 : direction == MAGIC_CAST_DIRECTION.RIGHT ? 1 : 0;
                end = lane.transform.TransformPoint(new Vector3(x * 3.6f, 3.3f, 9));
            }
            yield return lane.Shoot(Effects, player, magic, direction, end, hit, correct && !door && Step != PRACTICE_STEP.RESIST);
            if (!lane.Arrived) yield break;
            if (hit) Effects.FinishShot(player, !correct);
            if (!hit) lane.Notify(door ? Lesson.Feedback.AimUp : lane == Left ? Lesson.Feedback.AimLeft : Lesson.Feedback.AimRight);
            else if (!correct) lane.Notify(Lesson.Feedback.WrongSpell);
            else
            {
                if (Step == PRACTICE_STEP.RESIST) lane.Notify(Lesson.Feedback.Resisted);
                Mark(player);
            }
        }

#if UNITY_EDITOR
        public void TryShot(PLAYER_SLOT player, byte magic, MAGIC_CAST_DIRECTION direction) => Cast(player, magic, direction);
        public void TryRead(PLAYER_SLOT player) => Read(player, (byte)Step);
#endif
    }
}
