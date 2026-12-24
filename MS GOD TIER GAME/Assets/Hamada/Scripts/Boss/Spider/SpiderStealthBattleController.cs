using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using YasudaHaruto;

public enum SPIDER_STEALTH_STATE_TYPE
{
    NONE,                  // 未開始
    STEALTH_INVESTIGATING, // 調べるフェーズ（隠れビネット・ズーム・時計音・ゆっくり回避移動・光魔法待ち）
    STUNNED_WINDOW,        // 光魔法でピヨり中（トロッコ停止・30秒以内に水で撃破待ち）
    DEFEATED_RETREATING,   // 撃破演出・天井退場待機中
    MOVING_TO_DETECTED,    // 時間切れ後にバレ停止点へ移動中（フォールバック用）
    DETECTED_RETALIATION,  // 時間切れ停止・振り向き攻撃・天井退場中
    COMPLETED              // 完了済み
}

/// <summary>
/// 蜘蛛戦（踊り場階段下 2-2）のステルス戦闘コントローラー。
/// マエストロ戦・ミニお化け戦と同じ StealthBattleController（隠れビネット・ズームイン・チックタック音・カメラ復帰）を利用し、
/// 調べるフェーズ中のゆっくり回避移動 → 時間切れ停止＆振り向き攻撃＆天井退場／光→水撃破を制御する。
/// </summary>
public class SpiderStealthBattleController : MonoBehaviour
{
    [Header("共通ステルス演出コントローラー（ズーム・時計音・カメラ復帰）")]
    [SerializeField] private StealthBattleController m_stealthBattleController;

    [Header("参照データ・蜘蛛本体")]
    [SerializeField] private BattleData m_battleData;
    [SerializeField] private SpiderController m_spiderController;

    [Header("停止ギミック（図2: 開始 / 図4: 時間切れ停止）")]
    [Tooltip("図2：調べるフェーズ開始点の GimmickSplineStop")]
    [SerializeField] private GimmickSplineStop m_stealthStop;

    [Tooltip("図4：時間切れ到達・停止点の GimmickSplineStop")]
    [SerializeField] private GimmickSplineStop m_detectedStop;

    [Header("ステルス中のゆっくり回避移動設定")]
    [Tooltip("調べるフェーズ開始時に停止せず、時間切れと同時刻に図4（Detected）へ到達するようゆっくり進み続けるか")]
    [SerializeField] private bool m_moveDuringStealthFlag = true;

    [Tooltip("ステルス中の移動速度の上限（m/s）")]
    [SerializeField, Min(0.1f)] private float m_maxStealthMoveSpeed = 1.5f;

    [Tooltip("戦闘完了後に復帰させるトロッコ速度（m/s）。0以下なら進入前または CartController.BaseSpeed を使用")]
    [SerializeField, Min(0f)] private float m_resumeCartSpeed = 3.0f;

    [Tooltip("戦闘完了後に目標速度まで滑らかに加速する時間（秒）")]
    [SerializeField, Min(0f)] private float m_resumeAccelerateDuration = 1.0f;

    [Header("ピヨり（水攻撃待ち）制限時間設定")]
    [Tooltip("灯りをつけてピヨらせてから水で撃破するまでの制限時間（秒・仕様書: 30秒）")]
    [SerializeField, Min(1f)] private float m_stunTimeLimit = 30.0f;

    [Tooltip("ピヨり中も残り時間に応じてチックタック音を鳴らすか")]
    [SerializeField] private bool m_playWatchTickDuringStunFlag = true;

    [Header("カメラ注視・復帰設定")]
    [Tooltip("調べるフェーズ〜戦闘中に注視し続けるターゲット（蜘蛛の胴体位置）")]
    [SerializeField] private Transform m_stealthLookTarget;
    [SerializeField] private Vector3 m_stealthLookTargetOffset = Vector3.zero;
    [SerializeField, Min(0f)] private float m_stealthCameraLookDuration = 1.0f;
    [SerializeField] private bool m_returnToFpsCameraOnDefeatFlag = true;
    [SerializeField] private bool m_returnToFpsCameraAfterTimeoutFlag = true;

    [Header("隠れビネット設定（SoftEdgePulse・マエストロ戦と同一）")]
    [SerializeField] private Shader m_softEdgeVignetteShader;

    [Header("安全タイムアウト")]
    [SerializeField, Min(2f)] private float m_retreatSafetyTimeout = 12.0f;

    [Header("イベントフック")]
    [SerializeField] private UnityEvent m_onStealthStarted;
    [SerializeField] private UnityEvent m_onSpiderStunned;
    [SerializeField] private UnityEvent m_onSpiderTimeUp;
    [SerializeField] private UnityEvent m_onEncounterCompleted;

    private const float DETECTED_ARRIVAL_EPSILON = 0.05f;
    private const float DETECTED_EARLY_TRIGGER_TOLERANCE = 0.25f;

    private SPIDER_STEALTH_STATE_TYPE m_stateType = SPIDER_STEALTH_STATE_TYPE.NONE;
    private Coroutine m_activeCoroutine;
    private Coroutine m_resumeSpeedCoroutine;
    private SoftEdgePulse m_softEdgeVignette;
    private bool m_softEdgeVignetteShowingFlag;
    private GameObject m_runtimeLookTargetObject;
    private bool m_hasRegisteredLookTargetFlag;

    private CartController m_activeCart;
    private float m_savedCartSpeed;
    private bool m_hasSavedCartSpeedFlag;
    private bool m_stealthMovingActiveFlag;
    private float m_detectedTargetSplineOffset;
    private bool m_reachedDetectedColliderFlag;
    private float m_stealthRemainingTime;

    private bool m_spiderStunnedFlag;
    private bool m_spiderDeadFinishedFlag;
    private bool m_spiderAttackFinishedFlag;
    private bool m_isSubscribedSpiderEvents;

    public SPIDER_STEALTH_STATE_TYPE StateType => m_stateType;

    private void Awake()
    {
        if (m_stealthBattleController == null)
        {
            m_stealthBattleController = GetComponent<StealthBattleController>();
        }

        if (m_battleData == null)
        {
            m_battleData = GetComponent<BattleData>();
        }

        if (m_spiderController != null)
        {
            m_spiderController.SetExternalStealthControl(true);
        }
    }

    private void OnEnable()
    {
        SubscribeSpiderEvents();
    }

    private void OnDisable()
    {
        UnsubscribeSpiderEvents();

        if (m_activeCoroutine != null)
        {
            StopCoroutine(m_activeCoroutine);
            m_activeCoroutine = null;
        }

        if (m_resumeSpeedCoroutine != null)
        {
            StopCoroutine(m_resumeSpeedCoroutine);
            m_resumeSpeedCoroutine = null;
        }

        HideSoftEdgeVignette();
        m_stealthBattleController?.StopStealthWatchTick();
        m_hasRegisteredLookTargetFlag = false;
    }

    private void OnDestroy()
    {
        if (m_runtimeLookTargetObject != null)
        {
            Destroy(m_runtimeLookTargetObject);
            m_runtimeLookTargetObject = null;
        }

        if (m_softEdgeVignette != null)
        {
            Destroy(m_softEdgeVignette.gameObject);
            m_softEdgeVignette = null;
        }
    }

    private void SubscribeSpiderEvents()
    {
        if (m_isSubscribedSpiderEvents || m_spiderController == null)
        {
            return;
        }

        m_spiderController.SetExternalStealthControl(true);
        m_spiderController.OnStunned += HandleSpiderStunned;
        m_spiderController.OnDeadFinishedEvent += HandleSpiderDeadFinished;
        m_spiderController.OnAttackFinishedEvent += HandleSpiderAttackFinished;
        m_isSubscribedSpiderEvents = true;
    }

    private void UnsubscribeSpiderEvents()
    {
        if (!m_isSubscribedSpiderEvents || m_spiderController == null)
        {
            return;
        }

        m_spiderController.OnStunned -= HandleSpiderStunned;
        m_spiderController.OnDeadFinishedEvent -= HandleSpiderDeadFinished;
        m_spiderController.OnAttackFinishedEvent -= HandleSpiderAttackFinished;
        m_isSubscribedSpiderEvents = false;
    }

    // 図2：調べるフェーズ開始点到達時（HitReceiverController.m_onHit 向け）
    public void OnStealthStopReached(HitData hitData)
    {
        if (m_stateType != SPIDER_STEALTH_STATE_TYPE.NONE)
        {
            return;
        }

        SubscribeSpiderEvents();
        CaptureCartAndSavedSpeed(hitData);

        if (m_spiderController == null)
        {
            m_stateType = SPIDER_STEALTH_STATE_TYPE.COMPLETED;
            ResumeCartSpeed();
            m_onEncounterCompleted?.Invoke();
            return;
        }

        m_spiderStunnedFlag = m_spiderController.IsStunned;
        m_spiderDeadFinishedFlag = false;
        m_spiderAttackFinishedFlag = false;

        m_stateType = SPIDER_STEALTH_STATE_TYPE.STEALTH_INVESTIGATING;
        ConfigureStealthMovementStart(hitData);

        // クモを見ながらゆっくり避けて進むため BattleCamera の注視を確実に維持する
        LookAtSpider();

        // マエストロ戦・ミニお化け戦と同じズームイン＋隠れビネットを開始
        if (m_stealthBattleController != null)
        {
            m_stealthBattleController.BeginStealthPresentation();
        }
        ShowSoftEdgeVignette();

        // 光の魔法を受け付ける状態にする
        m_spiderController.BattleStart();
        m_onStealthStarted?.Invoke();

        if (m_activeCoroutine != null)
        {
            StopCoroutine(m_activeCoroutine);
        }

        m_activeCoroutine = StartCoroutine(StealthInvestigatingRoutine());
    }

    // 図4：時間切れ到達・バレ停止点到達時（HitReceiverController.m_onHit 向け）
    public void OnDetectedStopReached(HitData hitData)
    {
        if (m_activeCart == null && hitData != null)
        {
            CaptureCartAndSavedSpeed(hitData);
        }

        // 調べるフェーズのゆっくり移動中に図4へ到達した場合
        if (m_stateType == SPIDER_STEALTH_STATE_TYPE.STEALTH_INVESTIGATING && m_stealthMovingActiveFlag)
        {
            if (m_spiderStunnedFlag || (m_spiderController != null && (m_spiderController.IsDead || m_spiderController.HasFinishedBattle)))
            {
                return;
            }

            m_reachedDetectedColliderFlag = true;
            if (m_stealthRemainingTime <= DETECTED_EARLY_TRIGGER_TOLERANCE)
            {
                StartDetectedRetaliationSequence(hitData);
            }
            else
            {
                // 残り時間がまだ少しある場合は図4位置で停止して時間切れを待つ
                StopCartImmediately();
            }

            return;
        }

        if (m_stateType != SPIDER_STEALTH_STATE_TYPE.MOVING_TO_DETECTED)
        {
            return;
        }

        StartDetectedRetaliationSequence(hitData);
    }

    private IEnumerator StealthInvestigatingRoutine()
    {
        bool hasTimeLimitFlag = HasValidTimeLimitFlag();
        float totalDuration = hasTimeLimitFlag ? m_battleData.BattleTime : 0f;

        if (hasTimeLimitFlag)
        {
            m_stealthBattleController?.BeginStealthWatchTick();
        }

        float elapsed = 0f;
        while (m_stateType == SPIDER_STEALTH_STATE_TYPE.STEALTH_INVESTIGATING)
        {
            if (m_spiderDeadFinishedFlag || (m_spiderController != null && m_spiderController.IsDead))
            {
                BeginDefeatedRetreatSequence();
                yield break;
            }

            if (m_spiderStunnedFlag || (m_spiderController != null && m_spiderController.IsStunned))
            {
                BeginStunnedWindowSequence();
                yield break;
            }

            yield return null;
            float dt = Time.deltaTime;
            elapsed += dt;

            if (m_stealthMovingActiveFlag)
            {
                m_stealthRemainingTime = Mathf.Max(0f, totalDuration - elapsed);
                UpdateStealthCartSpeed(m_stealthRemainingTime);
            }

            if (hasTimeLimitFlag && elapsed >= totalDuration)
            {
                m_activeCoroutine = null;
                HandleInvestigatingTimeUp();
                yield break;
            }

            if (hasTimeLimitFlag)
            {
                m_stealthBattleController?.UpdateStealthWatchTick(elapsed, totalDuration, dt);
            }
        }
    }

    private void BeginStunnedWindowSequence()
    {
        if (m_stateType != SPIDER_STEALTH_STATE_TYPE.STEALTH_INVESTIGATING)
        {
            return;
        }

        m_stealthMovingActiveFlag = false;
        m_stateType = SPIDER_STEALTH_STATE_TYPE.STUNNED_WINDOW;

        // ピヨったらその場でトロッコを止めて水をかけやすくする
        StopCartImmediately();

        // 調べるフェーズの隠れビネットとズームインを解除
        HideSoftEdgeVignette();
        m_stealthBattleController?.StopStealthWatchTick();
        m_stealthBattleController?.EndStealthPresentation();

        m_onSpiderStunned?.Invoke();

        if (m_activeCoroutine != null)
        {
            StopCoroutine(m_activeCoroutine);
        }

        m_activeCoroutine = StartCoroutine(StunnedWindowRoutine());
    }

    private IEnumerator StunnedWindowRoutine()
    {
        float stunDuration = Mathf.Max(1f, m_stunTimeLimit);
        if (m_playWatchTickDuringStunFlag)
        {
            m_stealthBattleController?.BeginStealthWatchTick();
        }

        float elapsed = 0f;
        while (m_stateType == SPIDER_STEALTH_STATE_TYPE.STUNNED_WINDOW)
        {
            if (m_spiderDeadFinishedFlag || (m_spiderController != null && m_spiderController.IsDead))
            {
                BeginDefeatedRetreatSequence();
                yield break;
            }

            yield return null;
            float dt = Time.deltaTime;
            elapsed += dt;

            if (elapsed >= stunDuration)
            {
                m_activeCoroutine = null;
                StartDetectedRetaliationSequence(null);
                yield break;
            }

            if (m_playWatchTickDuringStunFlag)
            {
                m_stealthBattleController?.UpdateStealthWatchTick(elapsed, stunDuration, dt);
            }
        }
    }

    private void BeginDefeatedRetreatSequence()
    {
        if (m_stateType == SPIDER_STEALTH_STATE_TYPE.DEFEATED_RETREATING ||
            m_stateType == SPIDER_STEALTH_STATE_TYPE.COMPLETED)
        {
            return;
        }

        m_stealthMovingActiveFlag = false;
        m_stateType = SPIDER_STEALTH_STATE_TYPE.DEFEATED_RETREATING;

        HideSoftEdgeVignette();
        m_stealthBattleController?.StopStealthWatchTick();
        m_stealthBattleController?.EndStealthPresentation();

        if (m_activeCoroutine != null)
        {
            StopCoroutine(m_activeCoroutine);
        }

        m_activeCoroutine = StartCoroutine(DefeatedRetreatWaitRoutine());
    }

    private IEnumerator DefeatedRetreatWaitRoutine()
    {
        float elapsed = 0f;
        while (!m_spiderDeadFinishedFlag && elapsed < m_retreatSafetyTimeout)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (m_stealthBattleController != null && m_returnToFpsCameraOnDefeatFlag)
        {
            m_hasRegisteredLookTargetFlag = false;
            m_stealthBattleController.ReturnCameraToFrontSmoothly();
        }

        m_stateType = SPIDER_STEALTH_STATE_TYPE.COMPLETED;
        m_activeCoroutine = null;

        ResumeCartSpeed();
        m_onEncounterCompleted?.Invoke();
    }

    private void HandleInvestigatingTimeUp()
    {
        // 時間切れでトロッコを即停止し、寝ていた蜘蛛をこちらへ向かせて攻撃→天井退場させる
        StartDetectedRetaliationSequence(null);
    }

    private void StartDetectedRetaliationSequence(HitData hitData)
    {
        if (m_stateType == SPIDER_STEALTH_STATE_TYPE.DETECTED_RETALIATION ||
            m_stateType == SPIDER_STEALTH_STATE_TYPE.DEFEATED_RETREATING ||
            m_stateType == SPIDER_STEALTH_STATE_TYPE.COMPLETED)
        {
            return;
        }

        m_stealthMovingActiveFlag = false;
        m_stateType = SPIDER_STEALTH_STATE_TYPE.DETECTED_RETALIATION;

        // 隠れビネットとズームインを解除し、時間切れSEを再生
        HideSoftEdgeVignette();
        if (m_stealthBattleController != null)
        {
            m_stealthBattleController.PlayStealthTimeUpSe();
            m_stealthBattleController.EndStealthPresentation();
        }

        // トロッコを停止する
        if (m_activeCart != null)
        {
            StopCartImmediately();
        }
        else if (m_detectedStop != null && hitData != null)
        {
            m_detectedStop.StopHit(hitData);
        }

        LookAtSpider();
        m_onSpiderTimeUp?.Invoke();

        if (m_activeCoroutine != null)
        {
            StopCoroutine(m_activeCoroutine);
        }

        m_activeCoroutine = StartCoroutine(DetectedRetaliationRoutine());
    }

    private IEnumerator DetectedRetaliationRoutine()
    {
        if (m_spiderController != null && !m_spiderController.HasFinishedBattle)
        {
            Transform target = ResolvePlayerTransform();
            m_spiderController.TriggerWakeUpAndAttack(target);

            float elapsed = 0f;
            while (!m_spiderAttackFinishedFlag && !m_spiderController.HasFinishedBattle && elapsed < m_retreatSafetyTimeout)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        if (m_stealthBattleController != null && m_returnToFpsCameraAfterTimeoutFlag)
        {
            m_hasRegisteredLookTargetFlag = false;
            m_stealthBattleController.ReturnCameraToFrontSmoothly();
        }

        m_stateType = SPIDER_STEALTH_STATE_TYPE.COMPLETED;
        m_activeCoroutine = null;

        ResumeCartSpeed();
        m_onEncounterCompleted?.Invoke();
    }

    private void HandleSpiderStunned()
    {
        m_spiderStunnedFlag = true;

        if (m_stateType == SPIDER_STEALTH_STATE_TYPE.STEALTH_INVESTIGATING)
        {
            BeginStunnedWindowSequence();
        }
    }

    private void HandleSpiderDeadFinished()
    {
        m_spiderDeadFinishedFlag = true;
    }

    private void HandleSpiderAttackFinished()
    {
        m_spiderAttackFinishedFlag = true;
    }

    private Transform ResolvePlayerTransform()
    {
        if (Camera.main != null)
        {
            return Camera.main.transform;
        }

        if (m_activeCart != null)
        {
            return m_activeCart.transform;
        }

        return PlayerController.Instance != null ? PlayerController.Instance.transform : null;
    }

    private void LookAtSpider()
    {
        if (CameraManager.Instance == null)
        {
            return;
        }

        Vector3 lookPos;
        if (m_stealthLookTarget != null)
        {
            lookPos = m_stealthLookTarget.position + m_stealthLookTargetOffset;
        }
        else if (m_spiderController != null)
        {
            lookPos = m_spiderController.transform.position + m_stealthLookTargetOffset;
        }
        else
        {
            lookPos = transform.position + m_stealthLookTargetOffset;
        }

        bool alreadyBattleCameraFlag = CameraManager.Instance.GetCurrentCamera().GetCameraName() == "BattleCamera";
        if (alreadyBattleCameraFlag && m_hasRegisteredLookTargetFlag && m_runtimeLookTargetObject != null)
        {
            m_runtimeLookTargetObject.transform.position = lookPos;
            return;
        }

        if (m_runtimeLookTargetObject == null)
        {
            m_runtimeLookTargetObject = new GameObject($"{gameObject.name}_LookTarget");
        }

        m_runtimeLookTargetObject.transform.position = lookPos;

        if (!alreadyBattleCameraFlag)
        {
            CameraManager.Instance.ResetCameraOrientation();
        }

        CameraManager.Instance.RegisterLookTarget(m_runtimeLookTargetObject);
        CameraManager.Instance.SetLookTarget(m_stealthCameraLookDuration);
        m_hasRegisteredLookTargetFlag = true;

        if (!alreadyBattleCameraFlag)
        {
            CameraManager.Instance.SwitchCamera("BattleCamera");
        }
    }

    private void CaptureCartAndSavedSpeed(HitData hitData)
    {
        CartController cart = hitData != null ? hitData.GetHitObjectComponent<CartController>() : null;
        if (cart == null)
        {
            cart = m_activeCart != null ? m_activeCart : FindFirstObjectByType<CartController>();
        }

        if (cart == null)
        {
            return;
        }

        m_activeCart = cart;
        if (m_hasSavedCartSpeedFlag)
        {
            return;
        }

        float currentSpeed = cart.Speed;
        if (Mathf.Abs(currentSpeed) <= 0.0001f && m_stealthStop != null)
        {
            m_stealthStop.Move();
            currentSpeed = cart.Speed;
        }

        if (Mathf.Abs(currentSpeed) <= 0.0001f)
        {
            currentSpeed = cart.BaseSpeed;
        }

        m_savedCartSpeed = currentSpeed;
        m_hasSavedCartSpeedFlag = true;
    }

    private void ConfigureStealthMovementStart(HitData hitData)
    {
        m_reachedDetectedColliderFlag = false;

        float totalDuration = HasValidTimeLimitFlag() ? m_battleData.BattleTime : 0f;
        bool canContinuousMoveFlag = m_moveDuringStealthFlag
            && totalDuration > 0f
            && m_detectedStop != null
            && m_activeCart != null;

        if (!canContinuousMoveFlag)
        {
            m_stealthMovingActiveFlag = false;
            if (m_activeCart != null)
            {
                StopCartImmediately();
            }
            else if (m_stealthStop != null && hitData != null)
            {
                m_stealthStop.StopHit(hitData);
            }
            return;
        }

        m_stealthMovingActiveFlag = true;
        m_detectedTargetSplineOffset = ComputeDetectedTargetSplineOffset(m_activeCart);
        m_stealthRemainingTime = totalDuration;
        UpdateStealthCartSpeed(m_stealthRemainingTime);
    }

    private bool HasValidTimeLimitFlag()
    {
        return m_battleData != null && m_battleData.HasTimeLimit && m_battleData.BattleTime > 0f;
    }

    private float ComputeDetectedTargetSplineOffset(CartController cart)
    {
        float targetOffset = m_detectedStop.GimmickPoint;
        float hitMargin = 0f;

        SphereCollider detectedSphere = m_detectedStop.GetComponent<SphereCollider>();
        if (detectedSphere != null)
        {
            Vector3 lossyScale = m_detectedStop.transform.lossyScale;
            float maxScale = Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Max(Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z)));
            hitMargin += detectedSphere.radius * maxScale;
        }

        BoxCollider cartBox = cart.GetComponent<BoxCollider>();
        if (cartBox != null)
        {
            hitMargin += cartBox.size.z * 0.5f * Mathf.Abs(cart.transform.lossyScale.z);
        }

        float adjustedOffset = targetOffset - hitMargin;
        return adjustedOffset > cart.SplineOffset ? adjustedOffset : targetOffset;
    }

    private void UpdateStealthCartSpeed(float remainingTime)
    {
        if (!m_stealthMovingActiveFlag || m_activeCart == null || m_reachedDetectedColliderFlag)
        {
            return;
        }

        float remainingDistance = m_detectedTargetSplineOffset - m_activeCart.SplineOffset;
        if (remainingDistance <= DETECTED_ARRIVAL_EPSILON)
        {
            m_activeCart.SetSpeed(0f);
            return;
        }

        float safeTime = Mathf.Max(remainingTime, Time.deltaTime, 0.0001f);
        float desiredSpeed = remainingDistance / safeTime;
        float maxSpeed = Mathf.Max(m_maxStealthMoveSpeed, 0.1f);
        m_activeCart.SetSpeed(Mathf.Clamp(desiredSpeed, 0f, maxSpeed));
    }

    private void StopCartImmediately()
    {
        if (m_activeCart != null)
        {
            m_activeCart.SetSpeed(0f);
        }
    }

    private void ResumeCartSpeed()
    {
        m_stealthMovingActiveFlag = false;

        if (m_activeCart == null)
        {
            m_stealthStop?.Move();
            m_detectedStop?.Move();
            return;
        }

        float targetSpeed = m_resumeCartSpeed > 0.001f
            ? m_resumeCartSpeed
            : (m_hasSavedCartSpeedFlag && m_savedCartSpeed > 0.001f ? m_savedCartSpeed : m_activeCart.BaseSpeed);

        if (m_resumeAccelerateDuration <= 0.001f)
        {
            m_activeCart.SetSpeed(targetSpeed);
            return;
        }

        if (m_resumeSpeedCoroutine != null)
        {
            StopCoroutine(m_resumeSpeedCoroutine);
        }

        m_resumeSpeedCoroutine = StartCoroutine(SmoothAccelerateCartRoutine(targetSpeed, m_resumeAccelerateDuration));
    }

    private IEnumerator SmoothAccelerateCartRoutine(float targetSpeed, float duration)
    {
        float startSpeed = m_activeCart != null ? m_activeCart.Speed : 0f;
        float elapsed = 0f;

        while (elapsed < duration && m_activeCart != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Easing.EaseOutCubic(t);
            m_activeCart.SetSpeed(Mathf.Lerp(startSpeed, targetSpeed, eased));
            yield return null;
        }

        if (m_activeCart != null)
        {
            m_activeCart.SetSpeed(targetSpeed);
        }

        m_resumeSpeedCoroutine = null;
    }

    private void ShowSoftEdgeVignette()
    {
        if (m_softEdgeVignetteShowingFlag || m_softEdgeVignetteShader == null)
        {
            return;
        }

        if (m_softEdgeVignette == null)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                return;
            }

            GameObject canvasObject = new GameObject("Spider stealth aim vignette", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            m_softEdgeVignette = canvasObject.AddComponent<SoftEdgePulse>();
            m_softEdgeVignette.Configure(mainCamera, m_softEdgeVignetteShader);
        }

        m_softEdgeVignetteShowingFlag = true;
        m_softEdgeVignette.Play();
    }

    private void HideSoftEdgeVignette()
    {
        m_softEdgeVignetteShowingFlag = false;

        if (m_softEdgeVignette != null)
        {
            m_softEdgeVignette.Clear();
        }
    }
}
