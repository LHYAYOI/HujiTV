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

        public void Cancel() => m_cancel = true;

        private void Enter(PRACTICE_STEP step)
        {
            // 直前の段階で飛んだ弾は、次の的を倒せない。
            StopAllCoroutines();
            Step = step;
            Completed = 0;
            m_readyAt = float.PositiveInfinity;
            Left.Show(step);
            Right.Show(step);
            Door.gameObject.SetActive(step >= PRACTICE_STEP.DOOR);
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
            view.backgroundColor = new Color(.036f, .048f, .068f);
            // 本編の弾、発射光、着弾光も撮影する。離れた本編ステージは描画範囲外。
            view.cullingMask |= (1 << 10) | 1;
            view.farClipPlane = 18;
            view.enabled = true;
            Effects.Bind(this, server);
            server.BeginGame();
            server.PracticeCast += Cast;
            server.LessonAction += Read;
            try
            {
                Enter(PRACTICE_STEP.READY);
                m_readyAt = Time.time + Lesson.IntroSeconds;
                while (!m_cancel && Step != PRACTICE_STEP.EXIT)
                {
                    if (Time.time >= m_readyAt) Enter((PRACTICE_STEP)((byte)Step + 1));
                    yield return null;
                }

                if (!m_cancel)
                {
                    // まず扉を奥に開けてから、同じワゴンと乗車カメラをシーンのレールに沿わせる。
                    for (float t = 0; t < 3.8f && !m_cancel; t += Time.deltaTime)
                    {
                        Hinge.localRotation = m_closed * Quaternion.Euler(0, -104 * Mathf.SmoothStep(0, 1, t / 1.15f), 0);
                        float u = Mathf.Clamp01((t - .58f) / 3.2f);
                        cart.position = Rail.EvaluatePosition(u * u);
                        view.transform.position = cart.position + heading * localEye;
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

        private void Read(PLAYER_SLOT player, byte step)
        {
            if (Step == PRACTICE_STEP.GUIDE && (byte)Step == step) Mark(player);
        }

        private void Mark(PLAYER_SLOT player)
        {
            int bit = (int)player;
            if ((Players & bit) == 0 || (Completed & bit) != 0) return;
            Completed |= bit;
            var lane = bit == 1 ? Left : Right;
            lane.Check.SetActive(true);
            m_server.SetLessonState((byte)Step, Completed);
            if (Completed == Players || Step == PRACTICE_STEP.DOOR)
                m_readyAt = Time.time + (Step == PRACTICE_STEP.GUIDE ? Lesson.ReadSeconds : .85f);
        }

        private void Cast(PLAYER_SLOT player, byte magic, MAGIC_CAST_DIRECTION direction)
        {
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
            var page = door ? Lesson.Open : Step == PRACTICE_STEP.WEAKNESS ? Lesson.Smell : Lesson.Ball;
            bool correct = magic == page.Action.MagicData.MagicId;
            var point = door ? DoorCenter : lane.Target;
            Vector3 end = point.position;
            if (!hit)
            {
                float x = direction == MAGIC_CAST_DIRECTION.LEFT ? -1 : direction == MAGIC_CAST_DIRECTION.RIGHT ? 1 : 0;
                end = transform.TransformPoint(new Vector3(x * 3.6f, 3.3f, 9));
            }
            yield return lane.Shoot(Effects, player, magic, direction, end, hit, correct && !door && Step != PRACTICE_STEP.RESIST);
            if (!lane.Arrived) yield break;
            if (hit) Effects.FinishShot(player, !correct);
            if (!hit) lane.Notify(door ? "上の矢印を使おう" : lane == Left ? "左の矢印を使おう" : "右の矢印を使おう");
            else if (!correct) lane.Notify("別の魔法を試そう");
            else
            {
                if (Step == PRACTICE_STEP.RESIST) lane.Notify("効かない…！");
                Mark(player);
            }
        }

#if UNITY_EDITOR
        public void TryShot(PLAYER_SLOT player, byte magic, MAGIC_CAST_DIRECTION direction) => Cast(player, magic, direction);
        public void TryRead(PLAYER_SLOT player) => Read(player, (byte)Step);
#endif
    }
}
