using UnityEngine;
using YasudaHaruto;

/// <summary>
/// 肖像画戦の待機ステート。
/// プレイヤーが正しい魔法（光を消す）を調べて発動するまでのカウントダウン（初期15秒）を計測し、
/// 魔法発動または時間切れで Ascend（下フォグから）または Descend（上フォグから）へ移行する。
/// </summary>
[CreateAssetMenu(fileName = "SpiralPortrait_Wait", menuName = "Scriptable Objects/SpiralPortrait/Wait")]
public class SpiralPortrait_Wait : StateBase
{
    [SerializeField, Min(0.5f), Tooltip("プレイヤーが魔法を調べるためのカウントダウン時間（秒）")]
    private float m_countdownDuration = 15.0f;

    private SpiralPortrait m_portrait;
    private float m_timer;
    private bool m_transitioned;

    public float CountdownDuration => m_countdownDuration;

    public override void Awake()
    {
        if (string.IsNullOrEmpty(m_stateName)) m_stateName = "Wait";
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

        m_timer = 0f;
        m_transitioned = false;

        if (m_portrait == null) return;

        m_portrait.SetGazeState(0f, 0f, 0f);
        m_portrait.BattleManager?.OnEnterWaitState(m_countdownDuration);
    }

    public override void UpdateState()
    {
        if (m_transitioned || m_portrait == null) return;

        PortraitBattleManager manager = m_portrait.BattleManager;
        if (manager == null || !manager.IsRunning) return;

        m_timer += Time.deltaTime;
        float remaining = Mathf.Max(0f, m_countdownDuration - m_timer);
        manager.UpdateWaitCountdown(m_timer, m_countdownDuration, remaining, Time.deltaTime);

        // 正しい魔法（光を消す）を撃ったら即座に移動開始、未発動ならカウントダウン終了で移動開始
        bool timedOut = m_timer >= m_countdownDuration && !manager.HasCastExtinguishSpell;
        if (manager.HasCastExtinguishSpell || m_timer >= m_countdownDuration)
        {
            m_transitioned = true;
            manager.OnExitWaitState(timedOut);
            m_portrait.PrepareMoveToCenter(false);
            string nextState = m_portrait.IsInUpperFog ? "Descend" : "Ascend";
            m_portrait.ChangeState(nextState);
        }
    }

    public override void ExitState()
    {
        if (!m_transitioned && m_portrait != null)
        {
            m_portrait.BattleManager?.StopWatchTick();
        }
        m_transitioned = false;
    }
}
