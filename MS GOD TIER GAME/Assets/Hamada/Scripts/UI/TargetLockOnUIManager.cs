using System.Collections.Generic;
using UnityEngine;

public class TargetLockOnUIManager : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private TargetSelector m_targetSelector;

    [Header("方向別UIマッピング")]
    [SerializeField] private List<LockOnTargetController> m_lockOnUIList = new List<LockOnTargetController>();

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
        List<TargetableObject> inRangeTargets = m_targetSelector.GetInRangeTargetList();
        TargetableObject player1Target = m_targetSelector.GetSelectedTarget(PLAYER_SLOT.PLAYER1);
        TargetableObject player2Target = m_targetSelector.GetSelectedTarget(PLAYER_SLOT.PLAYER2);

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

        //範囲内の全ターゲットにUIを割り当て、1P/2P/両方/非選択で見た目を切り替える
        foreach (TargetableObject target in inRangeTargets)
        {
            if (target == null)
            {
                continue;
            }

            LOCK_ON_SELECT_STATE selectState = GetSelectState(target, player1Target, player2Target);
            bool isAlreadyAssigned = false;

            foreach (LockOnTargetController ui in m_lockOnUIList)
            {
                if (ui == null || !ui.gameObject.activeSelf || ui.GetTarget() != target)
                {
                    continue;
                }

                if (ui.IsCanceling())
                {
                    ui.AppearTargetUI(selectState);
                }
                else if (!ui.IsPlayingSelectedEffect())
                {
                    ui.SetSelectState(selectState);
                }

                isAlreadyAssigned = true;
                break;
            }

            if (isAlreadyAssigned)
            {
                continue;
            }

            //割り当ててないUIを割り当てる
            LockOnTargetController freeUI = GetFreeUI();

            if (freeUI != null)
            {
                freeUI.gameObject.SetActive(true);
                freeUI.SetTarget(target);
                freeUI.AppearTargetUI(selectState);
            }
        }
    }

    private static LOCK_ON_SELECT_STATE GetSelectState(TargetableObject target, TargetableObject player1Target, TargetableObject player2Target)
    {
        bool isSelectedByPlayer1 = target == player1Target;
        bool isSelectedByPlayer2 = target == player2Target;

        if (isSelectedByPlayer1 && isSelectedByPlayer2)
        {
            return LOCK_ON_SELECT_STATE.BOTH;
        }

        if (isSelectedByPlayer1)
        {
            return LOCK_ON_SELECT_STATE.PLAYER1;
        }

        if (isSelectedByPlayer2)
        {
            return LOCK_ON_SELECT_STATE.PLAYER2;
        }

        return LOCK_ON_SELECT_STATE.NONE;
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

        foreach (LockOnTargetController ui in m_lockOnUIList)
        {
            if (ui == null)
            {
                continue;
            }

            if (!ui.gameObject.activeSelf)
            {
                continue;
            }

            if (ui.GetTarget() == targetable)
            {
                ui.AddMagicBulletController(bullet);
                ui.SelectedTargetUI(shooterSlot);
                break;
            }
        }
    }
}
