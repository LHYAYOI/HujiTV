using UnityEngine;

//RunAwayPortraitがお化けを生成している間（Frameの紫発光＋Z軸左右揺れ）を制御するステート
[CreateAssetMenu(fileName = "RunAwayPortrait_SpawnGhost", menuName = "Scriptable Objects/RunAwayPortrait/SpawnGhost")]
public class RunAwayPortrait_SpawnGhost : StateBase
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

    //ステート開始時：Frameの紫発光とZ軸の左右揺れを開始する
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

        m_controller.StartSpawnGhost();
    }

    public override void UpdateState()
    {
    }

    //ステート終了時：Frameの紫発光をオフにして元の見た目へ戻す
    public override void ExitState()
    {
        if (m_controller != null)
        {
            m_controller.StopFrameGlow();
        }
    }
}
