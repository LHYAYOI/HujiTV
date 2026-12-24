using UnityEngine;

[CreateAssetMenu(fileName = "Spider_Attack", menuName = "Scriptable Objects/Spider/Spider_Attack")]
public class Spider_Attack : StateBase
{
    SpiderController m_controller;
    bool m_isNotified;
    bool m_hasEnteredAttackState;

    public override void Awake()
    {

    }

    public override void Start()
    {
        m_controller = m_stateOwner.GetComponent<SpiderController>();
    }

    public override void EnterState()
    {
        if (m_controller == null)
        {
            m_controller = m_stateOwner.GetComponent<SpiderController>();
        }

        m_isNotified = false;
        m_hasEnteredAttackState = false;

        Animator animator = m_controller != null ? m_controller.GetAnimator() : null;
        if (animator != null)
        {
            // 直前の Idle ステート遷移で未消費のまま残ったトリガーをリセットしてから攻撃へ入る
            animator.ResetTrigger("Idle");
            animator.ResetTrigger("Retreat");
            animator.SetTrigger("Attack");
        }
    }

    public override void UpdateState()
    {
        if (m_controller == null || m_isNotified)
        {
            return;
        }

        Animator animator = m_controller.GetAnimator();
        bool exitedAttackToIdle = false;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.IsName("Attack"))
            {
                m_hasEnteredAttackState = true;
            }
            else if (m_hasEnteredAttackState && stateInfo.IsName("Idle"))
            {
                exitedAttackToIdle = true;
            }
        }

        // 攻撃アニメーションが終わったら天井へ退場してから戦闘終了する
        if (m_controller.IsAnimationFinished("Attack") || exitedAttackToIdle)
        {
            Debug.Log("攻撃終わり");

            m_isNotified = true;
            m_controller.StartRetreatToCeiling();
        }
    }

    public override void ExitState()
    {

    }
}
