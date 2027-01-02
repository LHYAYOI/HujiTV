using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public class BattleManager : MonoBehaviour
{
    [SerializeField] private ActiveEnemyManager m_activeEnemyManager;

    private EnemySpawnManager m_spawnManager;
    private BattleData m_currentBattleData;
    private UnityEvent m_onFinishEvent;
    private Coroutine m_battleCoroutine;
    
    public static BattleManager Instance {  get; private set; }

    // Emitted before cleanup, only when the full starting roster left the active list.
    public event System.Action<IReadOnlyList<EnemyBase>> EnemiesCleared;

    private bool m_isBattleFlag;
    public static bool IsBattleFlag => Instance?.m_isBattleFlag ?? false;
    public ActiveEnemyManager ActiveEnemyManager => m_activeEnemyManager;



    private void Awake()
    {
        m_spawnManager = FindAnyObjectByType<EnemySpawnManager>();
        if (m_activeEnemyManager == null)
        {
            m_activeEnemyManager = FindAnyObjectByType<ActiveEnemyManager>();
        }
        Instance = this; 
    }

    public static void SetCurrentBattleData(BattleData battleData)
    {
        if (Instance == null)
        {
            return;
        }
        Instance.m_currentBattleData = battleData;
    }

    public static void StartBattle(UnityEvent onFinishEvent)
    {
        if (Instance == null || Instance.m_activeEnemyManager == null)
        {
            return;
        }

        if(Instance.m_isBattleFlag)
        {
            return;
        }

        Instance.m_isBattleFlag = true;
        Instance.m_onFinishEvent = onFinishEvent;

        Instance.m_battleCoroutine = Instance.StartCoroutine(Instance.BattleCoroutine());
    }

    /// <summary>デバッグスキップや強制遷移時に進行中のバトルを安全に中断する。</summary>
    public static void CancelBattle()
    {
        if (Instance == null || !Instance.m_isBattleFlag)
        {
            return;
        }

        if (Instance.m_battleCoroutine != null)
        {
            Instance.StopCoroutine(Instance.m_battleCoroutine);
            Instance.m_battleCoroutine = null;
        }

        Instance.m_onFinishEvent = null;
        Instance.m_isBattleFlag = false;
    }

  

    private IEnumerator BattleCoroutine()
    {
        if(m_currentBattleData == null)
        {
            m_isBattleFlag = false;
            m_battleCoroutine = null;
            yield break;
        }
        
        // バトルの情報
        float startTime = Time.time;
        float lastSpawnTime = startTime;


        // エネミーをバトル開始状態にする
        var participants = m_activeEnemyManager.GetActiveEnemies().ToArray();
        int expectedCount = m_currentBattleData.SpawnIds != null && m_currentBattleData.SpawnIds.Count > 0
            ? m_currentBattleData.SpawnIds.Count
            : participants.Length;
        m_activeEnemyManager.SetAllActiveEnemiesToBattleStart();

        // バトル始まります
        float time = 0.0f;
        time = Time.time;

        while(true)
        {
            yield return null;

            // 全ての敵が倒された場合はバトル終了イベントを呼び出す
            if (m_activeEnemyManager.GetActiveEnemies().Count() == 0)
            {
                if (participants.Length > 0 && participants.Length == expectedCount)
                    EnemiesCleared?.Invoke(participants);
                break;
            }

            if(m_currentBattleData.HasTimeLimit)
            {
                // バトル時間が経過するまで待機する
                if (Time.time - time > m_currentBattleData.BattleTime)
                {
                    // アクティブな敵が残っている場合はバトルを終了する
                    if (m_activeEnemyManager.GetActiveEnemies().Count() != 0)
                    {
                        m_activeEnemyManager.SetAllActiveEnemiesToBattleEnd();
                    }
                    break;
                }
            }
   
        }
        

        UnityEvent finishEvent = m_onFinishEvent;
        m_onFinishEvent = null;
        m_battleCoroutine = null;
        m_isBattleFlag = false;
        // 終了コールバック内から次のバトル（例：肖像画戦→ボス戦）をそのまま開始できるように先にフラグを戻す
        finishEvent?.Invoke();

        yield return null;
    }
}
