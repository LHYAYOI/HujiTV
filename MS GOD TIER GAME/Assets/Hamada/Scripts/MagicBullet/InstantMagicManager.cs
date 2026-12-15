using System;
using UnityEngine;

public class InstantMagicManager : MonoBehaviour
{
    public static InstantMagicManager Instance { get; private set; }

    // このマネージャー経由で即時魔法が発動したときのイベント。
    public event Action<MagicData> OnInstantMagicExecuted;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void Execute(MagicData magicData)
    {
        Execute(PLAYER_SLOT.PLAYER1, magicData);
    }

    public void Execute(PLAYER_SLOT slot, MagicData magicData)
    {
        if (magicData == null)
        {
            return;
        }

        // 魔法固有の演出・処理が Prefab として設定されていれば生成して実行する
        if (magicData.InstantMagicPrefab != null)
        {
            InstantMagicBase instance = Instantiate(magicData.InstantMagicPrefab, transform.position, Quaternion.identity);
            instance.Execute();
        }

        OnInstantMagicExecuted?.Invoke(magicData);
    }
}
