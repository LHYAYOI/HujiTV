using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "PreSelect", menuName = "Scriptable Objects/Poltergeist/PreSelect")]
public class PreSelect : StateBase
{
    PoltergeistController m_controller;
    Coroutine m_preSelectRoutine;

    public override void Awake()
    {
        m_preSelectRoutine = null;
    }

    public override void Start()
    {
        m_controller = m_stateOwner.GetComponent<PoltergeistController>();
    }

    public override void EnterState()
    {
        if (m_preSelectRoutine != null && RoutineRunner.instance != null)
        {
            RoutineRunner.instance.StopRoutine(m_preSelectRoutine);
            m_preSelectRoutine = null;
        }

        m_preSelectRoutine = RoutineRunner.instance.RunRoutine(PreSelectRoutine());
    }

    public override void UpdateState()
    {

    }

    public override void ExitState()
    {
        if (m_preSelectRoutine != null && RoutineRunner.instance != null)
        {
            RoutineRunner.instance.StopRoutine(m_preSelectRoutine);
            m_preSelectRoutine = null;
        }
    }

    IEnumerator PreSelectRoutine() 
    {
        //体全体を下に移動（初期位置基準で移動し、Attackからのループ時に足が沈み続けないようにする）
        yield return m_controller.MoveAllPartsToOffsetRoutine(new Vector3(0, -10, 0), 2);

        m_controller.SetBodyMeshFlag(false);
        m_controller.RegisterRandomQuizProcess();
        m_controller.ApplyQuizMaterialsToAllFrames();

        //３つの額縁を上に移動
        yield return m_controller.MoveUpperBodyToOffsetRoutine(new Vector3(0, 0, -2.5f), 2);

        m_preSelectRoutine = null;

        //アニメーション終わったら選択に移行
        m_controller.ChangeState("Select");
    }
}
