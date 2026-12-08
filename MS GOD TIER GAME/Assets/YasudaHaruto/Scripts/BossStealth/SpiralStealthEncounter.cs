using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    /// <summary>PC が実走距離とランタンの状態を管理し、発見時の結果を各端末へ送る。</summary>
    public sealed class SpiralStealthEncounter : MonoBehaviour
    {
        [SerializeField] private CartController cart;
        [SerializeField] private SplineContainer descent;
        [SerializeField] private SplineController2 approach;
        [SerializeField] private Light lantern;
        [SerializeField] private Shader shaftFogShader;
        [SerializeField] private Mesh stairWallSeam;
        [SerializeField] private SpiralPortrait portrait;
        [SerializeField] private MagicData lightSpell, extinguishSpell;
        [SerializeField] private AudioSource warning;
        [SerializeField] private GameObject fallingDust;
        [SerializeField, Min(1f), Tooltip("点灯してワゴンが実際に進む距離（m）")] private float travelDistance = 150f;
        [SerializeField, Min(.1f), Tooltip("両方の本でインクが消えるまでの秒数")] private float inkSeconds = 5f;
        [SerializeField, Min(.1f)] private float rideSpeed = 2.4f;
        [SerializeField] private PoltergeistController secondPhase;
        [SerializeField] private UnityEvent onCleared = new UnityEvent();
        [SerializeField] private ScreenEffectManager damageScreen;
        public bool IsRunning { get; private set; }
        public bool IsCleared { get; private set; }
        public float DistanceTravelled { get; private set; }
        private BookNetworkServer server;
        private SpiralStealthView view;
        private Vector3 previousPosition;
        private float approachLength;
        private SpiralPortraitPatrol m_patrol;
        private SpiralStealthLighting m_lighting;
        private bool m_lit;

        private void Start()
        {
            approachLength = approach.Spline.CalculateLength();
            if (!IsRunning) { portrait.gameObject.SetActive(false); lantern.enabled = false; }
        }

        private void OnDisable()
        {
            if (server) server.CastMagicReceived -= OnCast;
            server = null;
            if (IsRunning && view) PauseStairEffects();
        }

        private void PauseStairEffects()
        {
            if (!view.enabled) return;
            lantern.enabled = false;
            portrait.gameObject.SetActive(false);
            m_lighting.enabled = false;
            view.enabled = false;
        }

        private void LateUpdate()
        {
            if (IsCleared) return;
            if (server != BookNetworkServer.Instance)
            {
                if (server) server.CastMagicReceived -= OnCast;
                server = BookNetworkServer.Instance;
                if (server) server.CastMagicReceived += OnCast;
            }
            if (!IsRunning)
            {
                // StageSpline has applied the selected section by the first LateUpdate.
                if (cart.CurrentSpline == descent)
                {
                    BeginDescent(Mathf.Max(0f, cart.SplineOffset));
                    return;
                }
                if (cart.CurrentSpline != approach.Spline) return;
                Vector3 exit = approach.Spline.EvaluatePosition(1f);
                if ((cart.transform.position - exit).sqrMagnitude < 1f &&
                    Mathf.Abs(cart.SplineOffset - approachLength) < 1f) Enter();
                return;
            }
            if (cart.CurrentSpline != descent)
            {
                PauseStairEffects();
                return;
            }
            if (!view.enabled)
            {
                previousPosition = cart.transform.position;
                portrait.gameObject.SetActive(true);
                view.enabled = true;
                m_lighting.enabled = true;
                SetLit(m_lit);
            }
            DistanceTravelled += Vector3.Distance(previousPosition, cart.transform.position);
            previousPosition = cart.transform.position;
            if (DistanceTravelled >= travelDistance)
            {
                StartCoroutine(HandOff());
                return;
            }
            bool wasIntroduction = m_patrol.IsIntroduction;
            var reaction = m_patrol.Advance(cart.transform.position + Vector3.up * 1.45f, m_lit, Time.deltaTime);
            if (reaction != SpiralPortraitPatrol.Reaction.NONE)
            {
                portrait.StartRampage();
                view.Shake(fallingDust);
                if (reaction == SpiralPortraitPatrol.Reaction.DISCOVERED)
                {
                    if (!TryGetComponent<BookDrippingInk>(out var ink)) ink = gameObject.AddComponent<BookDrippingInk>();
                    ink.Show(inkSeconds);
                    if (server) server.SendTemporaryInk(inkSeconds);
                    m_lighting.ShowDamage();
                }
            }
            if (wasIntroduction && !m_patrol.IsIntroduction) SetLit(m_lit);
            m_lighting.UpdateFeedback(m_lit, m_patrol.WarningWeight, Time.deltaTime);
            Vector3 focus = portrait.ShaftCenter;
            focus.y = m_patrol.PatrolAltitude(cart.transform.position.y + 1.45f);
            view.Aim(cart.transform, focus, portrait.transform.position, m_patrol.LookWeight, m_patrol.IsIntroduction, false);
        }

        [ContextMenu("Play Mode / 階段上から開始")]
        public void Enter() => BeginDescent(0f);

        private void BeginDescent(float startOffset)
        {
            if (!Application.isPlaying || IsRunning || IsCleared) return;
            SpiralStairRoute.Extend(descent, startOffset + travelDistance, stairWallSeam);
            cart.SetSpline(descent, startOffset, false, true);
            previousPosition = cart.transform.position;
            IsRunning = true;
            portrait.gameObject.SetActive(true);
            if (!portrait.TryGetComponent(out m_patrol))
                m_patrol = portrait.gameObject.AddComponent<SpiralPortraitPatrol>();
            m_patrol.Begin(portrait, warning.clip, previousPosition + Vector3.up * 1.45f);
            view = gameObject.AddComponent<SpiralStealthView>();
            view.Begin(shaftFogShader);
            m_lighting = gameObject.AddComponent<SpiralStealthLighting>();
            m_lighting.Begin(damageScreen, lantern);
            var focus = portrait.ShaftCenter;
            focus.y = m_patrol.PatrolAltitude(previousPosition.y + 1.45f);
            view.Aim(cart.transform, focus, portrait.transform.position, m_patrol.LookWeight, m_patrol.IsIntroduction, true);
            SetLit(true);
        }

        private IEnumerator HandOff()
        {
            IsRunning = false;
            IsCleared = true;
            cart.SetSpeed(0f);
            lantern.enabled = false;
            m_lighting.enabled = false;
            Vector3 focus = portrait.transform.position;
            focus.y = cart.transform.position.y + 1.5f;
            portrait.gameObject.SetActive(false);
            var look = Quaternion.LookRotation(Vector3.ProjectOnPlane(focus - cart.transform.position, Vector3.up));
            if (!RoutineRunner.instance) RoutineRunner.instance = gameObject.AddComponent<RoutineRunner>();
            // StateMachine.Start が各ステートを初期化してから Encounter を開始する。
            var boss = Instantiate(secondPhase, focus, look);
            boss.enabled = false;
            boss.gameObject.SetActive(true);
            view.enabled = false;
            if (CameraManager.Instance)
            {
                CameraManager.Instance.SwitchCamera("BattleCamera");
                CameraManager.Instance.RegisterLookTarget(boss.gameObject);
                CameraManager.Instance.SetLookTarget(1f);
            }
            yield return null;
            boss.enabled = true;
            onCleared.Invoke();
        }

        private void OnCast(PLAYER_SLOT slot, byte id, MAGIC_CAST_DIRECTION directionReceived)
        {
            if (!IsRunning || cart.CurrentSpline != descent) return;
            if (id == lightSpell.MagicId) SetLit(true);
            else if (id == extinguishSpell.MagicId) SetLit(false);
        }

        private void SetLit(bool lit)
        {
            m_lit = lit;
            // 導入中も呪文で明暗を切り替えられる。退避開始時に最後の灯りの状態で発進する。
            cart.SetSpeed(lit && !m_patrol.IsIntroduction ? rideSpeed : 0f);
        }
    }
}
