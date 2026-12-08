using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "Stun", menuName = "Scriptable Objects/Poltergeist/Stun")]
public class Stun : StateBase
{
    [SerializeField] float m_stunDuration;

    bool m_startTimerFlag = false;

    float m_timer;

    PoltergeistController m_controller;
    Coroutine m_bringBackRoutine;

    public override void Awake()
    {

    }

    public override void Start()
    {
        m_controller = m_stateOwner.GetComponent<PoltergeistController>();
    }

    public override void EnterState()
    {
        Debug.Log("スタン");

        m_timer = 0;

        m_startTimerFlag = false;

        if (m_bringBackRoutine != null)
        {
            RoutineRunner.instance.StopRoutine(m_bringBackRoutine);
        }

        if (m_controller != null)
        {
            m_controller.StartSwirlAllFramesToDefaultMaterial();
        }

        m_bringBackRoutine = RoutineRunner.instance.RunRoutine(BringBackBodyPartsRoutine());
    }

    public override void UpdateState()
    {
        if (!m_startTimerFlag) 
        {
            return;
        }

        m_timer += Time.deltaTime;

        if (m_timer >= m_stunDuration) 
        {
            //m_controller.SetBodyMeshFlag(false);
            m_controller.ChangeState("PreSelect");
        }
    }

    public override void ExitState()
    {
        if (m_bringBackRoutine != null && RoutineRunner.instance != null)
        {
            RoutineRunner.instance.StopRoutine(m_bringBackRoutine);
            m_bringBackRoutine = null;
        }

        if (m_controller != null)
        {
            m_controller.StopPanting();
            m_controller.StunStateCollidersActivateFlag(false);
        }
    }

    IEnumerator BringBackBodyPartsRoutine()
    {
        yield return m_controller.ResetBodyPartsPosition(2);

        m_bringBackRoutine = null;
        m_startTimerFlag = true;


        m_controller.SetBodyMeshFlag(true);
        m_controller.SetAnimationTrigger("EncountDamaged");

        m_controller.StunStateCollidersActivateFlag(true);
        m_controller.StartPanting();
    }
}
