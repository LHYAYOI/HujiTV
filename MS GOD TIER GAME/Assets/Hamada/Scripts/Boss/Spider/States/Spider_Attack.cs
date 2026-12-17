using UnityEngine;

[CreateAssetMenu(fileName = "Spider_Attack", menuName = "Scriptable Objects/Spider/Spider_Attack")]
public class Spider_Attack : StateBase
{
    SpiderController m_controller;
    bool m_isNotified;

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
        m_controller.GetAnimator().SetTrigger("Attack");
    }

    public override void UpdateState()
    {
        if (m_controller == null || m_isNotified)
        {
            return;
        }

        //アニメーション終わったら戦闘終了してアイドルに戻る
        if (m_controller.IsAnimationFinished("Attack")) 
        {
            Debug.Log("攻撃終わり");

            m_isNotified = true;
            m_controller.NotifyAttackFinished();
            m_controller.ChangeState("Idle");
        }
    }

    public override void ExitState()
    {

    }
}
