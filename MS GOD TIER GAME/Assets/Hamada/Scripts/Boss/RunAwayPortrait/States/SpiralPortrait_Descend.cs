using System.Collections;
using UnityEngine;
using YasudaHaruto;

/// <summary>
/// 肖像画の下降ステート。
/// Enter 時に SpiralPortrait.DescendRoutine(目的位置, 時間) を呼び出し、
/// 下降完了後に LookAround / Attack または黒フォグ帰還完了処理へ移行する。
/// </summary>
[CreateAssetMenu(fileName = "SpiralPortrait_Descend", menuName = "Scriptable Objects/SpiralPortrait/Descend")]
public class SpiralPortrait_Descend : StateBase
{
    private SpiralPortrait m_portrait;
    private Coroutine m_routine;

    public override void Awake()
    {
        if (string.IsNullOrEmpty(m_stateName)) m_stateName = "Descend";
        m_routine = null;
    }

    public override void Start()
    {
        if (m_stateOwner != null)
        {
            m_portrait = m_stateOwner.GetComponent<SpiralPortrait>();
        }
    }

    public override void EnterState()
    {
        if (m_portrait == null && m_stateOwner != null)
        {
            m_portrait = m_stateOwner.GetComponent<SpiralPortrait>();
        }

        StopRoutine();
        if (m_portrait == null || RoutineRunner.instance == null) return;

        m_routine = RoutineRunner.instance.RunRoutine(DescendAndNextRoutine());
    }

    public override void ExitState()
    {
        StopRoutine();
    }

    private void StopRoutine()
    {
        if (m_routine != null && RoutineRunner.instance != null)
        {
            RoutineRunner.instance.StopRoutine(m_routine);
        }
        m_routine = null;
    }

    private IEnumerator DescendAndNextRoutine()
    {
        PortraitBattleManager manager = m_portrait.BattleManager;

        yield return m_portrait.DescendRoutine(m_portrait.PendingMoveTarget, m_portrait.PendingMoveDuration);
        m_routine = null;

        if (m_portrait == null || manager == null || !manager.IsRunning) yield break;

        if (m_portrait.IsReturningToFog)
        {
            m_portrait.IsInUpperFog = false;
            manager.OnPortraitEnteredFog();
            yield break;
        }

        bool safe = manager.IsIntroduction || manager.HasCastExtinguishSpell;
        m_portrait.ChangeState(safe ? "LookAround" : "Attack");
    }
}
