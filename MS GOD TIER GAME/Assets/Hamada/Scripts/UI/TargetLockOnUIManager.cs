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

        //選定されてるターゲット取得
        TargetableObject activeTarget = m_targetSelector.GetSelectedTarget();

        //すでに割り当てられているUIで範囲外、またはフラグfalseになったものの解除
        foreach (LockOnTargetController ui in m_lockOnUIList)
        {
            if (!ui.gameObject.activeSelf)
            {
                continue;
            }

            TargetableObject assignedTarget = ui.GetTarget();

            //ターゲット自体が消滅、または選択中ターゲットから外れた、狙えるフラグがfalseになった
            bool shouldRelease = assignedTarget == null || !assignedTarget.IsTargetable() || assignedTarget != activeTarget;

            if (shouldRelease)
            {
                ui.CancelTargetUI();
            }
        }

        if (activeTarget == null)
        {
            return;
        }

        //すでにこのターゲットを担当しているUIがあるか確認
        foreach (LockOnTargetController ui in m_lockOnUIList)
        {
            if (ui.gameObject.activeSelf && ui.GetTarget() == activeTarget)
            {
                if (ui.IsCanceling())
                {
                    ui.AppearTargetUI();
                }

                return;
            }
        }

        //割り当ててないUIを割り当てる
        LockOnTargetController freeUI = GetFreeUI();

        if (freeUI != null)
        {
            freeUI.gameObject.SetActive(true);
            freeUI.SetTarget(activeTarget);
            freeUI.AppearTargetUI();
        }
    }

    //空いている（使われていない）UIをプールから1つ見つける
    private LockOnTargetController GetFreeUI()
    {
        foreach (LockOnTargetController ui in m_lockOnUIList)
        {
            if (!ui.gameObject.activeSelf)
            {
                return ui;
            }
        }

        return null;
    }

    public void PlaySelectedEffect(MAGIC_CAST_DIRECTION direction, MagicBulletController bullet)
    {
        TargetableObject targetable = m_targetSelector != null ? m_targetSelector.GetSelectedTarget() : null;
        PlaySelectedEffect(targetable, bullet);
    }

    public void PlaySelectedEffect(TargetableObject targetable, MagicBulletController bullet)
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
                ui.SetMagicBulletController(bullet);
                ui.SelectedTargetUI();
                break;
            }
        }
    }
}
