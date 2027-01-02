using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Splines;
using YasudaHaruto;

/// <summary>
/// 螺旋階段の肖像画戦を管理するマネージャー。
/// BattleManager / ActiveEnemyManager と連携して開始・完了を管理し、
/// 巡回・消灯・発見判定・肖像画戦カメラ制御を行う。
/// </summary>
public sealed class PortraitBattleManager : MonoBehaviour
{
    [Header("バトルマネージャー連携")]
    [SerializeField] private BattleData m_battleData;
    [SerializeField] private ActiveEnemyManager m_activeEnemyManager;
    [SerializeField] private UnityEvent m_onBattleFinished = new UnityEvent();

    [Header("肖像画戦設定")]
    [SerializeField] private SpiralPortrait m_portrait;
    [SerializeField] private Light m_lantern;
    [SerializeField] private MagicData m_lightSpell;
    [SerializeField] private MagicData m_extinguishSpell;
    [SerializeField, Min(.1f), InspectorName("通常の消灯時間（秒）"),
     Tooltip("消す魔法でワゴンが止まってから、自動点灯・発進するまでの時間")]
    private float m_darkSeconds = 4f;
    [SerializeField, Min(0f), InspectorName("通過まで消灯を延長する接近猶予（秒）"),
     Tooltip("肖像画が乗客の高さに来る何秒前から、消す魔法を通過まで有効にするか。見回し中の消灯も対象")]
    private float m_safeLeadSeconds = 3f;
    [SerializeField] private AudioSource m_warning;
    [SerializeField] private GameObject m_fallingDust;
    [SerializeField, Min(1f), Tooltip("下降用に確保する階段の最低距離（m）")]
    private float m_travelDistance = 150f;
    [SerializeField, Min(.1f), Tooltip("両方の本でインクが消えるまでの秒数")]
    private float m_inkSeconds = 5f;
    [SerializeField] private ScreenEffectManager m_damageScreen;

    public SpiralPortrait Portrait => m_portrait;
    public float TravelDistance => m_travelDistance;
    public bool IsRunning { get; private set; }
    public float DistanceTravelled { get; private set; }

    private CartController m_cart;
    private SplineContainer m_descent;
    private SpiralStealthView m_view;
    private float m_rideSpeed;
    private float m_riderEyeHeight;
    private float m_landingEnd;
    private bool m_onLandingApproach;
    private bool m_lit;
    private float m_darkRemaining;
    private bool m_holdForPass;
    private Vector3 m_previousPosition;
    private BookNetworkServer m_server;
    private SpiralPortraitPatrol m_patrol;
    private SpiralStealthLighting m_lighting;
    private bool m_completing;
    private bool m_usingBattleManager;
    private Action m_onCompletedCallback;
    private UnityEvent m_internalFinishEvent;

    private void Awake()
    {
        if (m_battleData == null)
        {
            m_battleData = GetComponent<BattleData>();
        }
    }

    private void OnDisable()
    {
        UnsubscribeServer();
        if (IsRunning)
        {
            PauseEffects();
            CleanupActiveEnemyRegistration();
            if (m_usingBattleManager)
            {
                BattleManager.CancelBattle();
                m_usingBattleManager = false;
            }
            IsRunning = false;
            m_completing = false;
        }
    }

    /// <summary>他シーン互換用：SpiralStealthEncounter の既存フィールドからランタイム初期化する。</summary>
    public void ConfigureFromLegacy(
        SpiralPortrait portrait,
        Light lantern,
        MagicData lightSpell,
        MagicData extinguishSpell,
        float darkSeconds,
        float safeLeadSeconds,
        AudioSource warning,
        GameObject fallingDust,
        float travelDistance,
        float inkSeconds,
        ScreenEffectManager damageScreen)
    {
        m_portrait = portrait;
        m_lantern = lantern;
        m_lightSpell = lightSpell;
        m_extinguishSpell = extinguishSpell;
        m_darkSeconds = darkSeconds;
        m_safeLeadSeconds = safeLeadSeconds;
        m_warning = warning;
        m_fallingDust = fallingDust;
        m_travelDistance = travelDistance;
        m_inkSeconds = inkSeconds;
        m_damageScreen = damageScreen;
    }

    public void PrepareIdleState()
    {
        if (IsRunning) return;
        if (m_portrait) m_portrait.gameObject.SetActive(false);
        if (m_lantern) m_lantern.enabled = false;
    }

    public float ResolveRouteLength(float rideSpeed)
    {
        EnsurePatrol();
        float patrolSeconds = m_patrol != null ? m_patrol.MaximumRideSeconds : 0f;
        return Mathf.Max(m_travelDistance, rideSpeed * patrolSeconds);
    }

    internal void Begin(
        CartController cart,
        SplineContainer descent,
        SpiralStealthView view,
        Shader shaftFogShader,
        float rideSpeed,
        float riderEyeHeight,
        float startOffset,
        float landingEnd,
        Action onCompleted)
    {
        if (!Application.isPlaying || IsRunning || m_portrait == null) return;

        m_cart = cart;
        m_descent = descent;
        m_view = view;
        m_rideSpeed = rideSpeed;
        m_riderEyeHeight = riderEyeHeight;
        m_landingEnd = landingEnd;
        m_onLandingApproach = startOffset < landingEnd - .01f;
        m_onCompletedCallback = onCompleted;
        m_completing = false;
        DistanceTravelled = 0f;

        EnsurePatrol();
        if (m_lighting == null)
        {
            m_lighting = gameObject.AddComponent<SpiralStealthLighting>();
        }

        m_cart.SetSuppressBattleCameraYawFollow(true);
        m_previousPosition = m_cart.transform.position;
        IsRunning = true;

        m_portrait.gameObject.SetActive(true);
        m_patrol.Begin(m_portrait, m_warning != null ? m_warning.clip : null, m_previousPosition + Vector3.up * m_riderEyeHeight);
        m_view.Begin(shaftFogShader);
        m_lighting.enabled = true;
        m_lighting.Begin(m_damageScreen, m_lantern);

        Vector3 focus = m_portrait.ShaftCenter;
        focus.y = m_patrol.PatrolAltitude(m_previousPosition.y + m_riderEyeHeight);
        m_view.Aim(m_cart.transform, focus, m_portrait.transform.position, m_patrol.LookWeight, m_patrol.PortraitLight, m_patrol.IsIntroduction, m_onLandingApproach, true, m_riderEyeHeight);
        SetLit(true);

        SyncServerSubscription();
        StartWithBattleManager();
    }

    public void Tick(float deltaTime)
    {
        if (!IsRunning || m_completing) return;

        SyncServerSubscription();

        if (m_cart.CurrentSpline != m_descent)
        {
            PauseEffects();
            return;
        }

        if (!m_view.enabled)
        {
            m_previousPosition = m_cart.transform.position;
            m_portrait.gameObject.SetActive(true);
            m_view.enabled = true;
            if (m_lighting) m_lighting.enabled = true;
            SetLit(m_lit);
        }

        DistanceTravelled += Vector3.Distance(m_previousPosition, m_cart.transform.position);
        m_previousPosition = m_cart.transform.position;
        bool wasIntroduction = m_patrol.IsIntroduction;

        if (!m_lit)
        {
            m_darkRemaining -= deltaTime;
            if (m_holdForPass && m_patrol.HasPassed) m_holdForPass = false;
            if (!m_holdForPass && m_darkRemaining <= 0f) SetLit(true);
        }

        if (m_onLandingApproach)
        {
            m_onLandingApproach = m_cart.SplineOffset < m_landingEnd - .01f;
            SetLit(m_lit);
        }

        var reaction = m_onLandingApproach
            ? SpiralPortraitPatrol.Reaction.NONE
            : m_patrol.Advance(m_cart.transform.position + Vector3.up * m_riderEyeHeight, m_lit, deltaTime);

        if (reaction == SpiralPortraitPatrol.Reaction.DISCOVERED)
        {
            m_portrait.StartRampage();
            m_view.Shake(m_fallingDust);
            if (!TryGetComponent<BookDrippingInk>(out var ink)) ink = gameObject.AddComponent<BookDrippingInk>();
            ink.Show(m_inkSeconds);
            if (m_server) m_server.SendTemporaryInk(m_inkSeconds);
            if (m_lighting) m_lighting.ShowDamage();
        }

        if (m_patrol.IsComplete)
        {
            CompletePortraitBattle();
            return;
        }

        if (wasIntroduction != m_patrol.IsIntroduction) SetLit(m_lit);
        if (m_lighting) m_lighting.UpdateFeedback(m_lit, m_patrol.WarningWeight, deltaTime);

        Vector3 focus = m_portrait.ShaftCenter;
        focus.y = m_patrol.PatrolAltitude(m_cart.transform.position.y + m_riderEyeHeight);
        m_view.Aim(m_cart.transform, focus, m_portrait.transform.position, m_patrol.LookWeight, m_patrol.PortraitLight, m_patrol.IsIntroduction, m_onLandingApproach, false, m_riderEyeHeight);
    }

    public void PauseEffects()
    {
        if (m_view == null || !m_view.enabled) return;
        if (m_lantern) m_lantern.enabled = false;
        if (m_portrait) m_portrait.gameObject.SetActive(false);
        if (m_lighting) m_lighting.enabled = false;
        m_view.enabled = false;
    }

    /// <summary>デバッグスキップ等で肖像画戦を中断し、BattleManager 状態も安全に解除する。</summary>
    public void CancelForSkip()
    {
        UnsubscribeServer();
        CleanupActiveEnemyRegistration();
        if (m_usingBattleManager)
        {
            BattleManager.CancelBattle();
            m_usingBattleManager = false;
        }
        DisablePortraitVisuals();
        IsRunning = false;
        m_completing = false;
        m_onCompletedCallback = null;
    }

    private void EnsurePatrol()
    {
        if (m_portrait != null && m_patrol == null && !m_portrait.TryGetComponent(out m_patrol))
        {
            m_patrol = m_portrait.gameObject.AddComponent<SpiralPortraitPatrol>();
        }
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
        if (BattleManager.Instance == null || activeEnemies == null || m_portrait == null)
        {
            return;
        }

        if (BattleManager.IsBattleFlag)
        {
            BattleManager.CancelBattle();
        }

        BattleData battleData = EnsureBattleData();
        m_portrait.SetActiveEnemyManager(activeEnemies);
        activeEnemies.AddActiveEnemy(m_portrait);

        if (m_internalFinishEvent == null)
        {
            m_internalFinishEvent = new UnityEvent();
            m_internalFinishEvent.AddListener(HandleBattleManagerFinished);
        }

        BattleManager.SetCurrentBattleData(battleData);
        BattleManager.StartBattle(m_internalFinishEvent);
        m_usingBattleManager = BattleManager.IsBattleFlag;
    }

    private void CompletePortraitBattle()
    {
        m_completing = true;
        UnsubscribeServer();
        DisablePortraitVisuals();

        if (m_usingBattleManager && m_portrait != null)
        {
            // ActiveEnemyManager から除外することで BattleManager 側の終了イベントを発火させる
            m_portrait.CompleteBattleForManager();
            return;
        }

        HandleBattleManagerFinished();
    }

    private void HandleBattleManagerFinished()
    {
        if (!IsRunning && !m_completing) return;

        m_usingBattleManager = false;
        IsRunning = false;
        m_completing = false;
        UnsubscribeServer();
        DisablePortraitVisuals();

        m_onBattleFinished.Invoke();
        Action callback = m_onCompletedCallback;
        m_onCompletedCallback = null;
        callback?.Invoke();
    }

    private void DisablePortraitVisuals()
    {
        if (m_lantern) m_lantern.enabled = false;
        if (m_lighting) m_lighting.enabled = false;
        if (m_portrait) m_portrait.gameObject.SetActive(false);
    }

    private void CleanupActiveEnemyRegistration()
    {
        if (m_portrait != null)
        {
            m_portrait.CompleteBattleForManager();
        }
    }

    private void SyncServerSubscription()
    {
        if (m_server == BookNetworkServer.Instance) return;
        if (m_server) m_server.CastMagicReceived -= OnCast;
        m_server = BookNetworkServer.Instance;
        if (m_server) m_server.CastMagicReceived += OnCast;
    }

    private void UnsubscribeServer()
    {
        if (m_server) m_server.CastMagicReceived -= OnCast;
        m_server = null;
    }

    private void OnCast(PLAYER_SLOT slot, byte id, MAGIC_CAST_DIRECTION directionReceived)
    {
        if (!IsRunning || m_completing || m_cart == null || m_cart.CurrentSpline != m_descent) return;
        if (m_lightSpell != null && id == m_lightSpell.MagicId)
        {
            SetLit(true);
        }
        else if (m_extinguishSpell != null && id == m_extinguishSpell.MagicId && m_lit)
        {
            m_darkRemaining = m_darkSeconds;
            m_holdForPass = m_patrol != null && m_patrol.CanHideForThisPass(m_safeLeadSeconds);
            SetLit(false);
        }
    }

    private void SetLit(bool lit)
    {
        m_lit = lit;
        if (m_cart == null || m_patrol == null) return;
        // 導入中も呪文で明暗を切り替えられる。退避開始時に最後の灯りの状態で発進する。
        float speed = m_patrol.IsIntroduction ? 0f : m_rideSpeed;
        if (m_onLandingApproach)
        {
            speed = Mathf.Min(m_rideSpeed, (m_landingEnd - m_cart.SplineOffset) / Mathf.Max(.001f, Time.deltaTime));
        }
        m_cart.SetSpeed(lit ? speed : 0f);
    }
}
