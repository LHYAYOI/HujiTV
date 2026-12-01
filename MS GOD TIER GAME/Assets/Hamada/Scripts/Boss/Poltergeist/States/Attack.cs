using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Attack", menuName = "Scriptable Objects/Poltergeist/Attack")]
public class Attack : StateBase
{
    [Header("攻撃間隔（秒）")]
    [SerializeField] float m_attackInterval = 1.0f;

    [Header("最後の発射物が到達するまで待機するか")]
    [SerializeField] bool m_waitUntilLastShotArrives = true;

    [Header("攻撃終了後にPreSelectへ戻るまでの待機時間（秒）")]
    [SerializeField] float m_postAttackDelay = 0.5f;

    PoltergeistController m_controller;
    Coroutine m_attackRoutine;

    public override void Awake()
    {
        m_attackRoutine = null;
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
        Debug.Log("Attack");

        if (m_controller == null && m_stateOwner != null)
        {
            m_controller = m_stateOwner.GetComponent<PoltergeistController>();
        }

        if (m_controller == null)
        {
            return;
        }

        StopAttackRoutine();

        if (RoutineRunner.instance != null)
        {
            m_attackRoutine = RoutineRunner.instance.RunRoutine(AttackRoutine());
        }
    }

    public override void UpdateState()
    {

    }

    public override void ExitState()
    {
        StopAttackRoutine();
    }

    private void StopAttackRoutine()
    {
        if (m_attackRoutine == null)
        {
            return;
        }

        if (RoutineRunner.instance != null)
        {
            RoutineRunner.instance.StopRoutine(m_attackRoutine);
        }

        m_attackRoutine = null;
    }

    private IEnumerator AttackRoutine()
    {
        List<QuizController> unAttackedFrames = m_controller.GetUnAttackedPictureFramesLeftToRight();
        PoltergeistAttackProjectile lastProjectile = null;

        float interval = Mathf.Max(0.0f, m_attackInterval);

        //順番に攻撃
        for (int i = 0; i < unAttackedFrames.Count; i++)
        {
            lastProjectile = m_controller.ShootObjectFromFrame(unAttackedFrames[i]);

            // 次の額縁が残っている場合のみ間隔を空ける
            if (i < unAttackedFrames.Count - 1 && interval > 0.0f)
            {
                yield return new WaitForSeconds(interval);
            }
        }

        if (m_waitUntilLastShotArrives && lastProjectile != null)
        {
            float waitElapsed = 0.0f;
            const float maxWaitSeconds = 10.0f;

            while (lastProjectile != null && waitElapsed < maxWaitSeconds)
            {
                waitElapsed += Time.deltaTime;
                yield return null;
            }
        }

        // 攻撃終了後の待機時間
        if (m_postAttackDelay > 0.0f)
        {
            yield return new WaitForSeconds(m_postAttackDelay);
        }

        m_attackRoutine = null;

        if (m_controller != null)
        {
            m_controller.ChangeState("PreSelect");
        }
    }
}
