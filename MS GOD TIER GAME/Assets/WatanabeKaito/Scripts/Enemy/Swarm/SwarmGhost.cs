using System.Collections;
using TeamToon;
using UnityEngine;
using UnityEngine.InputSystem;

public class SwarmGhost : MonoBehaviour
{
    [Header("カメラを向く高さの補正")]
    [SerializeField] private float m_cameraHeightOffset = 1.5f;

    [Header("毎フレームプレイヤーに向く角度")]
    [SerializeField] private float m_turnSpeed = 60f;

    [SerializeField]
    private string[] m_chargeStates =
    {
        "Charge1",
        "Charge2",
        "Charge3",
        "Charge4"
    };

    [Header("待ち時間（秒）")]
    [SerializeField] private float m_minDelay = 0f;
    [SerializeField] private float m_maxDelay = 4f;

    [Header("移動設定")]
    [SerializeField] private float m_moveSpeed = 5f;

    [Tooltip("カメラの位置を通り過ぎる距離")]
    [SerializeField] private float m_passDistance = 3f;

    [Header("帰還設定")]
    [Tooltip("元の位置まで戻る時間")]
    [SerializeField] private float m_returnDuration = 1.5f;

    [Tooltip("帰還時の弧の大きさ")]
    [SerializeField] private float m_returnArcHeight = 3f;

    [Header("帰還中のアニメーション速度")]
    [SerializeField] private float m_returnAnimationSpeed = 0.5f;

    [Header("縮小にかかる時間（秒）")]
    [SerializeField] private float m_shrinkDuration = 2.0f;

    [Header("パーティクル")]
    [SerializeField] private GameObject m_deathParticle;

    [Header("モデル単位のマテリアルブレンド")]
    [SerializeField] private TeamToonMaterialBlend m_toonMaterialBlend;

    [Header("定位置到着後のフヨフヨ浮遊設定")]
    [SerializeField] private bool m_enableResidentHoverFlag = true;
    [SerializeField] private float m_residentHoverAmplitudeY = 0.14f;
    [SerializeField] private float m_residentHoverAmplitudeX = 0.06f;
    [SerializeField] private float m_residentHoverSpeedMin = 1.4f;
    [SerializeField] private float m_residentHoverSpeedMax = 2.4f;
    [SerializeField] private float m_residentSettleTurnSpeed = 120f;



    private Transform m_target; // プレイヤーのTransformを保持する変数

    private float m_defaultAnimatorSpeed = 1f; // Animatorの初期再生速度
    private GameObject m_spawnedDeathParticle;  // 生成されたパーティクルの参照

    private Coroutine m_shrinkCoroutine;    // 縮小コルーチンの参照
    private Coroutine m_chargeCoroutine;    // 突撃コルーチンの参照
    private Coroutine m_returnCoroutine;    // 帰還コルーチンの参照
    private Coroutine m_emergeCoroutine;    // 湧き出し移動コルーチンの参照
    private Coroutine m_disperseCoroutine;  // 退散移動コルーチンの参照
    private Coroutine m_materialBlendCoroutine; // マテリアルブレンドコルーチンの参照

    private Animator m_animator;    // Animatorの参照

    private bool m_isDying = false; // 死亡中かどうかのフラグ

    private Vector3 m_initialPosition; // 初期位置を保存
    private Vector3 m_originalScale = Vector3.one; // 初期スケールを保存

    private bool m_isChargingFlag = false; // 突撃中フラグ

    private bool m_turnToPlayerFlag = true; // プレイヤーの方向を向くフラグ

    private bool m_emergeMoveFlag = false; // 湧き出し移動中フラグ

    private bool m_disperseFlag = false; // 退散中フラグ

    private bool m_residentHoverActiveFlag = false; // 定位置フヨフヨ浮遊中フラグ

    private float m_residentHoverTime = 0f; // 浮遊経過時間

    private float m_residentHoverPhase = 0f; // 浮遊位相オフセット

    private float m_residentHoverSpeed = 1.8f; // 個体ごとの浮遊角速度

    private Quaternion m_residentIdleFacingRotation = Quaternion.identity; // 定位置到着後の自然な向き

    private SwarmGhostManager m_swarmGhostManager;  // 群れお化けマネージャーの参照

    private bool m_hasNotifiedTargetArrivalFlag = false;// ターゲット到達を通知したか

    private void Awake()
    {
        m_initialPosition = transform.position;
        m_originalScale = transform.localScale;

        m_animator = GetComponentInChildren<Animator>();

        if (Camera.main != null)
        {
            m_target = Camera.main.transform;
        }

        if (m_animator != null)
        {
            m_defaultAnimatorSpeed = m_animator.speed;
        }

        TurnToPlayerImmediately();
    }

    private void Update()
    {
        //// Eキーで突撃
        //if (Keyboard.current != null &&
        //    Keyboard.current.eKey.wasPressedThisFrame)
        //{
        //    StartCharge();
        //}

        if (!m_isChargingFlag && !m_emergeMoveFlag && !m_disperseFlag && !m_isDying)
        {
            if (m_residentHoverActiveFlag)
            {
                m_residentHoverTime += Time.deltaTime;
                // 到着直後の位置ワープ・カクツキを防ぐため 0→1 へ滑らかに浮遊振幅を立ち上げる
                float hoverFadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(m_residentHoverTime / 0.65f));
                float angle = m_residentHoverTime * m_residentHoverSpeed + m_residentHoverPhase;
                float offsetY = Mathf.Sin(angle) * m_residentHoverAmplitudeY * hoverFadeIn;
                float offsetX = Mathf.Cos(angle * 0.7f + m_residentHoverPhase) * m_residentHoverAmplitudeX * hoverFadeIn;
                transform.position = m_initialPosition + new Vector3(offsetX, offsetY, 0f);

                if (!m_turnToPlayerFlag)
                {
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation,
                        m_residentIdleFacingRotation,
                        m_residentSettleTurnSpeed * Time.deltaTime);
                }
            }

            if (m_turnToPlayerFlag)
            {
                TurnToPlayer();
            }
        }
    }

    // プレイヤーの方向へ即座に向く
    private void TurnToPlayerImmediately()
    {
        if (m_target == null)
        {
            return;
        }

        Vector3 playerPosition = m_target.position;

        // プレイヤーの狙う位置を調整
        playerPosition.y -= m_cameraHeightOffset;

        Vector3 direction = playerPosition - transform.position;

        // 方向ベクトルがほぼゼロなら回転しない
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        // プレイヤーの方向へ即座に回転
        transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }

    // プレイヤーの方向を向く
    private void TurnToPlayer()
    {
        if (m_target == null)
        {
            return;
        }

        Vector3 playerPosition = m_target.position;

        // プレイヤーの狙う位置を調整
        playerPosition.y -= m_cameraHeightOffset;

        Vector3 direction = playerPosition - transform.position;

        // 方向ベクトルがほぼゼロなら回転しない
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        // プレイヤーの方向を向く回転
        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);

        // 毎フレーム少しずつ回転する
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            m_turnSpeed * Time.deltaTime
        );
    }

    // プレイヤー方向を向き終えているか判定する（TurnToPlayer と同一基準）
    public bool IsFacingPlayer(float angleThresholdDeg = 2.0f)
    {
        if (m_target == null)
        {
            return true;
        }

        Vector3 playerPosition = m_target.position;
        playerPosition.y -= m_cameraHeightOffset;

        Vector3 direction = playerPosition - transform.position;
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return true;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        return Quaternion.Angle(transform.rotation, targetRotation) <= angleThresholdDeg;
    }

    // 突撃を開始する
    public void StartCharge()
    {
        // 死亡中・湧き出し中・退散中や突撃中の重複呼び出しを防ぐ
        if (m_isDying || m_emergeMoveFlag || m_disperseFlag || m_chargeCoroutine != null)
        {
            return;
        }

        m_residentHoverActiveFlag = false;

        if (m_animator == null ||
            m_target == null ||
            m_chargeStates == null ||
            m_chargeStates.Length == 0 ||
            m_moveSpeed <= 0f)
        {
            return;
        }

        m_chargeCoroutine = StartCoroutine(ChargeRoutine());
    }

    // ステルス待機用に可視状態・向き追従・待機アニメ位相を設定する
    public void ConfigureStealthIdle(bool immediateVisibleFlag, bool turnToPlayerFlag, float normalizedIdleTime)
    {
        m_turnToPlayerFlag = turnToPlayerFlag;

        if (m_toonMaterialBlend != null && m_toonMaterialBlend.isActiveAndEnabled)
        {
            if (immediateVisibleFlag)
            {
                m_toonMaterialBlend.blend = 0f;
            }
            else
            {
                StartMaterialBlend();
            }
        }

        if (m_animator != null)
        {
            m_animator.Play("Base Layer.idle", 0, Mathf.Repeat(normalizedIdleTime, 1f));
        }
    }

    // ターゲットへ突撃してカメラを通過後、帰還せずにデストロイする（vs群れオバケ時間切れ用）
    public void StartChargeAndDestroy(
        Transform target,
        float passDistanceOverride,
        float moveSpeedOverride,
        float minDelayOverride,
        float maxDelayOverride,
        System.Action onReachedTarget,
        System.Action onDestroyed)
    {
        if (m_isDying || m_chargeCoroutine != null)
        {
            onDestroyed?.Invoke();
            return;
        }

        if (m_emergeCoroutine != null)
        {
            StopCoroutine(m_emergeCoroutine);
            m_emergeCoroutine = null;
        }
        m_emergeMoveFlag = false;

        if (m_disperseCoroutine != null)
        {
            StopCoroutine(m_disperseCoroutine);
            m_disperseCoroutine = null;
        }
        m_disperseFlag = false;
        m_residentHoverActiveFlag = false;

        if (target != null)
        {
            m_target = target;
        }

        if (m_target == null)
        {
            onDestroyed?.Invoke();
            Destroy(gameObject);
            return;
        }

        float resolvedSpeed = moveSpeedOverride > 0f ? moveSpeedOverride : Mathf.Max(0.5f, m_moveSpeed);
        float resolvedPassDistance = passDistanceOverride > 0f ? passDistanceOverride : Mathf.Max(2f, m_passDistance);
        float resolvedMinDelay = Mathf.Max(0f, minDelayOverride);
        float resolvedMaxDelay = Mathf.Max(resolvedMinDelay, maxDelayOverride);

        m_chargeCoroutine = StartCoroutine(
            ChargeAndDestroyRoutine(
                resolvedPassDistance,
                resolvedSpeed,
                resolvedMinDelay,
                resolvedMaxDelay,
                onReachedTarget,
                onDestroyed));
    }

    private IEnumerator ChargeAndDestroyRoutine(
        float passDistance,
        float moveSpeed,
        float minDelay,
        float maxDelay,
        System.Action onReachedTarget,
        System.Action onDestroyed)
    {
        m_isChargingFlag = true;
        m_hasNotifiedTargetArrivalFlag = false;

        // 通常の旋回速度でプレイヤー方向を向き終えるまで待機する
        const float MAX_TURN_WAIT_SECONDS = 4.0f;
        float turnElapsed = 0f;
        while (!IsFacingPlayer() && turnElapsed < MAX_TURN_WAIT_SECONDS)
        {
            if (m_isDying || m_target == null)
            {
                m_isChargingFlag = false;
                m_chargeCoroutine = null;
                onDestroyed?.Invoke();
                yield break;
            }

            TurnToPlayer();
            turnElapsed += Time.deltaTime;
            yield return null;
        }

        // 振り向き完了後の個体ごとの微小遅延
        float delay = Random.Range(minDelay, maxDelay);
        float delayElapsed = 0f;
        while (delayElapsed < delay)
        {
            if (m_isDying || m_target == null)
            {
                m_isChargingFlag = false;
                m_chargeCoroutine = null;
                onDestroyed?.Invoke();
                yield break;
            }

            TurnToPlayer();
            delayElapsed += Time.deltaTime;
            yield return null;
        }

        if (m_isDying || m_target == null)
        {
            m_isChargingFlag = false;
            m_chargeCoroutine = null;
            onDestroyed?.Invoke();
            yield break;
        }

        int chargeStateIndex = -1;
        if (m_animator != null && m_chargeStates != null && m_chargeStates.Length > 0)
        {
            chargeStateIndex = Random.Range(0, m_chargeStates.Length);
            m_animator.speed = m_defaultAnimatorSpeed;
            m_animator.CrossFadeInFixedTime($"Base Layer.{m_chargeStates[chargeStateIndex]}", 0.3f, 0, 0f);
        }

        // ChargeRoutine と同じくアニメーションの再生を 0.5 秒待ってから直進する
        const float PRE_CHARGE_WAIT_SECONDS = 0.5f;
        float waitElapsed = 0f;
        while (waitElapsed < PRE_CHARGE_WAIT_SECONDS)
        {
            if (m_isDying || m_target == null)
            {
                m_isChargingFlag = false;
                m_chargeCoroutine = null;
                onDestroyed?.Invoke();
                yield break;
            }

            TurnToPlayer();
            waitElapsed += Time.deltaTime;
            yield return null;
        }

        if (m_isDying || m_target == null)
        {
            m_isChargingFlag = false;
            m_chargeCoroutine = null;
            onDestroyed?.Invoke();
            yield break;
        }

        Vector3 targetPosition = m_target.position;
        Vector3 direction = targetPosition - transform.position;
        if (direction.sqrMagnitude > 0.0001f)
        {
            direction.Normalize();
        }
        else
        {
            direction = transform.forward;
        }

        // ChargeRoutine と同様に直進時の強制 LookRotation 上書きは行わず TurnToPlayer() の姿勢を維持する
        Vector3 passPosition = targetPosition + direction * passDistance;

        while (Vector3.Distance(transform.position, passPosition) > 0.05f)
        {
            if (m_isDying)
            {
                m_isChargingFlag = false;
                m_chargeCoroutine = null;
                onDestroyed?.Invoke();
                yield break;
            }

            KeepChargeAnimationAlive(ref chargeStateIndex);

            Vector3 currentPosition = transform.position;
            Vector3 nextPosition = Vector3.MoveTowards(
                currentPosition,
                passPosition,
                moveSpeed * Time.deltaTime);

            transform.position = nextPosition;

            if (!m_hasNotifiedTargetArrivalFlag &&
                HasCrossedTarget(currentPosition, nextPosition, targetPosition, direction))
            {
                m_hasNotifiedTargetArrivalFlag = true;
                onReachedTarget?.Invoke();
            }

            yield return null;
        }

        m_isChargingFlag = false;
        m_chargeCoroutine = null;
        onDestroyed?.Invoke();
        Destroy(gameObject);
    }

    // 左右の廊下（視界外）から正面視界内へ大きく回り込んでプレイヤーへ突撃し、カメラ外でデストロイする
    public void StartCurvedCorridorChargeAndDestroy(
        Transform target,
        Vector3 visibleConvergePoint,
        float passDistanceOverride,
        float moveSpeedOverride,
        float startDelay,
        System.Action onReachedTarget,
        System.Action onDestroyed)
    {
        if (m_isDying || m_chargeCoroutine != null)
        {
            onDestroyed?.Invoke();
            return;
        }

        if (m_emergeCoroutine != null)
        {
            StopCoroutine(m_emergeCoroutine);
            m_emergeCoroutine = null;
        }
        m_emergeMoveFlag = false;

        if (m_disperseCoroutine != null)
        {
            StopCoroutine(m_disperseCoroutine);
            m_disperseCoroutine = null;
        }
        m_disperseFlag = false;
        m_residentHoverActiveFlag = false;

        if (target != null)
        {
            m_target = target;
        }

        if (m_target == null)
        {
            onDestroyed?.Invoke();
            Destroy(gameObject);
            return;
        }

        float resolvedSpeed = moveSpeedOverride > 0f ? moveSpeedOverride : Mathf.Max(5.5f, m_moveSpeed * 2.0f);
        float resolvedPassDistance = passDistanceOverride > 0f ? passDistanceOverride : Mathf.Max(2.5f, m_passDistance);

        m_chargeCoroutine = StartCoroutine(CurvedCorridorChargeRoutine(
            visibleConvergePoint,
            resolvedPassDistance,
            resolvedSpeed,
            Mathf.Max(0f, startDelay),
            onReachedTarget,
            onDestroyed));
    }

    private IEnumerator CurvedCorridorChargeRoutine(
        Vector3 visibleConvergePoint,
        float passDistance,
        float moveSpeed,
        float startDelay,
        System.Action onReachedTarget,
        System.Action onDestroyed)
    {
        m_isChargingFlag = true;
        m_hasNotifiedTargetArrivalFlag = false;

        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        if (m_isDying || m_target == null)
        {
            m_isChargingFlag = false;
            m_chargeCoroutine = null;
            onDestroyed?.Invoke();
            yield break;
        }

        // フェーズ1: 廊下の奥からプレイヤー正面の視界内ポイントへ弧を描いて飛び出す
        Vector3 startPos = transform.position;
        Vector3 swoopControl = Vector3.Lerp(startPos, visibleConvergePoint, 0.5f) + Vector3.up * Random.Range(0.2f, 0.9f);
        float swoopDistance = Vector3.Distance(startPos, swoopControl) + Vector3.Distance(swoopControl, visibleConvergePoint);
        float swoopDuration = Mathf.Clamp(swoopDistance / Mathf.Max(1.0f, moveSpeed), 0.35f, 1.8f);

        // 廊下の奥からカメラ通過まで突撃アニメーション（move_*）のみで途切れなく突撃する
        int chargeStateIndex = -1;
        if (m_animator != null && m_chargeStates != null && m_chargeStates.Length > 0)
        {
            chargeStateIndex = Random.Range(0, m_chargeStates.Length);
            float estimatedDashDistance = Vector3.Distance(visibleConvergePoint, m_target.position) + passDistance;
            float estimatedTotalDuration = swoopDuration + estimatedDashDistance / Mathf.Max(1.0f, moveSpeed * 1.15f);
            // 2.033s の突撃クリップが移動途中で終わらないよう少しゆったり再生し、終端手前では別突撃ステートへ滑らかにつなぐ
            float pacedSpeed = Mathf.Clamp(1.85f / Mathf.Max(0.8f, estimatedTotalDuration), 0.72f, 1.0f);
            m_animator.speed = m_defaultAnimatorSpeed * pacedSpeed;
            m_animator.Play($"Base Layer.{m_chargeStates[chargeStateIndex]}", 0, 0.15f);
        }

        float elapsed = 0f;
        Vector3 prevPos = startPos;
        while (elapsed < swoopDuration)
        {
            if (m_isDying || m_target == null)
            {
                m_isChargingFlag = false;
                m_chargeCoroutine = null;
                onDestroyed?.Invoke();
                yield break;
            }

            KeepChargeAnimationAlive(ref chargeStateIndex);

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / swoopDuration);
            float oneMinusT = 1f - t;
            Vector3 nextPos =
                (oneMinusT * oneMinusT) * startPos +
                (2f * oneMinusT * t) * swoopControl +
                (t * t) * visibleConvergePoint;

            transform.position = nextPos;

            Vector3 vel = nextPos - prevPos;
            if (vel.sqrMagnitude > 0.000001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(vel.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, 540f * Time.deltaTime);
            }
            prevPos = nextPos;

            yield return null;
        }

        transform.position = visibleConvergePoint;

        // フェーズ2: 突撃アニメーションのまま視界内からカメラ正面へ向かって一気に突進し、通過後にデストロイ
        Vector3 targetPosition = m_target.position;
        Vector3 direction = targetPosition - transform.position;
        if (direction.sqrMagnitude > 0.0001f)
        {
            direction.Normalize();
        }
        else
        {
            direction = transform.forward;
        }

        Vector3 passPosition = targetPosition + direction * passDistance;
        float dashSpeed = moveSpeed * 1.15f;

        while (Vector3.Distance(transform.position, passPosition) > 0.05f)
        {
            if (m_isDying)
            {
                m_isChargingFlag = false;
                m_chargeCoroutine = null;
                onDestroyed?.Invoke();
                yield break;
            }

            KeepChargeAnimationAlive(ref chargeStateIndex);

            Vector3 currentPosition = transform.position;
            Vector3 nextPosition = Vector3.MoveTowards(
                currentPosition,
                passPosition,
                dashSpeed * Time.deltaTime);

            transform.position = nextPosition;

            Quaternion chargeRot = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, chargeRot, 540f * Time.deltaTime);

            if (!m_hasNotifiedTargetArrivalFlag &&
                HasCrossedTarget(currentPosition, nextPosition, targetPosition, direction))
            {
                m_hasNotifiedTargetArrivalFlag = true;
                onReachedTarget?.Invoke();
            }

            yield return null;
        }

        m_isChargingFlag = false;
        m_chargeCoroutine = null;
        onDestroyed?.Invoke();
        Destroy(gameObject);
    }

    // 突撃から帰還までの処理
    private IEnumerator ChargeRoutine()
    {
        m_isChargingFlag = true;

        // ターゲット到達通知フラグをリセット
        m_hasNotifiedTargetArrivalFlag = false;

        // 待ち時間とアニメーションをランダムに選ぶ
        float delay = Random.Range(m_minDelay, m_maxDelay);
        int index = Random.Range(0, m_chargeStates.Length);

        yield return new WaitForSeconds(delay);

        if (m_isDying || m_target == null)
        {
            m_chargeCoroutine = null;
            yield break;
        }

        // ターゲットの位置を取得
        Vector3 targetPosition = m_target.position;

        // お化けからターゲットに向かう方向
        Vector3 direction = targetPosition - transform.position;

        if (direction.sqrMagnitude > 0.0001f)
        {
            direction.Normalize();
        }
        else
        {
            direction = transform.forward;
        }

        // ターゲットを通り過ぎた位置
        Vector3 passPosition = targetPosition + direction * m_passDistance;

        // 突撃アニメーションを再生
        m_animator.CrossFadeInFixedTime(
            $"Base Layer.{m_chargeStates[index]}",
            0.3f,
            0,
            0f
        );

        // アニメーションの再生を少し待つ
        yield return new WaitForSeconds(0.5f);

        if (m_isDying)
        {
            m_chargeCoroutine = null;
            yield break;
        }

        // ターゲットを通り過ぎるまで直線移動
        while (Vector3.Distance(transform.position, passPosition) > 0.01f)
        {
            if (m_isDying)
            {
                m_chargeCoroutine = null;
                yield break;
            }

            Vector3 currentPosition = transform.position;

            Vector3 nextPosition = Vector3.MoveTowards(
                currentPosition,
                passPosition,
                m_moveSpeed * Time.deltaTime
            );

            transform.position = nextPosition;

            // ターゲットを通過したか判定
            if (!m_hasNotifiedTargetArrivalFlag &&
                HasCrossedTarget(currentPosition, nextPosition, targetPosition, direction))
            {
                m_hasNotifiedTargetArrivalFlag = true;

                if (m_swarmGhostManager != null)
                {
                    m_swarmGhostManager.OnSwarmGhostReachedTarget();
                }
            }

            yield return null;
        }

        // 通過地点に正確に合わせる
        transform.position = passPosition;

        // 帰還開始時にアニメーション速度を変更
        m_animator.speed = m_returnAnimationSpeed;

        // 選択したアニメーションに応じた方向へ帰還
        m_returnCoroutine = StartCoroutine(ReturnToInitialPositionCoroutine(passPosition, m_initialPosition, index));

        yield return m_returnCoroutine;

        m_returnCoroutine = null;

        // 死亡していなければ速度を戻してIdleへ移行
        if (!m_isDying && m_animator != null)
        {
            m_animator.speed = m_defaultAnimatorSpeed;

            m_animator.CrossFadeInFixedTime(
                "Base Layer.idle",
                0.6f,
                0,
                0f
            );
        }

        m_chargeCoroutine = null;
    }

    // 放物線を描きながら一回転して元の位置に戻る
    private IEnumerator ReturnToInitialPositionCoroutine(Vector3 startPosition, Vector3 targetPosition, int chargeIndex)
    {
        if (m_returnDuration <= 0f)
        {
            transform.position = targetPosition;
            yield break;
        }

        // アニメーションに応じた帰還方向
        Vector3 arcDirection = GetReturnArcDirection(chargeIndex);

        // アニメーションに応じた回転軸と回転方向
        GetReturnRotationSettings(chargeIndex, out Vector3 rotationAxis, out float rotationSign);

        // 回転開始時の向きを保存
        Quaternion startRotation = transform.rotation;

        float elapsedTime = 0f;

        while (elapsedTime < m_returnDuration)
        {
            if (m_isDying)
            {
                yield break;
            }

            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(elapsedTime / m_returnDuration);

            // 移動を滑らかにするイージング
            float easedT = Easing.EaseInOutSine(t);

            // 始点から終点までの基本位置
            Vector3 position = Vector3.Lerp(
                startPosition,
                targetPosition,
                easedT
            );

            // 放物線の弧を計算
            float arcHeight = 4f * m_returnArcHeight * easedT * (1f - easedT);

            // 指定された方向に放物線を描く
            position += arcDirection * arcHeight;

            transform.position = position;

            // 帰還中に360度、一回転させる
            float rotationAngle = 360f * rotationSign * t;

            transform.rotation = Quaternion.AngleAxis(rotationAngle, rotationAxis) * startRotation;

            yield return null;
        }

        // 最終位置と回転を正確に戻す
        transform.position = targetPosition;
        transform.rotation = startRotation;

        m_isChargingFlag = false;
    }

    // 突撃中かどうかを取得
    public bool GetIsChargingFlag()
    {
        return m_isChargingFlag;
    }

    // アニメーション番号に対応する帰還方向を取得
    private Vector3 GetReturnArcDirection(int chargeIndex)
    {
        // 画面の上下左右をカメラの向きから取得
        Transform viewTransform = null;

        if (Camera.main != null)
        {
            viewTransform = Camera.main.transform;
        }
        else if (m_target != null)
        {
            viewTransform = m_target;
        }

        Vector3 up = Vector3.up;
        Vector3 right = Vector3.right;

        if (viewTransform != null)
        {
            up = viewTransform.up;
            right = viewTransform.right;
        }

        // m_chargeStatesの配列順に帰還方向を設定
        switch (chargeIndex)
        {
            // Charge1：上方向
            case 0:
                return up.normalized;

            // Charge2：下方向
            case 1:
                return -up.normalized;

            // Charge3：右斜め上方向
            case 2:
                return (-right + up).normalized;

            // Charge4：左斜め上方向
            case 3:
                
                return (right + up).normalized;

            // その他：上方向
            default:
                return up.normalized;
        }
    }

    // アニメーションに応じた回転軸と回転方向を取得
    private void GetReturnRotationSettings(int chargeIndex, out Vector3 rotationAxis, out float rotationSign)
    {
        Transform viewTransform = null;

        if (Camera.main != null)
        {
            viewTransform = Camera.main.transform;
        }
        else if (m_target != null)
        {
            viewTransform = m_target;
        }

        Vector3 cameraRight = Vector3.right;
        Vector3 cameraUp = Vector3.up;

        if (viewTransform != null)
        {
            cameraRight = viewTransform.right;
            cameraUp = viewTransform.up;
        }

        switch (chargeIndex)
        {
            // Charge1：上方向の軌道
            case 0:
                rotationAxis = cameraRight;
                rotationSign = 1f;
                break;

            // Charge2：下方向の軌道
            case 1:
                rotationAxis = cameraRight;
                rotationSign = -1f;
                break;

            // Charge3：右斜め上方向の軌道
            case 2:
                rotationAxis = cameraUp;
                rotationSign = 1f;
                break;

            // Charge4：左斜め上方向の軌道
            case 3:
                rotationAxis = cameraUp;
                rotationSign = -1f;
                break;

            default:
                rotationAxis = cameraRight;
                rotationSign = 1f;
                break;
        }

        rotationAxis.Normalize();
    }

    // ターゲットの位置を通過したか判定
    private bool HasCrossedTarget(Vector3 currentPosition, Vector3 nextPosition, Vector3 targetPosition, Vector3 direction)
    {
        float currentDistance = Vector3.Dot(
            currentPosition - targetPosition,
            direction
        );

        float nextDistance = Vector3.Dot(
            nextPosition - targetPosition,
            direction
        );

        // ターゲットの手前から奥に移動した場合
        return currentDistance <= 0f && nextDistance >= 0f;
    }

    public void StartMaterialBlend()
    {
        if (m_toonMaterialBlend == null || !m_toonMaterialBlend.isActiveAndEnabled)
        {
            return;
        }

        float duration = m_toonMaterialBlend.blend > 0.01f
            ? m_toonMaterialBlend.blend
            : Mathf.Max(0.2f, m_shrinkDuration);

        // 透明から元のマテリアルに戻す
        StartMaterialBlend(1f, 0f, duration);
    }

    public void StartMaterialBlend(float startValue, float endValue, float duration)
    {
        if (m_toonMaterialBlend == null || !m_toonMaterialBlend.isActiveAndEnabled)
        {
            return;
        }

        if (m_materialBlendCoroutine != null)
        {
            StopCoroutine(m_materialBlendCoroutine);
        }

        m_materialBlendCoroutine = StartCoroutine(SwitchMaterialBlendWithDurationCoroutine(startValue, endValue, duration));
    }

    // マテリアルブレンドのコルーチン
    public IEnumerator SwitchMaterialBlendCoroutine(float startValue, float endValue)
    {
        if (m_toonMaterialBlend == null || !m_toonMaterialBlend.isActiveAndEnabled)
        {
            yield break;
        }

        float duration = m_toonMaterialBlend.blend > 0.01f
            ? m_toonMaterialBlend.blend
            : Mathf.Max(0.2f, m_shrinkDuration);

        yield return SwitchMaterialBlendWithDurationCoroutine(startValue, endValue, duration);
    }

    private IEnumerator SwitchMaterialBlendWithDurationCoroutine(float startValue, float endValue, float duration)
    {
        if (m_toonMaterialBlend == null || !m_toonMaterialBlend.isActiveAndEnabled)
        {
            m_materialBlendCoroutine = null;
            yield break;
        }

        if (duration <= 0f)
        {
            m_toonMaterialBlend.blend = endValue;
            m_materialBlendCoroutine = null;
            yield break;
        }

        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(elapsedTime / duration);
            float easedT = Easing.EaseInOutSine(t);

            float blendValue = Mathf.Lerp(startValue, endValue, easedT);
            m_toonMaterialBlend.blend = blendValue;

            yield return null;
        }

        m_toonMaterialBlend.blend = endValue;
        m_materialBlendCoroutine = null;
    }

    // 右のタンスから常駐エリア・画面上部へ向かって湧き出す移動を開始する
    public void StartEmergeMove(
        Vector3 startPosition,
        Vector3 controlPosition,
        Vector3 targetPosition,
        float moveDuration,
        bool destroyOnArrivalFlag,
        float fadeOutDuration,
        System.Action<SwarmGhost> onArrivedCallback = null)
    {
        if (m_isDying || m_disperseFlag)
        {
            return;
        }

        if (m_emergeCoroutine != null)
        {
            StopCoroutine(m_emergeCoroutine);
            m_emergeCoroutine = null;
        }

        m_emergeCoroutine = StartCoroutine(EmergeMoveCoroutine(
            startPosition,
            controlPosition,
            targetPosition,
            moveDuration,
            destroyOnArrivalFlag,
            fadeOutDuration,
            onArrivedCallback));
    }

    private IEnumerator EmergeMoveCoroutine(
        Vector3 startPosition,
        Vector3 controlPosition,
        Vector3 targetPosition,
        float moveDuration,
        bool destroyOnArrivalFlag,
        float fadeOutDuration,
        System.Action<SwarmGhost> onArrivedCallback)
    {
        m_emergeMoveFlag = true;
        m_turnToPlayerFlag = false;
        transform.position = startPosition;

        Vector3 startScale = m_originalScale * 0.25f;
        transform.localScale = startScale;

        StartMaterialBlend(1f, 0f, 0.25f);
        PlaySwimAnimationSafe();

        float duration = Mathf.Max(0.05f, moveDuration);
        float elapsed = 0f;
        float swayPhase = Random.Range(0f, Mathf.PI * 2f);
        float swayAmplitude = Random.Range(0.08f, 0.2f);
        float swayFrequency = Random.Range(2.5f, 4.5f);

        Quaternion arrivalFacingRot = ComputeResidentIdleFacingRotation(targetPosition);
        bool idleCrossFadeStartedFlag = false;
        Vector3 previousPosition = startPosition;

        while (elapsed < duration)
        {
            if (m_isDying || m_disperseFlag)
            {
                m_emergeCoroutine = null;
                yield break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easedT = Easing.EaseInOutSine(t);

            // 2次ベジェ曲線でタンスから天井を貫通せず定位置へ直接移動
            float oneMinusT = 1f - easedT;
            Vector3 curvePos =
                (oneMinusT * oneMinusT) * startPosition +
                (2f * oneMinusT * easedT) * controlPosition +
                (easedT * easedT) * targetPosition;

            float sway = Mathf.Sin(elapsed * swayFrequency + swayPhase) * swayAmplitude * (1f - t);
            curvePos.x += sway;
            curvePos.y += Mathf.Cos(elapsed * swayFrequency * 0.8f + swayPhase) * swayAmplitude * 0.5f * (1f - t);

            transform.position = curvePos;

            if (!destroyOnArrivalFlag && t >= 0.78f)
            {
                if (!idleCrossFadeStartedFlag)
                {
                    idleCrossFadeStartedFlag = true;
                    CrossFadeToIdleSmooth(0.45f);
                }

                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    arrivalFacingRot,
                    240f * Time.deltaTime);
            }
            else
            {
                Vector3 velocity = curvePos - previousPosition;
                if (velocity.sqrMagnitude > 0.000001f)
                {
                    Quaternion moveRot = Quaternion.LookRotation(velocity.normalized, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, moveRot, 360f * Time.deltaTime);
                }
            }
            previousPosition = curvePos;

            // 出始めで本来のスケールまで拡大
            float scaleT = Mathf.Clamp01(t / 0.25f);
            transform.localScale = Vector3.Lerp(startScale, m_originalScale, Easing.EaseOutSine(scaleT));

            yield return null;
        }

        transform.position = targetPosition;
        transform.localScale = m_originalScale;
        m_emergeMoveFlag = false;
        m_emergeCoroutine = null;

        if (destroyOnArrivalFlag)
        {
            // 上限到達済みの場合は常駐群れの方へ進んだ後にフェード＆縮小して消滅
            float fadeDuration = Mathf.Max(0.05f, fadeOutDuration);
            StartMaterialBlend(0f, 1f, fadeDuration);

            Vector3 continueDir = (targetPosition - controlPosition);
            if (continueDir.sqrMagnitude <= 0.0001f)
            {
                continueDir = Vector3.up;
            }
            continueDir.Normalize();

            float fadeElapsed = 0f;
            Vector3 fadeStartScale = transform.localScale;
            while (fadeElapsed < fadeDuration)
            {
                if (m_isDying || m_disperseFlag)
                {
                    yield break;
                }

                fadeElapsed += Time.deltaTime;
                float ft = Mathf.Clamp01(fadeElapsed / fadeDuration);
                transform.position += continueDir * (0.8f * Time.deltaTime);
                transform.localScale = Vector3.Lerp(fadeStartScale, Vector3.zero, Easing.EaseInSine(ft));
                yield return null;
            }

            onArrivedCallback?.Invoke(this);
            Destroy(gameObject);
            yield break;
        }

        // 常駐スロットへ合流：到着直前のクロスフェードに続けてスムーズに浮遊開始
        if (!idleCrossFadeStartedFlag)
        {
            CrossFadeToIdleSmooth(0.45f);
        }
        m_initialPosition = targetPosition;
        m_turnToPlayerFlag = false;
        BeginResidentHover(targetPosition, arrivalFacingRot);
        onArrivedCallback?.Invoke(this);
    }

    // 引き出しから部屋の四方へ向かって飛び出し、壁を抜けてから定位置へ移動する（上限到達時は到達後消滅）
    public void StartWallLoopEmergeMove(
        Vector3 startPosition,
        Vector3 burstApexPosition,
        Vector3 wallOuterPosition,
        Vector3 targetPosition,
        float outwardDuration,
        float inwardDuration,
        bool destroyOnArrivalFlag,
        float fadeOutDuration,
        bool turnToPlayerOnArrivalFlag = false,
        System.Action<SwarmGhost> onArrivedCallback = null)
    {
        if (m_isDying || m_disperseFlag)
        {
            return;
        }

        if (m_emergeCoroutine != null)
        {
            StopCoroutine(m_emergeCoroutine);
            m_emergeCoroutine = null;
        }

        m_emergeCoroutine = StartCoroutine(WallLoopEmergeMoveCoroutine(
            startPosition,
            burstApexPosition,
            wallOuterPosition,
            targetPosition,
            outwardDuration,
            inwardDuration,
            destroyOnArrivalFlag,
            fadeOutDuration,
            turnToPlayerOnArrivalFlag,
            onArrivedCallback));
    }

    private IEnumerator WallLoopEmergeMoveCoroutine(
        Vector3 startPosition,
        Vector3 burstApexPosition,
        Vector3 wallOuterPosition,
        Vector3 targetPosition,
        float outwardDuration,
        float inwardDuration,
        bool destroyOnArrivalFlag,
        float fadeOutDuration,
        bool turnToPlayerOnArrivalFlag,
        System.Action<SwarmGhost> onArrivedCallback)
    {
        m_emergeMoveFlag = true;
        m_turnToPlayerFlag = false;
        transform.position = startPosition;

        Vector3 startScale = m_originalScale * 0.2f;
        transform.localScale = startScale;
        StartMaterialBlend(1f, 0f, 0.25f);
        PlaySwimAnimationSafe();

        float phase1Duration = Mathf.Max(0.1f, outwardDuration);
        float phase2Duration = Mathf.Max(0.1f, inwardDuration);
        float swayPhase = Random.Range(0f, Mathf.PI * 2f);
        float swayAmplitude = Random.Range(0.08f, 0.2f);
        float swayFrequency = Random.Range(2.5f, 4.5f);

        // フェーズ1: 引き出しから部屋の四方へ飛び出し、壁の外側まで抜ける
        float elapsed = 0f;
        Vector3 previousPosition = startPosition;
        while (elapsed < phase1Duration)
        {
            if (m_isDying || m_disperseFlag)
            {
                m_emergeCoroutine = null;
                yield break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / phase1Duration);
            float easedT = Easing.EaseOutSine(t);

            float oneMinusT = 1f - easedT;
            Vector3 curvePos =
                (oneMinusT * oneMinusT) * startPosition +
                (2f * oneMinusT * easedT) * burstApexPosition +
                (easedT * easedT) * wallOuterPosition;

            float sway = Mathf.Sin(elapsed * swayFrequency + swayPhase) * swayAmplitude;
            curvePos.x += sway;
            curvePos.y += Mathf.Cos(elapsed * swayFrequency * 0.8f + swayPhase) * swayAmplitude * 0.5f;

            transform.position = curvePos;

            Vector3 velocity = curvePos - previousPosition;
            if (velocity.sqrMagnitude > 0.000001f)
            {
                Quaternion moveRot = Quaternion.LookRotation(velocity.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, moveRot, 420f * Time.deltaTime);
            }
            previousPosition = curvePos;

            float scaleT = Mathf.Clamp01(t / 0.35f);
            transform.localScale = Vector3.Lerp(startScale, m_originalScale, Easing.EaseOutSine(scaleT));

            yield return null;
        }

        transform.localScale = m_originalScale;

        // フェーズ2: 壁の外側から定位置（または上限到達時の消滅先）へ滑り込む
        Vector3 inwardControl = Vector3.Lerp(wallOuterPosition, targetPosition, 0.5f);
        inwardControl.y += Random.Range(0.2f, 0.9f);
        Quaternion arrivalFacingRot = ComputeResidentIdleFacingRotation(targetPosition);
        bool idleCrossFadeStartedFlag = false;

        elapsed = 0f;
        while (elapsed < phase2Duration)
        {
            if (m_isDying || m_disperseFlag)
            {
                m_emergeCoroutine = null;
                yield break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / phase2Duration);
            float easedT = Easing.EaseInOutSine(t);

            float oneMinusT = 1f - easedT;
            Vector3 curvePos =
                (oneMinusT * oneMinusT) * wallOuterPosition +
                (2f * oneMinusT * easedT) * inwardControl +
                (easedT * easedT) * targetPosition;

            float sway = Mathf.Sin(elapsed * swayFrequency + swayPhase) * swayAmplitude * (1f - t);
            curvePos.x += sway;

            transform.position = curvePos;

            // 到着直前（78%以降）で泳ぎ→待機へ滑らかにクロスフェードし、正面寄りの向きへ自然に整える
            if (!destroyOnArrivalFlag && t >= 0.78f)
            {
                if (!idleCrossFadeStartedFlag)
                {
                    idleCrossFadeStartedFlag = true;
                    CrossFadeToIdleSmooth(0.45f);
                }

                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    arrivalFacingRot,
                    240f * Time.deltaTime);
            }
            else
            {
                Vector3 velocity = curvePos - previousPosition;
                if (velocity.sqrMagnitude > 0.000001f)
                {
                    Quaternion moveRot = Quaternion.LookRotation(velocity.normalized, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, moveRot, 360f * Time.deltaTime);
                }
            }
            previousPosition = curvePos;

            yield return null;
        }

        transform.position = targetPosition;
        transform.localScale = m_originalScale;
        m_emergeMoveFlag = false;
        m_emergeCoroutine = null;

        if (destroyOnArrivalFlag)
        {
            // 上限到達時: 定位置エリア到達後にフェード＆縮小して消滅
            float fadeDuration = Mathf.Max(0.05f, fadeOutDuration);
            StartMaterialBlend(0f, 1f, fadeDuration);

            Vector3 continueDir = (targetPosition - inwardControl);
            if (continueDir.sqrMagnitude <= 0.0001f)
            {
                continueDir = Vector3.up;
            }
            continueDir.Normalize();

            float fadeElapsed = 0f;
            Vector3 fadeStartScale = transform.localScale;
            while (fadeElapsed < fadeDuration)
            {
                if (m_isDying || m_disperseFlag)
                {
                    yield break;
                }

                fadeElapsed += Time.deltaTime;
                float ft = Mathf.Clamp01(fadeElapsed / fadeDuration);
                transform.position += continueDir * (0.8f * Time.deltaTime);
                transform.localScale = Vector3.Lerp(fadeStartScale, Vector3.zero, Easing.EaseInSine(ft));
                yield return null;
            }

            onArrivedCallback?.Invoke(this);
            Destroy(gameObject);
            yield break;
        }

        // 常駐スロットへ合流：個体ごとのランダム位相でフヨフヨ浮遊＋自然な正面寄り回転を途切れなく開始
        if (!idleCrossFadeStartedFlag)
        {
            CrossFadeToIdleSmooth(0.45f);
        }
        m_initialPosition = targetPosition;
        m_turnToPlayerFlag = turnToPlayerOnArrivalFlag;
        BeginResidentHover(targetPosition, arrivalFacingRot);
        onArrivedCallback?.Invoke(this);
    }

    // 常駐上限到達時：引き出しから噴水状に飛び出し、中央へ戻らず天井・壁の外（画面外）まで抜けて消滅する
    public void StartWallPassThroughEmergeMove(
        Vector3 startPosition,
        Vector3 burstApexPosition,
        Vector3 exitOuterPosition,
        float outwardDuration,
        System.Action<SwarmGhost> onFinishedCallback = null)
    {
        if (m_isDying || m_disperseFlag)
        {
            onFinishedCallback?.Invoke(this);
            return;
        }

        if (m_emergeCoroutine != null)
        {
            StopCoroutine(m_emergeCoroutine);
            m_emergeCoroutine = null;
        }

        m_emergeMoveFlag = true;
        m_residentHoverActiveFlag = false;
        m_turnToPlayerFlag = false;
        transform.position = startPosition;

        m_emergeCoroutine = StartCoroutine(WallPassThroughEmergeRoutine(
            startPosition,
            burstApexPosition,
            exitOuterPosition,
            outwardDuration,
            onFinishedCallback));
    }

    private IEnumerator WallPassThroughEmergeRoutine(
        Vector3 startPosition,
        Vector3 burstApexPosition,
        Vector3 exitOuterPosition,
        float outwardDuration,
        System.Action<SwarmGhost> onFinishedCallback)
    {
        if (m_originalScale.sqrMagnitude <= 0.0001f)
        {
            m_originalScale = Vector3.one;
        }

        Vector3 startScale = m_originalScale * 0.35f;
        transform.localScale = startScale;
        StartMaterialBlend(1f, 0f, 0.25f);
        PlaySwimAnimationSafe();

        float duration = Mathf.Max(0.2f, outwardDuration);
        float swayPhase = Random.Range(0f, Mathf.PI * 2f);
        float swayAmplitude = Random.Range(0.08f, 0.22f);
        float swayFrequency = Random.Range(2.5f, 4.5f);

        float elapsed = 0f;
        Vector3 previousPosition = startPosition;
        while (elapsed < duration)
        {
            if (m_isDying || m_disperseFlag)
            {
                m_emergeCoroutine = null;
                yield break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // 壁・天井を抜ける際に失速しすぎないよう滑らかな進行カーブにする
            float curvedT = Mathf.Lerp(t, Easing.EaseInOutSine(t), 0.35f);

            float oneMinusT = 1f - curvedT;
            Vector3 curvePos =
                (oneMinusT * oneMinusT) * startPosition +
                (2f * oneMinusT * curvedT) * burstApexPosition +
                (curvedT * curvedT) * exitOuterPosition;

            float sway = Mathf.Sin(elapsed * swayFrequency + swayPhase) * swayAmplitude;
            curvePos.x += sway;
            curvePos.y += Mathf.Cos(elapsed * swayFrequency * 0.8f + swayPhase) * swayAmplitude * 0.5f;

            transform.position = curvePos;

            Vector3 velocity = curvePos - previousPosition;
            if (velocity.sqrMagnitude > 0.000001f)
            {
                Quaternion moveRot = Quaternion.LookRotation(velocity.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, moveRot, 420f * Time.deltaTime);
            }
            previousPosition = curvePos;

            float scaleT = Mathf.Clamp01(t / 0.28f);
            transform.localScale = Vector3.Lerp(startScale, m_originalScale, Easing.EaseOutSine(scaleT));

            yield return null;
        }

        m_emergeMoveFlag = false;
        m_emergeCoroutine = null;

        onFinishedCallback?.Invoke(this);
        Destroy(gameObject);
    }

    // 湧き出し・廊下接近中の泳ぎアニメーション（oyogu）を再生する
    private void PlaySwimAnimationSafe()
    {
        if (m_animator == null || !m_animator.isActiveAndEnabled)
        {
            return;
        }

        int oyoguHash = Animator.StringToHash("oyogu");
        if (m_animator.HasState(0, oyoguHash))
        {
            m_animator.speed = m_defaultAnimatorSpeed;
            m_animator.Play("Base Layer.oyogu", 0, Random.value);
        }
    }

    // 退散開始時などに待機状態から泳ぎアニメーション（oyogu）へ滑らかにクロスフェードする
    private void CrossFadeToSwimSmooth(float fadeDuration = 0.2f)
    {
        if (m_animator == null || !m_animator.isActiveAndEnabled)
        {
            return;
        }

        int oyoguHash = Animator.StringToHash("oyogu");
        if (!m_animator.HasState(0, oyoguHash))
        {
            return;
        }

        m_animator.speed = m_defaultAnimatorSpeed;
        AnimatorStateInfo stateInfo = m_animator.GetCurrentAnimatorStateInfo(0);
        if (stateInfo.shortNameHash != oyoguHash)
        {
            m_animator.CrossFadeInFixedTime("Base Layer.oyogu", Mathf.Max(0.05f, fadeDuration), 0, Random.value);
        }
    }

    // 到着時に泳ぎから待機アニメーション（idle）へ滑らかにクロスフェードする
    private void CrossFadeToIdleSmooth(float fadeDuration = 0.45f)
    {
        if (m_animator == null || !m_animator.isActiveAndEnabled)
        {
            return;
        }

        int idleHash = Animator.StringToHash("idle");
        if (m_animator.HasState(0, idleHash))
        {
            m_animator.speed = m_defaultAnimatorSpeed;
            m_animator.CrossFadeInFixedTime("Base Layer.idle", Mathf.Max(0.05f, fadeDuration), 0, Random.value);
        }
    }

    // 突撃移動中に非ループ突撃クリップがカメラ到達前に終了・停止しないよう別の突撃ステートへ滑らかにつなぐ
    private void KeepChargeAnimationAlive(ref int currentChargeIndex)
    {
        if (m_animator == null || !m_animator.isActiveAndEnabled || m_chargeStates == null || m_chargeStates.Length == 0)
        {
            return;
        }

        if (currentChargeIndex < 0 || currentChargeIndex >= m_chargeStates.Length)
        {
            return;
        }

        if (m_animator.IsInTransition(0))
        {
            return;
        }

        string currentStateName = m_chargeStates[currentChargeIndex];
        AnimatorStateInfo stateInfo = m_animator.GetCurrentAnimatorStateInfo(0);
        if (stateInfo.IsName(currentStateName) && !stateInfo.loop && stateInfo.normalizedTime >= 0.85f)
        {
            if (m_chargeStates.Length > 1)
            {
                int nextIndex = (currentChargeIndex + 1) % m_chargeStates.Length;
                currentChargeIndex = nextIndex;
                // 同一ステートへの CrossFade は Unity 上でリセットされないため、別ステートの突撃姿勢区間（0.35）へ遷移する
                m_animator.CrossFadeInFixedTime($"Base Layer.{m_chargeStates[nextIndex]}", 0.22f, 0, 0.35f);
            }
            else
            {
                m_animator.Play($"Base Layer.{currentStateName}", 0, 0.35f);
            }
        }
    }

    private Quaternion ComputeResidentIdleFacingRotation(Vector3 anchorPosition)
    {
        // 到着後はカメラ／手前方向をベースに±25°の自然なバラつきを持った向きへ整える
        Vector3 lookDir = Vector3.forward;
        if (m_target != null)
        {
            Vector3 toCam = m_target.position - anchorPosition;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.0001f)
            {
                lookDir = toCam.normalized;
            }
        }
        else if (Camera.main != null)
        {
            Vector3 toCam = Camera.main.transform.position - anchorPosition;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.0001f)
            {
                lookDir = toCam.normalized;
            }
        }

        return Quaternion.LookRotation(lookDir, Vector3.up)
            * Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f);
    }

    private void BeginResidentHover(Vector3 anchorPosition, Quaternion idleFacingRotation)
    {
        m_initialPosition = anchorPosition;
        m_residentHoverTime = 0f;
        m_residentHoverPhase = Random.Range(0f, Mathf.PI * 2f);
        m_residentHoverSpeed = Random.Range(
            Mathf.Min(m_residentHoverSpeedMin, m_residentHoverSpeedMax),
            Mathf.Max(m_residentHoverSpeedMin, m_residentHoverSpeedMax));

        m_residentIdleFacingRotation = idleFacingRotation;
        m_residentHoverActiveFlag = m_enableResidentHoverFlag;
    }

    // クリア時に散り散りになって後方（ドア3つ側）や画面外へ退散しながら消滅する
    public void StartDisperse(
        Vector3 targetPosition,
        float startDelay,
        float moveDuration,
        float fadeOutDuration,
        System.Action<SwarmGhost> onFinishedCallback = null)
    {
        if (m_isDying || m_disperseFlag)
        {
            onFinishedCallback?.Invoke(this);
            return;
        }

        m_disperseFlag = true;
        m_isChargingFlag = false;
        m_emergeMoveFlag = false;
        m_residentHoverActiveFlag = false;

        if (m_chargeCoroutine != null)
        {
            StopCoroutine(m_chargeCoroutine);
            m_chargeCoroutine = null;
        }

        if (m_returnCoroutine != null)
        {
            StopCoroutine(m_returnCoroutine);
            m_returnCoroutine = null;
        }

        if (m_emergeCoroutine != null)
        {
            StopCoroutine(m_emergeCoroutine);
            m_emergeCoroutine = null;
        }

        if (m_animator != null)
        {
            m_animator.speed = m_defaultAnimatorSpeed;
        }

        m_disperseCoroutine = StartCoroutine(DisperseCoroutine(
            targetPosition,
            startDelay,
            moveDuration,
            fadeOutDuration,
            onFinishedCallback));
    }

    private IEnumerator DisperseCoroutine(
        Vector3 targetPosition,
        float startDelay,
        float moveDuration,
        float fadeOutDuration,
        System.Action<SwarmGhost> onFinishedCallback)
    {
        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        // 退散開始時に泳ぎアニメーションへ滑らかに切り替える
        CrossFadeToSwimSmooth(0.2f);

        Vector3 startPosition = transform.position;
        Vector3 startScale = transform.localScale;
        Vector3 midPoint = Vector3.Lerp(startPosition, targetPosition, 0.5f);
        midPoint.y += Random.Range(0.4f, 1.5f);
        midPoint.x += Random.Range(-0.8f, 0.8f);

        float duration = Mathf.Max(0.1f, moveDuration);
        float fadeDuration = Mathf.Clamp(fadeOutDuration, 0.05f, duration);
        float fadeStartTime = Mathf.Max(0f, duration - fadeDuration);
        bool fadeStartedFlag = false;

        float elapsed = 0f;
        Vector3 previousPosition = startPosition;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easedT = Easing.EaseInOutSine(t);

            float oneMinusT = 1f - easedT;
            Vector3 nextPos =
                (oneMinusT * oneMinusT) * startPosition +
                (2f * oneMinusT * easedT) * midPoint +
                (easedT * easedT) * targetPosition;

            transform.position = nextPos;

            Vector3 velocity = nextPos - previousPosition;
            if (velocity.sqrMagnitude > 0.000001f)
            {
                Quaternion moveRot = Quaternion.LookRotation(velocity.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, moveRot, 480f * Time.deltaTime);
            }
            previousPosition = nextPos;

            if (!fadeStartedFlag && elapsed >= fadeStartTime)
            {
                fadeStartedFlag = true;
                StartMaterialBlend(0f, 1f, fadeDuration);
            }

            if (fadeStartedFlag)
            {
                float ft = Mathf.Clamp01((elapsed - fadeStartTime) / fadeDuration);
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, Easing.EaseInSine(ft));
            }

            yield return null;
        }

        transform.localScale = Vector3.zero;
        m_disperseCoroutine = null;

        onFinishedCallback?.Invoke(this);
        Destroy(gameObject);
    }

    public void SetInitialPosition(Vector3 initialPosition)
    {
        m_initialPosition = initialPosition;
    }

    public bool GetEmergeMoveFlag()
    {
        return m_emergeMoveFlag;
    }

    public bool GetDisperseFlag()
    {
        return m_disperseFlag;
    }

    public void SetTarget(Transform target)
    {
        m_target = target;
    }

    public void Die()
    {
        if (m_isDying)
        {
            return;
        }

        m_isDying = true;
        m_residentHoverActiveFlag = false;

        // 移動中や帰還中のコルーチンを停止
        if (m_chargeCoroutine != null)
        {
            StopCoroutine(m_chargeCoroutine);
            m_chargeCoroutine = null;
        }

        if (m_returnCoroutine != null)
        {
            StopCoroutine(m_returnCoroutine);
            m_returnCoroutine = null;
        }

        if (m_emergeCoroutine != null)
        {
            StopCoroutine(m_emergeCoroutine);
            m_emergeCoroutine = null;
        }

        if (m_disperseCoroutine != null)
        {
            StopCoroutine(m_disperseCoroutine);
            m_disperseCoroutine = null;
        }

        // Animatorの速度を戻してから死亡アニメーションを再生
        if (m_animator != null)
        {
            m_animator.speed = m_defaultAnimatorSpeed;
            m_animator.SetBool("bDead", true);
        }

        // 縮小コルーチンを開始
        if (m_shrinkCoroutine != null)
        {
            StopCoroutine(m_shrinkCoroutine);
        }

        m_shrinkCoroutine = StartCoroutine(ShrinkCoroutine());

        // パーティクルを再生
        PlayDeathEffect(transform.position);

        // 元のマテリアルから透明マテリアルに切り替える
        StartCoroutine(SwitchMaterialBlendCoroutine(0, 1));
    }

    // 縮小して消滅する
    private IEnumerator ShrinkCoroutine()
    {
        Vector3 originalScale = transform.localScale;
        float elapsed = 0f;

        if (m_shrinkDuration <= 0f)
        {
            transform.localScale = Vector3.zero;

            Destroy(m_spawnedDeathParticle);
            Destroy(gameObject);

            yield break;
        }

        while (elapsed < m_shrinkDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / m_shrinkDuration
            );

            float easedT = Easing.EaseInSine(t);

            transform.localScale = Vector3.Lerp(
                originalScale,
                Vector3.zero,
                easedT
            );

            yield return null;
        }

        transform.localScale = Vector3.zero;

        Destroy(m_spawnedDeathParticle);
        Destroy(gameObject);
    }

    // パーティクルを再生する
    private void PlayDeathEffect(Vector3 position)
    {
        if (m_deathParticle == null)
        {
            return;
        }

        m_spawnedDeathParticle = Instantiate(
            m_deathParticle,
            position,
            Quaternion.identity
        );

        // パーティクルのサイズを半分にする
        m_spawnedDeathParticle.transform.localScale *= 0.5f;
    }

    public void SetTurnToPlayerFlag(bool flag)
    {
        m_turnToPlayerFlag = flag;
    }

    public void SetSwarmGhostManager(SwarmGhostManager manager)
    {
        m_swarmGhostManager = manager;
    }
}