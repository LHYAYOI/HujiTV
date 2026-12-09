using UnityEngine;

[CreateAssetMenu(fileName = "RunAwayPortrait_Teleport", menuName = "Scriptable Objects/RunAwayPortrait/Teleport")]
public class RunAwayPortrait_Teleport : StateBase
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
        if (m_controller == null)
        {
            return;
        }

        m_controller.StartTeleport();
    }

    public override void UpdateState()
    {
    }

    public override void ExitState()
    {
    }
}
