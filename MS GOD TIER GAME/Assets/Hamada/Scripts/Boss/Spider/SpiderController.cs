using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class SpiderController : EnemyBase
{
    public event Action OnStunned;
    public event Action OnDeadFinishedEvent;
    public event Action OnAttackFinishedEvent;

    [SerializeField] StateMachine m_stateMachine;

    [SerializeField] Animator m_animator;

    [SerializeField] GameObject m_webShootPoint;

    [SerializeField] GameObject m_spiderWeb;

    [SerializeField] GameObject m_stunEffect;

    [SerializeField] GameObject m_sleepEffect;

    [SerializeField] PlayerController m_playerController;

    [SerializeField] InstantMagicManager m_instantMagicManager;

    [SerializeField] List<SpiderHitColliderController> m_colliders;

    [Header("戦闘制限時間設定")]
    [SerializeField] bool m_hasTimeLimit = true;
    [SerializeField, Min(0f)] float m_battleTimeLimit = 15f;

    [Header("振り向き・天井退場設定")]
    [SerializeField, Min(1f)] float m_facePlayerRotateSpeed = 360f;
    [SerializeField, Min(0.1f)] float m_facePlayerMaxWaitSeconds = 1.0f;
    [SerializeField, Min(0f)] float m_retreatStartDelay = 0f;
    [SerializeField, Min(0.5f)] float m_retreatAnimTimeoutSeconds = 5f;

    [Header("イベント")]
    [SerializeField] UnityEvent m_onDeadFinished;
    [SerializeField] UnityEvent m_onBattleFinished;

    [Header("デバッグ設定")]
    [SerializeField] bool m_debugStartBattle = false;

    private bool m_hasNotifiedDeadFinished;
    private bool m_isBattleActive;
    private bool m_hasFinishedBattle;
    private bool m_hasTriggeredTimeoutAttack;
    private bool m_useExternalStealthControl;
    private float m_battleElapsedTime;
    private InstantMagicManager m_subscribedInstantMagicManager;
    private Transform m_sleepRotatePivot;
    private bool m_isSleepRotating;
    private float m_sleepRotateSpeed;
    private float m_sleepReturnRotateSpeed = 360f;
    private float m_sleepRotationAngle;
    private bool m_isFacingTarget;
    private Transform m_faceTarget;
    private bool m_isRetreatingToCeiling;
    private Coroutine m_wakeUpAttackCoroutine;
    private Coroutine m_retreatCeilingCoroutine;

    public bool IsBattleActive => m_isBattleActive;
    public bool HasFinishedBattle => m_hasFinishedBattle;
    public bool IsStunned => m_stateMachine != null && m_stateMachine.IsCurrentState("Stun");
    public bool IsDead => m_stateMachine != null && m_stateMachine.IsCurrentState("Dead");
    public bool IsAttacking => m_stateMachine != null && m_stateMachine.IsCurrentState("Attack_State");
    public bool IsRetreatingToCeiling => m_isRetreatingToCeiling;
    public bool UseExternalStealthControl => m_useExternalStealthControl;

    // 外部のステルス戦闘コントローラー（SpiderStealthBattleController）と連携するかを設定する
    public void SetExternalStealthControl(bool useExternalControl)
    {
        m_useExternalStealthControl = useExternalControl;
    }

    // スポナーからの呼び出し用初期化関数
    public override void Initialize()
    {

    }

    // バトル開始時の処理を行う関数
    [ContextMenu("デバッグ: バトル開始")]
    public override void BattleStart()
    {
        if (m_isBattleActive || m_hasFinishedBattle)
        {
            return;
        }

        m_isBattleActive = true;
        m_hasTriggeredTimeoutAttack = false;
        m_battleElapsedTime = 0f;
    }

    // HitReceiverController.m_onHit 用のバトル開始エントリーポイント
    public void StartSpiderBattle(HitData hitData)
    {
        BattleStart();
    }

    // バトル終了時の処理を行う関数
    public override void BattleEnd()
    {
        FinishBattle();
    }

    private void Awake()
    {
        SubscribeInstantMagicEvent();
    }

    private void OnEnable()
    {
        SubscribeInstantMagicEvent();

        StopActionCoroutines();

        m_hasNotifiedDeadFinished = false;
        m_isBattleActive = false;
        m_hasFinishedBattle = false;
        m_hasTriggeredTimeoutAttack = false;
        m_battleElapsedTime = 0f;
        m_isSleepRotating = false;
        m_sleepRotationAngle = 0f;
        m_isFacingTarget = false;
        m_faceTarget = null;
        m_isRetreatingToCeiling = false;

        foreach (SpiderHitColliderController collider in m_colliders)
        {
            collider.SetSpiderController(this);

            collider.SetTargetable(false);
        }

        SetStunEffectActive(false);
        SetSleepEffectActive(false);

        if (m_debugStartBattle)
        {
            BattleStart();
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying && isActiveAndEnabled && m_debugStartBattle)
        {
            BattleStart();
        }
    }

    private void OnDisable()
    {
        StopActionCoroutines();
        UnsubscribeInstantMagicEvent();
    }

    private void StopActionCoroutines()
    {
        if (m_wakeUpAttackCoroutine != null)
        {
            StopCoroutine(m_wakeUpAttackCoroutine);
            m_wakeUpAttackCoroutine = null;
        }

        if (m_retreatCeilingCoroutine != null)
        {
            StopCoroutine(m_retreatCeilingCoroutine);
            m_retreatCeilingCoroutine = null;
        }
    }

    private void SubscribeInstantMagicEvent()
    {
        if (m_subscribedInstantMagicManager != null)
        {
            return;
        }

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

    private void Start()
    {
        SubscribeInstantMagicEvent();
        ChangeState("Sleep");
    }

    private void OnInstantMagicExecuted(MagicData magicData)
    {
        if (magicData == null || magicData.MagicType != MAGIC_TYPE.LIGHT)
        {
            return;
        }

        // 戦闘開始前・戦闘終了後は他エリアの光魔法に反応させない
        if (!m_isBattleActive || m_hasFinishedBattle)
        {
            return;
        }

        // 死亡・スタン・攻撃ステート中・時間切れ攻撃開始後はスタンに上書きしない
        if (m_hasTriggeredTimeoutAttack || m_isRetreatingToCeiling)
        {
            return;
        }

        if (m_stateMachine != null && (m_stateMachine.IsCurrentState("Dead") || m_stateMachine.IsCurrentState("Stun") || m_stateMachine.IsCurrentState("Attack_State")))
        {
            return;
        }

        EnableDamageableState();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.L))
        {
            EnableDamageableState();
        }

        // 外部ステルス戦闘コントローラーが制限時間を管理している場合は内部タイマーを動かさない
        if (m_useExternalStealthControl)
        {
            return;
        }

        if (!m_isBattleActive || m_hasFinishedBattle || !m_hasTimeLimit || m_hasTriggeredTimeoutAttack)
        {
            return;
        }

        m_battleElapsedTime += Time.deltaTime;

        if (m_battleElapsedTime >= m_battleTimeLimit)
        {
            Transform target = ResolveDefaultPlayerTarget();
            TriggerWakeUpAndAttack(target);
        }
    }

    private void LateUpdate()
    {
        if (m_isFacingTarget)
        {
            float targetAngle = CalculateYawAngleToTarget(m_faceTarget);
            m_sleepRotationAngle = Mathf.MoveTowardsAngle(m_sleepRotationAngle, targetAngle, m_facePlayerRotateSpeed * Time.deltaTime);
        }
        else if (m_isSleepRotating)
        {
            m_sleepRotationAngle = Mathf.Repeat(m_sleepRotationAngle + m_sleepRotateSpeed * Time.deltaTime, 360f);
        }
        else if (!Mathf.Approximately(m_sleepRotationAngle, 0f))
        {
            if (m_sleepReturnRotateSpeed <= 0f)
            {
                m_sleepRotationAngle = 0f;
            }
            else
            {
                m_sleepRotationAngle = Mathf.MoveTowardsAngle(m_sleepRotationAngle, 0f, m_sleepReturnRotateSpeed * Time.deltaTime);
                if (Mathf.Abs(Mathf.DeltaAngle(m_sleepRotationAngle, 0f)) < 0.01f)
                {
                    m_sleepRotationAngle = 0f;
                }
            }
        }

        if (Mathf.Approximately(m_sleepRotationAngle, 0f))
        {
            return;
        }

        Transform pivot = GetSleepRotatePivot();
        if (pivot != null)
        {
            pivot.Rotate(Vector3.up, m_sleepRotationAngle, Space.World);
        }
    }

    private Transform GetSleepRotatePivot()
    {
        if (m_sleepRotatePivot != null)
        {
            return m_sleepRotatePivot;
        }

        if (m_animator != null)
        {
            m_sleepRotatePivot = m_animator.transform.Find("String1");
            if (m_sleepRotatePivot == null)
            {
                m_sleepRotatePivot = m_animator.transform;
            }
        }

        return m_sleepRotatePivot;
    }

    private Transform ResolveDefaultPlayerTarget()
    {
        if (Camera.main != null)
        {
            return Camera.main.transform;
        }

        PlayerController player = m_playerController != null ? m_playerController : PlayerController.Instance;
        return player != null ? player.transform : null;
    }

    private float CalculateYawAngleToTarget(Transform target)
    {
        if (target == null)
        {
            return 0f;
        }

        Transform pivot = GetSleepRotatePivot();
        Vector3 origin = pivot != null ? pivot.position : transform.position;
        Vector3 toTarget = target.position - origin;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude <= 0.0001f)
        {
            return m_sleepRotationAngle;
        }

        Vector3 baseForward = m_animator != null ? m_animator.transform.forward : transform.forward;
        baseForward.y = 0f;
        if (baseForward.sqrMagnitude <= 0.0001f)
        {
            baseForward = Vector3.forward;
        }

        return Vector3.SignedAngle(baseForward.normalized, toTarget.normalized, Vector3.up);
    }

    // 蜘蛛のぶら下がり軸をプレイヤー（または指定ターゲット）の方向へ向ける
    public void StartFaceTarget(Transform target)
    {
        m_isSleepRotating = false;
        m_faceTarget = target != null ? target : ResolveDefaultPlayerTarget();
        m_isFacingTarget = m_faceTarget != null;
    }

    public void StopFaceTarget()
    {
        m_isFacingTarget = false;
        m_faceTarget = null;
    }

    // 寝ている／ピヨり中の蜘蛛を起こしてこちらを向かせ、向き直ってから糸吐き攻撃を行う
    public void TriggerWakeUpAndAttack(Transform target = null)
    {
        if (m_hasFinishedBattle || m_hasTriggeredTimeoutAttack || IsDead || m_isRetreatingToCeiling)
        {
            return;
        }

        m_hasTriggeredTimeoutAttack = true;
        SetCollidersTargetableFlag(false);
        SetStunEffectActive(false);
        SetSleepEffectActive(false);
        StopSleepRotation();

        if (m_wakeUpAttackCoroutine != null)
        {
            StopCoroutine(m_wakeUpAttackCoroutine);
        }

        m_wakeUpAttackCoroutine = StartCoroutine(WakeUpFaceAndAttackRoutine(target != null ? target : ResolveDefaultPlayerTarget()));
    }

    private IEnumerator WakeUpFaceAndAttackRoutine(Transform target)
    {
        StartFaceTarget(target);

        // 睡眠中だった場合は一旦起き上がり（Idle）へ移しながら振り向く
        if (m_stateMachine != null && m_stateMachine.IsCurrentState("Sleep"))
        {
            ChangeState("Idle");
        }

        if (m_isFacingTarget && m_faceTarget != null)
        {
            float elapsed = 0f;
            float maxWait = Mathf.Max(0.1f, m_facePlayerMaxWaitSeconds);
            while (elapsed < maxWait)
            {
                float targetAngle = CalculateYawAngleToTarget(m_faceTarget);
                if (Mathf.Abs(Mathf.DeltaAngle(m_sleepRotationAngle, targetAngle)) <= 2.5f)
                {
                    break;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        m_wakeUpAttackCoroutine = null;

        if (m_hasFinishedBattle || IsDead)
        {
            yield break;
        }

        if (m_stateMachine != null && !m_stateMachine.IsCurrentState("Dead") && !m_stateMachine.IsCurrentState("Attack_State"))
        {
            ChangeState("Attack_State");
        }
    }

    // 攻撃アニメーション完了後に Retreat アニメーションを再生して天井へ退場させる
    public void StartRetreatToCeiling()
    {
        if (m_isRetreatingToCeiling || m_hasFinishedBattle)
        {
            return;
        }

        m_isRetreatingToCeiling = true;
        SetCollidersTargetableFlag(false);
        SetStunEffectActive(false);
        SetSleepEffectActive(false);

        if (m_retreatCeilingCoroutine != null)
        {
            StopCoroutine(m_retreatCeilingCoroutine);
        }

        m_retreatCeilingCoroutine = StartCoroutine(RetreatToCeilingRoutine());
    }

    private IEnumerator RetreatToCeilingRoutine()
    {
        if (m_retreatStartDelay > 0f)
        {
            yield return new WaitForSeconds(m_retreatStartDelay);
        }

        if (m_animator != null && m_animator.runtimeAnimatorController != null)
        {
            m_animator.ResetTrigger("Idle");
            m_animator.SetTrigger("Retreat");

            float elapsed = 0f;
            float timeout = Mathf.Max(0.5f, m_retreatAnimTimeoutSeconds);
            while (elapsed < timeout)
            {
                if (IsAnimationFinished("Retreat"))
                {
                    break;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        m_isRetreatingToCeiling = false;
        m_retreatCeilingCoroutine = null;

        NotifyAttackFinished();
    }

    public void StartSleepRotation(float rotateSpeed, float returnRotateSpeed)
    {
        m_isFacingTarget = false;
        m_isSleepRotating = true;
        m_sleepRotateSpeed = rotateSpeed;
        m_sleepReturnRotateSpeed = returnRotateSpeed;
    }

    public void StopSleepRotation()
    {
        m_isSleepRotating = false;
    }

    public void ChangeState(string stateName)
    {
        m_stateMachine.ChangeState(stateName);
    }

    public void CheckIfDead()
    {
        foreach (SpiderHitColliderController collider in m_colliders)
        {
            if (collider.gameObject.activeSelf)
            {
                return;
            }
        }

        //死亡ステートへ
        ChangeState("Dead");
    }

    //狙える状態にする
    public void EnableDamageableState()
    {
        // ピヨった時点でもプレイヤーの方を向き直す（視認性・当たり判定の見やすさ向上）
        StartFaceTarget(ResolveDefaultPlayerTarget());
        ChangeState("Stun");
        OnStunned?.Invoke();
    }

    public void SetStunEffectActive(bool active)
    {
        if (m_stunEffect == null)
        {
            return;
        }

        m_stunEffect.SetActive(active);
    }

    public void SetSleepEffectActive(bool active)
    {
        if (m_sleepEffect == null)
        {
            return;
        }

        m_sleepEffect.SetActive(active);
    }

    public void SetCollidersTargetableFlag(bool flag)
    {
        //コライダーたちを狙えるように
        foreach (SpiderHitColliderController collider in m_colliders)
        {
            if (!collider.gameObject.activeSelf)
            {
                continue;
            }

            collider.SetTargetable(flag);
        }
    }

    public bool IsAnimationFinished(string animationName)
    {
        if (m_animator == null || m_animator.runtimeAnimatorController == null)
        {
            return false;
        }

        AnimatorStateInfo stateInfo = m_animator.GetCurrentAnimatorStateInfo(0);

        if (stateInfo.IsName(animationName) && stateInfo.normalizedTime >= 1.0f)
        {
            return true;
        }

        return false;
    }

    public void IntroEffect()
    {
        CameraManager.Instance.ShakeCamera(2, 3);
        RadialBlurController.Instance.Play(2, .2f);
    }

    public void NotifyDeadFinished()
    {
        if (m_hasNotifiedDeadFinished)
        {
            return;
        }

        m_hasNotifiedDeadFinished = true;
        m_onDeadFinished?.Invoke();
        OnDeadFinishedEvent?.Invoke();
        FinishBattle();
    }

    public void NotifyAttackFinished()
    {
        OnAttackFinishedEvent?.Invoke();
        FinishBattle();
    }

    private void FinishBattle()
    {
        if (m_hasFinishedBattle)
        {
            return;
        }

        m_hasFinishedBattle = true;
        m_isBattleActive = false;
        SetCollidersTargetableFlag(false);
        SetStunEffectActive(false);
        SetSleepEffectActive(false);
        m_onBattleFinished?.Invoke();
    }

    public void AttackPlayer()
    {
        Instantiate(m_spiderWeb, m_webShootPoint.transform.position, m_webShootPoint.transform.rotation);

        PlayerController player = m_playerController != null ? m_playerController : PlayerController.Instance;
        if (player != null)
        {
            player.TakeDamage((byte)m_enemyData.m_attack);
        }
    }

    public Animator GetAnimator()
    {
        return m_animator;
    }
}
