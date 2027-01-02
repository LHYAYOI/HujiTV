using System.Collections.Generic;
using UnityEngine;

public class BattleData : MonoBehaviour
{
    [SerializeField] private float m_battleTime;
    [SerializeField] private List<int> m_spawnIds;

    [Header("制限時間の有無（無しの場合はチェックを外す）")]
    [SerializeField] private bool m_hasTimeLimit = true;

    public float BattleTime => m_battleTime;

    public List<int> SpawnIds => m_spawnIds;

    public bool HasTimeLimit => m_hasTimeLimit;

    /// <summary>コード生成フォールバック用のランタイム初期化。</summary>
    public void ConfigureRuntime(bool hasTimeLimit, float battleTime = 0f, int expectedEnemyCount = 1)
    {
        m_hasTimeLimit = hasTimeLimit;
        m_battleTime = battleTime;
        m_spawnIds = new List<int>(Mathf.Max(0, expectedEnemyCount));
        for (int i = 0; i < expectedEnemyCount; i++)
        {
            m_spawnIds.Add(0);
        }
    }
}
