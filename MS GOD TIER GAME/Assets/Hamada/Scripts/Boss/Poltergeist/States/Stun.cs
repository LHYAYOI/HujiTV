using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "Stun", menuName = "Scriptable Objects/Poltergeist/Stun")]
public class Stun : StateBase
{
    [SerializeField] float m_stunDuration;
    [SerializeField, Min(0f), Tooltip("ExitStunトリガー発火後、Stun_Exitアニメーションが終わるまで待つ秒数（0で即PreSelectへ移行）")]
    float m_exitStunDuration = 1.0f;

    bool m_startTimerFlag = false;
    bool m_isExitingStun = false;

    float m_timer;

    PoltergeistController m_controller;
    Coroutine m_bringBackRoutine;
    Coroutine m_exitStunRoutine;

    public override void Awake()
    {
        m_bringBackRoutine = null;
        m_exitStunRoutine = null;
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
        m_isExitingStun = false;

        StopRoutines();

        if (m_controller != null)
        {
            m_controller.StartSwirlAllFramesToDefaultMaterial();
        }

        m_bringBackRoutine = RoutineRunner.instance.RunRoutine(BringBackBodyPartsRoutine());
    }

    public override void UpdateState()
    {
        if (!m_startTimerFlag || m_isExitingStun)
        {
            return;
        }

        m_timer += Time.deltaTime;

        if (m_timer >= m_stunDuration)
        {
            m_isExitingStun = true;
            if (RoutineRunner.instance != null)
            {
                m_exitStunRoutine = RoutineRunner.instance.RunRoutine(ExitStunRoutine());
            }
            else if (m_controller != null)
            {
                m_controller.SetAnimationTrigger("ExitStun");
                m_controller.ChangeState("PreSelect");
            }
        }
    }

    public override void ExitState()
    {
        StopRoutines();

        if (m_controller != null)
        {
            m_controller.StopPanting();
            m_controller.StunStateCollidersActivateFlag(false);
        }
    }

    private void StopRoutines()
    {
        if (m_bringBackRoutine != null && RoutineRunner.instance != null)
        {
            RoutineRunner.instance.StopRoutine(m_bringBackRoutine);
            m_bringBackRoutine = null;
        }

        if (m_exitStunRoutine != null && RoutineRunner.instance != null)
        {
            RoutineRunner.instance.StopRoutine(m_exitStunRoutine);
            m_exitStunRoutine = null;
        }
    }

    IEnumerator BringBackBodyPartsRoutine()
    {
        yield return m_controller.ResetBodyPartsPosition(2);

        m_bringBackRoutine = null;
        m_startTimerFlag = true;

        m_controller.SetBodyMeshFlag(true);
        m_controller.ResetAnimationTrigger("ExitStun");
        m_controller.SetAnimationTrigger("EncountDamaged");

        m_controller.StunStateCollidersActivateFlag(true);
        m_controller.StartPanting();
    }

    IEnumerator ExitStunRoutine()
    {
        if (m_controller != null)
        {
            m_controller.StopPanting();
            m_controller.StunStateCollidersActivateFlag(false);
            m_controller.SetAnimationTrigger("ExitStun");
        }

        if (m_exitStunDuration > 0f)
        {
            yield return new WaitForSeconds(m_exitStunDuration);
        }

        m_exitStunRoutine = null;

        if (m_controller != null)
        {
            //m_controller.SetBodyMeshFlag(false);
            m_controller.ChangeState("PreSelect");
        }
    }
}
