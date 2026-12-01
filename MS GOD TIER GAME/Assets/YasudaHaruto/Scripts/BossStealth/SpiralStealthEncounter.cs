using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    /// <summary>PC側で走行・灯り・発見判定を一元管理する。下端のイベントが後半への接続点。</summary>
    public sealed class SpiralStealthEncounter : MonoBehaviour
    {
        [SerializeField] private CartController cart;
        [SerializeField] private SplineContainer descent;
        [SerializeField] private SplineController2 approach;
        [SerializeField] private Light lantern;
        [SerializeField] private SpiralPortrait portrait;
        [SerializeField] private MagicData lightSpell, extinguishSpell;
        [SerializeField] private AudioSource warning;
        [SerializeField, Min(.1f)] private float rideSpeed = 2.4f;
        [SerializeField, Min(.1f)] private float patrolSpeed = 2.2f;
        [SerializeField, Min(.1f)] private float searchDuration = 2.4f;
        [SerializeField, Min(.1f)] private float warningRange = 7f;
        [SerializeField, Min(.1f)] private float dangerRange = 1.5f;
        [SerializeField] private UnityEvent onCleared = new UnityEvent();
        public bool IsRunning { get; private set; }
        public bool IsCleared { get; private set; }
        private BookNetworkServer server;
        [SerializeField] private ScreenEffectManager damageScreen;
        private float approachLength;
        private float upper, lower, altitude, length, searchTime, direction;
        private bool warned, searched, punished;

        private void Start()
        {
            approachLength = approach.Spline.CalculateLength();
            server = BookNetworkServer.Instance;
            if (server) server.CastMagicReceived += OnCast;
            portrait.gameObject.SetActive(false);
            lantern.enabled = false;
        }

        private void OnDestroy()
        {
            if (server) server.CastMagicReceived -= OnCast;
        }

        private void LateUpdate()
        {
            if (IsCleared) return;
            if (!IsRunning)
            {
                // 分岐によって移動する踊り場の出口は、そのフレームのワールド座標で照合する。
                Vector3 exit = approach.Spline.EvaluatePosition(1f);
                if ((cart.transform.position - exit).sqrMagnitude < 1f &&
                    Mathf.Abs(cart.SplineOffset - approachLength) < 1f)
                    Enter();
                return;
            }

            if (cart.SplineOffset >= length)
            {
                cart.SetSpline(descent, length, false, true);
                cart.SetSpeed(0f);
                IsRunning = false;
                IsCleared = true;
                portrait.gameObject.SetActive(false);
                warning.Stop();
                RestoreRideView();
                onCleared.Invoke();
                return;
            }

            float riderY = cart.transform.position.y + 1.2f;
            float dt = Time.deltaTime;
            // 消灯で止まるのはカートだけ。肖像画は巡回を続けるので安全な再発進の機会が来る。
            if (searchTime > 0f) searchTime = Mathf.Max(0f, searchTime - dt);
            else altitude = Mathf.MoveTowards(altitude, direction > 0f ? upper : lower, patrolSpeed * dt);
            if (altitude >= upper || altitude <= lower) direction = altitude >= upper ? -1f : 1f;
            float gap = Mathf.Abs(altitude - riderY);
            if (gap > warningRange)
            {
                if (warned) RestoreRideView();
                warned = searched = punished = false;
            }
            else if (!warned)
            {
                warned = true;
                warning.Play();
                var cameras = CameraManager.Instance;
                if (cameras)
                {
                    cameras.SwitchCamera("BattleCamera");
                    cameras.RegisterLookTarget(portrait.gameObject);
                    cameras.SetLookTarget(.65f);
                }
            }

            if (gap <= dangerRange)
            {
                if (!searched)
                {
                    searched = true;
                    searchTime = searchDuration;
                }
                if (lantern.enabled && !punished)
                {
                    punished = true;
                    portrait.StartRampage();
                    if (server)
                    {
                        server.SendDirt(PLAYER_SLOT.PLAYER1, 4);
                        server.SendDirt(PLAYER_SLOT.PLAYER2, 4);
                    }
                    if (CameraManager.Instance) CameraManager.Instance.ShakeCamera(.6f, 8f);
                    if (damageScreen) damageScreen.DoDamageScreen();
                }
            }

            float scan = searchTime > 0f ? Mathf.Sin((1f - searchTime / searchDuration) * Mathf.PI * 4f) : 0f;
            portrait.Pose(altitude, cart.transform.position, scan);
        }

        // 通常は出口で一度だけ開始。同じ入口をPlay Modeの区間確認にも使う。
        [ContextMenu("Play Mode / 階段上から開始")]
        public void Enter()
        {
            if (!Application.isPlaying || IsRunning || IsCleared) return;
            length = descent.CalculateLength();
            Vector3 start = descent.EvaluatePosition(0f), end = descent.EvaluatePosition(1f);
            upper = start.y + warningRange + 3f;
            lower = end.y - warningRange - 3f;
            altitude = upper;
            direction = -1f;
            cart.SetSpline(descent, 0f, false, true);
            IsRunning = true;
            RestoreRideView();
            portrait.gameObject.SetActive(true);
            portrait.Pose(altitude, cart.transform.position, 0f);
            SetLit(true);
        }

        private void OnCast(PLAYER_SLOT slot, byte id, MAGIC_CAST_DIRECTION directionReceived)
        {
            if (!IsRunning || !BookRoles.IsSpell(slot)) return;
            if (id == lightSpell.MagicId) SetLit(true);
            if (id == extinguishSpell.MagicId) SetLit(false);
        }

        private static void RestoreRideView()
        {
            var cameras = CameraManager.Instance;
            if (cameras) cameras.SwitchCamera("FPSCamera");
        }

        private void SetLit(bool lit)
        {
            lantern.enabled = lit;
            cart.SetSpeed(lit ? rideSpeed : 0f);
        }
    }
}
