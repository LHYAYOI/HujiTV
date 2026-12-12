using UnityEngine;

//RunAwayPortraitが話している間（1秒ごとのうなずき挙動）を制御するステート
[CreateAssetMenu(fileName = "RunAwayPortrait_Talk", menuName = "Scriptable Objects/RunAwayPortrait/Talk")]
public class RunAwayPortrait_Talk : StateBase
{
    RunAwayPortraitController m_controller;

    public override void Awake()
    {
    }

    //ステート初期化時：所有者のRunAwayPortraitController参照を取得する
    public override void Start()
    {
        if (m_stateOwner != null)
        {
            m_controller = m_stateOwner.GetComponent<RunAwayPortraitController>();
        }
    }

    //ステート開始時：うなずき挙動を開始する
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
