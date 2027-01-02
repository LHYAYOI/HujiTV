using System.Collections;
using UnityEngine;
using YasudaHaruto;

/// <summary>
/// 肖像画の攻撃ステート。
/// 時間切れまたは正しい魔法を撃っていなかったときに移行し、
/// プレイヤーへHPダメージ＋暴れ・カメラ揺れ・インク演出を与えてから反対側の黒フォグへ退避する。
/// </summary>
[CreateAssetMenu(fileName = "SpiralPortrait_Attack", menuName = "Scriptable Objects/SpiralPortrait/Attack")]
public class SpiralPortrait_Attack : StateBase
{
    [SerializeField, Min(0.05f)] private float m_openEyesDuration = 0.35f;
    [SerializeField, Min(0.05f)] private float m_alertDuration = 0.55f;
    [SerializeField, Min(0.2f)] private float m_rampageDuration = 1.3f;
    [SerializeField, Min(0.05f)] private float m_closeEyesDuration = 0.3f;
    [SerializeField] private byte m_damage = 1;

    private SpiralPortrait m_portrait;
    private Coroutine m_routine;

    public override void Awake()
    {
        if (string.IsNullOrEmpty(m_stateName)) m_stateName = "Attack";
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

        m_routine = RoutineRunner.instance.RunRoutine(AttackRoutine());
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

    private IEnumerator AttackRoutine()
    {
        // 1. 目を開く
        float t = 0f;
        while (t < m_openEyesDuration)
        {
            t += Time.deltaTime;
            float eyes = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / m_openEyesDuration));
            m_portrait.SetGazeState(eyes, 0f, 0f);
            yield return null;
        }

        // 2. 目が赤く光る（発見）
        t = 0f;
        while (t < m_alertDuration)
        {
            t += Time.deltaTime;
            float alert = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / m_alertDuration));
            m_portrait.SetGazeState(1f, 0f, alert);
            yield return null;
        }

        // 3. 攻撃ヒット（HPダメージ＋暴れ＋カメラ揺れ＋インク汚れ）
        m_portrait.SetGazeState(1f, 0f, 1f);
        m_portrait.StartRampage();
        PortraitBattleManager manager = m_portrait.BattleManager;
        manager?.OnPortraitAttackHit(m_damage);

        yield return new WaitForSeconds(m_rampageDuration);

        // 4. 目を閉じる
        t = 0f;
        while (t < m_closeEyesDuration)
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / m_closeEyesDuration));
            m_portrait.SetGazeState(k, 0f, k);
            yield return null;
        }

        m_portrait.SetGazeState(0f, 0f, 0f);
        m_routine = null;

        if (manager == null || !manager.IsRunning) yield break;

        // 通り抜けて反対側の黒フォグへ移動する
        if (m_portrait.IsInUpperFog)
        {
            m_portrait.PrepareReturnToLowerFog();
            m_portrait.ChangeState("Descend");
        }
        else
        {
            m_portrait.PrepareReturnToUpperFog();
            m_portrait.ChangeState("Ascend");
        }
    }
}
