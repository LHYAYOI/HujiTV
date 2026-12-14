using UnityEngine;

[CreateAssetMenu(fileName = "Spider_Sleep", menuName = "Scriptable Objects/Spider/Spider_Sleep")]
public class Spider_Sleep : StateBase
{
    SpiderController m_controller;

    public override void Awake()
    {

    }

    public override void Start()
    {
        m_controller = m_stateOwner.GetComponent<SpiderController>();
    }

    public override void EnterState()
    {
        m_controller.GetAnimator().SetTrigger("Sleep");
    }

    public override void UpdateState()
    {
        
    }

    public override void ExitState()
    {

    }
}
