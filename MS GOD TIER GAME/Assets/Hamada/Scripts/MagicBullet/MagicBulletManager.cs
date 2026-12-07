using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using System.Collections;


public class MagicBulletManager : MonoBehaviour
{
    [SerializeField] TargetHitUIManager m_targetHitUIManager;
    [SerializeField] TargetLockOnUIManager m_lockOnUIManager;
    [SerializeField] List<MagicBulletController> m_magicBulletPrefabList;
    [SerializeField] Transform m_bulletSpawnPoint;

    //弾の発射
    public void FireBullet(MagicData magicData, MAGIC_CAST_DIRECTION direction, TargetableObject target)
    {
        Fire(magicData, direction, target);
    }

    private void Fire(MagicData magicData, MAGIC_CAST_DIRECTION direction, TargetableObject target) 
    {
        foreach (MagicBulletController prefab in m_magicBulletPrefabList)
        {
            if (prefab == null)
            {
                continue;
            }

            if (prefab.GetMagicData().DisplayName == magicData.DisplayName)
            {
                //CameraManager.Instance.ChangeCameraFOV010(1.5f, 65);
                //CameraManager.Instance.KickCameraRotation(new Vector3(-5, 0, 0), 0.8f);

                CameraManager.Instance.ShakeCameraInVHF(0.8f, 1.0f, 0.0f, 0.2f);

                MagicBulletController bullet = Instantiate(prefab, m_bulletSpawnPoint.position, Quaternion.identity);
                bullet.SetHitUIManager(m_targetHitUIManager);
                bullet.FireBullet(target, direction);

                Instantiate(bullet.GetKiranEffect(), m_bulletSpawnPoint.transform.position, Quaternion.identity);
                m_lockOnUIManager.PlaySelectedEffect(target, bullet);
                break;
            }
        }
    }
}
