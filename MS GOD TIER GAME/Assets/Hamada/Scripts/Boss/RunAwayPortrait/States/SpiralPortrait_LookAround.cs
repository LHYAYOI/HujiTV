using System.Collections;
using UnityEngine;
using YasudaHaruto;

/// <summary>
/// 肖像画の見渡しステート。
/// 登場演出中またはプレイヤーが光を消す魔法を発動していたときに移行し、
/// 約2秒間きょろきょろ周囲を見渡してから黒フォグへ移動する。
/// </summary>
[CreateAssetMenu(fileName = "SpiralPortrait_LookAround", menuName = "Scriptable Objects/SpiralPortrait/LookAround")]
public class SpiralPortrait_LookAround : StateBase
{
    [SerializeField, Min(0.05f)] private float m_openEyesDuration = 0.45f;
    [SerializeField, Min(0.2f), Tooltip("きょろきょろ周囲を見渡す時間（秒）")]
    private float m_lookAroundDuration = 2.0f;
    [SerializeField, Min(0.05f)] private float m_closeEyesDuration = 0.35f;

    private SpiralPortrait m_portrait;
    private Coroutine m_routine;

    public override void Awake()
    {
        if (string.IsNullOrEmpty(m_stateName)) m_stateName = "LookAround";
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

        m_routine = RoutineRunner.instance.RunRoutine(LookAroundRoutine());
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

    private IEnumerator LookAroundRoutine()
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

        // 2. 左右をきょろきょろ見渡す
        t = 0f;
        while (t < m_lookAroundDuration)
        {
            t += Time.deltaTime;
            float progress = Mathf.Clamp01(t / m_lookAroundDuration);
            float scan = Mathf.Clamp(1.8f * Mathf.Sin(progress * Mathf.PI * 4f), -1f, 1f);
            m_portrait.SetGazeState(1f, scan, 0f);
            yield return null;
        }

        // 3. 目を閉じる
        t = 0f;
        while (t < m_closeEyesDuration)
        {
            t += Time.deltaTime;
            float eyes = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / m_closeEyesDuration));
            m_portrait.SetGazeState(eyes, 0f, 0f);
            yield return null;
        }

        m_portrait.SetGazeState(0f, 0f, 0f);
        m_routine = null;

        PortraitBattleManager manager = m_portrait.BattleManager;
        if (manager == null || !manager.IsRunning) yield break;

        // 登場時は下の黒フォグへ戻る。戦闘中は通り抜けて反対側の黒フォグへ交互に移動する。
        if (manager.IsIntroduction)
        {
            m_portrait.PrepareReturnToLowerFog();
            m_portrait.ChangeState("Descend");
        }
        else if (m_portrait.IsInUpperFog)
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
