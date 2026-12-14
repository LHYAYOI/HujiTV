using System;
using System.Collections;
using TeamToon;
using UnityEngine;
using UnityEngine.Splines;

public enum MINI_GHOST_STATE_TYPE // ミニお化けのステートタイプ
{
    NONE,
    IDLE,   // 待機
    SPAWN,  // 出現
    MOVE,   // 移動
    ATTACK, // 攻撃
    DYING   // 死亡
}

public class MiniGhostEnemy : SplineMoveEnemy
{
    [Header("制限時間")]
    [SerializeField] private float m_timeLimit = 15.0f;

    [Header("蹴りの弾の発射位置")]
    [SerializeField] private Transform m_kickFirePoint;

    [Header("投げの弾の発射位置")]
    [SerializeField] private Transform m_throwFirePoint;

    [Header("カメラを向く高さの補正")]
    [SerializeField] private float m_cameraHeightOffset = 1.5f;

    [Header("毎フレームプレイヤーに向く角度")]
    [SerializeField] private float m_turnSpeed = 60f;

    [Header("モデル単位のマテリアルブレンド")]
    [SerializeField] private TeamToonMaterialBlend m_toonMaterialBlend;

    [Header("マテリアルブレンドの時間")]
    [SerializeField] private float m_toonMaterialBlendDuration = 1.0f;

    [Header("ミニお化けのTargetable")]
    [SerializeField] private TargetableObject m_targetableObject;

    [Header("ターゲットUI位置のボーン追従設定（アニメ中のUIズレ防止）")]
    [SerializeField] private bool m_syncTargetToBodyBoneFlag = true;
    [SerializeField] private string m_targetFollowBoneName = "Spine3";
    [SerializeField] private Vector3 m_targetFollowBoneLocalOffset = new Vector3(-0.085f, -0.042f, 0.0f);

    [Header("効く魔法の種類")]
    [SerializeField] private MAGIC_TYPE m_effectiveMagicType = MAGIC_TYPE.NONE;

    [Header("振り向き時のびっくりマーク演出")]
    [SerializeField] private DetectedAlertEffect m_detectedAlertEffect;

    private MiniGhostIdleState m_idleState;     // 待機ステート
    private MiniGhostSpawnState m_spawnState;   // 出現ステート
    private MiniGhostMoveState m_moveState;     // 移動ステート
    private MiniGhostAttackState m_attackState; // 攻撃ステート
    private MiniGhostDyingState m_dyingState;   // 死亡ステート

    private MINI_GHOST_STATE_TYPE m_currentStateType = MINI_GHOST_STATE_TYPE.NONE; // 現在のステートタイプ
    private MiniGhostState m_currentState;  // 現在のステートコンポーネント

    private bool m_isInitialized;       // 初期化済みフラグ
    private bool m_timeLimitStarted;    // 制限時間開始フラグ
    private bool m_isDying;             // 死亡中フラグ

    private bool m_stealthModeFlag;             // ステルス戦闘モードか
    private bool m_stealthUseSplineFlag;        // ステルス中にスプライン移動を使うか
    private bool m_stealthFixedIdleFlag;        // ステルス中に固定位置でアイドル待機するか
    private bool m_stealthCatchBallModeFlag;    // ステルス中にキャッチボール待機するか
    private bool m_hasStealthSplineMoveSpeedFlag; // ステルス用スプライン速度の上書きがあるか
    private float m_stealthSplineMoveSpeed = 0.5f; // ステルス中のスプライン移動速度
    private bool m_stealthDetectedFlag;         // ステルス中にプレイヤーへ気づいたか
    private bool m_stealthAllowHitFlag;         // ステルス中の攻撃ヒット許可フラグ
    private bool m_keepBulletsOnDyingFlag;      // 死亡/ドロン消滅時に発射済み弾を維持するか
    private bool m_skipDeadAnimationOnDyingFlag; // ドロン退場時にやられアニメーションを再生しないか
    private Vector3 m_stealthHoverCenter;       // ステルス中の左右フヨフヨ基準位置
    private Vector3 m_stealthHoverRightAxis;    // ステルス中の左右移動軸
    private Vector3 m_stealthIdleFacing;        // ステルス未発見時の基準向き
    private float m_stealthHoverAmplitude = 0.6f;       // 左右移動の片側幅
    private float m_stealthHoverSpeed = 1.4f;           // 左右移動の角速度
    private float m_stealthVerticalAmplitude = 0.12f;   // 上下揺れの片側幅
    private float m_stealthVerticalSpeed = 2.0f;        // 上下揺れの角速度
    private float m_stealthPhaseOffset;                 // 位相オフセット
    private float m_stealthHoverElapsed;                // フヨフヨ経過時間
    private float m_stealthYawSwayAngle = 15f;          // 未発見時の左右揺れ角度
    private Animator m_stealthAnimator;                 // ステルス演出用Animator参照
    private Transform m_targetFollowBone;               // ターゲットUI追従用の胴体ボーン参照
    private Action m_onVanishCompleted;                 // ドロン消滅完了通知

    public bool StealthModeFlag => m_stealthModeFlag;
    public bool StealthUseSplineFlag => m_stealthUseSplineFlag;
    public bool StealthFixedIdleFlag => m_stealthFixedIdleFlag;
    public bool StealthCatchBallModeFlag => m_stealthCatchBallModeFlag;
    public bool HasStealthSplineMoveSpeedFlag => m_hasStealthSplineMoveSpeedFlag;
    public float StealthSplineMoveSpeed => m_stealthSplineMoveSpeed;
    public bool StealthDetectedFlag => m_stealthDetectedFlag;
    public bool KeepBulletsOnDyingFlag => m_keepBulletsOnDyingFlag;
    public bool SkipDeadAnimationOnDyingFlag => m_skipDeadAnimationOnDyingFlag;


    public override void Initialize()
    {
        base.Initialize();

        if (m_isInitialized)
        {
            return;
        }

        m_isInitialized = true;
        if (m_detectedAlertEffect == null)
        {
            m_detectedAlertEffect = GetComponentInChildren<DetectedAlertEffect>(true);
        }
        ResolveTargetFollowBone();
        ResolveStateComponents();
        InitializeStateComponents();
        ChangeState(MINI_GHOST_STATE_TYPE.SPAWN);
    }

    public override void BattleStart()
    {
        base.BattleStart();
        StartTimeLimit();
    }

    public override void BattleEnd()
    {
        base.BattleEnd();
        m_targetableObject.SetTargetable(false);
        ChangeState(MINI_GHOST_STATE_TYPE.IDLE);
    }

    protected override void Update()
    {
        //if (m_timeLimitStarted && !m_isDying)
        //{
        //    m_timeLimit -= Time.deltaTime;
        //    if (m_timeLimit <= 0f)
        //    {
        //        BeginDying();
        //    }
        //}

        // 現在の状態だけを更新する。
        if (m_currentState != null)
        {
            m_currentState.UpdateState();
        }

        // プレイヤーの方向を向く（ステルス未発見時はプレイヤーに気付かないため向かない）
        if (!m_stealthModeFlag || m_stealthDetectedFlag)
        {
            TurnToPlayer();
        }
    }

    private void LateUpdate()
    {
        if (!m_syncTargetToBodyBoneFlag || m_targetableObject == null)
        {
            return;
        }

        if (m_targetFollowBone == null)
        {
            ResolveTargetFollowBone();
        }

        if (m_targetFollowBone != null)
        {
            // アニメーションで動く胴体中心（Spine3基準）へ Target を毎フレーム追従させて照準UIのズレを防ぐ
            m_targetableObject.transform.position = m_targetFollowBone.TransformPoint(m_targetFollowBoneLocalOffset);
        }
    }

    private void ResolveTargetFollowBone()
    {
        if (m_targetFollowBone != null)
        {
            return;
        }

        if (!string.IsNullOrEmpty(m_targetFollowBoneName))
        {
            m_targetFollowBone = FindChildBoneRecursive(transform, m_targetFollowBoneName);
        }

        if (m_targetFollowBone == null)
        {
            m_targetFollowBone = FindChildBoneRecursive(transform, "Spine2") ?? FindChildBoneRecursive(transform, "Pelvis");
        }
    }

    private Transform FindChildBoneRecursive(Transform parent, string boneName)
    {
        if (parent == null)
        {
            return null;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == boneName)
            {
                return child;
            }

            Transform found = FindChildBoneRecursive(child, boneName);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    // プレイヤーの方向を向く
    private void TurnToPlayer()
    {
        Vector3 playerPosition = m_playerPosition.position;

        // プレイヤーの狙う位置を調整
        playerPosition.y -= m_cameraHeightOffset;

        Vector3 direction = playerPosition - transform.position;

        // 方向ベクトルがほぼゼロなら回転しない
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        // プレイヤーの方向を向く回転
        Quaternion targetRotation = Quaternion.LookRotation(-direction.normalized, Vector3.up);

        // 毎フレーム少しずつ回転する
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            m_turnSpeed * Time.deltaTime
        );
    }
    // 各状態コンポーネントを取得する。
    private void ResolveStateComponents()
    {
        m_idleState = GetComponent<MiniGhostIdleState>();
        m_spawnState = GetComponent<MiniGhostSpawnState>();
        m_moveState = GetComponent<MiniGhostMoveState>();
        m_attackState = GetComponent<MiniGhostAttackState>();
        m_dyingState = GetComponent<MiniGhostDyingState>();
    }

    // 各状態コンポーネントを初期化する。
    private void InitializeStateComponents()
    {
        InitializeComponent(m_idleState);
        InitializeComponent(m_spawnState);
        InitializeComponent(m_moveState);
        InitializeComponent(m_attackState);
        InitializeComponent(m_dyingState);
    }

    // 各状態コンポーネントを初期化する。
    private void InitializeComponent(MiniGhostState state)
    {
        if (state != null)
        {
            state.InitializeState(this);
        }
    }

    // ステートを変更
    public void ChangeState(MINI_GHOST_STATE_TYPE nextStateType)
    {
        // 死亡後にほかの状態へ戻ることを防ぐ。
        if (m_isDying && nextStateType != MINI_GHOST_STATE_TYPE.DYING)
        {
            return;
        }

        MiniGhostState nextState = GetStateComponent(nextStateType);
        if (nextState == null)
        {
            return;
        }

        if (m_currentState == nextState)
        {
            return;
        }

        if (m_currentState != null)
        {
            m_currentState.ExitState();
        }

        m_currentState = nextState;
        m_currentStateType = nextStateType;
        m_currentState.EnterState();
    }

    // 各ステートを取得
    private MiniGhostState GetStateComponent(MINI_GHOST_STATE_TYPE stateType)
    {
        switch (stateType)
        {
            case MINI_GHOST_STATE_TYPE.IDLE: return m_idleState;
            case MINI_GHOST_STATE_TYPE.SPAWN: return m_spawnState;
            case MINI_GHOST_STATE_TYPE.MOVE: return m_moveState;
            case MINI_GHOST_STATE_TYPE.ATTACK: return m_attackState;
            case MINI_GHOST_STATE_TYPE.DYING: return m_dyingState;
            default: return null;
        }
    }

    // 死亡処理を開始する
    public void BeginDying()
    {
        if (m_isDying)
        {
            return;
        }

        EnemyDeathTextManager manager = FindFirstObjectByType<EnemyDeathTextManager>();

        if (manager != null) 
        {
            manager.PlayText(transform.position + new Vector3(0, 1.5f, 0), m_enemyData.m_deathText.GetScaleReversed(), m_enemyData.m_deathText);
        }

        m_isDying = true;
        m_timeLimitStarted = false;

        if (m_activeEnemyManager != null)
        {
            m_activeEnemyManager.RemoveActiveEnemy(this);
        }

        ChangeState(MINI_GHOST_STATE_TYPE.DYING);
    }

    // マテリアルブレンドのコルーチン
    public IEnumerator SwitchMaterialBlendCoroutine(float startValue, float endValue)
    {
        float duration = GetToonMaterialBlendDuration();
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(elapsedTime / duration);
            float easedT = Easing.EaseInOutSine(t);

            float blendValue = Mathf.Lerp(startValue, endValue, easedT);
            SetToonMaterialBlendValue(blendValue);

            yield return null;
        }

        SetToonMaterialBlendValue(endValue);
    }

    // 現在のステートタイプを取得する
    public MINI_GHOST_STATE_TYPE GetCurrentStateType()
    {
        return m_currentStateType;
    }

    // 死亡中かどうかを取得する
    public bool GetIsDying()
    {
        return m_isDying;
    }

    // 蹴りの弾の発射位置を取得する
    public Transform GetKickFirePoint()
    {
        return m_kickFirePoint;
    }

    // 投げの弾の発射位置を取得する
    public Transform GetThrowFirePoint()
    {
        return m_throwFirePoint;
    }

    // SplineMoveEnemyの移動更新
    public void UpdateSplineMove()
    {
        base.Update();
    }

    // スプラインのターゲットを取得する
    public SplineContainer GetTargetSpline()
    {
        return m_targetSpline;
    }

    // スポーン位置を取得する
    public Vector3 GetSpawnPosition()
    {
        return m_spawnPosition;
    }

    // プレイヤーの位置を取得する
    public Vector3 GetPlayerPosition()
    {
        return m_playerPosition.position;
    }

    // 移動速度を取得する
    public float GetMoveSpeed()
    {
        return m_moveSpeed;
    }

    // マテリアル単位のブレンドを取得する
    public TeamToonMaterialBlend GetToonMaterialBlend()
    {
        return m_toonMaterialBlend;
    }

    // マテリアルブレンドの時間を取得する
    public float GetToonMaterialBlendDuration()
    {
        return m_toonMaterialBlendDuration;
    }

    // ミニお化けのTargetableを取得する
    public TargetableObject GetTargetableObject()
    {
        return m_targetableObject;
    }


    // 移動速度を設定する
    public void SetMoveSpeed(float speed)
    {
        m_moveSpeed = speed;
    }

    // スプラインに合わせて回転するかのフラグを設定する
    public void SetRotateWithSplineFlag(bool flag)
    {
        m_rotateWithSplineFlag = flag;
    }

    // 移動距離を設定する
    public void SetDistanceTraveled(float distance)
    {
        m_distanceTraveled = distance;
    }

    // マテリアル単位のブレンドの値を設定する
    public void SetToonMaterialBlendValue(float value)
    {
        m_toonMaterialBlend.blend = value;
    }


    // 制限時間を開始する
    public void StartTimeLimit()
    {
        if (!m_timeLimitStarted && !m_isDying)
        {
            m_timeLimitStarted = true;
        }
    }

    //private void OnTriggerEnter(Collider collision)
    //{
    //    if (collision.gameObject.CompareTag("MagicBullet"))
    //    {
    //        if(!m_timeLimitStarted || m_isDying)
    //        {
    //            return;
    //        }

    //        BeginDying();
    //    }
    //}

    public void OnMiniGhostHit(HitData hitData)
    {
        if (m_isDying)
        {
            return;
        }

        if (m_stealthModeFlag)
        {
            if (!m_stealthAllowHitFlag)
            {
                return;
            }
        }
        else if (!m_timeLimitStarted)
        {
            return;
        }

        if (hitData != null)
        {
            MagicData magicData = hitData.GetMagicData;
            if (magicData != null)
            {
                if (magicData.MagicType == m_effectiveMagicType)
                {
                    BeginDying();
                }
            }
        }
    }

    // ステルス戦闘用のスプライン移動待機モードを設定する（進行方向を向いてスプライン上を移動）
    public void ConfigureStealthSplinePatrol(
        float initialProgress = 0f,
        float splineMoveSpeed = -1f,
        bool randomizeDirectionFlag = true)
    {
        m_stealthModeFlag = true;
        m_stealthUseSplineFlag = m_targetSpline != null;
        m_hasStealthSplineMoveSpeedFlag = splineMoveSpeed >= 0f;
        if (m_hasStealthSplineMoveSpeedFlag)
        {
            m_stealthSplineMoveSpeed = splineMoveSpeed;
        }
        m_stealthDetectedFlag = false;
        m_stealthAllowHitFlag = false;
        m_keepBulletsOnDyingFlag = false;
        m_skipDeadAnimationOnDyingFlag = false;

        if (randomizeDirectionFlag)
        {
            float randomDirection = UnityEngine.Random.Range(0, 2) == 0 ? 1f : -1f;
            SetMoveDirection(randomDirection);
        }

        if (m_targetableObject != null)
        {
            m_targetableObject.SetTargetable(false);
        }

        if (m_toonMaterialBlend != null)
        {
            m_toonMaterialBlend.blend = 0f;
        }

        m_rotateWithSplineFlag = true;
        if (m_targetSpline != null)
        {
            float clampedProgress = Mathf.Repeat(initialProgress, 1f);
            SetSplinePosition(clampedProgress);
            Vector3 initialTangent = m_targetSpline.EvaluateTangent(clampedProgress);
            ApplyTravelDirectionRotation(initialTangent, true);
        }

        // スポーン移動を経ずにスプライン上で進行方向を向いて待機移動させる
        ChangeState(MINI_GHOST_STATE_TYPE.MOVE);
    }

    // ステルス戦闘用の左右フヨフヨ待機モードを設定する
    public void ConfigureStealthHover(
        Vector3 hoverCenter,
        Vector3 hoverRightAxis,
        Vector3 idleFacingDirection,
        float horizontalAmplitude,
        float horizontalSpeed,
        float verticalAmplitude,
        float verticalSpeed,
        float phaseOffset)
    {
        m_stealthModeFlag = true;
        m_stealthUseSplineFlag = false;
        m_stealthDetectedFlag = false;
        m_stealthAllowHitFlag = false;
        m_keepBulletsOnDyingFlag = false;
        m_skipDeadAnimationOnDyingFlag = false;
        m_stealthHoverCenter = hoverCenter;
        m_stealthHoverRightAxis = hoverRightAxis.sqrMagnitude > 0.0001f ? hoverRightAxis.normalized : Vector3.right;
        m_stealthIdleFacing = idleFacingDirection.sqrMagnitude > 0.0001f ? idleFacingDirection.normalized : Vector3.forward;
        m_stealthHoverAmplitude = horizontalAmplitude;
        m_stealthHoverSpeed = horizontalSpeed;
        m_stealthVerticalAmplitude = verticalAmplitude;
        m_stealthVerticalSpeed = verticalSpeed;
        m_stealthPhaseOffset = phaseOffset;
        m_stealthHoverElapsed = 0f;

        if (m_targetableObject != null)
        {
            m_targetableObject.SetTargetable(false);
        }

        if (m_toonMaterialBlend != null)
        {
            m_toonMaterialBlend.blend = 0f;
        }

        transform.position = m_stealthHoverCenter;
        transform.rotation = Quaternion.LookRotation(-m_stealthIdleFacing, Vector3.up);

        // スポーン移動を経ずに図2位置で左右フヨフヨ待機させる
        ChangeState(MINI_GHOST_STATE_TYPE.MOVE);
    }

    // スプライン移動時の回転更新（MiniGhostモデルはローカル-Zが正面のため進行方向へ顔を向ける）
    protected override void UpdateRotation(Vector3 tangent)
    {
        if (m_stealthModeFlag && !m_stealthDetectedFlag)
        {
            ApplyTravelDirectionRotation(tangent, false);
            return;
        }

        base.UpdateRotation(tangent);
    }

    private void ApplyTravelDirectionRotation(Vector3 tangent, bool immediateFlag)
    {
        float directionSign = MoveDirection < 0f ? -1f : 1f;
        Vector3 travelDirection = tangent * directionSign;
        travelDirection.y = 0f;

        if (travelDirection.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        // モデル正面（ローカル-Z）を実際の進行方向へ向ける
        Quaternion targetRotation = Quaternion.LookRotation(-travelDirection.normalized, Vector3.up);
        if (immediateFlag)
        {
            transform.rotation = targetRotation;
        }
        else
        {
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                Mathf.Max(m_turnSpeed * 3f, 180f) * Time.deltaTime);
        }
    }

    // ステルス中の左右フヨフヨ移動を更新する
    public void UpdateStealthHoverMove()
    {
        if (!m_stealthModeFlag || m_isDying)
        {
            return;
        }

        m_stealthHoverElapsed += Time.deltaTime;
        float horizontalOffset = Mathf.Sin(m_stealthHoverElapsed * m_stealthHoverSpeed + m_stealthPhaseOffset) * m_stealthHoverAmplitude;
        float verticalOffset = Mathf.Sin(m_stealthHoverElapsed * m_stealthVerticalSpeed + m_stealthPhaseOffset * 1.3f) * m_stealthVerticalAmplitude;

        transform.position = m_stealthHoverCenter
            + m_stealthHoverRightAxis * horizontalOffset
            + Vector3.up * verticalOffset;

        if (!m_stealthDetectedFlag)
        {
            float swayAngle = Mathf.Cos(m_stealthHoverElapsed * m_stealthHoverSpeed + m_stealthPhaseOffset) * m_stealthYawSwayAngle;
            Quaternion baseRotation = Quaternion.LookRotation(-m_stealthIdleFacing, Vector3.up);
            transform.rotation = baseRotation * Quaternion.Euler(0f, swayAngle, 0f);
        }
    }

    // ステルス中の照準とヒット受付を切り替える
    public void SetStealthTargetable(bool targetableFlag)
    {
        if (m_isDying)
        {
            return;
        }

        m_stealthAllowHitFlag = targetableFlag;
        if (m_targetableObject != null)
        {
            m_targetableObject.SetTargetable(targetableFlag);
        }
    }

    // ステルス戦闘用の固定位置アイドル待機モードを設定する（壁の額縁等を見て待機）
    public void ConfigureStealthFixedIdle(Vector3 worldPosition, Vector3 lookDirection)
    {
        m_stealthModeFlag = true;
        m_stealthUseSplineFlag = false;
        m_stealthFixedIdleFlag = true;
        m_stealthCatchBallModeFlag = false;
        m_stealthDetectedFlag = false;
        m_stealthAllowHitFlag = false;
        m_keepBulletsOnDyingFlag = false;
        m_skipDeadAnimationOnDyingFlag = false;

        if (m_targetableObject != null)
        {
            m_targetableObject.SetTargetable(false);
        }

        if (m_toonMaterialBlend != null)
        {
            m_toonMaterialBlend.blend = 0f;
        }

        transform.position = worldPosition;

        Vector3 flatDirection = lookDirection;
        flatDirection.y = 0f;
        if (flatDirection.sqrMagnitude > 0.0001f)
        {
            // MiniGhostモデルはローカル-Zが正面のため反転ベクトルでLookRotationする
            transform.rotation = Quaternion.LookRotation(-flatDirection.normalized, Vector3.up);
        }

        m_stealthAnimator = GetComponentInChildren<Animator>();
        ChangeState(MINI_GHOST_STATE_TYPE.IDLE);
    }

    // ステルス戦闘用のキャッチボール待機モードを設定する（相手方向を向き、投げアニメで掛け合い）
    public void ConfigureStealthCatchBall(Vector3 worldPosition, Vector3 partnerLookDirection)
    {
        ConfigureStealthFixedIdle(worldPosition, partnerLookDirection);
        m_stealthCatchBallModeFlag = true;
    }

    // ステルス未発見時のキャッチボール用投げアニメーション（ghost_mini_throw_clip）を遷移待ちなしで即再生する
    public void PlayStealthThrowAnimation(float crossFadeDuration = 0.12f)
    {
        if (m_isDying || m_stealthDetectedFlag)
        {
            return;
        }

        if (m_stealthAnimator == null)
        {
            m_stealthAnimator = GetComponentInChildren<Animator>();
        }

        if (m_stealthAnimator != null)
        {
            // throw -> Idle の1.0sブレンド中でもブロックされず即座に normalizedTime=0 から再生開始する
            m_stealthAnimator.ResetTrigger("tThrow");
            m_stealthAnimator.CrossFadeInFixedTime("throw", Mathf.Max(0f, crossFadeDuration), 0, 0f);
        }
    }

    // 現在の throw ステートの正規化再生時刻（0〜1）を取得する（クロスフェード中は遷移先を優先）
    public bool TryGetStealthThrowNormalizedTime(out float normalizedTime)
    {
        normalizedTime = 0f;

        if (m_stealthAnimator == null)
        {
            m_stealthAnimator = GetComponentInChildren<Animator>();
        }

        if (m_stealthAnimator == null)
        {
            return false;
        }

        if (m_stealthAnimator.IsInTransition(0))
        {
            AnimatorStateInfo nextInfo = m_stealthAnimator.GetNextAnimatorStateInfo(0);
            if (nextInfo.IsName("throw"))
            {
                normalizedTime = nextInfo.normalizedTime;
                return true;
            }
        }

        AnimatorStateInfo currentInfo = m_stealthAnimator.GetCurrentAnimatorStateInfo(0);
        if (currentInfo.IsName("throw"))
        {
            normalizedTime = currentInfo.normalizedTime;
            return true;
        }

        return false;
    }

    // 時間切れでプレイヤーに気づき、1発投擲したあとにその場でドロンと消える
    public void TriggerDetectedThrowAndVanish(float staggerDelay, float postThrowDelay, Action onCompleted)
    {
        if (m_isDying)
        {
            onCompleted?.Invoke();
            return;
        }

        m_stealthFixedIdleFlag = false;
        m_stealthCatchBallModeFlag = false;
        m_stealthDetectedFlag = true;
        m_stealthAllowHitFlag = false;
        m_keepBulletsOnDyingFlag = true;
        m_skipDeadAnimationOnDyingFlag = true;
        m_onVanishCompleted = onCompleted;

        // 振り向き開始タイミングで頭上のびっくりマーク演出を再生する
        if (m_detectedAlertEffect == null)
        {
            m_detectedAlertEffect = GetComponentInChildren<DetectedAlertEffect>(true);
        }
        if (m_detectedAlertEffect != null)
        {
            m_detectedAlertEffect.PlayDetectedAlerts();
        }

        if (m_targetableObject != null)
        {
            m_targetableObject.SetTargetable(false);
        }

        if (m_attackState == null)
        {
            BeginDying();
            return;
        }

        // MOVE状態から切り替えて専用投擲1発ルーチンを実行する
        ChangeState(MINI_GHOST_STATE_TYPE.IDLE);
        m_attackState.StartDetectedThrowOnce(staggerDelay, postThrowDelay, OnDetectedThrowCompleted);
    }

    private void OnDetectedThrowCompleted()
    {
        if (!m_isDying)
        {
            BeginDying();
        }
    }

    // 死亡/ドロン消滅の完了を外部へ通知する
    public void NotifyDyingFinished()
    {
        Action callback = m_onVanishCompleted;
        m_onVanishCompleted = null;
        callback?.Invoke();
    }
}