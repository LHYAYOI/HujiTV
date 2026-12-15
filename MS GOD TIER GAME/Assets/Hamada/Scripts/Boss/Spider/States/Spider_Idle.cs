using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "Spider_Idle", menuName = "Scriptable Objects/Spider/Spider_Idle")]
public class Spider_Idle : StateBase
{
    [SerializeField] float m_LeaveTime = 10;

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
        m_controller.GetAnimator().SetTrigger("Idle");
    }

    public override void UpdateState()
    {
        
    }

    public override void ExitState()
    {

    }

    private IEnumerator LeaveRoutine()
    {
        float elapsedTime = 0f;

        while (elapsedTime < m_LeaveTime)
        {
            elapsedTime += Time.deltaTime;
            yield return null;
        }
    }
}
