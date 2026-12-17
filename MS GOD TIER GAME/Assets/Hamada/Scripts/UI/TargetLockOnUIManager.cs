using System.Collections.Generic;
using UnityEngine;

public class TargetLockOnUIManager : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private TargetSelector m_targetSelector;

    [Header("方向別UIマッピング")]
    [SerializeField] private List<LockOnTargetController> m_lockOnUIList = new List<LockOnTargetController>();

    [Header("デバッグ設定")]
    [SerializeField] private bool m_forceShowSelectorForDebug = false;

    private readonly List<LockOnTargetController> m_targetNormalUIs = new List<LockOnTargetController>();
    private readonly List<LockOnTargetController> m_targetShootingUIs = new List<LockOnTargetController>();

    private void Start()
    {
        //初期化
        foreach (LockOnTargetController ui in m_lockOnUIList)
        {
            if (ui != null)
            {
                ui.Init();
                ui.gameObject.SetActive(false);
            }
        }
    }

    private void Update()
    {
        if (m_targetSelector == null)
        {
            return;
        }

        //範囲内の全ターゲットと各プレイヤーの選択中ターゲットを取得
        //タブレットから照準中（またはデバッグ強制表示ON）のプレイヤーのみ UI_TargetSelector に切り替える
        List<TargetableObject> inRangeTargets = m_targetSelector.GetInRangeTargetList();
        bool isPlayer1Selecting = m_forceShowSelectorForDebug || m_targetSelector.IsPlayerAiming(PLAYER_SLOT.PLAYER1);
        bool isPlayer2Selecting = m_targetSelector.IsPlayerActive(PLAYER_SLOT.PLAYER2)
            && (m_forceShowSelectorForDebug || m_targetSelector.IsPlayerAiming(PLAYER_SLOT.PLAYER2));

        TargetableObject player1Target = isPlayer1Selecting
            ? m_targetSelector.GetSelectedTarget(PLAYER_SLOT.PLAYER1)
            : null;
        TargetableObject player2Target = isPlayer2Selecting
            ? m_targetSelector.GetSelectedTarget(PLAYER_SLOT.PLAYER2)
            : null;

        //すでに割り当てられているUIで範囲外、またはフラグfalseになったものの解除
        foreach (LockOnTargetController ui in m_lockOnUIList)
        {
            if (ui == null || !ui.gameObject.activeSelf || ui.IsPlayingSelectedEffect())
            {
                continue;
            }

            TargetableObject assignedTarget = ui.GetTarget();

            //ターゲット自体が消滅、または範囲外に出た、狙えるフラグがfalseになった
            bool shouldRelease = assignedTarget == null || !assignedTarget.IsTargetable() || !inRangeTargets.Contains(assignedTarget);

            if (shouldRelease)
            {
                ui.CancelTargetUI();
            }
        }

        //範囲内の全ターゲットにUIを割り当て（1P・2P重複時は1P外側・2P内側の2つを表示）
        foreach (TargetableObject target in inRangeTargets)
        {
            if (target == null)
            {
                continue;
            }

            bool isSelectedByPlayer1 = target == player1Target;
            bool isSelectedByPlayer2 = target == player2Target;

            CollectAssignedUIs(target);

            if (isSelectedByPlayer1 && isSelectedByPlayer2)
            {
                UpdateOverlappedTargetUI(target);
            }
            else if (isSelectedByPlayer1)
            {
                UpdateSingleTargetUI(target, LOCK_ON_SELECT_STATE.PLAYER1);
            }
            else if (isSelectedByPlayer2)
            {
                UpdateSingleTargetUI(target, LOCK_ON_SELECT_STATE.PLAYER2);
            }
            else
            {
                UpdateSingleTargetUI(target, LOCK_ON_SELECT_STATE.NONE);
            }
        }
    }

    private void CollectAssignedUIs(TargetableObject target)
    {
        m_targetNormalUIs.Clear();
        m_targetShootingUIs.Clear();

        foreach (LockOnTargetController ui in m_lockOnUIList)
        {
            if (ui == null || !ui.gameObject.activeSelf || ui.GetTarget() != target)
            {
                continue;
            }

            if (ui.IsPlayingSelectedEffect())
            {
                m_targetShootingUIs.Add(ui);
            }
            else
            {
                m_targetNormalUIs.Add(ui);
            }
        }
    }

    private bool HasShootingUIForState(LOCK_ON_SELECT_STATE selectState)
    {
        foreach (LockOnTargetController ui in m_targetShootingUIs)
        {
            if (ui.GetSelectState() == selectState)
            {
                return true;
            }
        }

        return false;
    }

    //1Pと2Pが同じターゲットを狙っている場合：1Pを外側（大）、2Pを内側（小）に同時表示
    private void UpdateOverlappedTargetUI(TargetableObject target)
    {
        bool p1HandledByShoot = HasShootingUIForState(LOCK_ON_SELECT_STATE.PLAYER1);
        bool p2HandledByShoot = HasShootingUIForState(LOCK_ON_SELECT_STATE.PLAYER2);

        LockOnTargetController p1UI = p1HandledByShoot ? null : TakeBestMatchingUI(LOCK_ON_SELECT_STATE.PLAYER1);
        LockOnTargetController p2UI = p2HandledByShoot ? null : TakeBestMatchingUI(LOCK_ON_SELECT_STATE.PLAYER2);

        //残った未選択UI等があれば再利用し、余剰分は解除
        for (int i = 0; i < m_targetNormalUIs.Count; i++)
        {
            LockOnTargetController extraUI = m_targetNormalUIs[i];
            if (extraUI == null)
            {
                continue;
            }

            if (!p1HandledByShoot && p1UI == null)
            {
                p1UI = extraUI;
            }
            else if (!p2HandledByShoot && p2UI == null)
            {
                p2UI = extraUI;
            }
            else
            {
                extraUI.CancelTargetUI();
            }
        }

        if (!p1HandledByShoot)
        {
            p1UI = ApplyOrSpawnUI(p1UI, target, LOCK_ON_SELECT_STATE.PLAYER1, true);
        }

        if (!p2HandledByShoot)
        {
            p2UI = ApplyOrSpawnUI(p2UI, target, LOCK_ON_SELECT_STATE.PLAYER2, true);
        }

        //描画順：1P（外側）→ 2P（内側）の順にして2Pが内側に綺麗に見えるようにする
        if (p1UI != null)
        {
            p1UI.transform.SetAsLastSibling();
        }

        if (p2UI != null)
        {
            p2UI.transform.SetAsLastSibling();
        }
    }

    //単体選択（1Pのみ / 2Pのみ）または非選択時のUI割り当て
    private void UpdateSingleTargetUI(TargetableObject target, LOCK_ON_SELECT_STATE desiredState)
    {
        bool handledByShoot = desiredState == LOCK_ON_SELECT_STATE.NONE
            ? m_targetShootingUIs.Count > 0
            : HasShootingUIForState(desiredState);

        if (handledByShoot)
        {
            foreach (LockOnTargetController ui in m_targetNormalUIs)
            {
                if (ui != null)
                {
                    ui.CancelTargetUI();
                }
            }

            return;
        }

        //現在のステートと一致するUIを優先して残す（重複解除時に残るプレイヤー側のUIをそのまま使う）
        LockOnTargetController primaryUI = TakeBestMatchingUI(desiredState);
        if (primaryUI == null)
        {
            primaryUI = TakeAnyNonCancelingUI();
        }
        if (primaryUI == null && m_targetNormalUIs.Count > 0)
        {
            primaryUI = m_targetNormalUIs[0];
            m_targetNormalUIs.RemoveAt(0);
        }

        //重複解除などで不要になった2つ目のUIをフェードアウトさせる
        foreach (LockOnTargetController extraUI in m_targetNormalUIs)
        {
            if (extraUI != null)
            {
                extraUI.CancelTargetUI();
            }
        }

        ApplyOrSpawnUI(primaryUI, target, desiredState, false);
    }

    private LockOnTargetController TakeBestMatchingUI(LOCK_ON_SELECT_STATE desiredState)
    {
        int matchedCancelingIndex = -1;

        for (int i = 0; i < m_targetNormalUIs.Count; i++)
        {
            LockOnTargetController ui = m_targetNormalUIs[i];
            if (ui == null || ui.GetSelectState() != desiredState)
            {
                continue;
            }

            if (!ui.IsCanceling())
            {
                m_targetNormalUIs.RemoveAt(i);
                return ui;
            }

            if (matchedCancelingIndex < 0)
            {
                matchedCancelingIndex = i;
            }
        }

        if (matchedCancelingIndex >= 0)
        {
            LockOnTargetController ui = m_targetNormalUIs[matchedCancelingIndex];
            m_targetNormalUIs.RemoveAt(matchedCancelingIndex);
            return ui;
        }

        return null;
    }

    private LockOnTargetController TakeAnyNonCancelingUI()
    {
        for (int i = 0; i < m_targetNormalUIs.Count; i++)
        {
            LockOnTargetController ui = m_targetNormalUIs[i];
            if (ui != null && !ui.IsCanceling())
            {
                m_targetNormalUIs.RemoveAt(i);
                return ui;
            }
        }

        return null;
    }

    private LockOnTargetController ApplyOrSpawnUI(LockOnTargetController existingUI, TargetableObject target, LOCK_ON_SELECT_STATE selectState, bool isOverlapping)
    {
        if (existingUI != null)
        {
            if (existingUI.IsCanceling())
            {
                existingUI.AppearTargetUI(selectState, isOverlapping);
            }
            else
            {
                existingUI.SetSelectState(selectState, isOverlapping);
            }

            return existingUI;
        }

        LockOnTargetController freeUI = GetFreeUI();
        if (freeUI != null)
        {
            freeUI.gameObject.SetActive(true);
            freeUI.SetTarget(target);
            freeUI.AppearTargetUI(selectState, isOverlapping);
        }

        return freeUI;
    }

    //空いている（使われていない）UIをプールから1つ見つける
    private LockOnTargetController GetFreeUI()
    {
        foreach (LockOnTargetController ui in m_lockOnUIList)
        {
            if (ui != null && !ui.gameObject.activeSelf)
            {
                return ui;
            }
        }

        //プールが足りない場合は既存のUIを複製して追加
        if (m_lockOnUIList.Count > 0 && m_lockOnUIList[0] != null)
        {
            LockOnTargetController template = m_lockOnUIList[0];
            LockOnTargetController createdUI = Instantiate(template, template.transform.parent);
            createdUI.Init();
            createdUI.gameObject.SetActive(false);
            m_lockOnUIList.Add(createdUI);
            return createdUI;
        }

        return null;
    }

    public void PlaySelectedEffect(MAGIC_CAST_DIRECTION direction, MagicBulletController bullet)
    {
        TargetableObject targetable = m_targetSelector != null ? m_targetSelector.GetSelectedTarget(PLAYER_SLOT.PLAYER1) : null;
        PlaySelectedEffect(targetable, bullet, PLAYER_SLOT.PLAYER1);
    }

    public void PlaySelectedEffect(TargetableObject targetable, MagicBulletController bullet)
    {
        PlaySelectedEffect(targetable, bullet, PLAYER_SLOT.NONE);
    }

    public void PlaySelectedEffect(TargetableObject targetable, MagicBulletController bullet, PLAYER_SLOT shooterSlot)
    {
        if (targetable == null)
        {
            return;
        }

        LOCK_ON_SELECT_STATE expectedState = shooterSlot == PLAYER_SLOT.PLAYER2
            ? LOCK_ON_SELECT_STATE.PLAYER2
            : (shooterSlot == PLAYER_SLOT.PLAYER1 ? LOCK_ON_SELECT_STATE.PLAYER1 : LOCK_ON_SELECT_STATE.NONE);

        LockOnTargetController exactMatch = null;
        LockOnTargetController fallbackMatch = null;

        foreach (LockOnTargetController ui in m_lockOnUIList)
        {
            if (ui == null || !ui.gameObject.activeSelf || ui.GetTarget() != targetable)
            {
                continue;
            }

            if (expectedState != LOCK_ON_SELECT_STATE.NONE && ui.GetSelectState() == expectedState)
            {
                if (exactMatch == null || (exactMatch.IsCanceling() && !ui.IsCanceling()))
                {
                    exactMatch = ui;
                }
            }

            if (fallbackMatch == null || (fallbackMatch.IsCanceling() && !ui.IsCanceling()))
            {
                fallbackMatch = ui;
            }
        }

        LockOnTargetController targetUI = exactMatch != null ? exactMatch : fallbackMatch;
        if (targetUI != null)
        {
            targetUI.AddMagicBulletController(bullet);
            targetUI.SelectedTargetUI(shooterSlot);
        }
    }
}
