using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class ConductorGhostManager : EnemyBase, IMagicReceiver
{
    private enum CONDUCTOR_DRAWER_TYPE
    {
        LEFT_UPPER,  // 左タンス上段の引き出し
        RIGHT_UPPER, // 右タンス上段の引き出し
        RIGHT_LOWER  // 右タンス下段の引き出し
    }

    [Header("左タンス上の引き出しのTargetable")]
    [SerializeField] private TargetableObject m_upperDrawerTargetable;

    [Header("右タンス上の引き出しのTargetable")]
    [SerializeField] private TargetableObject m_rightUpperDrawerTargetable;

    [Header("右タンス下の引き出しのTargetable")]
    [SerializeField] private TargetableObject m_lowerDrawerTargetable;

    [Header("指揮者お化け")]
    [SerializeField] private ConductorGhost m_conductorGhost;

    private bool m_battleStartFlag = false; // 戦闘開始フラグ

    private CONDUCTOR_DRAWER_TYPE m_pendingDrawerType = CONDUCTOR_DRAWER_TYPE.LEFT_UPPER; // 魔法判定対象の引き出し種別

    private bool m_clearingFlag = false; // クリア退散演出中フラグ

    private bool m_battleEndFlag = false; // 戦闘終了フラグ

    private bool m_wasDefeatedFlag = false; // 撃破完了フラグ

    public bool WasDefeated => m_wasDefeatedFlag;

    protected override void Awake()
    {
        base.Awake();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (!m_battleStartFlag)
        {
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
    }

    public override void BattleStart()
    {
        StartBattle();
    }

    public override void BattleEnd()
    {
        EndBattle();
    }

    // Update is called once per frame
    void Update()
    {
        if (m_battleEndFlag || m_clearingFlag)
        {
            return;
        }

        BattleEndCheck();
    }

    private void BattleEndCheck()
    {
        if (m_conductorGhost == null)
        {
            return;
        }

        if (m_conductorGhost.AreAllDrawersClosedFlag())
        {
            // 左右すべての引き出し（左上・右上・右下）を閉め切ったら退散演出後に戦闘終了
            m_clearingFlag = true;
            StartCoroutine(ClearSequenceCoroutine());
        }
    }

    private IEnumerator ClearSequenceCoroutine()
    {
        SetTargetableSafe(m_upperDrawerTargetable, false);
        SetTargetableSafe(m_rightUpperDrawerTargetable, false);
        SetTargetableSafe(m_lowerDrawerTargetable, false);

        if (m_conductorGhost != null)
        {
            m_conductorGhost.PrepareBattleClear();
            yield return StartCoroutine(m_conductorGhost.DisperseAllSwarmGhostsCoroutine(CompleteBattleClear));
        }
        else
        {
            CompleteBattleClear();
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
        if (eventMagicType != MAGIC_TYPE.CLOSE || m_conductorGhost == null)
        {
            return false;
        }

        switch (m_pendingDrawerType)
        {
            case CONDUCTOR_DRAWER_TYPE.LEFT_UPPER:
                if (m_conductorGhost.CanCloseLeftUpperDrawerFlag())
                {
                    StartCoroutine(m_conductorGhost.LockUpperChest());
                    return true;
                }
                break;

            case CONDUCTOR_DRAWER_TYPE.RIGHT_UPPER:
                if (m_conductorGhost.CanCloseRightUpperDrawerFlag())
                {
                    StartCoroutine(m_conductorGhost.LockRightUpperChest());
                    return true;
                }
                break;

            case CONDUCTOR_DRAWER_TYPE.RIGHT_LOWER:
                if (m_conductorGhost.CanCloseRightLowerDrawerFlag())
                {
                    StartCoroutine(m_conductorGhost.LockLowerChest());
                    return true;
                }
                break;
        }

        return false;
    }

    // 左タンス上の引き出しに当たった場合
    public void OnUpperDrawerHit(HitData hitData)
    {
        if (m_conductorGhost != null && m_conductorGhost.CanCloseLeftUpperDrawerFlag())
        {
            m_pendingDrawerType = CONDUCTOR_DRAWER_TYPE.LEFT_UPPER;
            HandleMagicBulletHit(hitData);
        }
    }

    // 右タンス上の引き出しに当たった場合
    public void OnRightUpperDrawerHit(HitData hitData)
    {
        if (m_conductorGhost != null && m_conductorGhost.CanCloseRightUpperDrawerFlag())
        {
            m_pendingDrawerType = CONDUCTOR_DRAWER_TYPE.RIGHT_UPPER;
            HandleMagicBulletHit(hitData);
        }
    }

    // 右タンス下の引き出しに当たった場合
    public void OnLowerDrawerHit(HitData hitData)
    {
        if (m_conductorGhost != null && m_conductorGhost.CanCloseRightLowerDrawerFlag())
        {
            m_pendingDrawerType = CONDUCTOR_DRAWER_TYPE.RIGHT_LOWER;
            HandleMagicBulletHit(hitData);
        }
    }
}
