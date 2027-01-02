using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    /// <summary>
    /// 螺旋階段区間全体の進行窓口。
    /// 共通インフラ（階段延長・黒フォグ・帰還接続）を保持し、
    /// 肖像画戦は PortraitBattleManager、ボス戦は BossBattleManager へ委譲する。
    /// </summary>
    public sealed class SpiralStealthEncounter : MonoBehaviour
    {
        [Header("共通ルート・進行設定")]
        [SerializeField] private CartController cart;
        [SerializeField] private SplineContainer descent;
        [SerializeField] private Transform bedroomReturnRail;
        [SerializeField] private SplineController2 approach;
        [SerializeField] private Shader shaftFogShader;
        [SerializeField] private Mesh stairWallSeam;
        [SerializeField, Min(.1f)] private float rideSpeed = 2.4f;
        [SerializeField] private float m_riderEyeHeight = 1.45f;
        [SerializeField] private UnityEvent onCleared = new UnityEvent();

        [Header("戦闘マネージャー（未割り当て時は下の互換フィールドから自動生成）")]
        [SerializeField] private PortraitBattleManager m_portraitBattleManager;
        [SerializeField] private BossBattleManager m_bossBattleManager;

        [Header("デバッグ")]
        [SerializeField, InspectorName("肖像画をスキップしてボス戦へ"),
         Tooltip("オンにすると階段突入時に肖像画ステルスを飛ばして直接ポルターガイスト戦を開始する")]
        private bool m_debugSkipPortrait;
        [SerializeField, InspectorName("肖像画スキップキー"),
         Tooltip("Play Mode中に押すと肖像画ステルスをスキップしてボス戦を開始する（Noneで無効）")]
        private KeyCode m_debugSkipKey = KeyCode.F9;

        [Header("互換用フォールバック（マネージャー未割り当てシーン向け）")]
        [SerializeField] private Light lantern;
        [SerializeField] private SpiralPortrait portrait;
        [SerializeField] private MagicData lightSpell, extinguishSpell;
        [SerializeField, Min(.1f), InspectorName("通常の消灯時間（秒）")]
        private float m_darkSeconds = 4f;
        [SerializeField, Min(0f), InspectorName("通過まで消灯を延長する接近猶予（秒）")]
        private float m_safeLeadSeconds = 3f;
        [SerializeField] private AudioSource warning;
        [SerializeField] private GameObject fallingDust;
        [SerializeField, Min(1f)] private float travelDistance = 150f;
        [SerializeField, Min(.1f)] private float inkSeconds = 5f;
        [SerializeField] private ScreenEffectManager damageScreen;
        [SerializeField] private PoltergeistController secondPhase;
        [SerializeField] private float m_bossHeight;
        [SerializeField, Min(0.1f)] private float m_bossDistance = 10f;
        [SerializeField] private float m_bossCameraLookHeight = 0f;
        [SerializeField] private string m_bossCameraName = "BossBattleCamera";
        [SerializeField, Min(0f)] private float m_bossAppearDelay = 2f;
        [SerializeField] private ParticleSystem m_bossFogParticlePrefab;
        [SerializeField] private float m_bossFogParticleBottomY = -3.5f;
        [SerializeField] private bool m_enableBossLightingDim = true;
        [SerializeField, ColorUsage(false, true)] private Color m_bossAmbientColor = new Color(0.14f, 0.12f, 0.21f, 1f);
        [SerializeField] private Color m_bossSunColor = new Color(0.40f, 0.48f, 0.78f, 1f);
        [SerializeField, Min(0f)] private float m_bossSunIntensity = 0.22f;
        [SerializeField, Min(0f)] private float m_bossLightingFadeSeconds = 1.5f;
        [SerializeField] private LightMood m_spiralLightMood;

        public bool IsRunning => m_portraitBattleManager != null && m_portraitBattleManager.IsRunning;
        public bool IsCleared { get; private set; }
        public float DistanceTravelled => m_portraitBattleManager != null ? m_portraitBattleManager.DistanceTravelled : 0f;

        private SpiralStealthView view;
        private SpiralStairRoute m_route;
        private float approachLength;
        private bool m_battle;

        private void Awake()
        {
            EnsureBattleManagers();
        }

        private void Start()
        {
            if (approach != null)
            {
                approachLength = approach.Spline.CalculateLength();
            }
            EnsureBattleManagers();
            m_portraitBattleManager?.PrepareIdleState();
        }

        private void OnDisable()
        {
            if (IsRunning && m_portraitBattleManager != null)
            {
                m_portraitBattleManager.PauseEffects();
            }
            else if (m_battle && view)
            {
                view.EndBattleFog();
            }
            if (cart) cart.SetSuppressBattleCameraYawFollow(false);
        }

        private void LateUpdate()
        {
            if (IsCleared) return;

            if (m_battle)
            {
                if (cart != null && cart.CurrentSpline == descent) AdvanceBattle();
                return;
            }

            if (m_debugSkipKey != KeyCode.None && Input.GetKeyDown(m_debugSkipKey))
            {
                SkipPortraitToBoss();
                return;
            }

            if (!IsRunning)
            {
                // StageSpline has applied the selected section by the first LateUpdate.
                if (cart != null && cart.CurrentSpline == descent)
                {
                    BeginDescent(Mathf.Max(0f, cart.SplineOffset));
                    return;
                }
                if (cart == null || approach == null || cart.CurrentSpline != approach.Spline) return;
                Vector3 exit = approach.Spline.EvaluatePosition(1f);
                if ((cart.transform.position - exit).sqrMagnitude < 1f &&
                    Mathf.Abs(cart.SplineOffset - approachLength) < 1f)
                {
                    Enter();
                }
                return;
            }

            m_portraitBattleManager?.Tick(Time.deltaTime);
        }

        public void AlignEntrance(SplineContainer exit)
        {
            Vector3 heading = Vector3.ProjectOnPlane((Vector3)exit.EvaluateTangent(1f), Vector3.up);
            Vector3 entryHeading = Vector3.ProjectOnPlane((Vector3)descent.EvaluateTangent(0f), Vector3.up);
            var stairs = descent.transform.parent;
            // The wall-room hallway already supplies the two opening leaves.
            var stairDoor = stairs.Find("door15");
            if (stairDoor) stairDoor.gameObject.SetActive(false);
            stairs.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(entryHeading, heading, Vector3.up), Vector3.up) * stairs.rotation;
            stairs.position += (Vector3)exit.EvaluatePosition(1f) - (Vector3)descent.EvaluatePosition(0f);
        }

        [ContextMenu("Play Mode / 階段上から開始")]
        public void Enter() => BeginDescent(0f);

        [ContextMenu("Play Mode / 肖像画をスキップしてボス戦開始")]
        public void SkipPortraitToBoss()
        {
            if (!Application.isPlaying || m_battle || IsCleared) return;
            EnsureBattleManagers();
            if (IsRunning)
            {
                m_portraitBattleManager?.CancelForSkip();
                if (cart.CurrentSpline != descent)
                {
                    cart.SetSpline(descent, ResolveLandingEnd(), false, true);
                }
                BeginBossPhase();
                return;
            }
            float startOffset = cart.CurrentSpline == descent ? Mathf.Max(0f, cart.SplineOffset) : 0f;
            BeginBossDirectly(startOffset);
        }

        public void JumpToPortrait()
        {
            if (!Application.isPlaying || IsRunning || m_battle || IsCleared) return;
            BeginDescent(0f, ignoreDebugSkip: true);
        }

        public void JumpToPreBoss()
        {
            if (!Application.isPlaying || m_battle || IsCleared) return;
            float startOffset = ResolveLandingEnd() + 4f;
            BeginBossDirectly(startOffset);
        }

        private void EnsureBattleManagers()
        {
            if (m_portraitBattleManager == null)
            {
                var go = new GameObject("PortraitBattleManager (Runtime)");
                go.transform.SetParent(transform, false);
                m_portraitBattleManager = go.AddComponent<PortraitBattleManager>();
                m_portraitBattleManager.ConfigureFromLegacy(
                    portrait, lantern,
                    warning, fallingDust,
                    travelDistance, inkSeconds, damageScreen);
            }

            if (m_bossBattleManager == null)
            {
                var go = new GameObject("BossBattleManager (Runtime)");
                go.transform.SetParent(transform, false);
                m_bossBattleManager = go.AddComponent<BossBattleManager>();
                m_bossBattleManager.ConfigureFromLegacy(
                    secondPhase, m_bossHeight, m_bossDistance, m_bossCameraLookHeight,
                    m_bossCameraName, m_bossAppearDelay, m_bossFogParticlePrefab, m_bossFogParticleBottomY,
                    m_enableBossLightingDim, m_bossAmbientColor, m_bossSunColor, m_bossSunIntensity,
                    m_bossLightingFadeSeconds, m_spiralLightMood);
            }
        }

        private float ResolveLandingEnd()
        {
            // 平場の縁にある2番目のノットより少し手前で停車する。
            float landingLength = Vector3.Distance(
                descent.transform.TransformPoint(descent.Spline[0].Position),
                descent.transform.TransformPoint(descent.Spline[1].Position));
            return Mathf.Max(0f, landingLength - .3f);
        }

        private void BeginBossDirectly(float startOffset)
        {
            if (!Application.isPlaying || m_battle || IsCleared) return;
            EnsureBattleManagers();
            if (m_route == null) m_route = new SpiralStairRoute(descent, stairWallSeam);
            float battleOffset = Mathf.Max(startOffset, ResolveLandingEnd());
            m_route.SetMiddleEnd(battleOffset + 24f);
            cart.SetSpline(descent, battleOffset, false, true);
            BeginBossPhase();
        }

        private void BeginDescent(float startOffset, bool ignoreDebugSkip = false)
        {
            if (!Application.isPlaying || IsRunning || m_battle || IsCleared) return;
            EnsureBattleManagers();

            if (!ignoreDebugSkip && m_debugSkipPortrait)
            {
                BeginBossDirectly(startOffset);
                return;
            }

            float routeLength = m_portraitBattleManager.ResolveRouteLength(rideSpeed);
            m_route = new SpiralStairRoute(descent, stairWallSeam);
            m_route.SetMiddleEnd(startOffset + routeLength + 18f);

            float landingEnd = ResolveLandingEnd();
            cart.SetSpline(descent, startOffset, false, true);
            if (!view) view = gameObject.AddComponent<SpiralStealthView>();

            m_portraitBattleManager.Begin(
                cart, descent, m_route, view, shaftFogShader,
                rideSpeed, m_riderEyeHeight, startOffset, landingEnd,
                OnPortraitBattleFinished);
        }

        private void OnPortraitBattleFinished()
        {
            if (m_battle || IsCleared) return;
            BeginBossPhase();
        }

        private void BeginBossPhase()
        {
            if (m_battle || IsCleared) return;
            EnsureBattleManagers();
            m_battle = true;

            if (!view) view = gameObject.AddComponent<SpiralStealthView>();
            if (m_route == null) m_route = new SpiralStairRoute(descent, stairWallSeam);

            SpiralPortrait activePortrait = m_portraitBattleManager != null && m_portraitBattleManager.Portrait != null
                ? m_portraitBattleManager.Portrait
                : portrait;

            Color preDimAmbient = default;
            Color preDimSunColor = default;
            float preDimSunIntensity = 0f;
            bool alreadyDimmed = m_portraitBattleManager != null
                && m_portraitBattleManager.TryConsumeLightingHandoff(out preDimAmbient, out preDimSunColor, out preDimSunIntensity);

            m_bossBattleManager.Begin(
                cart, descent, m_route, view, shaftFogShader,
                activePortrait, rideSpeed, m_riderEyeHeight,
                null,
                alreadyDimmed, preDimAmbient, preDimSunColor, preDimSunIntensity);
        }

        private void AdvanceBattle()
        {
            m_bossBattleManager?.Tick(Time.deltaTime);

            float end = descent.CalculateLength();
            float remaining = end - cart.SplineOffset;
            if (remaining > .015f)
            {
                bool returned = m_bossBattleManager != null && m_bossBattleManager.HasBossVanished;
                float targetSpeed = returned ? m_bossBattleManager.ArrivalSpeed : rideSpeed;
                float speed = Mathf.MoveTowards(cart.Speed, targetSpeed, Time.deltaTime * 2f);
                cart.SetSpeed(Mathf.Min(speed, Mathf.Sqrt(5f * remaining), remaining / Mathf.Max(.001f, Time.deltaTime)));
                return;
            }

            cart.SetSpeed(0f);
            cart.SetSpline(descent, end, false, true);
            m_bossBattleManager?.CleanupOnRouteFinished();
            if (view) view.EndBattleFog();
            cart.SetSuppressBattleCameraYawFollow(false);
            m_battle = false;
            IsCleared = true;
            onCleared.Invoke();

            if (RideSceneFlow.IsPresentation(gameObject.scene))
                gameObject.AddComponent<GuideReturnRide>().BeginTerminalReturn(cart);
            else if (bedroomReturnRail)
                gameObject.AddComponent<GuideReturnRide>().Begin(cart, bedroomReturnRail.GetComponent<SplineController2>().Spline);
        }
    }
}
