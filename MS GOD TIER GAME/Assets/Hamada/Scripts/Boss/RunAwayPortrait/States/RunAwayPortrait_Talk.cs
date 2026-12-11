using UnityEngine;

[CreateAssetMenu(fileName = "RunAwayPortrait_Talk", menuName = "Scriptable Objects/RunAwayPortrait/Talk")]
public class RunAwayPortrait_Talk : StateBase
{
    RunAwayPortraitController m_controller;

    public override void Awake()
    {
    }

    public override void Start()
    {
        if (m_stateOwner != null)
        {
            m_controller = m_stateOwner.GetComponent<RunAwayPortraitController>();
        }
    }

    public override void EnterState()
    {
        if (m_controller == null && m_stateOwner != null)
        {
            m_controller = m_stateOwner.GetComponent<RunAwayPortraitController>();
        }

        if (m_controller == null)
        {
            return;
        }

        m_controller.StartTalk();
    }

    public override void UpdateState()
    {
    }

    public override void ExitState()
    {
    }
}
