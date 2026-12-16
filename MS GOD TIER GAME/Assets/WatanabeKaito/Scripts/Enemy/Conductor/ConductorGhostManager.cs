using System.Collections;
using UnityEngine;

public class ConductorGhostManager : EnemyBase, IMagicReceiver
{
    private enum CONDUCTOR_HIT_TARGET_TYPE
    {
        MAESTRO_BODY, // 指揮者オバケ本体（火をつける対象）
        LEFT_UPPER,   // 左タンス上段の引き出し（互換用・自動閉鎖）
        RIGHT_UPPER,  // 右タンス上段の引き出し（閉める対象）
        RIGHT_LOWER   // 右タンス下段の引き出し（新仕様では未使用）
    }

    [Header("マエストロ本体のTargetable")]
    [SerializeField] private TargetableObject m_maestroTargetable;

    [Header("左タンス上の引き出しのTargetable")]
    [SerializeField] private TargetableObject m_upperDrawerTargetable;

    [Header("右タンス上の引き出しのTargetable")]
    [SerializeField] private TargetableObject m_rightUpperDrawerTargetable;

    [Header("右タンス下の引き出しのTargetable")]
    [SerializeField] private TargetableObject m_lowerDrawerTargetable;

    [Header("指揮者お化け")]
    [SerializeField] private ConductorGhost m_conductorGhost;

    [Header("撃破時セリフ設定")]
    [SerializeField] private Vector3 m_maestroDeathTextOffset = new Vector3(0f, 1.55f, 0f);

    private bool m_battleStartFlag = false; // 戦闘（照準）開始フラグ
    private bool m_stealthControlledFlag = false; // 外部ステルス戦闘コントローラー制御中フラグ
    private CONDUCTOR_HIT_TARGET_TYPE m_pendingHitTargetType = CONDUCTOR_HIT_TARGET_TYPE.MAESTRO_BODY; // 魔法判定対象
    private bool m_clearingFlag = false; // クリア退散演出中フラグ
    private bool m_battleEndFlag = false; // 戦闘終了フラグ
    private bool m_wasDefeatedFlag = false; // 撃破完了フラグ
    private bool m_hasPlayedDeathTextFlag = false; // 撃破時セリフの重複表示防止フラグ

    public bool WasDefeated => m_wasDefeatedFlag;
    public ConductorGhost ConductorGhost => m_conductorGhost;

    protected override void Awake()
    {
        base.Awake();
    }

    private void Start()
    {
        if (!m_battleStartFlag)
        {
            SetTargetableSafe(m_maestroTargetable, false);
            SetTargetableSafe(m_upperDrawerTargetable, false);
            SetTargetableSafe(m_rightUpperDrawerTargetable, false);
            SetTargetableSafe(m_lowerDrawerTargetable, false);
        }
    }

    private void SetTargetableSafe(TargetableObject targetable, bool targetableFlag)
    {
        if (targetable != null)
        {
            targetable.SetTargetable(targetableFlag);
        }
    }

    public override void Initialize()
    {
        if (m_conductorGhost != null)
        {
            m_conductorGhost.EnsureInitialized();
        }
    }

    public override void BattleStart()
    {
        StartBattle();
    }

    public override void BattleEnd()
    {
        EndBattle();
    }

    // ステルス戦闘コントローラーからの制御モードを有効化する
    public void SetStealthControlMode(bool stealthControlledFlag)
    {
        m_stealthControlledFlag = stealthControlledFlag;
        if (m_conductorGhost != null)
        {
            m_conductorGhost.EnsureInitialized();
        }
    }

    // ステルス読み書きタイムの照準 ON/OFF を切り替える
    public void SetStealthTargetsEnabled(bool enabledFlag)
    {
        m_battleStartFlag = enabledFlag;
        if (m_conductorGhost != null)
        {
            m_conductorGhost.SetStealthTargetsEnabled(enabledFlag);
        }
    }

    private void Update()
    {
        if (m_stealthControlledFlag || m_battleEndFlag || m_clearingFlag)
        {
            return;
        }

        BattleEndCheck();
    }

    public bool IsBothClearedFlag()
    {
        return m_conductorGhost != null && m_conductorGhost.AreAllDrawersClosedFlag();
    }

    public bool IsBothResolvedOrClosingFlag()
    {
        return m_conductorGhost != null && m_conductorGhost.IsBothResolvedOrClosingFlag();
    }

    // クリア時の四方退散と撃破記録を実行する（ステルスコントローラーからも呼ばれる）
    public IEnumerator ClearAndDisperseCoroutine(System.Action onPathClearedCallback = null)
    {
        if (m_clearingFlag || m_battleEndFlag)
        {
            onPathClearedCallback?.Invoke();
            yield break;
        }

        m_clearingFlag = true;
        SetTargetableSafe(m_maestroTargetable, false);
        SetTargetableSafe(m_upperDrawerTargetable, false);
        SetTargetableSafe(m_rightUpperDrawerTargetable, false);
        SetTargetableSafe(m_lowerDrawerTargetable, false);

        if (m_conductorGhost != null)
        {
            m_conductorGhost.PrepareBattleClear();
            yield return StartCoroutine(m_conductorGhost.DisperseAllSwarmGhostsCoroutine(() =>
            {
                CompleteBattleClear();
                onPathClearedCallback?.Invoke();
            }));
        }
        else
        {
            CompleteBattleClear();
            onPathClearedCallback?.Invoke();
        }
    }

    // 時間切れ時の 3 分岐反撃シーケンスを実行する
    public IEnumerator ExecuteTimeoutSequenceCoroutine(
        Transform playerTransform,
        Vector3 leftCorridorOrigin,
        Vector3 rightCorridorOrigin,
        System.Action onShowMaestroAlert = null,
        System.Action onFirstGhostReachPlayer = null)
    {
        m_battleStartFlag = false;
        SetTargetableSafe(m_maestroTargetable, false);
        SetTargetableSafe(m_upperDrawerTargetable, false);
        SetTargetableSafe(m_rightUpperDrawerTargetable, false);
        SetTargetableSafe(m_lowerDrawerTargetable, false);

        if (m_conductorGhost != null)
        {
            yield return StartCoroutine(m_conductorGhost.ExecuteTimeoutSequenceCoroutine(
                playerTransform,
                leftCorridorOrigin,
                rightCorridorOrigin,
                onShowMaestroAlert,
                onFirstGhostReachPlayer));
        }

        m_battleEndFlag = true;

        if (m_activeEnemyManager != null)
        {
            m_activeEnemyManager.RemoveActiveEnemy(this);
        }
    }

    // 十字路通過時に右引き出しからの群れ湧き出しを停止する
    public void StopRightEmergeOnPassThrough()
    {
        if (m_conductorGhost != null)
        {
            m_conductorGhost.StopRightEmergeOnPassThrough();
        }
    }

    // 時間切れ時に右引き出しからの湧き出しを停止し、定位置へ移動中の群れオバケを退散させる
    public void StopRightEmergeAndDisperseEmergingOnTimeout()
    {
        if (m_conductorGhost != null)
        {
            m_conductorGhost.StopRightEmergeAndDisperseEmergingOnTimeout();
        }
    }

    private void BattleEndCheck()
    {
        if (m_conductorGhost == null)
        {
            return;
        }

        if (m_conductorGhost.AreAllDrawersClosedFlag())
        {
            StartCoroutine(ClearAndDisperseCoroutine(null));
        }
    }

    private void CompleteBattleClear()
    {
        if (m_battleEndFlag)
        {
            return;
        }

        m_battleEndFlag = true;
        m_wasDefeatedFlag = true;

        if (m_activeEnemyManager != null)
        {
            m_activeEnemyManager.RemoveActiveEnemy(this);
        }
    }

    private void StartBattle()
    {
        if (m_conductorGhost != null)
        {
            m_conductorGhost.StartBattle();
        }

        m_battleStartFlag = true;
    }

    private void EndBattle()
    {
        if (m_battleEndFlag || m_clearingFlag)
        {
            return;
        }

        m_battleEndFlag = true;

        SetTargetableSafe(m_maestroTargetable, false);
        SetTargetableSafe(m_upperDrawerTargetable, false);
        SetTargetableSafe(m_rightUpperDrawerTargetable, false);
        SetTargetableSafe(m_lowerDrawerTargetable, false);

        if (m_conductorGhost != null)
        {
            m_conductorGhost.SetUpperDrawerLockedFlag(true);
            m_conductorGhost.SetRightUpperDrawerLockedFlag(true);
            m_conductorGhost.SetLowerDrawerLockedFlag(true);
            m_conductorGhost.PrepareBattleClear();
            StartCoroutine(m_conductorGhost.DisperseAllSwarmGhostsCoroutine(null));
        }
    }

    // MagicBulletが当たったときの処理
    private void HandleMagicBulletHit(HitData hitData)
    {
        if (!m_battleStartFlag || m_battleEndFlag || m_clearingFlag)
        {
            return;
        }

        if (hitData != null)
        {
            MagicData magicData = hitData.GetMagicData;
            if (magicData != null)
            {
                TryReceiveEventMagic(magicData.MagicType);
            }
        }
    }

    public bool TryReceiveEventMagic(MAGIC_TYPE eventMagicType)
    {
        if (m_conductorGhost == null)
        {
            return false;
        }

        switch (m_pendingHitTargetType)
        {
            case CONDUCTOR_HIT_TARGET_TYPE.MAESTRO_BODY:
                if (eventMagicType == MAGIC_TYPE.FIRE && m_conductorGhost.CanHitMaestroWithFireFlag())
                {
                    m_conductorGhost.TriggerFireRetreat();
                    PlayMaestroDeathTextOnce();
                    return true;
                }
                break;

            case CONDUCTOR_HIT_TARGET_TYPE.RIGHT_UPPER:
                if (eventMagicType == MAGIC_TYPE.CLOSE && m_conductorGhost.CanCloseRightUpperDrawerFlag())
                {
                    StartCoroutine(m_conductorGhost.LockRightUpperChest());
                    return true;
                }
                break;

            case CONDUCTOR_HIT_TARGET_TYPE.LEFT_UPPER:
                if (eventMagicType == MAGIC_TYPE.CLOSE && m_conductorGhost.CanCloseLeftUpperDrawerFlag())
                {
                    StartCoroutine(m_conductorGhost.LockUpperChest());
                    return true;
                }
                break;

            case CONDUCTOR_HIT_TARGET_TYPE.RIGHT_LOWER:
                if (eventMagicType == MAGIC_TYPE.CLOSE && m_conductorGhost.CanCloseRightLowerDrawerFlag())
                {
                    StartCoroutine(m_conductorGhost.LockLowerChest());
                    return true;
                }
                break;
        }

        return false;
    }

    // マエストロ本体に当たった場合（火をつける）
    public void OnMaestroHit(HitData hitData)
    {
        if (m_conductorGhost != null && m_conductorGhost.CanHitMaestroWithFireFlag())
        {
            m_pendingHitTargetType = CONDUCTOR_HIT_TARGET_TYPE.MAESTRO_BODY;
            HandleMagicBulletHit(hitData);
        }
    }

    // 左タンス上の引き出しに当たった場合（互換用）
    public void OnUpperDrawerHit(HitData hitData)
    {
        if (m_conductorGhost != null && m_conductorGhost.CanCloseLeftUpperDrawerFlag())
        {
            m_pendingHitTargetType = CONDUCTOR_HIT_TARGET_TYPE.LEFT_UPPER;
            HandleMagicBulletHit(hitData);
        }
    }

    // 右タンス上の引き出しに当たった場合（閉める）
    public void OnRightUpperDrawerHit(HitData hitData)
    {
        if (m_conductorGhost != null && m_conductorGhost.CanCloseRightUpperDrawerFlag())
        {
            m_pendingHitTargetType = CONDUCTOR_HIT_TARGET_TYPE.RIGHT_UPPER;
            HandleMagicBulletHit(hitData);
        }
    }

    // 右タンス下の引き出しに当たった場合（互換用・新仕様では未使用）
    public void OnLowerDrawerHit(HitData hitData)
    {
        if (m_conductorGhost != null && m_conductorGhost.CanCloseRightLowerDrawerFlag())
        {
            m_pendingHitTargetType = CONDUCTOR_HIT_TARGET_TYPE.RIGHT_LOWER;
            HandleMagicBulletHit(hitData);
        }
    }

    // マエストロ撃破（火当て引っ込み開始）時のセリフを 1 回だけ表示する
    private void PlayMaestroDeathTextOnce()
    {
        if (m_hasPlayedDeathTextFlag)
        {
            return;
        }

        m_hasPlayedDeathTextFlag = true;
        Vector3 basePosition = m_conductorGhost != null ? m_conductorGhost.transform.position : transform.position;
        PlayDeathTextAt(basePosition + m_maestroDeathTextOffset);
    }
}
