using UnityEngine;

[CreateAssetMenu(fileName = "Spider_Dead", menuName = "Scriptable Objects/Spider/Spider_Dead")]
public class Spider_Dead : StateBase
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
        m_controller.GetAnimator().SetTrigger("Dead");
    }

    public override void UpdateState()
    {
        if (m_controller == null || m_isNotified)
        {
            return;
        }

        if (m_controller.IsAnimationFinished("Dead"))
        {
            m_isNotified = true;
            m_controller.NotifyDeadFinished();
        }
    }

    public override void ExitState()
    {

    }
}
