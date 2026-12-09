using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "Select", menuName = "Scriptable Objects/Poltergeist/Select")]
public class Select : StateBase
{
    [SerializeField] float m_timeLimit;

    [Header("時間切れ時の元の絵への渦切り替え設定")]
    [SerializeField] float m_revertSwirlDuration = 0.8f;
    [SerializeField] bool m_waitForRevertSwirl = true;

    float m_timer = 0;
    bool m_isTimeUp = false;

    PoltergeistController m_controller;
    Coroutine m_timeUpRoutine;

    public override void Awake()
    {
        m_timeUpRoutine = null;
        m_isTimeUp = false;
    }

    public override void Start()
    {
        m_controller = m_stateOwner.GetComponent<PoltergeistController>();
    }

    public override void EnterState()
    {
        StopTimeUpRoutine();

        m_timer = 0;
        m_isTimeUp = false;
        m_controller.ResetPictureFrameAttackedFlags();
        m_controller.ApplyQuizMaterialsToAllFrames();
        m_controller.SelectStateCollidersActivateFlag(true);
    }

    public override void UpdateState()
    {
        if (m_isTimeUp)
        {
            return;
        }

        m_timer += Time.deltaTime;

        if (m_timer >= m_timeLimit) 
        {
            m_isTimeUp = true;
            m_controller.SelectStateCollidersActivateFlag(false);

            if (RoutineRunner.instance != null)
            {
                m_timeUpRoutine = RoutineRunner.instance.RunRoutine(TimeUpRoutine());
            }
            else
            {
                m_controller.StartSwirlAllFramesToDefaultMaterial(m_revertSwirlDuration);
                m_controller.ChangeState("Attack");
            }
        }
    }

    public override void ExitState()
    {
        StopTimeUpRoutine();

        if (m_controller != null)
        {
            m_controller.SelectStateCollidersActivateFlag(false);
        }
    }

    private void StopTimeUpRoutine()
    {
        if (m_timeUpRoutine == null)
        {
            return;
        }

        if (RoutineRunner.instance != null)
        {
            RoutineRunner.instance.StopRoutine(m_timeUpRoutine);
        }

        m_timeUpRoutine = null;
    }

    //時間切れ時に渦演出で全額縁を元の絵に戻してからAttackへ移行する
    private IEnumerator TimeUpRoutine()
    {
        if (m_controller != null)
        {
            if (m_waitForRevertSwirl)
            {
                yield return m_controller.SwirlAllFramesToDefaultMaterialRoutine(m_revertSwirlDuration);
            }
            else
            {
                m_controller.StartSwirlAllFramesToDefaultMaterial(m_revertSwirlDuration);
            }
        }

        m_timeUpRoutine = null;

        if (m_controller != null)
        {
            m_controller.ChangeState("Attack");
        }
    }
}
