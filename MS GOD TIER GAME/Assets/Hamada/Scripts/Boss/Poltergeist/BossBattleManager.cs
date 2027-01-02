using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Splines;
using YasudaHaruto;

/// <summary>
/// ポルターガイスト戦（螺旋階段の後半ボス戦）を管理するマネージャー。
/// BattleManager / ActiveEnemyManager と連携して開始・撃破完了を管理し、
/// ボス配置追従・カメラ切替・ライティング暗転/復帰・フォグパーティクルを制御する。
/// </summary>
public sealed class BossBattleManager : MonoBehaviour
{
    [Header("バトルマネージャー連携")]
    [SerializeField] private BattleData m_battleData;
    [SerializeField] private ActiveEnemyManager m_activeEnemyManager;
    [SerializeField] private UnityEvent m_onBattleFinished = new UnityEvent();

    [Header("ボス本体・配置")]
    [SerializeField] private PoltergeistController m_boss;
    [SerializeField] private float m_bossHeight = 0f;
    [SerializeField, Min(0.1f), Tooltip("トロッコからボスまでの前後距離（m）。大きいほど奥、小さいほど手前")]
    private float m_bossDistance = 10f;

    [Header("ボス戦カメラ・登場演出")]
    [SerializeField, Tooltip("ボス戦カメラの注視点の高さオフセット（トロッコ基準・ボスの高さとは独立）")]
    private float m_bossCameraLookHeight = 0f;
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

    public PoltergeistController Boss => m_boss;
    public bool IsBattleActive { get; private set; }
    public bool HasBossVanished { get; private set; }
    public bool IsLanding { get; private set; }
    public float ArrivalSpeed { get; private set; }

    private CartController m_cart;
    private SplineContainer m_descent;
    private SpiralStairRoute m_route;
    private SpiralStealthView m_view;
    private SpiralPortrait m_portrait;
    private float m_rideSpeed;
    private float m_riderEyeHeight;

    private StateMachine m_bossStates;
    private CinemachineCameraOffset m_battleLean;
    private GameObject m_centerLook;
    private Coroutine m_introCoroutine;
    private bool m_bossSpawned;
    private bool m_defeatNotified;
    private bool m_usingBattleManager;
    private float m_defeatedAt;
    private Action m_onDefeatedCallback;
    private UnityEvent m_internalFinishEvent;

    private bool m_bossLightingActive;
    private float m_bossLightingWeight;
    private float m_bossLightingTarget;
    private Color m_preBossAmbient;
    private Light m_bossSunLight;
    private LightPulse m_bossSunPulse;
    private Color m_preBossSunColor;
    private float m_preBossSunIntensity;

    private void Awake()
    {
        if (m_battleData == null)
        {
            m_battleData = GetComponent<BattleData>();
        }
    }

    private void LateUpdate()
    {
        UpdateBossLightingDim();
    }

    private void OnDisable()
    {
        if (m_introCoroutine != null)
        {
            StopCoroutine(m_introCoroutine);
            m_introCoroutine = null;
        }
        if (IsBattleActive && m_boss != null && !m_defeatNotified)
        {
            m_boss.BattleEnd();
            if (m_usingBattleManager)
            {
                BattleManager.CancelBattle();
                m_usingBattleManager = false;
            }
        }
        RestoreBossLightingImmediately();
        DestroyCenterLook();
        IsBattleActive = false;
    }

    /// <summary>他シーン互換用：SpiralStealthEncounter の既存フィールドからランタイム初期化する。</summary>
    public void ConfigureFromLegacy(
        PoltergeistController boss,
        float bossHeight,
        float bossDistance,
        float bossCameraLookHeight,
        string bossCameraName,
        float bossAppearDelay,
        ParticleSystem bossFogParticlePrefab,
        float bossFogParticleBottomY,
        bool enableBossLightingDim,
        Color bossAmbientColor,
        Color bossSunColor,
        float bossSunIntensity,
        float bossLightingFadeSeconds,
        LightMood spiralLightMood)
    {
        m_boss = boss;
        m_bossHeight = bossHeight;
        m_bossDistance = bossDistance;
        m_bossCameraLookHeight = bossCameraLookHeight;
        m_bossCameraName = bossCameraName;
        m_bossAppearDelay = bossAppearDelay;
        m_bossFogParticlePrefab = bossFogParticlePrefab;
        m_bossFogParticleBottomY = bossFogParticleBottomY;
        m_enableBossLightingDim = enableBossLightingDim;
        m_bossAmbientColor = bossAmbientColor;
        m_bossSunColor = bossSunColor;
        m_bossSunIntensity = bossSunIntensity;
        m_bossLightingFadeSeconds = bossLightingFadeSeconds;
        m_spiralLightMood = spiralLightMood;
    }

    internal void Begin(
        CartController cart,
        SplineContainer descent,
        SpiralStairRoute route,
        SpiralStealthView view,
        Shader shaftFogShader,
        SpiralPortrait portrait,
        float rideSpeed,
        float riderEyeHeight,
        Action onDefeatedAndReturned,
        bool alreadyDimmedFromPortrait = false,
        Color preDimAmbient = default,
        Color preDimSunColor = default,
        float preDimSunIntensity = 0f)
    {
        if (!Application.isPlaying || IsBattleActive || m_boss == null) return;

        m_cart = cart;
        m_descent = descent;
        m_route = route;
        m_view = view;
        m_portrait = portrait;
        m_rideSpeed = rideSpeed;
        m_riderEyeHeight = riderEyeHeight;
        m_onDefeatedCallback = onDefeatedAndReturned;

        IsBattleActive = true;
        m_bossSpawned = false;
        IsLanding = false;
        HasBossVanished = false;
        m_defeatNotified = false;
        m_usingBattleManager = false;
        ArrivalSpeed = m_rideSpeed;

        m_cart.SetSuppressBattleCameraYawFollow(true);
        m_cart.SetSpeed(m_rideSpeed);
        if (!RoutineRunner.instance) RoutineRunner.instance = gameObject.AddComponent<RoutineRunner>();
        m_bossStates = m_boss.GetComponent<StateMachine>();

        // 肖像画戦の上下の黒いフォグをボス戦でもそのまま維持（直接ボス戦に入った場合も生成）
        m_view.BeginBattleFog(shaftFogShader, m_bossFogParticlePrefab, m_bossFogParticleBottomY);
        if (m_portrait != null)
        {
            m_view.UpdateBattleFog(m_portrait.ShaftCenter, m_cart.transform.position.y + m_riderEyeHeight, m_bossFogParticleBottomY);
        }

        if (alreadyDimmedFromPortrait)
        {
            ContinueDimmedLightingFromPortrait(preDimAmbient, preDimSunColor, preDimSunIntensity);
        }
        else
        {
            BeginBossLightingDim();
        }

        if (!m_centerLook) m_centerLook = new GameObject("Boss Stage Center Look");
        UpdateCenterLookPosition();

        if (m_introCoroutine != null) StopCoroutine(m_introCoroutine);
        m_introCoroutine = StartCoroutine(IntroAndStartBattleRoutine());
    }

    public void Tick(float deltaTime)
    {
        if (!IsBattleActive) return;

        if (m_view != null && m_portrait != null)
        {
            m_view.UpdateBattleFog(m_portrait.ShaftCenter, m_cart.transform.position.y + m_riderEyeHeight, m_bossFogParticleBottomY);
        }

        if (m_battleLean != null)
        {
            m_battleLean.Offset = Vector3.MoveTowards(
                m_battleLean.Offset,
                IsLanding ? Vector3.zero : new Vector3(0f, .12f, .65f),
                deltaTime);
        }

        if (!HasBossVanished) UpdateCenterLookPosition();

        if (!m_bossSpawned)
        {
            m_route?.SetMiddleEnd(m_cart.SplineOffset + 8f);
            return;
        }

        if (!HasBossVanished) PositionBattleBoss();

        if (!IsLanding)
        {
            if (m_bossStates == null || !(m_bossStates.GetCurrentState() is Death))
            {
                m_route?.SetMiddleEnd(m_cart.SplineOffset + 8f);
                return;
            }

            IsLanding = true;
            m_defeatedAt = Time.time;
            // 螺旋階段の追加生成を終了し、現在の周回の直後に下の部分（under）を接続する
            m_route?.SetMiddleEnd(m_cart.SplineOffset + 1f);
            ArrivalSpeed = m_rideSpeed;
        }

        // ボスの撃破演出が終わったら BattleManager へ撃破完了を通知する
        if (!m_defeatNotified)
        {
            bool deathFinished = m_bossStates == null
                || !(m_bossStates.GetCurrentState() is Death deathState)
                || deathState.IsFinished;
            if (deathFinished || Time.time - m_defeatedAt >= 6f)
            {
                m_defeatNotified = true;
                if (m_usingBattleManager && m_boss != null)
                {
                    // ActiveEnemyManager から除外 → BattleManager が EnemiesCleared（撃破記録）と終了イベントを発火
                    m_boss.NotifyBattleDefeated();
                }
                else
                {
                    EncounterDefeatRecord.Record(ENCOUNTER_SPECIES.POLTERGEIST);
                    HandleBattleManagerFinished();
                }
            }
        }
    }

    public void CleanupOnRouteFinished()
    {
        if (m_battleLean != null)
        {
            Destroy(m_battleLean);
            m_battleLean = null;
        }
        DestroyCenterLook();
        EndBossLightingDim();
        IsBattleActive = false;
    }

    private IEnumerator IntroAndStartBattleRoutine()
    {
        if (CameraManager.Instance != null)
        {
            bool hasBossCamera = CameraManager.Instance.GetCameraByName(m_bossCameraName).GetCamera() != null;
            string targetCamera = hasBossCamera ? m_bossCameraName : "BattleCamera";
            CameraManager.Instance.SwitchCamera(targetCamera);
            if (!hasBossCamera)
            {
                CameraManager.Instance.DollyCamera(.8f, 65f, 0f);
                var battleCamera = CameraManager.Instance.GetCurrentCamera().GetCamera();
                if (battleCamera && !m_battleLean)
                {
                    m_battleLean = battleCamera.gameObject.AddComponent<CinemachineCameraOffset>();
                }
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
        m_boss.gameObject.SetActive(true);
        m_bossSpawned = true;
        // 初回有効化時の Start() / StateMachine 初期化が完了するまで 1 フレーム待つ
        yield return null;

        m_introCoroutine = null;
        StartWithBattleManager();
    }

    private ActiveEnemyManager ResolveActiveEnemyManager()
    {
        if (m_activeEnemyManager != null) return m_activeEnemyManager;
        if (BattleManager.Instance != null && BattleManager.Instance.ActiveEnemyManager != null)
        {
            m_activeEnemyManager = BattleManager.Instance.ActiveEnemyManager;
            return m_activeEnemyManager;
        }
        m_activeEnemyManager = FindAnyObjectByType<ActiveEnemyManager>();
        return m_activeEnemyManager;
    }

    private BattleData EnsureBattleData()
    {
        if (m_battleData != null) return m_battleData;
        m_battleData = GetComponent<BattleData>();
        if (m_battleData == null)
        {
            m_battleData = gameObject.AddComponent<BattleData>();
            m_battleData.ConfigureRuntime(false, 0f, 1);
        }
        return m_battleData;
    }

    private void StartWithBattleManager()
    {
        m_usingBattleManager = false;
        ActiveEnemyManager activeEnemies = ResolveActiveEnemyManager();
        if (BattleManager.Instance != null && activeEnemies != null && m_boss != null)
        {
            if (BattleManager.IsBattleFlag)
            {
                BattleManager.CancelBattle();
            }

            BattleData battleData = EnsureBattleData();
            m_boss.SetActiveEnemyManager(activeEnemies);
            activeEnemies.AddActiveEnemy(m_boss);

            if (m_internalFinishEvent == null)
            {
                m_internalFinishEvent = new UnityEvent();
                m_internalFinishEvent.AddListener(HandleBattleManagerFinished);
            }

            BattleManager.SetCurrentBattleData(battleData);
            BattleManager.StartBattle(m_internalFinishEvent);
            m_usingBattleManager = BattleManager.IsBattleFlag;
            if (m_usingBattleManager)
            {
                // BattleManager.BattleCoroutine が PoltergeistController.BattleStart() を呼んで Encounter へ移行する
                return;
            }
        }

        if (m_boss != null)
        {
            m_boss.BattleStart();
        }
    }

    private void HandleBattleManagerFinished()
    {
        if (HasBossVanished) return;

        m_usingBattleManager = false;
        HasBossVanished = true;
        EndBossLightingDim();
        if (m_view != null) m_view.StopBattleFogParticles();
        if (m_boss != null) m_boss.gameObject.SetActive(false);

        if (CameraManager.Instance != null)
        {
            // ResetCameraOrientation() を先に呼ぶと一瞬スナップするため、まず FPSCamera へ滑らかにブレンドする
            CameraManager.Instance.SwitchCamera("FPSCamera");
        }

        DestroyCenterLook();

        if (m_descent != null && m_cart != null)
        {
            ArrivalSpeed = Mathf.Clamp((m_descent.CalculateLength() - m_cart.SplineOffset) / 6f, m_rideSpeed, 8f);
        }

        m_onBattleFinished.Invoke();
        Action callback = m_onDefeatedCallback;
        m_onDefeatedCallback = null;
        callback?.Invoke();
    }

    private Vector3 ComputeBossCenterPosition(bool forBoss, out Vector3 inward)
    {
        Vector3 seat = m_cart.transform.position;
        Vector3 shaftCenter = m_portrait != null ? m_portrait.ShaftCenter : seat + m_cart.transform.forward * 10f;
        inward = Vector3.ProjectOnPlane(shaftCenter - seat, Vector3.up).normalized;

        if (forBoss)
        {
            return seat + inward * m_bossDistance + Vector3.up * m_bossHeight;
        }

        return seat + inward * 10f;
    }

    private void UpdateCenterLookPosition()
    {
        if (!m_centerLook || m_cart == null) return;
        m_centerLook.transform.position = ComputeBossCenterPosition(false, out _) + Vector3.up * m_bossCameraLookHeight;
    }

    private void PositionBattleBoss()
    {
        if (m_boss == null || m_cart == null) return;
        Vector3 bossPos = ComputeBossCenterPosition(true, out Vector3 inward);
        // Keep the animated frames in the shaft, facing the rider throughout each revolution.
        m_boss.transform.SetPositionAndRotation(bossPos, Quaternion.LookRotation(inward));
    }

    private void DestroyCenterLook()
    {
        if (m_centerLook != null)
        {
            Destroy(m_centerLook);
            m_centerLook = null;
        }
    }

    /// <summary>肖像画戦の最終ラウンドで既に暗転している場合、暗さを維持したまま元の明るさだけ引き継ぐ。</summary>
    private void ContinueDimmedLightingFromPortrait(Color preDimAmbient, Color preDimSunColor, float preDimSunIntensity)
    {
        if (m_spiralLightMood == null)
        {
            var follower = FindFirstObjectByType<SpiralStairVolumeFollower>(FindObjectsInactive.Include);
            if (follower != null) m_spiralLightMood = follower.GetComponent<LightMood>();
        }

        m_bossSunLight = m_spiralLightMood != null ? m_spiralLightMood.Sun : LightMood.FindSun();
        m_bossSunPulse = m_bossSunLight != null ? m_bossSunLight.GetComponent<LightPulse>() : null;

        m_preBossAmbient = preDimAmbient;
        m_preBossSunColor = preDimSunColor;
        m_preBossSunIntensity = preDimSunIntensity;

        m_bossLightingWeight = 1f;
        m_bossLightingTarget = 1f;
        m_bossLightingActive = true;
        ApplyBossLightingBlend(1f);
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
}
