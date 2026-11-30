using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using System.Collections;

public class SpiderController : EnemyBase
{
    [SerializeField] StateMachine m_stateMachine;

    [SerializeField] Animator m_animator;

    [SerializeField] GameObject m_webShootPoint;

    [SerializeField] GameObject m_spiderWeb;

    [SerializeField] PlayerController m_playerController;

    [SerializeField] List<SpiderHitColliderController> m_colliders;

    [SerializeField] UnityEvent m_onDeadFinished;

    private bool m_hasNotifiedDeadFinished;

    // スポナーからの呼び出し用初期化関数
    public override void Initialize() 
    {
    
    }

    // バトル開始時の処理を行う関数
    public override void BattleStart() 
    {
    
    }

    // バトル終了時の処理を行う関数
    public override void BattleEnd() 
    {
    
    }

    private void OnEnable()
    {
        m_hasNotifiedDeadFinished = false;

        foreach (SpiderHitColliderController collider in m_colliders)
        {
            collider.SetSpiderController(this);

            collider.SetTargetable(false);
        }

        ChangeState("Encount_State");
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.L)) 
        {
            EnableDamageableState();
        }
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
        ChangeState("Dead_State");
    }

    //狙える状態にする
    public void EnableDamageableState() 
    {
        ChangeState("Damageable_State");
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
        RadialBlurController.Instance.Play(1, .2f);
    }

    public void NotifyDeadFinished()
    {
        if (m_hasNotifiedDeadFinished)
        {
            return;
        }

        m_hasNotifiedDeadFinished = true;
        m_onDeadFinished?.Invoke();
    }

    public void AttackPlayer() 
    {
        Instantiate(m_spiderWeb, m_webShootPoint.transform.position, m_webShootPoint.transform.rotation);

        if (m_playerController != null)
        {
            m_playerController.TakeDamage((byte)m_enemyData.m_attack);
        }
    }

    public Animator GetAnimator() 
    {
        return m_animator;
    }
}
