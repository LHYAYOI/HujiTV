using UnityEngine;
using System.Collections.Generic;

public class MagicBulletManager : MonoBehaviour
{
    [SerializeField] TargetHitUIManager m_targetHitUIManager;
    [SerializeField] TargetLockOnUIManager m_lockOnUIManager;
    [SerializeField] List<MagicBulletController> m_magicBulletPrefabList;
    [SerializeField] Transform m_bulletSpawnPoint;

    //弾の発射（後方互換：PLAYER1として発射）
    public void FireBullet(MagicData magicData, MAGIC_CAST_DIRECTION direction, TargetableObject target)
    {
        Fire(PLAYER_SLOT.PLAYER1, magicData, direction, target);
    }

    //プレイヤー指定での弾の発射
    public void FireBullet(PLAYER_SLOT slot, MagicData magicData, MAGIC_CAST_DIRECTION direction, TargetableObject target)
    {
        Fire(slot, magicData, direction, target);
    }

    private void Fire(PLAYER_SLOT slot, MagicData magicData, MAGIC_CAST_DIRECTION direction, TargetableObject target)
    {
        if (magicData == null || m_bulletSpawnPoint == null || target == null)
        {
            return;
        }

        foreach (MagicBulletController prefab in m_magicBulletPrefabList)
        {
            if (prefab == null || prefab.GetMagicData() == null)
            {
                continue;
            }

            if (prefab.GetMagicData().DisplayName == magicData.DisplayName)
            {
                //CameraManager.Instance.ChangeCameraFOV010(1.5f, 65);
                //CameraManager.Instance.KickCameraRotation(new Vector3(-5, 0, 0), 0.8f);

                if (CameraManager.Instance != null)
                {
                    CameraManager.Instance.ShakeCameraInVHF(0.8f, 1.0f, 0.0f, 0.2f);
                }

                MagicBulletController bullet = Instantiate(prefab, m_bulletSpawnPoint.position, Quaternion.identity);
                bullet.SetHitUIManager(m_targetHitUIManager);
                bullet.FireBullet(target, direction);

                GameObject kiranEffect = bullet.GetKiranEffect();
                if (kiranEffect != null)
                {
                    Instantiate(kiranEffect, m_bulletSpawnPoint.position, Quaternion.identity);
                }

                if (m_lockOnUIManager != null)
                {
                    m_lockOnUIManager.PlaySelectedEffect(target, bullet, slot);
                }

                break;
            }
        }
    }
}
