using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "Attacked", menuName = "Scriptable Objects/Poltergeist/Attacked")]
public class Attacked : StateBase
{
    [Header("やられ演出の時間（秒）")]
    [SerializeField] float m_reactionDuration = 2.2f;

    [Header("演出終了後にPreSelectへ戻すか")]
    [SerializeField] bool m_returnToPreSelect = true;

    PoltergeistController m_controller;
    Coroutine m_attackedRoutine;

    public override void Awake()
    {
        m_attackedRoutine = null;
    }

    public override void Start()
    {
        if (m_stateOwner != null)
        {
            m_controller = m_stateOwner.GetComponent<PoltergeistController>();
        }
    }

    public override void EnterState()
    {
        Debug.Log("Attacked");

        if (m_controller == null && m_stateOwner != null)
        {
            m_controller = m_stateOwner.GetComponent<PoltergeistController>();
        }

        if (m_controller == null)
        {
            return;
        }

        StopAttackedRoutine();

        m_controller.StartHitReaction(m_reactionDuration);

        if (RoutineRunner.instance != null)
        {
            m_attackedRoutine = RoutineRunner.instance.RunRoutine(AttackedRoutine());
        }
    }

    public override void UpdateState()
    {

    }

    public override void ExitState()
    {
        bool wasInterrupted = m_attackedRoutine != null;
        StopAttackedRoutine();

        if (wasInterrupted && m_controller != null)
        {
            m_controller.StopHitReaction(false);
        }
    }

    private void StopAttackedRoutine()
    {
        if (m_attackedRoutine == null)
        {
            return;
        }

        if (RoutineRunner.instance != null)
        {
            RoutineRunner.instance.StopRoutine(m_attackedRoutine);
        }

        m_attackedRoutine = null;
    }

    private IEnumerator AttackedRoutine()
    {
        float waitDuration = Mathf.Max(0.1f, m_reactionDuration);
        yield return new WaitForSeconds(waitDuration);

        m_attackedRoutine = null;

        if (m_controller != null)
        {
            if (m_controller.GetAttackedCount() >= 2)
            {
                m_controller.StopHitReaction(true);
                m_controller.ChangeState("Death");
            }
            else if (m_returnToPreSelect)
            {
                //PreSelectへ移行するときだけ浮遊ノイズへ滑らかにトランジションさせる
                m_controller.StopHitReaction(true);
                m_controller.ChangeState("PreSelect");
            }
            else
            {
                m_controller.StopHitReaction(false);
            }
        }
    }
}
