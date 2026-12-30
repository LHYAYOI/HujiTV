using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using Unity.Cinemachine;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    /// <summary>PC が実走距離とランタンの状態を管理し、発見時の結果を各端末へ送る。</summary>
    public sealed class SpiralStealthEncounter : MonoBehaviour
    {
        [SerializeField] private CartController cart;
        [SerializeField] private SplineContainer descent;
        [SerializeField] private Transform bedroomReturnRail;
        [SerializeField] private SplineController2 approach;
        [SerializeField] private Light lantern;
        [SerializeField] private Shader shaftFogShader;
        [SerializeField] private Mesh stairWallSeam;
        [SerializeField] private SpiralPortrait portrait;
        [SerializeField] private MagicData lightSpell, extinguishSpell;
        [SerializeField, Min(.1f), InspectorName("通常の消灯時間（秒）"),
         Tooltip("消す魔法でワゴンが止まってから、自動点灯・発進するまでの時間")]
        private float m_darkSeconds = 4f;
        [SerializeField, Min(0f), InspectorName("通過まで消灯を延長する接近猶予（秒）"),
         Tooltip("ボスが乗客の高さに来る何秒前から、消す魔法を通過まで有効にするか。見回し中の消灯も対象")]
        private float m_safeLeadSeconds = 3f;
        [SerializeField] private AudioSource warning;
        [SerializeField] private GameObject fallingDust;
        [SerializeField, Min(1f), Tooltip("下降用に確保する階段の最低距離（m）")] private float travelDistance = 150f;
        [SerializeField, Min(.1f), Tooltip("両方の本でインクが消えるまでの秒数")] private float inkSeconds = 5f;
        [SerializeField, Min(.1f)] private float rideSpeed = 2.4f;
        [SerializeField] private PoltergeistController secondPhase;
        [SerializeField] float m_bossHeight;
        [SerializeField, Min(0.1f), Tooltip("トロッコからボスまでの前後距離（m）。大きいほど奥、小さいほど手前")]
        private float m_bossDistance = 10f;
        [SerializeField, Tooltip("ボス戦カメラの注視点の高さオフセット（トロッコ基準・ボスの高さとは独立）")]
        private float m_bossCameraLookHeight = 0f;
        [SerializeField] private float m_riderEyeHeight = 1.45f;
        [SerializeField] private string m_bossCameraName = "BossBattleCamera";
        [SerializeField, Min(0f), Tooltip("前方を向くカメラに切り替わってからボスを有効化して登場させるまでの待機時間（秒）")]
        private float m_bossAppearDelay = 2f;
        [Header("ボス戦フォグパーティクル")]
        [SerializeField, Tooltip("ボス戦中に下側の黒フォグへ追従再生するパーティクル Prefab（上向きに自動配置）")]
        private ParticleSystem m_bossFogParticlePrefab;
        [SerializeField, Tooltip("下側の黒フォグ用パーティクルの高さオフセット（目線基準）")]
        private float m_bossFogParticleBottomY = -3.5f;
        [Header("ボス戦ライティング（開始時に暗くし、終了時に元の螺旋階段の明るさへ戻す）")]
        [SerializeField, Tooltip("オンにするとボス戦中だけ背景の環境光・太陽ライトを落とし、終了時に元へ戻す")]
        private bool m_enableBossLightingDim = true;
        [SerializeField, ColorUsage(false, true), Tooltip("ボス戦中の環境光（RenderSettings.ambientLight）")]
        private Color m_bossAmbientColor = new Color(0.14f, 0.12f, 0.21f, 1f);
        [SerializeField, Tooltip("ボス戦中の太陽ライト（Directional Light）の色")]
        private Color m_bossSunColor = new Color(0.40f, 0.48f, 0.78f, 1f);
        [SerializeField, Min(0f), Tooltip("ボス戦中の太陽ライトの強さ")]
        private float m_bossSunIntensity = 0.22f;
        [SerializeField, Min(0f), Tooltip("暗転・復帰にかけるフェード時間（秒）")]
        private float m_bossLightingFadeSeconds = 1.5f;
        [SerializeField, Tooltip("螺旋階段の基準 LightMood（未指定ならシーンから自動検索）")]
        private LightMood m_spiralLightMood;
        [SerializeField] private UnityEvent onCleared = new UnityEvent();
        [SerializeField] private ScreenEffectManager damageScreen;
        [Header("デバッグ")]
        [SerializeField, InspectorName("肖像画をスキップしてボス戦へ"),
         Tooltip("オンにすると階段突入時に肖像画ステルスを飛ばして直接ポルターガイスト戦を開始する")]
        private bool m_debugSkipPortrait;
        [SerializeField, InspectorName("肖像画スキップキー"),
         Tooltip("Play Mode中に押すと肖像画ステルスをスキップしてボス戦を開始する（Noneで無効）")]
        private KeyCode m_debugSkipKey = KeyCode.F9;
        public bool IsRunning { get; private set; }
        public bool IsCleared { get; private set; }
        public float DistanceTravelled { get; private set; }
        private BookNetworkServer server;
        private SpiralStealthView view;
        private Vector3 previousPosition;
        private float approachLength;
        private SpiralPortraitPatrol m_patrol;
        private SpiralStealthLighting m_lighting;
        private SpiralStairRoute m_route;
        private StateMachine m_bossStates;
        private CinemachineCameraOffset m_battleLean;
        private bool m_battle, m_bossSpawned, m_landing, m_forwardReturned;
        private float m_arrivalSpeed;
        private float m_defeatedAt;
        private GameObject m_arrivalLook;
        private GameObject m_centerLook;
        private bool m_lit;
        private float m_darkRemaining;
        private bool m_holdForPass;
        private float m_landingEnd;
        private bool m_onLandingApproach;
        private bool m_bossLightingActive;
        private float m_bossLightingWeight;
        private float m_bossLightingTarget;
        private Color m_preBossAmbient;
        private Light m_bossSunLight;
        private LightPulse m_bossSunPulse;
        private Color m_preBossSunColor;
        private float m_preBossSunIntensity;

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
            else if (m_battle && view) view.EndBattleFog();
            RestoreBossLightingImmediately();
            if (cart) cart.SetSuppressBattleCameraYawFollow(false);
            if (m_centerLook) { Destroy(m_centerLook); m_centerLook = null; }
        }

        private void PauseStairEffects()
        {
            if (!view.enabled) return;
            if (lantern) lantern.enabled = false;
            if (portrait) portrait.gameObject.SetActive(false);
            if (m_lighting) m_lighting.enabled = false;
            view.enabled = false;
        }

        private void LateUpdate()
        {
            UpdateBossLightingDim();
            if (IsCleared) return;
            if (m_battle)
            {
                if (cart.CurrentSpline == descent) AdvanceBattle();
                return;
            }
            if (m_debugSkipKey != KeyCode.None && Input.GetKeyDown(m_debugSkipKey))
            {
                SkipPortraitToBoss();
                return;
            }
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
            bool wasIntroduction = m_patrol.IsIntroduction;
            if (!m_lit)
            {
                m_darkRemaining -= Time.deltaTime;
                if (m_holdForPass && m_patrol.HasPassed) m_holdForPass = false;
                if (!m_holdForPass && m_darkRemaining <= 0f) SetLit(true);
            }
            if (m_onLandingApproach)
            {
                m_onLandingApproach = cart.SplineOffset < m_landingEnd - .01f;
                SetLit(m_lit);
            }
            var reaction = m_onLandingApproach ? SpiralPortraitPatrol.Reaction.NONE
                : m_patrol.Advance(cart.transform.position + Vector3.up * m_riderEyeHeight, m_lit, Time.deltaTime);
            if (reaction == SpiralPortraitPatrol.Reaction.DISCOVERED)
            {
                portrait.StartRampage();
                view.Shake(fallingDust);
                if (!TryGetComponent<BookDrippingInk>(out var ink)) ink = gameObject.AddComponent<BookDrippingInk>();
                ink.Show(inkSeconds);
                if (server) server.SendTemporaryInk(inkSeconds);
                m_lighting.ShowDamage();
            }
            if (m_patrol.IsComplete)
            {
                StartCoroutine(HandOff());
                return;
            }
            if (wasIntroduction != m_patrol.IsIntroduction) SetLit(m_lit);
            m_lighting.UpdateFeedback(m_lit, m_patrol.WarningWeight, Time.deltaTime);
            Vector3 focus = portrait.ShaftCenter;
            focus.y = m_patrol.PatrolAltitude(cart.transform.position.y + m_riderEyeHeight);
            view.Aim(cart.transform, focus, portrait.transform.position, m_patrol.LookWeight, m_patrol.PortraitLight, m_patrol.IsIntroduction, m_onLandingApproach, false, m_riderEyeHeight);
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
            if (IsRunning)
            {
                if (cart.CurrentSpline != descent)
                    cart.SetSpline(descent, ResolveLandingEnd(), false, true);
                StartCoroutine(HandOff());
                return;
            }
            float startOffset = cart.CurrentSpline == descent ? Mathf.Max(0f, cart.SplineOffset) : 0f;
            BeginBossDirectly(startOffset);
        }

        private float ResolveLandingEnd()
        {
            // 平場の縁にある2番目のノットより少し手前で停車する。
            float landingLength = Vector3.Distance(descent.transform.TransformPoint(descent.Spline[0].Position),
                descent.transform.TransformPoint(descent.Spline[1].Position));
            return Mathf.Max(0f, landingLength - .3f);
        }

        public void JumpToPreBoss()
        {
            if (!Application.isPlaying || m_battle || IsCleared) return;
            float startOffset = ResolveLandingEnd() + 4f;
            BeginBossDirectly(startOffset);
        }

        private void BeginBossDirectly(float startOffset)
        {
            if (!Application.isPlaying || m_battle || IsCleared) return;
            if (m_route == null) m_route = new SpiralStairRoute(descent, stairWallSeam);
            float battleOffset = Mathf.Max(startOffset, ResolveLandingEnd());
            m_route.SetMiddleEnd(battleOffset + 24f);
            cart.SetSpline(descent, battleOffset, false, true);
            StartCoroutine(HandOff());
        }

        private void BeginDescent(float startOffset)
        {
            if (!Application.isPlaying || IsRunning || m_battle || IsCleared) return;
            if (m_debugSkipPortrait)
            {
                BeginBossDirectly(startOffset);
                return;
            }
            if (!portrait.TryGetComponent(out m_patrol))
                m_patrol = portrait.gameObject.AddComponent<SpiralPortraitPatrol>();
            float routeLength = Mathf.Max(travelDistance, rideSpeed * m_patrol.MaximumRideSeconds);
            m_route = new SpiralStairRoute(descent, stairWallSeam);
            m_route.SetMiddleEnd(startOffset + routeLength + 18f);
            m_landingEnd = ResolveLandingEnd();
            m_onLandingApproach = startOffset < m_landingEnd - .01f;
            cart.SetSpline(descent, startOffset, false, true);
            cart.SetSuppressBattleCameraYawFollow(true);
            previousPosition = cart.transform.position;
            IsRunning = true;
            portrait.gameObject.SetActive(true);
            m_patrol.Begin(portrait, warning.clip, previousPosition + Vector3.up * m_riderEyeHeight);
            if (!view) view = gameObject.AddComponent<SpiralStealthView>();
            view.Begin(shaftFogShader);
            m_lighting = gameObject.AddComponent<SpiralStealthLighting>();
            m_lighting.Begin(damageScreen, lantern);
            var focus = portrait.ShaftCenter;
            focus.y = m_patrol.PatrolAltitude(previousPosition.y + m_riderEyeHeight);
            view.Aim(cart.transform, focus, portrait.transform.position, m_patrol.LookWeight, m_patrol.PortraitLight, m_patrol.IsIntroduction, m_onLandingApproach, true, m_riderEyeHeight);
            SetLit(true);
        }

        private Vector3 ComputeBossCenterPosition(bool forBoss, out Vector3 inward)
        {
            Vector3 seat = cart.transform.position;
            inward = Vector3.ProjectOnPlane(portrait.ShaftCenter - seat, Vector3.up).normalized;

            if (forBoss)
            {
                return seat + inward * m_bossDistance + Vector3.up * m_bossHeight;
            }

            return seat + inward * 10f;
        }

        private void UpdateCenterLookPosition()
        {
            if (!m_centerLook) return;
            m_centerLook.transform.position = ComputeBossCenterPosition(false, out _) + Vector3.up * m_bossCameraLookHeight;
        }

        private IEnumerator HandOff()
        {
            IsRunning = false;
            m_battle = true;
            m_bossSpawned = false;
            m_landing = false;
            m_forwardReturned = false;
            cart.SetSuppressBattleCameraYawFollow(true);
            cart.SetSpeed(rideSpeed);
            if (lantern) lantern.enabled = false;
            if (m_lighting) m_lighting.enabled = false;
            if (portrait) portrait.gameObject.SetActive(false);
            if (!RoutineRunner.instance) RoutineRunner.instance = gameObject.AddComponent<RoutineRunner>();
            var boss = secondPhase;
            m_bossStates = boss.GetComponent<StateMachine>();

            // 肖像画戦の上下の黒いフォグをボス戦でもそのまま維持（直接ボス戦に入った場合も生成）
            if (!view) view = gameObject.AddComponent<SpiralStealthView>();
            view.BeginBattleFog(shaftFogShader, m_bossFogParticlePrefab, m_bossFogParticleBottomY);
            view.UpdateBattleFog(portrait.ShaftCenter, cart.transform.position.y + m_riderEyeHeight, m_bossFogParticleBottomY);
            BeginBossLightingDim();

            // ステージ中心（ボスが出現する位置）を注視するアンカーを用意
            if (!m_centerLook) m_centerLook = new GameObject("Boss Stage Center Look");
            UpdateCenterLookPosition();

            if (CameraManager.Instance)
            {
                bool hasBossCamera = CameraManager.Instance.GetCameraByName(m_bossCameraName).GetCamera() != null;
                string targetCamera = hasBossCamera ? m_bossCameraName : "BattleCamera";
                CameraManager.Instance.SwitchCamera(targetCamera);
                if (!hasBossCamera)
                {
                    CameraManager.Instance.DollyCamera(.8f, 65f, 0f);
                    var battleCamera = CameraManager.Instance.GetCurrentCamera().GetCamera();
                    if (battleCamera && !m_battleLean) m_battleLean = battleCamera.gameObject.AddComponent<CinemachineCameraOffset>();
                }
                CameraManager.Instance.RegisterLookTarget(m_centerLook);
                CameraManager.Instance.SetLookTarget(0f);

                float waitTime = 0.1f;
                while (!CameraManager.Instance.IsCameraBlending() && waitTime > 0f)
                {
                    waitTime -= Time.deltaTime;
                    yield return null;
                }
                while (CameraManager.Instance.IsCameraBlending())
                {
                    yield return null;
                }
            }

            if (m_bossAppearDelay > 0f)
            {
                yield return new WaitForSeconds(m_bossAppearDelay);
            }

            PositionBattleBoss();
            boss.gameObject.SetActive(true);
            m_bossSpawned = true;
            yield return null;
            boss.ChangeState("Encounter");
        }

        private void PositionBattleBoss()
        {
            Vector3 bossPos = ComputeBossCenterPosition(true, out Vector3 inward);
            // Keep the animated frames in the shaft, facing the rider throughout each revolution.
            secondPhase.transform.SetPositionAndRotation(bossPos, Quaternion.LookRotation(inward));
        }

        private void AdvanceBattle()
        {
            if (view && portrait)
            {
                view.UpdateBattleFog(portrait.ShaftCenter, cart.transform.position.y + m_riderEyeHeight, m_bossFogParticleBottomY);
            }
            if (m_battleLean)
                m_battleLean.Offset = Vector3.MoveTowards(m_battleLean.Offset, m_landing ? Vector3.zero :
                    new Vector3(0f, .12f, .65f), Time.deltaTime);
            if (!m_forwardReturned) UpdateCenterLookPosition();
            if (!m_bossSpawned)
            {
                m_route.SetMiddleEnd(cart.SplineOffset + 8f);
                return;
            }
            if (!m_forwardReturned) PositionBattleBoss();
            if (!m_landing)
            {
                if (!(m_bossStates.GetCurrentState() is Death))
                {
                    m_route.SetMiddleEnd(cart.SplineOffset + 8f);
                    return;
                }
                EncounterDefeatRecord.Record(ENCOUNTER_SPECIES.POLTERGEIST);
                m_landing = true;
                m_defeatedAt = Time.time;
                // 螺旋階段の追加生成を終了し、現在の周回の直後に下の部分（under）を接続する
                m_route.SetMiddleEnd(cart.SplineOffset + 1f);
                m_arrivalSpeed = rideSpeed;
            }

            // ボスの撃破演出が終わったらカメラを前方（進行方向）へ滑らかに戻し、下層へ向かう
            if (!m_forwardReturned)
            {
                bool deathFinished = !(m_bossStates.GetCurrentState() is Death deathState) || deathState.IsFinished;
                if (deathFinished || Time.time - m_defeatedAt >= 6f)
                {
                    m_forwardReturned = true;
                    EndBossLightingDim();
                    if (view) view.StopBattleFogParticles();
                    if (secondPhase) secondPhase.gameObject.SetActive(false);
                    if (CameraManager.Instance)
                    {
                        // ResetCameraOrientation() を先に呼ぶと一瞬スナップするため、まず FPSCamera へ滑らかにブレンドする
                        CameraManager.Instance.SwitchCamera("FPSCamera");
                    }
                    if (m_centerLook)
                    {
                        Destroy(m_centerLook);
                        m_centerLook = null;
                    }
                    m_arrivalSpeed = Mathf.Clamp((descent.CalculateLength() - cart.SplineOffset) / 6f, rideSpeed, 8f);
                }
            }

            float end = descent.CalculateLength();
            float remaining = end - cart.SplineOffset;
            if (remaining > .015f)
            {
                float targetSpeed = m_forwardReturned ? m_arrivalSpeed : rideSpeed;
                float speed = Mathf.MoveTowards(cart.Speed, targetSpeed, Time.deltaTime * 2f);
                cart.SetSpeed(Mathf.Min(speed, Mathf.Sqrt(5f * remaining), remaining / Mathf.Max(.001f, Time.deltaTime)));
                return;
            }
            cart.SetSpeed(0f);
            cart.SetSpline(descent, end, false, true);
            if (m_battleLean) Destroy(m_battleLean);
            if (m_centerLook)
            {
                Destroy(m_centerLook);
                m_centerLook = null;
            }
            if (m_arrivalLook)
            {
                if (CameraManager.Instance) CameraManager.Instance.ResetCameraOrientation();
                Destroy(m_arrivalLook);
                m_arrivalLook = null;
            }
            if (view) view.EndBattleFog();
            EndBossLightingDim();
            cart.SetSuppressBattleCameraYawFollow(false);
            m_battle = false;
            IsCleared = true;
            onCleared.Invoke();
            if (RideSceneFlow.IsPresentation(gameObject.scene))
                gameObject.AddComponent<GuideReturnRide>().BeginTerminalReturn(cart);
            else if (bedroomReturnRail)
                gameObject.AddComponent<GuideReturnRide>().Begin(cart, bedroomReturnRail.GetComponent<SplineController2>().Spline);
        }

        private void BeginBossLightingDim()
        {
            if (!m_enableBossLightingDim) return;

            if (m_spiralLightMood == null)
            {
                var follower = FindFirstObjectByType<SpiralStairVolumeFollower>(FindObjectsInactive.Include);
                if (follower != null) m_spiralLightMood = follower.GetComponent<LightMood>();
            }

            if (!m_bossLightingActive)
            {
                m_preBossAmbient = RenderSettings.ambientLight;
                m_bossSunLight = m_spiralLightMood != null ? m_spiralLightMood.Sun : LightMood.FindSun();
                m_bossSunPulse = m_bossSunLight != null ? m_bossSunLight.GetComponent<LightPulse>() : null;

                // チャプターセレクト等で螺旋階段ムードのフェード途中にボス戦へ入った場合でも、
                // 肖像画戦と同じ螺旋階段基準の太陽値を「落とす前の値」として保持する
                if (m_spiralLightMood != null)
                {
                    m_preBossSunColor = m_spiralLightMood.SunColor;
                    m_preBossSunIntensity = m_spiralLightMood.SunIntensity;
                }
                else if (m_bossSunLight != null)
                {
                    bool pulseOn = m_bossSunPulse != null && m_bossSunPulse.isActiveAndEnabled;
                    m_preBossSunColor = pulseOn ? m_bossSunPulse.BaseColor : m_bossSunLight.color;
                    m_preBossSunIntensity = pulseOn ? m_bossSunPulse.BaseIntensity : m_bossSunLight.intensity;
                }
                m_bossLightingWeight = 0f;
            }

            m_bossLightingTarget = 1f;
            m_bossLightingActive = true;
            if (m_bossLightingFadeSeconds <= 0f)
            {
                m_bossLightingWeight = 1f;
                ApplyBossLightingBlend(1f);
            }
        }

        private void EndBossLightingDim()
        {
            if (!m_bossLightingActive) return;
            m_bossLightingTarget = 0f;
            if (m_bossLightingFadeSeconds <= 0f)
            {
                m_bossLightingWeight = 0f;
                ApplyBossLightingBlend(0f);
                m_bossLightingActive = false;
            }
        }

        private void UpdateBossLightingDim()
        {
            if (!m_bossLightingActive) return;

            // 復帰中に別エリアの LightMood（寝室など）へ切り替わった場合は新しいムードを優先する
            if (m_bossLightingTarget <= 0f)
            {
                var director = FindFirstObjectByType<LightMoodDirector>();
                if (director != null && director.Current != null && director.Current != m_spiralLightMood)
                {
                    m_bossLightingActive = false;
                    return;
                }
            }

            float step = m_bossLightingFadeSeconds > 0f ? Time.deltaTime / m_bossLightingFadeSeconds : 1f;
            m_bossLightingWeight = Mathf.MoveTowards(m_bossLightingWeight, m_bossLightingTarget, step);
            float eased = Mathf.SmoothStep(0f, 1f, m_bossLightingWeight);
            ApplyBossLightingBlend(eased);

            if (m_bossLightingTarget <= 0f && m_bossLightingWeight <= 0f)
            {
                m_bossLightingActive = false;
            }
        }

        private void ApplyBossLightingBlend(float t)
        {
            RenderSettings.ambientLight = Color.Lerp(m_preBossAmbient, m_bossAmbientColor, t);
            if (m_bossSunLight != null)
            {
                Color sunColor = Color.Lerp(m_preBossSunColor, m_bossSunColor, t);
                float sunIntensity = Mathf.Lerp(m_preBossSunIntensity, m_bossSunIntensity, t);
                if (m_bossSunPulse != null && m_bossSunPulse.isActiveAndEnabled)
                {
                    m_bossSunPulse.BaseColor = sunColor;
                    m_bossSunPulse.BaseIntensity = sunIntensity;
                }
                else
                {
                    m_bossSunLight.color = sunColor;
                    m_bossSunLight.intensity = sunIntensity;
                }
            }
        }

        private void RestoreBossLightingImmediately()
        {
            if (!m_bossLightingActive) return;
            ApplyBossLightingBlend(0f);
            m_bossLightingWeight = 0f;
            m_bossLightingTarget = 0f;
            m_bossLightingActive = false;
        }

        private void OnCast(PLAYER_SLOT slot, byte id, MAGIC_CAST_DIRECTION directionReceived)
        {
            if (!IsRunning || cart.CurrentSpline != descent) return;
            if (id == lightSpell.MagicId) SetLit(true);
            else if (id == extinguishSpell.MagicId && m_lit)
            {
                m_darkRemaining = m_darkSeconds;
                m_holdForPass = m_patrol.CanHideForThisPass(m_safeLeadSeconds);
                SetLit(false);
            }
        }

        private void SetLit(bool lit)
        {
            m_lit = lit;
            // 導入中も呪文で明暗を切り替えられる。退避開始時に最後の灯りの状態で発進する。
            float speed = m_patrol.IsIntroduction ? 0f : rideSpeed;
            if (m_onLandingApproach)
                speed = Mathf.Min(rideSpeed, (m_landingEnd - cart.SplineOffset) / Mathf.Max(.001f, Time.deltaTime));
            cart.SetSpeed(lit ? speed : 0f);
        }
    }
}
