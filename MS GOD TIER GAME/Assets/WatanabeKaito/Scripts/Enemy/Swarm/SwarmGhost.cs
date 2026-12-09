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

        if (!m_isChargingFlag && !m_emergeMoveFlag && !m_disperseFlag)
        {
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

        if (m_animator != null && m_chargeStates != null && m_chargeStates.Length > 0)
        {
            int index = Random.Range(0, m_chargeStates.Length);
            m_animator.CrossFadeInFixedTime($"Base Layer.{m_chargeStates[index]}", 0.3f, 0, 0f);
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
        transform.position = startPosition;

        Vector3 startScale = m_originalScale * 0.2f;
        transform.localScale = startScale;

        StartMaterialBlend(1f, 0f, 0.25f);

        float duration = Mathf.Max(0.05f, moveDuration);
        float elapsed = 0f;
        float swayPhase = Random.Range(0f, Mathf.PI * 2f);
        float swayAmplitude = Random.Range(0.08f, 0.2f);
        float swayFrequency = Random.Range(2.5f, 4.5f);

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
            float easedT = Easing.EaseOutSine(t);

            // 2次ベジェ曲線でタンスから常駐エリア／上部方向へ移動
            float oneMinusT = 1f - easedT;
            Vector3 curvePos =
                (oneMinusT * oneMinusT) * startPosition +
                (2f * oneMinusT * easedT) * controlPosition +
                (easedT * easedT) * targetPosition;

            float sway = Mathf.Sin(elapsed * swayFrequency + swayPhase) * swayAmplitude * (1f - t);
            curvePos.x += sway;
            curvePos.y += Mathf.Cos(elapsed * swayFrequency * 0.8f + swayPhase) * swayAmplitude * 0.5f * (1f - t);

            transform.position = curvePos;

            Vector3 velocity = curvePos - previousPosition;
            if (velocity.sqrMagnitude > 0.000001f)
            {
                Quaternion moveRot = Quaternion.LookRotation(velocity.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, moveRot, 360f * Time.deltaTime);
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
                transform.position += continueDir * (1.2f * Time.deltaTime);
                transform.localScale = Vector3.Lerp(fadeStartScale, Vector3.zero, Easing.EaseInSine(ft));
                yield return null;
            }

            onArrivedCallback?.Invoke(this);
            Destroy(gameObject);
            yield break;
        }

        // 常駐スロットへ合流
        m_initialPosition = targetPosition;
        m_turnToPlayerFlag = true;
        onArrivedCallback?.Invoke(this);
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