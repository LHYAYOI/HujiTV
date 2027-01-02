using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Splines;
using YasudaHaruto;

/// <summary>
/// 螺旋階段の肖像画戦を管理するマネージャー。
/// BattleManager / ActiveEnemyManager および SpiralPortrait の StateMachine
/// （Wait / Ascend / Descend / LookAround / Attack）と連携し、
/// 登場演出 → 3回のステルス攻防 → ボス戦引き継ぎを制御する。
/// </summary>
public sealed class PortraitBattleManager : MonoBehaviour
{
    [Header("バトルマネージャー連携")]
    [SerializeField] private BattleData m_battleData;
    [SerializeField] private ActiveEnemyManager m_activeEnemyManager;
    [SerializeField] private InstantMagicManager m_instantMagicManager;
    [SerializeField] private UnityEvent m_onBattleFinished = new UnityEvent();

    [Header("肖像画戦設定")]
    [SerializeField] private SpiralPortrait m_portrait;
    [SerializeField] private Light m_lantern;
    [SerializeField, Tooltip("CameraManager に登録した肖像画戦用カメラ名")]
    private string m_portraitCameraName = "PortraitCamera";
    [SerializeField, Tooltip("正解とみなす即時魔法タイプ（光を消す魔法 = DARK）")]
    private MAGIC_TYPE m_correctMagicType = MAGIC_TYPE.DARK;
    [SerializeField, Min(1), Tooltip("ボス戦へ移行するまでに繰り返す戦闘ラウンド数")]
    private int m_totalRounds = 3;
    [SerializeField, Min(0.2f), Tooltip("登場演出でカメラが下を向き切るまでの待機時間（秒）")]
    private float m_introCameraLookDownSeconds = 1.4f;
    [SerializeField, Tooltip("下フォグ注視時のカメラ目標高さオフセット（乗客目線基準）")]
    private float m_lowerFogLookOffsetY = -5.0f;
    [SerializeField, Tooltip("上フォグ注視時のカメラ目標高さオフセット（乗客目線基準）")]
    private float m_upperFogLookOffsetY = 5.5f;

    [Header("カメラ乗り出し（前かがみ）設定")]
    [SerializeField, Tooltip("進行方向（前）への基本乗り出し距離（m）")]
    private float m_cameraBaseForwardLean = 0.75f;
    [SerializeField, Tooltip("吹き抜け側（内側）への基本乗り出し距離（m）")]
    private float m_cameraBaseInwardLean = 0.85f;
    [SerializeField, Tooltip("登場演出中に吹き抜け側へ追加で乗り出す距離（m）")]
    private float m_cameraIntroExtraLean = 0.7f;
    [SerializeField, Tooltip("下フォグを見下ろすときに吹き抜け側へ追加で乗り出す距離（m）")]
    private float m_cameraLookDownExtraLean = 1.35f;
    [SerializeField, Min(0.1f), Tooltip("乗り出し・戻りの移動速度（m/秒）")]
    private float m_cameraLeanSpeed = 2.0f;

    [SerializeField] private AudioSource m_warning;
    [SerializeField] private GameObject m_fallingDust;
    [SerializeField, Min(1f), Tooltip("下降用に確保する階段の最低距離（m）")]
    private float m_travelDistance = 150f;
    [SerializeField, Min(.1f), Tooltip("両方の本でインクが消えるまでの秒数")]
    private float m_inkSeconds = 5f;
    [SerializeField] private ScreenEffectManager m_damageScreen;

    [Header("カウントダウン時計SE設定（クモ・マエストロ戦と同一）")]
    [SerializeField, Tooltip("カウントダウン中に鳴らすチックタック音の SE ID")]
    private string m_watchTickSeId = "Watch_SE";
    [SerializeField, Tooltip("カウントダウン終了（時間切れ）時に鳴らす SE ID")]
    private string m_timeUpSeId = "ClockTimeUp_SE";
    [SerializeField, Min(0.05f), Tooltip("カウントダウン開始直後の鳴動間隔（秒）")]
    private float m_watchStartInterval = 1.0f;
    [SerializeField, Min(0.05f), Tooltip("終了直前の鳴動間隔（秒）")]
    private float m_watchEndInterval = 0.2f;
    [SerializeField, Range(0.5f, 4.0f), Tooltip("終盤に向けて速くなる加速カーブ指数")]
    private float m_watchAccelerationPower = 1.8f;

    [Header("黒フォグ内ライト演出")]
    [SerializeField, Tooltip("カウントダウン中の黒フォグ内ライトの色")]
    private Color m_countdownFogLightColor = new Color(0.93f, 0.65f, 0.32f, 1f);
    [SerializeField, Min(0.1f), Tooltip("カウントダウン中（通常時）のライト範囲倍率")]
    private float m_countdownLightRangeScale = 1.0f;
    [SerializeField, Tooltip("カウントダウン終了後の黒フォグ内ライトの色（紫）")]
    private Color m_postCountdownFogLightColor = new Color(0.76f, 0.26f, 1.0f, 1f);
    [SerializeField, Min(0.1f), Tooltip("カウントダウン終了後のライト範囲倍率（通常の1.5倍）")]
    private float m_postCountdownLightRangeScale = 1.5f;
    [SerializeField, Range(0f, 1f), Tooltip("点滅の暗い側のベース明るさ")]
    private float m_blinkMinGlow = 0.06f;

    [Header("消灯魔法時のライティング暗転（ボス戦と同様）")]
    [SerializeField, Tooltip("オンにすると光を消す魔法発動中に周囲の環境光・太陽ライトを暗く落とし、フォグへ戻ったら元に戻す")]
    private bool m_enableExtinguishLightingDim = true;
    [SerializeField, ColorUsage(false, true), Tooltip("消灯魔法中の環境光（RenderSettings.ambientLight）")]
    private Color m_extinguishAmbientColor = new Color(0.14f, 0.12f, 0.21f, 1f);
    [SerializeField, Tooltip("消灯魔法中の太陽ライト（Directional Light）の色")]
    private Color m_extinguishSunColor = new Color(0.40f, 0.48f, 0.78f, 1f);
    [SerializeField, Min(0f), Tooltip("消灯魔法中の太陽ライトの強さ")]
    private float m_extinguishSunIntensity = 0.22f;
    [SerializeField, Min(0f), Tooltip("暗転・復帰にかけるフェード時間（秒）")]
    private float m_extinguishLightingFadeSeconds = 0.8f;
    [SerializeField, Tooltip("螺旋階段の基準 LightMood（未指定ならシーンから自動検索）")]
    private LightMood m_spiralLightMood;

    [Header("デバッグ")]
    [SerializeField, Tooltip("エディタ確認用：押すと光を消す魔法を発動した扱いにする（Noneで無効）")]
    private KeyCode m_debugExtinguishKey = KeyCode.None;

    public SpiralPortrait Portrait => m_portrait;
    public float TravelDistance => m_travelDistance;
    public bool IsRunning { get; private set; }
    public bool IsIntroduction { get; private set; }
    public bool HasCastExtinguishSpell { get; private set; }
    public int CompletedRounds { get; private set; }
    public float WaitRemainingSeconds { get; private set; }
    public float DistanceTravelled { get; private set; }

    private CartController m_cart;
    private SplineContainer m_descent;
    private SpiralStairRoute m_route;
    private SpiralStealthView m_view;
    private float m_rideSpeed;
    private float m_riderEyeHeight;
    private float m_landingEnd;
    private bool m_onLandingApproach;
    private bool m_introLookingDown;
    private bool m_lit;
    private Vector3 m_previousPosition;
    private InstantMagicManager m_subscribedInstantMagicManager;
    private SpiralStealthLighting m_lighting;
    private Coroutine m_introCoroutine;
    private bool m_completing;
    private bool m_usingBattleManager;
    private Action m_onCompletedCallback;
    private UnityEvent m_internalFinishEvent;

    // チックタック音・黒フォグ内ライト点滅状態
    private bool m_watchTickActive;
    private bool m_watchFirstTickPending;
    private float m_watchTickTimer;
    private float m_currentWatchInterval = 1.0f;
    private float m_fogBlinkPulse;
    private bool m_postCountdownPurpleActive;
    private float m_purpleGlowBlend;

    // 消灯魔法時の周囲ライティング暗転状態
    private bool m_extinguishLightingActive;
    private float m_extinguishLightingWeight;
    private float m_extinguishLightingTarget;
    private Color m_preExtinguishAmbient;
    private Light m_extinguishSunLight;
    private LightPulse m_extinguishSunPulse;
    private Color m_preExtinguishSunColor;
    private float m_preExtinguishSunIntensity;

    private void Awake()
    {
        if (m_battleData == null)
        {
            m_battleData = GetComponent<BattleData>();
        }
    }

    private void LateUpdate()
    {
        if (m_completing) return;
        UpdateExtinguishLightingDim();
    }

    private void OnDisable()
    {
        StopIntroCoroutine();
        StopWatchTick();
        RestoreExtinguishLightingImmediately();
        UnsubscribeInstantMagicEvent();
        if (IsRunning)
        {
            PauseEffects();
            m_portrait?.StopManagedBattle();
            CleanupActiveEnemyRegistration();
            if (m_usingBattleManager)
            {
                BattleManager.CancelBattle();
                m_usingBattleManager = false;
            }
            IsRunning = false;
            IsIntroduction = false;
            m_completing = false;
        }
    }

    /// <summary>他シーン互換用：SpiralStealthEncounter の既存フィールドからランタイム初期化する。</summary>
    public void ConfigureFromLegacy(
        SpiralPortrait portrait,
        Light lantern,
        AudioSource warning,
        GameObject fallingDust,
        float travelDistance,
        float inkSeconds,
        ScreenEffectManager damageScreen)
    {
        m_portrait = portrait;
        m_lantern = lantern;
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
        // 登場＋3ラウンド分の最低距離を確保（走行中も SpiralStairRoute で延長する）
        return Mathf.Max(m_travelDistance, rideSpeed * 65f);
    }

    internal void Begin(
        CartController cart,
        SplineContainer descent,
        SpiralStairRoute route,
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
        m_route = route;
        m_view = view;
        m_rideSpeed = rideSpeed;
        m_riderEyeHeight = riderEyeHeight;
        m_landingEnd = landingEnd;
        m_onLandingApproach = startOffset < landingEnd - .01f;
        m_onCompletedCallback = onCompleted;
        m_completing = false;
        IsIntroduction = true;
        m_introLookingDown = true;
        HasCastExtinguishSpell = false;
        CompletedRounds = 0;
        WaitRemainingSeconds = 0f;
        DistanceTravelled = 0f;
        StopWatchTick();
        m_postCountdownPurpleActive = false;
        m_purpleGlowBlend = 0f;
        m_fogBlinkPulse = 0f;

        if (!RoutineRunner.instance) RoutineRunner.instance = gameObject.AddComponent<RoutineRunner>();
        if (m_lighting == null)
        {
            m_lighting = gameObject.AddComponent<SpiralStealthLighting>();
        }

        m_cart.SetSuppressBattleCameraYawFollow(true);
        m_previousPosition = m_cart.transform.position;
        IsRunning = true;

        m_portrait.gameObject.SetActive(true);
        m_portrait.BeginManagedBattle(this, m_cart.transform, m_riderEyeHeight);

        m_view.Begin(shaftFogShader, m_portraitCameraName);
        m_lighting.enabled = true;
        m_lighting.Begin(m_damageScreen, m_lantern);

        SetLit(true);
        UpdateCamera(snap: true);
        SubscribeInstantMagicEvent();
        StartWithBattleManager();

        StopIntroCoroutine();
        m_introCoroutine = StartCoroutine(IntroSequenceRoutine());
    }

    public void Tick(float deltaTime)
    {
        if (!IsRunning || m_completing) return;

        SubscribeInstantMagicEvent();

        if (m_cart.CurrentSpline != m_descent)
        {
            PauseEffects();
            return;
        }

        // 戦闘中に螺旋階段が足りなくならないよう常に先を延長しておく
        m_route?.SetMiddleEnd(m_cart.SplineOffset + 24f);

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

        if (m_onLandingApproach)
        {
            m_onLandingApproach = m_cart.SplineOffset < m_landingEnd - .01f;
            SetLit(m_lit);
        }

        if (m_debugExtinguishKey != KeyCode.None && Input.GetKeyDown(m_debugExtinguishKey))
        {
            TryCastExtinguishInWait();
        }

        if (m_lighting != null)
        {
            float warningWeight = m_portrait != null ? m_portrait.CurrentLightLevel : 0f;
            m_lighting.UpdateFeedback(m_lit, warningWeight, deltaTime);
        }

        UpdateCamera(snap: false);
    }

    /// <summary>Wait ステート開始時に呼ばれる：明かりを戻し、チックタック音と黒フォグライト点滅を開始する。</summary>
    public void OnEnterWaitState(float countdownDuration)
    {
        HasCastExtinguishSpell = false;
        WaitRemainingSeconds = countdownDuration;
        m_postCountdownPurpleActive = false;
        m_purpleGlowBlend = 0f;
        SetLit(true);
        BeginWatchTick();

        if (m_view != null)
        {
            m_view.SetShaftFogGlowStyle(m_countdownFogLightColor, m_countdownLightRangeScale);
        }
        if (m_portrait != null)
        {
            m_portrait.SetLightStyle(m_countdownFogLightColor, m_countdownLightRangeScale, 1f);
        }
    }

    public void UpdateWaitCountdown(float elapsedSeconds, float totalDuration, float remainingSeconds, float deltaTime)
    {
        WaitRemainingSeconds = remainingSeconds;
        UpdateWatchTick(elapsedSeconds, totalDuration, deltaTime);

        // チックタック音と同じタイミングで点滅させる（鳴動直後が最も明るく、次の音までに暗くなる）
        float decaySpeed = 1f / Mathf.Max(0.08f, m_currentWatchInterval * 0.85f);
        m_fogBlinkPulse = Mathf.MoveTowards(m_fogBlinkPulse, 0f, deltaTime * decaySpeed);

        if (m_portrait != null)
        {
            float blinkLevel = Mathf.Lerp(m_blinkMinGlow, 1f, m_fogBlinkPulse * m_fogBlinkPulse);
            m_portrait.SetLightStyle(m_countdownFogLightColor, m_countdownLightRangeScale, blinkLevel);
        }
    }

    /// <summary>Wait カウントダウン終了時に呼ばれる：チックタック音を止め、ライトを1.5倍サイズ＆紫色に切り替える。</summary>
    public void OnExitWaitState(bool timedOut)
    {
        StopWatchTick();
        if (timedOut && !string.IsNullOrEmpty(m_timeUpSeId) && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySE(m_timeUpSeId);
        }

        m_postCountdownPurpleActive = true;
        m_purpleGlowBlend = 0f;
        if (m_view != null)
        {
            m_view.SetShaftFogGlowStyle(m_postCountdownFogLightColor, m_postCountdownLightRangeScale);
        }
        if (m_portrait != null)
        {
            m_portrait.SetLightStyle(m_postCountdownFogLightColor, m_postCountdownLightRangeScale, 1.35f);
        }
    }

    public void StopWatchTick()
    {
        m_watchTickActive = false;
        m_watchFirstTickPending = false;
        m_watchTickTimer = 0f;
        m_fogBlinkPulse = 0f;
    }

    private void BeginWatchTick()
    {
        m_watchTickActive = true;
        m_watchFirstTickPending = true;
        m_watchTickTimer = 0f;
        m_currentWatchInterval = Mathf.Max(0.05f, m_watchStartInterval);
        m_fogBlinkPulse = 0f;
    }

    private void UpdateWatchTick(float elapsedSeconds, float totalDuration, float deltaTime)
    {
        if (!m_watchTickActive || totalDuration <= 0.001f) return;

        float progress = Mathf.Clamp01(elapsedSeconds / totalDuration);
        float curvedProgress = Mathf.Pow(progress, m_watchAccelerationPower);
        float startInterval = Mathf.Max(0.05f, m_watchStartInterval);
        float endInterval = Mathf.Clamp(m_watchEndInterval, 0.05f, startInterval);
        m_currentWatchInterval = Mathf.Lerp(startInterval, endInterval, curvedProgress);

        if (m_watchFirstTickPending)
        {
            m_watchFirstTickPending = false;
            m_watchTickTimer = 0f;
            TriggerWatchTickBeat();
            return;
        }

        m_watchTickTimer += deltaTime;
        if (m_watchTickTimer >= m_currentWatchInterval)
        {
            m_watchTickTimer -= m_currentWatchInterval;
            if (m_watchTickTimer > m_currentWatchInterval)
            {
                m_watchTickTimer = 0f;
            }
            TriggerWatchTickBeat();
        }
    }

    private void TriggerWatchTickBeat()
    {
        m_fogBlinkPulse = 1f;
        if (!string.IsNullOrEmpty(m_watchTickSeId) && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySE(m_watchTickSeId);
        }
    }

    public void PlayPortraitApproachCue()
    {
        if (m_portrait != null && m_warning != null && m_warning.clip != null)
        {
            m_portrait.PlayApproach(m_warning.clip);
        }
    }

    /// <summary>Attack ステートで攻撃が成立したときに呼ばれる：HPダメージ＋暴れ・揺れ・インク演出。</summary>
    public void OnPortraitAttackHit(byte damage)
    {
        if (PlayerController.Instance != null && damage > 0)
        {
            PlayerController.Instance.TakeDamage(damage);
        }

        if (m_view != null)
        {
            m_view.Shake(m_fallingDust);
        }

        if (!TryGetComponent<BookDrippingInk>(out var ink))
        {
            ink = gameObject.AddComponent<BookDrippingInk>();
        }
        ink.Show(m_inkSeconds);

        if (BookNetworkServer.Instance != null)
        {
            BookNetworkServer.Instance.SendTemporaryInk(m_inkSeconds);
        }

        if (m_lighting != null)
        {
            m_lighting.ShowDamage();
        }
    }

    /// <summary>肖像画が黒フォグの中へ移動し終えたときに呼ばれる。</summary>
    public void OnPortraitEnteredFog()
    {
        if (!IsRunning || m_completing) return;

        m_postCountdownPurpleActive = false;
        m_purpleGlowBlend = 0f;
        if (m_view != null)
        {
            m_view.SetShaftFogGlowStyle(m_countdownFogLightColor, m_countdownLightRangeScale);
        }
        m_portrait?.ResetLightStyle();

        // 登場演出の最後（下フォグへ下降完了）→ トロッコを動かして戦闘開始（Wait）
        if (IsIntroduction)
        {
            IsIntroduction = false;
            CompletedRounds = 0;
            SetLit(true);
            m_portrait.ChangeState("Wait");
            return;
        }

        // 戦闘ラウンド 1 回完了
        CompletedRounds++;
        HasCastExtinguishSpell = false;

        if (CompletedRounds >= m_totalRounds)
        {
            CompletePortraitBattle();
            return;
        }

        // フォグの中に戻ったら元の明るさへ戻して次ラウンドへ
        EndExtinguishLightingDim();
        m_portrait.ChangeState("Wait");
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
        StopIntroCoroutine();
        StopWatchTick();
        RestoreExtinguishLightingImmediately();
        m_postCountdownPurpleActive = false;
        UnsubscribeInstantMagicEvent();
        m_portrait?.StopManagedBattle();
        CleanupActiveEnemyRegistration();
        if (m_usingBattleManager)
        {
            BattleManager.CancelBattle();
            m_usingBattleManager = false;
        }
        DisablePortraitVisuals();
        IsRunning = false;
        IsIntroduction = false;
        m_completing = false;
        m_onCompletedCallback = null;
    }

    private IEnumerator IntroSequenceRoutine()
    {
        // ① 入口の平場端まで進んで停止し、カメラが下（下の黒フォグ）を向き切るのを待つ
        while (m_onLandingApproach && IsRunning)
        {
            yield return null;
        }

        SetLit(true);
        if (CameraManager.Instance != null)
        {
            float waitBlend = 0.1f;
            while (!CameraManager.Instance.IsCameraBlending() && waitBlend > 0f)
            {
                waitBlend -= Time.deltaTime;
                yield return null;
            }
            while (CameraManager.Instance.IsCameraBlending())
            {
                yield return null;
            }
        }
        if (m_introCameraLookDownSeconds > 0f)
        {
            yield return new WaitForSeconds(m_introCameraLookDownSeconds);
        }
        else
        {
            // StateMachine.Start() の初期化完了を保証するため最低 1 フレーム待つ
            yield return null;
        }

        m_introCoroutine = null;
        if (!IsRunning || m_completing || m_portrait == null) yield break;

        // ② カメラが下を向き切ったら黒フォグの中から肖像画を上昇させる
        m_introLookingDown = false;
        m_portrait.PrepareMoveToCenter(isIntro: true);
        m_portrait.ChangeState("Ascend");
    }

    private void StopIntroCoroutine()
    {
        if (m_introCoroutine != null)
        {
            StopCoroutine(m_introCoroutine);
            m_introCoroutine = null;
        }
    }

    private void UpdateCamera(bool snap)
    {
        if (m_view == null || m_cart == null || m_portrait == null) return;

        float eyeY = m_cart.transform.position.y + m_riderEyeHeight;
        Vector3 shaftCenter = m_portrait.ShaftCenter;
        Vector3 portraitPos = m_portrait.transform.position;

        // 肖像画の Y 座標（目線基準）に応じて注視位置を連続トランジションする：
        // ・上下フォグ注視オフセットの外側（黒フォグ内）ではフォグ注視位置で待機（LookTarget 追従を外す）
        // ・オフセット内側〜中心へ近づくほど滑らかに肖像画本体の位置へロック（中心で追従度 1）
        float lowerY = Mathf.Min(m_lowerFogLookOffsetY, m_upperFogLookOffsetY);
        float upperY = Mathf.Max(m_lowerFogLookOffsetY, m_upperFogLookOffsetY);
        float portraitOffsetY = portraitPos.y - eyeY;
        float clampedOffsetY = Mathf.Clamp(portraitOffsetY, lowerY, upperY);
        float rawTrack = portraitOffsetY < 0f
            ? Mathf.InverseLerp(lowerY, 0f, portraitOffsetY)
            : Mathf.InverseLerp(upperY, 0f, portraitOffsetY);
        float portraitTrackWeight = Mathf.SmoothStep(0f, 1f, rawTrack);

        Vector3 fogAnchor = new Vector3(shaftCenter.x, eyeY + clampedOffsetY, shaftCenter.z);
        Vector3 portraitTarget = new Vector3(portraitPos.x, eyeY + clampedOffsetY, portraitPos.z);
        Vector3 focus = Vector3.Lerp(fogAnchor, portraitTarget, portraitTrackWeight);

        bool isWaiting = m_portrait.StateMachine != null && m_portrait.StateMachine.IsCurrentState("Wait");
        Vector3 glowWorldPos = portraitPos;
        float glowIntensity = m_portrait.CurrentLightLevel;

        if (m_introLookingDown)
        {
            // 登場①：下フォグを見る
            focus = new Vector3(shaftCenter.x, eyeY + lowerY, shaftCenter.z);
        }
        else if (isWaiting)
        {
            // 戦闘①：肖像画が待機しているフォグ側でチックタック同期点滅
            glowWorldPos = new Vector3(
                shaftCenter.x,
                eyeY + (m_portrait.IsInUpperFog ? 6.0f : -4.0f),
                shaftCenter.z);
            glowIntensity = Mathf.Lerp(m_blinkMinGlow, 1f, m_fogBlinkPulse * m_fogBlinkPulse);
            m_view.SetShaftFogGlowStyle(m_countdownFogLightColor, m_countdownLightRangeScale);
        }
        else
        {
            if (m_postCountdownPurpleActive)
            {
                m_purpleGlowBlend = Mathf.MoveTowards(m_purpleGlowBlend, 1f, Time.deltaTime * 4f);
                float scale = Mathf.Lerp(m_countdownLightRangeScale, m_postCountdownLightRangeScale, m_purpleGlowBlend);
                Color col = Color.Lerp(m_countdownFogLightColor, m_postCountdownFogLightColor, m_purpleGlowBlend);
                m_view.SetShaftFogGlowStyle(col, scale);
                m_portrait.SetLightStyle(col, scale, 1.35f);
                // 中心へ飛び出す瞬間からフォグ内でも紫の光が途切れず見えるよう位置・下限を滑らかに繋ぐ
                if (!m_portrait.IsReturningToFog)
                {
                    glowWorldPos.y = Mathf.Clamp(glowWorldPos.y, eyeY - 4.0f, eyeY + 6.0f);
                }
                glowIntensity = Mathf.Max(m_portrait.CurrentLightLevel, m_portrait.IsReturningToFog ? 0f : 0.85f);
            }
            else
            {
                m_view.SetShaftFogGlowStyle(m_countdownFogLightColor, m_countdownLightRangeScale);
            }
        }

        m_view.Aim(
            m_cart.transform,
            focus,
            glowWorldPos,
            lookWeight: 1f,
            portraitLight: glowIntensity,
            introduction: IsIntroduction,
            approachingEdge: m_onLandingApproach,
            snap: snap,
            eyeHeight: m_riderEyeHeight,
            baseForwardLean: m_cameraBaseForwardLean,
            baseInwardLean: m_cameraBaseInwardLean,
            introExtraInwardLean: m_cameraIntroExtraLean,
            lookDownExtraInwardLean: m_cameraLookDownExtraLean,
            leanSpeed: m_cameraLeanSpeed,
            shaftCenterOverride: shaftCenter);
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
        StopIntroCoroutine();
        StopWatchTick();
        // 最後のラウンドで消灯暗転中だった場合は、暗さを保ったままボス戦へ引き継ぐ（戻さない）
        m_postCountdownPurpleActive = false;
        UnsubscribeInstantMagicEvent();
        m_portrait?.StopManagedBattle();
        DisablePortraitVisuals();

        if (m_usingBattleManager && m_portrait != null)
        {
            // ActiveEnemyManager から除外することで BattleManager 側の終了イベントを発火させる
            m_portrait.CompleteBattleForManager();
            return;
        }

        HandleBattleManagerFinished();
    }

    /// <summary>
    /// 肖像画戦の最終ラウンドで消灯暗転が有効だった場合、暗さを維持したまま
    /// 「落とす前の元の明るさ」を BossBattleManager へ引き継ぐ。
    /// </summary>
    public bool TryConsumeLightingHandoff(out Color preDimAmbient, out Color preDimSunColor, out float preDimSunIntensity)
    {
        if (m_extinguishLightingActive && m_extinguishLightingWeight > 0.01f)
        {
            preDimAmbient = m_preExtinguishAmbient;
            preDimSunColor = m_preExtinguishSunColor;
            preDimSunIntensity = m_preExtinguishSunIntensity;
            m_extinguishLightingActive = false;
            m_extinguishLightingWeight = 0f;
            m_extinguishLightingTarget = 0f;
            return true;
        }

        RestoreExtinguishLightingImmediately();
        preDimAmbient = default;
        preDimSunColor = default;
        preDimSunIntensity = 0f;
        return false;
    }

    private void HandleBattleManagerFinished()
    {
        if (!IsRunning && !m_completing) return;

        m_usingBattleManager = false;
        IsRunning = false;
        IsIntroduction = false;
        m_completing = false;
        UnsubscribeInstantMagicEvent();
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

    private void SubscribeInstantMagicEvent()
    {
        if (m_subscribedInstantMagicManager != null) return;

        InstantMagicManager manager = m_instantMagicManager != null
            ? m_instantMagicManager
            : InstantMagicManager.Instance;

        if (manager != null)
        {
            m_subscribedInstantMagicManager = manager;
            m_subscribedInstantMagicManager.OnInstantMagicExecuted += OnInstantMagicExecuted;
        }
    }

    private void UnsubscribeInstantMagicEvent()
    {
        if (m_subscribedInstantMagicManager != null)
        {
            m_subscribedInstantMagicManager.OnInstantMagicExecuted -= OnInstantMagicExecuted;
            m_subscribedInstantMagicManager = null;
        }
    }

    private void OnInstantMagicExecuted(MagicData magicData)
    {
        if (magicData == null || magicData.MagicType != m_correctMagicType) return;
        if (!IsRunning || m_completing || m_cart == null || m_cart.CurrentSpline != m_descent) return;

        TryCastExtinguishInWait();
    }

    private void TryCastExtinguishInWait()
    {
        if (IsIntroduction || HasCastExtinguishSpell || m_portrait == null) return;
        if (m_portrait.StateMachine == null || !m_portrait.StateMachine.IsCurrentState("Wait")) return;

        HasCastExtinguishSpell = true;
        SetLit(false);
        BeginExtinguishLightingDim();
    }

    private void BeginExtinguishLightingDim()
    {
        if (!m_enableExtinguishLightingDim) return;

        if (m_spiralLightMood == null)
        {
            var follower = FindFirstObjectByType<SpiralStairVolumeFollower>(FindObjectsInactive.Include);
            if (follower != null) m_spiralLightMood = follower.GetComponent<LightMood>();
        }

        if (!m_extinguishLightingActive)
        {
            m_preExtinguishAmbient = RenderSettings.ambientLight;
            m_extinguishSunLight = m_spiralLightMood != null ? m_spiralLightMood.Sun : LightMood.FindSun();
            m_extinguishSunPulse = m_extinguishSunLight != null ? m_extinguishSunLight.GetComponent<LightPulse>() : null;

            if (m_spiralLightMood != null)
            {
                m_preExtinguishSunColor = m_spiralLightMood.SunColor;
                m_preExtinguishSunIntensity = m_spiralLightMood.SunIntensity;
            }
            else if (m_extinguishSunLight != null)
            {
                bool pulseOn = m_extinguishSunPulse != null && m_extinguishSunPulse.isActiveAndEnabled;
                m_preExtinguishSunColor = pulseOn ? m_extinguishSunPulse.BaseColor : m_extinguishSunLight.color;
                m_preExtinguishSunIntensity = pulseOn ? m_extinguishSunPulse.BaseIntensity : m_extinguishSunLight.intensity;
            }
            m_extinguishLightingWeight = 0f;
        }

        m_extinguishLightingTarget = 1f;
        m_extinguishLightingActive = true;
        if (m_extinguishLightingFadeSeconds <= 0f)
        {
            m_extinguishLightingWeight = 1f;
            ApplyExtinguishLightingBlend(1f);
        }
    }

    private void EndExtinguishLightingDim()
    {
        if (!m_extinguishLightingActive) return;
        m_extinguishLightingTarget = 0f;
        if (m_extinguishLightingFadeSeconds <= 0f)
        {
            m_extinguishLightingWeight = 0f;
            ApplyExtinguishLightingBlend(0f);
            m_extinguishLightingActive = false;
        }
    }

    private void UpdateExtinguishLightingDim()
    {
        if (!m_extinguishLightingActive) return;

        float step = m_extinguishLightingFadeSeconds > 0f ? Time.deltaTime / m_extinguishLightingFadeSeconds : 1f;
        m_extinguishLightingWeight = Mathf.MoveTowards(m_extinguishLightingWeight, m_extinguishLightingTarget, step);
        float eased = Mathf.SmoothStep(0f, 1f, m_extinguishLightingWeight);
        ApplyExtinguishLightingBlend(eased);

        if (m_extinguishLightingTarget <= 0f && m_extinguishLightingWeight <= 0f)
        {
            m_extinguishLightingActive = false;
        }
    }

    private void ApplyExtinguishLightingBlend(float t)
    {
        RenderSettings.ambientLight = Color.Lerp(m_preExtinguishAmbient, m_extinguishAmbientColor, t);
        if (m_extinguishSunLight != null)
        {
            Color sunColor = Color.Lerp(m_preExtinguishSunColor, m_extinguishSunColor, t);
            float sunIntensity = Mathf.Lerp(m_preExtinguishSunIntensity, m_extinguishSunIntensity, t);
            if (m_extinguishSunPulse != null && m_extinguishSunPulse.isActiveAndEnabled)
            {
                m_extinguishSunPulse.BaseColor = sunColor;
                m_extinguishSunPulse.BaseIntensity = sunIntensity;
            }
            else
            {
                m_extinguishSunLight.color = sunColor;
                m_extinguishSunLight.intensity = sunIntensity;
            }
        }
    }

    private void RestoreExtinguishLightingImmediately()
    {
        if (!m_extinguishLightingActive) return;
        ApplyExtinguishLightingBlend(0f);
        m_extinguishLightingWeight = 0f;
        m_extinguishLightingTarget = 0f;
        m_extinguishLightingActive = false;
    }

    private void SetLit(bool lit)
    {
        m_lit = lit;
        if (m_cart == null) return;
        // 登場中は平場の縁で停止。戦闘中は明かりを消して隠れている間停止し、点灯時に進行する。
        float speed = IsIntroduction ? 0f : m_rideSpeed;
        if (m_onLandingApproach)
        {
            speed = Mathf.Min(m_rideSpeed, (m_landingEnd - m_cart.SplineOffset) / Mathf.Max(.001f, Time.deltaTime));
        }
        m_cart.SetSpeed(lit ? speed : 0f);
    }
}
