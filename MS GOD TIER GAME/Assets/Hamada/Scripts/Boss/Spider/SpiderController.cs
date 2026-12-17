using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

public class SpiderController : EnemyBase
{
    [SerializeField] StateMachine m_stateMachine;

    [SerializeField] Animator m_animator;

    [SerializeField] GameObject m_webShootPoint;

    [SerializeField] GameObject m_spiderWeb;

    [SerializeField] GameObject m_stunEffect;

    [SerializeField] PlayerController m_playerController;

    [SerializeField] InstantMagicManager m_instantMagicManager;

    [SerializeField] List<SpiderHitColliderController> m_colliders;

    [Header("戦闘制限時間設定")]
    [SerializeField] bool m_hasTimeLimit = true;
    [SerializeField, Min(0f)] float m_battleTimeLimit = 15f;

    [Header("イベント")]
    [SerializeField] UnityEvent m_onDeadFinished;
    [SerializeField] UnityEvent m_onBattleFinished;

    private bool m_hasNotifiedDeadFinished;
    private bool m_isBattleActive;
    private bool m_hasFinishedBattle;
    private bool m_hasTriggeredTimeoutAttack;
    private float m_battleElapsedTime;
    private InstantMagicManager m_subscribedInstantMagicManager;
    private Transform m_sleepRotatePivot;
    private bool m_isSleepRotating;
    private float m_sleepRotateSpeed;
    private float m_sleepReturnRotateSpeed = 360f;
    private float m_sleepRotationAngle;

    // スポナーからの呼び出し用初期化関数
    public override void Initialize() 
    {
    
    }

    // バトル開始時の処理を行う関数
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

    private void OnEnable()
    {
        SubscribeInstantMagicEvent();

        m_hasNotifiedDeadFinished = false;
        m_isBattleActive = false;
        m_hasFinishedBattle = false;
        m_hasTriggeredTimeoutAttack = false;
        m_battleElapsedTime = 0f;
        m_isSleepRotating = false;
        m_sleepRotationAngle = 0f;

        foreach (SpiderHitColliderController collider in m_colliders)
        {
            collider.SetSpiderController(this);

            collider.SetTargetable(false);
        }

        SetStunEffectActive(false);
    }

    private void OnDisable()
    {
        UnsubscribeInstantMagicEvent();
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

        // 死亡・スタン・攻撃ステート中はスタンに上書きしない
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

        if (!m_isBattleActive || m_hasFinishedBattle || !m_hasTimeLimit || m_hasTriggeredTimeoutAttack)
        {
            return;
        }

        m_battleElapsedTime += Time.deltaTime;

        if (m_battleElapsedTime >= m_battleTimeLimit)
        {
            m_hasTriggeredTimeoutAttack = true;

            if (m_stateMachine != null && !m_stateMachine.IsCurrentState("Dead") && !m_stateMachine.IsCurrentState("Attack_State"))
            {
                SetCollidersTargetableFlag(false);
                ChangeState("Attack_State");
            }
        }
    }

    private void LateUpdate()
    {
        if (m_isSleepRotating)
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

    public void StartSleepRotation(float rotateSpeed, float returnRotateSpeed)
    {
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
        ChangeState("Stun");
    }

    public void SetStunEffectActive(bool active)
    {
        if (m_stunEffect == null)
        {
            return;
        }

        m_stunEffect.SetActive(active);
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
        FinishBattle();
    }

    public void NotifyAttackFinished()
    {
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
