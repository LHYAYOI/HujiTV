//-----------------------------------------------
// EnemyDeathTextHub.cs
// 制作日：2026/12/14
// 概要：敵の撃破時セリフ再生リクエストをシーン上の EnemyDeathTextManager へ仲介する静的イベントハブ
//-----------------------------------------------
using System;
using UnityEngine;

public static class EnemyDeathTextHub
{
    public static event Action<Vector3, Vector2, DeathTextData> OnPlayTextRequested;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticEvents()
    {
        OnPlayTextRequested = null;
    }

    // 既定スケール（左右反転）で撃破時セリフの再生をリクエストする
    public static void RequestPlayText(Vector3 worldPosition, DeathTextData deathTextData)
    {
        if (deathTextData == null)
        {
            return;
        }

        RequestPlayText(worldPosition, deathTextData.GetScaleReversed(), deathTextData);
    }

    // スケールを指定して撃破時セリフの再生をリクエストする
    public static void RequestPlayText(Vector3 worldPosition, Vector2 scale, DeathTextData deathTextData)
    {
        if (deathTextData == null)
        {
            return;
        }

        OnPlayTextRequested?.Invoke(worldPosition, scale, deathTextData);
    }
}
