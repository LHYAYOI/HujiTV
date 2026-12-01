using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CrushingWallEnemy : SplineMoveEnemy
{
    [Header("アニメーター")]
    [SerializeField] private Animator m_animator;

    [Header("移動アニメーションの速度")]
    [SerializeField] private float m_animationSpeed = 2.0f;

    [Header("移動速度グラフ")]
    [SerializeField]
    private AnimationCurve m_speedCurve =
        new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(1f, 3f)
        );

    [Header("通常加速時間")]
    [SerializeField] private float m_speedRampDuration = 10f;

    [Header("再スタート時の加速時間")]
    [SerializeField] private float m_restartSpeedRampDuration = 10f;

    [Header("最後の移動の加速時間")]
    [SerializeField] private float m_lastSpeedRampDuration = 1f;

    [Header("移動再開時の加速時間")]
    [SerializeField] private float m_resumeSpeedRampDuration = 3f;

    [Header("被弾時の減速")]
    [SerializeField] private float m_damageSpeedRate = 0.7f;
    [SerializeField] private float m_minSpeedRate = 0.3f;

    [Header("攻撃終了からプレイヤー移動開始までの時間")]
    [SerializeField] private float m_attackToPlayerMoveDelay = 2f;

    [Header("プレイヤー移動開始から自身の移動開始までの時間")]
    [SerializeField] private float m_playerMoveToSelfMoveDelay = 1f;

    [Header("プレイヤーの移動再開時の速度")]
    [SerializeField] private float m_playerMoveSpeed = 5f;

    [Header("Targetable")]
    [SerializeField] private List<TargetableObject> m_targetableObjects = new List<TargetableObject>();

    [Header("LookTarget")]
    [SerializeField] private GameObject m_lookTarget;

    [Header("一回目の停止地点の割合")]
    [SerializeField] private float m_firstStopPointT = 0.53f;

    [Header("角を曲がる時のアニメーションのディレイ")]
    [SerializeField] private float m_turnAnimationDelay = 3.0f;

    [Header("二回目の停止地点の割合")]
    [SerializeField] private float m_secondStopPointT = 0.9f;

    [Header("曲がり角への接近移動設定")]
    [SerializeField] private float m_approachMoveSpeed = 4.5f; // 停止地点へ迫るときの基準移動速度
    [SerializeField] private bool m_enableOffscreenCatchUpFlag = true; // 大きく離れている場合のみ画面外で距離を詰めるか
    [SerializeField] private float m_maxApproachDistance = 12f; // 画面外補正後に自力ステップ接近させる距離（m）

    [Header("重みステップ移動設定")]
    [SerializeField] private float m_stepMoveDuration = 0.75f; // 1回の移動時間
    [SerializeField] private float m_stepStopDuration = 0.65f; // 1回の停止時間
    [SerializeField] private float m_stepSpeedMultiplier = 2.2f; // 停止時間による減速を補う速度倍率
    [SerializeField]
    private AnimationCurve m_stepMoveEaseCurve =
        new AnimationCurve(
            new Keyframe(0f, 0.35f),
            new Keyframe(0.3f, 1.25f),
            new Keyframe(0.85f, 1.0f),
            new Keyframe(1f, 0.1f)
        ); // 移動中の重み加減速カーブ
    [SerializeField] private bool m_useStepMoveOnLastChargeFlag = false; // 最終突進時にもステップ移動を行うか

    [Header("画面シェイク設定（CameraShake）")]
    [SerializeField] private float m_stepStopShakeDuration = 0.35f; // 停止時の画面シェイク時間
    [SerializeField] private float m_stepStopShakeIntensity = 2.4f; // 停止時の画面シェイク強度（近距離最大時）
    [SerializeField] private bool m_useDistanceScaledShakeFlag = true; // プレイヤーとの距離に応じてステップシェイク強度を変えるか
    [SerializeField] private float m_shakeNearDistance = 5f; // 最大強度になる距離（m）
    [SerializeField] private float m_shakeFarDistance = 30f; // 最小強度になる距離（m）
    [SerializeField] private float m_minDistanceShakeRate = 0.05f; // 遠距離時の最小シェイク倍率
    [SerializeField]
    private AnimationCurve m_shakeDistanceFalloffCurve =
        new AnimationCurve(
            new Keyframe(0f, 1f, 0f, -1.8f),
            new Keyframe(0.5f, 0.28f, -0.9f, -0.9f),
            new Keyframe(1f, 0f, -0.3f, 0f)
        ); // 距離率（0=近距離, 1=遠距離）に対するシェイク減衰カーブ
    [SerializeField] private float m_crashShakeDuration = 1.2f; // 壁激突時の画面シェイク時間
    [SerializeField] private float m_crashShakeIntensity = 4.5f; // 壁激突時の画面シェイク強度
    [SerializeField] private float m_crashFovPulseDuration = 0.65f; // 壁激突時のFOVインパクト時間（0で無効）
    [SerializeField] private float m_crashFovPulseMax = 74f; // 壁激突時の瞬間最大FOV
    [SerializeField] private Vector3 m_crashKickAngle = new Vector3(-3.5f, 0f, 1.5f); // 壁激突時のカメラキック角
    [SerializeField] private float m_crashKickDuration = 0.4f; // 壁激突時のカメラキック時間（0で無効）

    [Header("攻撃インパクト演出設定（右手→左手）")]
    [SerializeField] private float m_firstAttackImpactDelay = 2.5f; // 1撃目（右手）振り下ろしまでの時間
    [SerializeField] private float m_firstAttackShakeDuration = 0.35f; // 1撃目のカメラシェイク時間
    [SerializeField] private float m_firstAttackShakeHorizontal = 1.2f; // 1撃目の横シェイク強度
    [SerializeField] private float m_firstAttackShakeVertical = 3.5f; // 1撃目の縦シェイク強度
    [SerializeField] private float m_firstAttackShakeForward = 1.0f; // 1撃目のZ回転シェイク強度
    [SerializeField] private Vector3 m_firstAttackKickAngle = new Vector3(5.0f, -2.5f, -3.0f); // 1撃目のカメラキック角
    [SerializeField] private float m_firstAttackKickDuration = 0.3f; // 1撃目のカメラキック時間
    [SerializeField] private Vector3 m_firstAttackParticleOffset = new Vector3(0.4f, 0.5f, 2.6f); // 1撃目のパーティクル生成位置オフセット

    [SerializeField] private float m_secondAttackImpactDelay = 3.05f; // 2撃目（左手）振り下ろしまでの時間
    [SerializeField] private float m_secondAttackShakeDuration = 0.45f; // 2撃目のカメラシェイク時間
    [SerializeField] private float m_secondAttackShakeHorizontal = 1.6f; // 2撃目の横シェイク強度
    [SerializeField] private float m_secondAttackShakeVertical = 4.8f; // 2撃目の縦シェイク強度
    [SerializeField] private float m_secondAttackShakeForward = 1.5f; // 2撃目のZ回転シェイク強度
    [SerializeField] private Vector3 m_secondAttackKickAngle = new Vector3(6.5f, 2.5f, 3.5f); // 2撃目のカメラキック角
    [SerializeField] private float m_secondAttackKickDuration = 0.35f; // 2撃目のカメラキック時間
    [SerializeField] private Vector3 m_secondAttackParticleOffset = new Vector3(-1.4f, 0.5f, 2.6f); // 2撃目のパーティクル生成位置オフセット
    [SerializeField] private GameObject m_attackImpactParticlePrefab; // 攻撃振り下ろし時の衝撃・砂煙パーティクル

    [Header("砂煙パーティクル設定")]
    [SerializeField] private GameObject m_stepDustParticlePrefab; // 移動開始・停止時の砂煙パーティクル
    [SerializeField] private Vector3 m_stepDustSpawnOffset = new Vector3(-0.25f, 0f, 1.75f); // 移動開始・停止時の生成位置オフセット
    [SerializeField] private GameObject m_crashDustParticlePrefab; // 壁激突時の砂煙パーティクル
    [SerializeField] private Vector3 m_crashDustSpawnOffset = new Vector3(-0.25f, 0f, 2.2f); // 壁激突時の生成位置オフセット
    [SerializeField] private float m_particleDestroyDelay = 4f; // 生成したパーティクルの破棄遅延時間

    private const float SPLINE_END_EPSILON = 0.01f; // スプライン終端到達判定の許容誤差

    private float m_speedElapsedTime = 0f; // 移動速度グラフの経過時間

    
    private float m_damageSpeedMultiplier = 1f; // 被弾による速度倍率

    
    private bool m_isAttackingFlag = false; // 攻撃中フラグ

    private bool m_battleStartFlag = false; // 戦闘開始フラグ
    private bool m_battleEndFlag = false; // 戦闘終了フラグ

    private int m_startCount = 0; // 初期化回数のカウント

    private bool m_stepMovingFlag = true; // ステップ移動フェーズ中フラグ
    private float m_stepPhaseElapsedTime = 0f; // 現在のステップフェーズ経過時間
    private bool m_stepStartedFlag = false; // ステップ移動の初回開始済みフラグ
    private bool m_lastChargeFlag = false; // 最終突進（壁激突）フェーズフラグ
    private bool m_crashedFlag = false; // 壁激突済みフラグ
    private bool m_approachingStopPointFlag = false; // 曲がり角の停止地点へ接近移動中フラグ
    private float m_approachTargetDistance = 0f; // 接近移動の目標スプライン距離
    private CameraShake m_cachedCameraShake; // フォールバック用CameraShakeキャッシュ
    private Coroutine m_attackImpactCoroutine; // 攻撃インパクト演出コルーチン


    public override void Initialize()
    {
        base.Initialize();
        m_speedElapsedTime = 0f;
        m_damageSpeedMultiplier = 1f;
        m_isAttackingFlag = false;
        m_lastChargeFlag = false;
        m_crashedFlag = false;
        m_approachingStopPointFlag = false;
        m_approachTargetDistance = 0f;
        ResetStepMovement();

        m_animator.SetFloat("fSpeed", 0f);

        // スプラインの始点に移動
        if (m_targetSpline != null)
        {
            m_distanceTraveled = 0f;
            Vector3 startPosition = m_targetSpline.EvaluatePosition(0f);
            transform.position = startPosition;
        }

        m_lookTarget.SetActive(false);

        DeactivateAllTargetableObjects();

        ResetMoveSpeed();

    }

    public override void BattleStart()
    {
        base.BattleStart();
        m_speedElapsedTime = 0f;
        m_damageSpeedMultiplier = 1f;
        m_isAttackingFlag = false;
        m_battleEndFlag = false;
        m_crashedFlag = false;
        m_approachingStopPointFlag = false;
        ResetStepMovement();

        m_animator.SetFloat("fSpeed", m_animationSpeed);
        m_animator.SetBool("bMove", true);

        m_lookTarget.SetActive(true);

        ResetMoveSpeed();

        m_battleStartFlag = true;

        if(m_startCount == 1)
        {
            m_lastChargeFlag = false;
            m_speedRampDuration = m_restartSpeedRampDuration;

            StartCoroutine(ResumeMovementCoroutine());
        }
        else if(m_startCount > 1)
        {
            m_lastChargeFlag = true;
            m_animator.SetBool("bMove", false);

            m_speedRampDuration = m_lastSpeedRampDuration;

            DeactivateAllTargetableObjects();

            if (!m_useStepMoveOnLastChargeFlag)
            {
                SpawnDustParticle(m_stepDustParticlePrefab, m_stepDustSpawnOffset);
            }
        }
        else
        {
            m_lastChargeFlag = false;
            ActivateAllTargetableObjects();
        }

        m_startCount++;
    }

    public override void BattleEnd()
    {
        base.BattleEnd();

        m_animator.SetBool("bMove", false);
        m_animator.SetFloat("fSpeed", 1.0f);

        DeactivateAllTargetableObjects();

        m_battleEndFlag = true;
        StopAttackImpactCoroutine();

        // 曲がり角前の一時停止時は即完全停止せず、次の停止地点までステップ接近して緊迫感を維持
        if (!m_crashedFlag && m_startCount == 1)
        {
            StartApproachToStopPosition(m_firstStopPointT);
        }
        else if (!m_crashedFlag && m_startCount == 2)
        {
            StartApproachToStopPosition(m_secondStopPointT);
        }
        else
        {
            m_approachingStopPointFlag = false;
            ResetStepMovement();
        }
    }

    // 外部イベントから停止地点への接近移動を指示（瞬間ワープの代替）
    public void ApproachToStopPosition(float targetRatio)
    {
        if (m_targetSpline == null || m_splineLength <= 0f || m_crashedFlag)
        {
            return;
        }

        // すでにチェイス再開済みなら上書きしない
        if (m_battleStartFlag && !m_battleEndFlag)
        {
            return;
        }

        float targetDistance = Mathf.Clamp01(targetRatio) * m_splineLength;

        // すでに同じ目標地点へ接近中ならそのまま継続
        if (m_approachingStopPointFlag && Mathf.Abs(m_approachTargetDistance - targetDistance) <= 0.1f)
        {
            return;
        }

        StartApproachToStopPosition(targetRatio);
    }

    // 移動処理
    protected override void UpdateMovement()
    {
        // 攻撃中、壁激突後は移動しない
        if (m_isAttackingFlag || m_crashedFlag)
        {
            return;
        }

        // 曲がり角の停止地点へ向かう接近移動中
        if (m_approachingStopPointFlag)
        {
            UpdateApproachMovement();
            return;
        }

        // バトル開始前、バトル終了後は移動しない
        if (!m_battleStartFlag || m_battleEndFlag)
        {
            return;
        }

        // 移動速度を更新
        UpdateMoveSpeed();

        bool useStepMoveFlag = (!m_lastChargeFlag || m_useStepMoveOnLastChargeFlag) && m_stepMoveDuration > 0f;

        if (useStepMoveFlag)
        {
            UpdateStepMovement();
        }
        else
        {
            // 基底クラスの移動処理
            base.UpdateMovement();
        }

        // 最終突進時の壁激突判定
        CheckWallCrash();
    }

    // 停止地点へ向けたステップ接近移動を開始
    private void StartApproachToStopPosition(float targetRatio)
    {
        if (m_targetSpline == null || m_splineLength <= 0f)
        {
            return;
        }

        float clampedRatio = Mathf.Clamp01(targetRatio);
        float targetDistance = clampedRatio * m_splineLength;

        // すでに目標地点へ到達済みなら逆方向へワープさせず待機
        if (m_distanceTraveled >= targetDistance - SPLINE_END_EPSILON)
        {
            m_approachingStopPointFlag = false;
            ResetStepMovement();
            return;
        }

        // 減速等で大きく離れている場合のみ、画面外で一定距離手前まで詰めてから自力ステップ接近させる
        if (m_enableOffscreenCatchUpFlag && m_maxApproachDistance > 0f)
        {
            float remainingDistance = targetDistance - m_distanceTraveled;
            if (remainingDistance > m_maxApproachDistance)
            {
                float catchUpDistance = Mathf.Max(0f, targetDistance - m_maxApproachDistance);
                SetSplinePosition(catchUpDistance / m_splineLength);
            }
        }

        m_approachTargetDistance = targetDistance;
        m_approachingStopPointFlag = true;
    }

    // 曲がり角の停止地点までステップ移動で徐々に迫る更新処理
    private void UpdateApproachMovement()
    {
        if (m_targetSpline == null || m_splineLength <= 0f)
        {
            m_approachingStopPointFlag = false;
            return;
        }

        if (m_distanceTraveled >= m_approachTargetDistance - SPLINE_END_EPSILON)
        {
            m_approachingStopPointFlag = false;
            ResetStepMovement();
            return;
        }

        m_moveSpeed = Mathf.Max(0.1f, m_approachMoveSpeed);
        bool wasMovingFlag = m_stepMovingFlag;

        if (m_stepMoveDuration > 0f)
        {
            UpdateStepMovement();
        }
        else
        {
            base.UpdateMovement();
        }

        // 目標地点に到達したらオーバーシュートを防いでピタッと停止
        if (m_distanceTraveled >= m_approachTargetDistance - SPLINE_END_EPSILON)
        {
            SetSplinePosition(m_approachTargetDistance / m_splineLength);

            // ステップ移動途中で到達した場合は到達停止の砂煙・シェイクを1回発生させる
            if (wasMovingFlag && m_stepMovingFlag)
            {
                SpawnDustParticle(m_stepDustParticlePrefab, m_stepDustSpawnOffset);
                TriggerStepStopCameraShake();
            }

            m_approachingStopPointFlag = false;
            ResetStepMovement();
        }
    }

    // 重みのある一定間隔の移動→停止処理
    private void UpdateStepMovement()
    {
        if (!m_stepStartedFlag)
        {
            m_stepStartedFlag = true;
            m_stepMovingFlag = true;
            m_stepPhaseElapsedTime = 0f;
            SpawnDustParticle(m_stepDustParticlePrefab, m_stepDustSpawnOffset);
        }

        m_stepPhaseElapsedTime += Time.deltaTime;

        if (m_stepMovingFlag)
        {
            float stepNormalizedTime = Mathf.Clamp01(m_stepPhaseElapsedTime / m_stepMoveDuration);
            float easeMultiplier = EvaluateStepEase(stepNormalizedTime);
            m_moveSpeed *= m_stepSpeedMultiplier * easeMultiplier;

            // 基底クラスの移動処理
            base.UpdateMovement();

            if (m_stepPhaseElapsedTime >= m_stepMoveDuration)
            {
                m_stepMovingFlag = false;
                m_stepPhaseElapsedTime = 0f;

                // 停止時の砂煙パーティクル生成と距離連動カメラシェイク
                SpawnDustParticle(m_stepDustParticlePrefab, m_stepDustSpawnOffset);
                TriggerStepStopCameraShake();
            }
        }
        else
        {
            if (m_stepPhaseElapsedTime >= m_stepStopDuration)
            {
                m_stepMovingFlag = true;
                m_stepPhaseElapsedTime = 0f;

                // 進行再開時の砂煙パーティクル生成
                SpawnDustParticle(m_stepDustParticlePrefab, m_stepDustSpawnOffset);
            }
        }
    }

    // ステップ停止時の距離連動カメラシェイクを実行
    private void TriggerStepStopCameraShake()
    {
        float distanceRate = CalculateDistanceShakeMultiplier();
        float scaledDuration = m_stepStopShakeDuration * Mathf.Lerp(0.55f, 1f, distanceRate);
        TriggerCameraShake(scaledDuration, m_stepStopShakeIntensity * distanceRate);
    }

    // プレイヤーとの距離に応じたカメラシェイク倍率を算出
    private float CalculateDistanceShakeMultiplier()
    {
        if (!m_useDistanceScaledShakeFlag)
        {
            return 1f;
        }

        Transform referenceTarget = m_playerPosition;
        if (referenceTarget == null && Camera.main != null)
        {
            referenceTarget = Camera.main.transform;
        }

        if (referenceTarget == null)
        {
            return 1f;
        }

        float minRate = Mathf.Clamp01(m_minDistanceShakeRate);
        float distance = Vector3.Distance(transform.position, referenceTarget.position);
        float distanceSpan = m_shakeFarDistance - m_shakeNearDistance;
        if (distanceSpan <= 0.0001f)
        {
            return distance <= m_shakeNearDistance ? 1f : minRate;
        }

        float normalizedDistance = Mathf.Clamp01((distance - m_shakeNearDistance) / distanceSpan);
        float falloffWeight = (m_shakeDistanceFalloffCurve != null && m_shakeDistanceFalloffCurve.length > 0)
            ? Mathf.Clamp01(m_shakeDistanceFalloffCurve.Evaluate(normalizedDistance))
            : (1f - normalizedDistance);

        return Mathf.Lerp(minRate, 1f, falloffWeight);
    }

    // ステップ移動の状態をリセット
    private void ResetStepMovement()
    {
        m_stepMovingFlag = true;
        m_stepPhaseElapsedTime = 0f;
        m_stepStartedFlag = false;
    }

    // ステップ移動の加減速カーブを評価
    private float EvaluateStepEase(float normalizedTime)
    {
        if (m_stepMoveEaseCurve == null || m_stepMoveEaseCurve.length == 0)
        {
            return 1f;
        }

        return Mathf.Max(0f, m_stepMoveEaseCurve.Evaluate(normalizedTime));
    }

    // 最終突進時の壁激突（スプライン終端到達）判定
    private void CheckWallCrash()
    {
        if (!m_lastChargeFlag || m_crashedFlag || m_isClosedSplineFlag)
        {
            return;
        }

        if (m_splineLength > 0f && m_distanceTraveled >= m_splineLength - SPLINE_END_EPSILON)
        {
            OnCrashIntoWall();
        }
    }

    // 壁へ激突したときの演出処理
    private void OnCrashIntoWall()
    {
        m_crashedFlag = true;
        m_battleEndFlag = true;

        TriggerCameraShake(m_crashShakeDuration, m_crashShakeIntensity);
        TriggerCrashCameraImpact();
        SpawnDustParticle(m_crashDustParticlePrefab, m_crashDustSpawnOffset);
    }

    // 壁激突時のFOVパルスおよびカメラキック演出を実行
    private void TriggerCrashCameraImpact()
    {
        if (CameraManager.Instance == null)
        {
            return;
        }

        if (m_crashFovPulseDuration > 0f && m_crashFovPulseMax > 0f)
        {
            CameraManager.Instance.ChangeCameraFOV010(m_crashFovPulseDuration, m_crashFovPulseMax);
        }

        if (m_crashKickDuration > 0f && m_crashKickAngle != Vector3.zero)
        {
            CameraManager.Instance.KickCameraRotation(m_crashKickAngle, m_crashKickDuration);
        }
    }

    // Assets/Hamada/Scripts/Camera/CameraShake を使用して画面シェイクを実行
    private void TriggerCameraShake(float duration, float intensity)
    {
        if (duration <= 0f || intensity <= 0f)
        {
            return;
        }

        CameraShake cameraShake = ResolveActiveCameraShake();
        if (cameraShake != null)
        {
            cameraShake.ShakeCamera(intensity, duration);
        }
    }

    // Assets/Hamada/Scripts/Camera/CameraShake を使用して方向別画面シェイクを実行
    private void TriggerCameraVHShake(float duration, float horizontalIntensity, float verticalIntensity, float forwardIntensity)
    {
        if (duration <= 0f)
        {
            return;
        }

        if (horizontalIntensity <= 0f && verticalIntensity <= 0f && forwardIntensity <= 0f)
        {
            return;
        }

        CameraShake cameraShake = ResolveActiveCameraShake();
        if (cameraShake != null)
        {
            cameraShake.VHShake(duration, horizontalIntensity, verticalIntensity, forwardIntensity);
        }
    }

    // Assets/Hamada/Scripts/Camera/CameraShake を使用して瞬間キック回転を実行
    private void TriggerCameraKick(Vector3 targetAngle, float duration)
    {
        if (duration <= 0f || targetAngle == Vector3.zero)
        {
            return;
        }

        CameraShake cameraShake = ResolveActiveCameraShake();
        if (cameraShake != null)
        {
            cameraShake.KickRotation(targetAngle, duration);
        }
    }

    // 現在アクティブなカメラに付いている CameraShake を取得
    private CameraShake ResolveActiveCameraShake()
    {
        if (CameraManager.Instance != null)
        {
            var currentCamera = CameraManager.Instance.GetCurrentCamera().GetCamera();
            if (currentCamera != null)
            {
                CameraShake currentShake = currentCamera.GetComponent<CameraShake>();
                if (currentShake != null)
                {
                    return currentShake;
                }
            }

            var battleCamera = CameraManager.Instance.GetCameraByName("BattleCamera").GetCamera();
            if (battleCamera != null)
            {
                CameraShake battleShake = battleCamera.GetComponent<CameraShake>();
                if (battleShake != null)
                {
                    return battleShake;
                }
            }

            var fpsCamera = CameraManager.Instance.GetCameraByName("FPSCamera").GetCamera();
            if (fpsCamera != null)
            {
                CameraShake fpsShake = fpsCamera.GetComponent<CameraShake>();
                if (fpsShake != null)
                {
                    return fpsShake;
                }
            }
        }

        if (m_cachedCameraShake == null)
        {
            m_cachedCameraShake = FindFirstObjectByType<CameraShake>();
        }

        return m_cachedCameraShake;
    }

    // 砂煙パーティクルを生成
    private void SpawnDustParticle(GameObject particlePrefab, Vector3 localOffset)
    {
        if (particlePrefab == null)
        {
            return;
        }

        Vector3 spawnPosition = transform.TransformPoint(localOffset);
        GameObject particleObject = Instantiate(particlePrefab, spawnPosition, transform.rotation);

        ParticleSystem[] particleSystems = particleObject.GetComponentsInChildren<ParticleSystem>();
        foreach (ParticleSystem particleSystem in particleSystems)
        {
            if (!particleSystem.isPlaying)
            {
                particleSystem.Play();
            }
        }

        if (m_particleDestroyDelay > 0f)
        {
            Destroy(particleObject, m_particleDestroyDelay);
        }
    }


    // 移動速度の更新
    private void UpdateMoveSpeed()
    {
        m_speedElapsedTime += Time.deltaTime;

        float normalizedTime = 1f;

        if (m_speedRampDuration > 0f)
        {
            normalizedTime = Mathf.Clamp01(m_speedElapsedTime / m_speedRampDuration);
        }

        float graphSpeed = EvaluateSpeed(normalizedTime);

        m_moveSpeed = graphSpeed * m_damageSpeedMultiplier;
    }


    // 速度グラフの評価
    private float EvaluateSpeed(float normalizedTime)
    {
        if (m_speedCurve == null || m_speedCurve.length == 0)
        {
            return 1f;
        }

        return Mathf.Max(0f, m_speedCurve.Evaluate(normalizedTime));
    }


    // 攻撃を受けたときに呼び出す
    public void ApplyDamageSlow()
    {
        m_damageSpeedMultiplier *= m_damageSpeedRate;

        m_damageSpeedMultiplier = Mathf.Max(m_damageSpeedMultiplier, m_minSpeedRate);

        float normalizedTime = 1f;

        if (m_speedRampDuration > 0f)
        {
            normalizedTime = Mathf.Clamp01(m_speedElapsedTime / m_speedRampDuration);
        }

        m_moveSpeed =  EvaluateSpeed(normalizedTime) * m_damageSpeedMultiplier;
    }

    // 移動再開コルーチン
    private IEnumerator ResumeMovementCoroutine()
    {
        m_animator.SetBool("bMove", false);

        yield return new WaitForSeconds(m_turnAnimationDelay);

        ActivateAllTargetableObjects();

        m_animator.SetBool("bMove", true);
    }


    // 移動速度を初期状態に戻す
    private void ResetMoveSpeed()
    {
        m_speedElapsedTime = 0f;
        m_damageSpeedMultiplier = 1f;

        // グラフの最初の速度に戻す
        m_moveSpeed = EvaluateSpeed(0f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if(m_battleEndFlag || !m_battleStartFlag)
        {
            return;
        }

        CartController cartController = other.GetComponent<CartController>();

        if (cartController != null)
        {
            StartCoroutine(AttackCoroutine(cartController));
        }

    }


    // 攻撃のコルーチン
    public IEnumerator AttackCoroutine(CartController cartController)
    {
        // TargetableObject全てを非アクティブにする
        DeactivateAllTargetableObjects();

        // お互いに移動を止める
        cartController.SetSpeed(0f);
        m_isAttackingFlag = true;
        ResetStepMovement();

        // 攻撃アニメーション
        m_animator.SetTrigger("tAttack");

        // 右手→左手の振り下ろしタイミングに合わせたカメラシェイクを開始
        StopAttackImpactCoroutine();
        m_attackImpactCoroutine = StartCoroutine(AttackImpactEffectCoroutine());

        // 攻撃終了後、プレイヤーの移動を再開するまでの待機
        yield return new WaitForSeconds(m_attackToPlayerMoveDelay);

        // プレイヤーの移動を再開
        cartController.SetSpeed(m_playerMoveSpeed);

        // プレイヤーの移動再開後、自身の移動を再開するまでの待機
        yield return new WaitForSeconds(m_playerMoveToSelfMoveDelay);

        // 自身の移動速度を初期状態に戻す
        ResetMoveSpeed();

        // 自身の移動を再開
        m_isAttackingFlag = false;

        m_speedRampDuration = m_resumeSpeedRampDuration;

        // TargetableObject全てをアクティブにする
        ActivateAllTargetableObjects();
    }

    // 右手→左手の振り下ろしに合わせたインパクト演出コルーチン
    private IEnumerator AttackImpactEffectCoroutine()
    {
        float firstDelay = Mathf.Max(0f, m_firstAttackImpactDelay);
        float secondDelay = Mathf.Max(0f, m_secondAttackImpactDelay);

        if (firstDelay <= secondDelay)
        {
            if (firstDelay > 0f)
            {
                yield return new WaitForSeconds(firstDelay);
            }

            if (m_battleEndFlag)
            {
                m_attackImpactCoroutine = null;
                yield break;
            }

            PlayFirstAttackImpact();

            float interval = secondDelay - firstDelay;
            if (interval > 0f)
            {
                yield return new WaitForSeconds(interval);
            }

            if (m_battleEndFlag)
            {
                m_attackImpactCoroutine = null;
                yield break;
            }

            PlaySecondAttackImpact();
        }
        else
        {
            if (secondDelay > 0f)
            {
                yield return new WaitForSeconds(secondDelay);
            }

            if (m_battleEndFlag)
            {
                m_attackImpactCoroutine = null;
                yield break;
            }

            PlaySecondAttackImpact();

            float interval = firstDelay - secondDelay;
            if (interval > 0f)
            {
                yield return new WaitForSeconds(interval);
            }

            if (m_battleEndFlag)
            {
                m_attackImpactCoroutine = null;
                yield break;
            }

            PlayFirstAttackImpact();
        }

        m_attackImpactCoroutine = null;
    }

    // 1撃目（右手振り下ろし）のインパクト演出
    private void PlayFirstAttackImpact()
    {
        TriggerCameraVHShake(
            m_firstAttackShakeDuration,
            m_firstAttackShakeHorizontal,
            m_firstAttackShakeVertical,
            m_firstAttackShakeForward
        );
        TriggerCameraKick(m_firstAttackKickAngle, m_firstAttackKickDuration);
        //SpawnDustParticle(m_attackImpactParticlePrefab, m_firstAttackParticleOffset);

        PlayerController.Instance.TakeDamage(1);
    }

    // 2撃目（左手振り下ろし）のインパクト演出
    private void PlaySecondAttackImpact()
    {
        TriggerCameraVHShake(
            m_secondAttackShakeDuration,
            m_secondAttackShakeHorizontal,
            m_secondAttackShakeVertical,
            m_secondAttackShakeForward
        );
        TriggerCameraKick(m_secondAttackKickAngle, m_secondAttackKickDuration);
        //SpawnDustParticle(m_attackImpactParticlePrefab, m_secondAttackParticleOffset);

        PlayerController.Instance.TakeDamage(1);
    }

    // 実行中の攻撃インパクト演出コルーチンを停止
    private void StopAttackImpactCoroutine()
    {
        if (m_attackImpactCoroutine != null)
        {
            StopCoroutine(m_attackImpactCoroutine);
            m_attackImpactCoroutine = null;
        }
    }


    // TargetableObject全てをアクティブにする
    public void ActivateAllTargetableObjects()
    {
        foreach (var targetable in m_targetableObjects)
        {
            targetable.SetTargetable(true);
        }
    }

    // TargetableObject全てを非アクティブにする
    public void DeactivateAllTargetableObjects()
    {
        foreach (var targetable in m_targetableObjects)
        {
            targetable.SetTargetable(false);
        }
    }
}
