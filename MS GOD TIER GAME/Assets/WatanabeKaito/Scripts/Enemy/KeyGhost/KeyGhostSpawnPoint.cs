using UnityEngine;

public class KeyGhostSpawnPoint : MonoBehaviour
{
    [Header("出現時の回転を上書きするか")]
    [SerializeField] private bool m_overrideRotationFlag = true;

    [Header("出現時のワールド回転（オイラー角）")]
    [SerializeField] private Vector3 m_spawnEulerAngles = Vector3.zero;

    [Header("出現先のローカルオフセットを上書きするか")]
    [SerializeField] private bool m_overrideMoveTargetOffsetFlag = false;

    [Header("出現先のローカルオフセット")]
    [SerializeField] private Vector3 m_moveTargetLocalOffset = new Vector3(0f, 1.0f, 0f);

    [Header("視界判定の最大奥行を上書きするか")]
    [SerializeField] private bool m_overrideMaxViewDepthFlag = false;

    [Header("視界判定の最大奥行")]
    [SerializeField] private float m_maxViewDepth = 7.0f;

    [Header("連動するトイレのふた（任意）")]
    [SerializeField] private ToiletLidController m_lidController;

    [Header("前後反転コンポーネントを付与するか（風呂など両面用）")]
    [SerializeField] private bool m_addRotationChangeFlag = false;

    [Header("本棚オバケ追従・逃走ルート設定（任意）")]
    [SerializeField] private Transform[] m_bookChaseWaypoints;
    [SerializeField] private Transform[] m_bookFleeWaypoints;
    [SerializeField] private GameObject[] m_temporarilyDisabledLookTargets;
    [SerializeField] private GameObject m_postChaseLookTarget;

    public bool OverrideRotationFlag => m_overrideRotationFlag;

    public Quaternion GetSpawnRotation()
    {
        return Quaternion.Euler(m_spawnEulerAngles);
    }

    public void ApplyToKeyGhost(KeyGhostManager keyGhost)
    {
        if (keyGhost == null)
        {
            return;
        }

        if (m_overrideMoveTargetOffsetFlag)
        {
            keyGhost.SetMoveTargetLocalPosition(m_moveTargetLocalOffset);
        }

        if (m_overrideMaxViewDepthFlag)
        {
            keyGhost.SetMaxViewDepth(m_maxViewDepth);
        }

        if (m_lidController != null)
        {
            keyGhost.SetLidController(m_lidController);
        }

        if (m_addRotationChangeFlag && keyGhost.GetComponent<KeyGhostRotationChange>() == null)
        {
            keyGhost.gameObject.AddComponent<KeyGhostRotationChange>();
        }

        KeyGhostBookChaseController chaseController = keyGhost.GetComponent<KeyGhostBookChaseController>();
        if (chaseController != null)
        {
            chaseController.ConfigureRoute(
                m_bookChaseWaypoints,
                m_bookFleeWaypoints,
                m_temporarilyDisabledLookTargets,
                m_postChaseLookTarget
            );
        }
    }

    private void OnDrawGizmos()
    {
        if (m_bookChaseWaypoints != null && m_bookChaseWaypoints.Length > 0)
        {
            Gizmos.color = Color.yellow;
            Vector3 prev = transform.position;
            for (int i = 0; i < m_bookChaseWaypoints.Length; i++)
            {
                if (m_bookChaseWaypoints[i] == null)
                {
                    continue;
                }

                Vector3 current = m_bookChaseWaypoints[i].position;
                Gizmos.DrawLine(prev, current);
                Gizmos.DrawWireSphere(current, 0.25f);
                prev = current;
            }

            if (m_bookFleeWaypoints != null && m_bookFleeWaypoints.Length > 0)
            {
                Gizmos.color = Color.cyan;
                for (int i = 0; i < m_bookFleeWaypoints.Length; i++)
                {
                    if (m_bookFleeWaypoints[i] == null)
                    {
                        continue;
                    }

                    Vector3 current = m_bookFleeWaypoints[i].position;
                    Gizmos.DrawLine(prev, current);
                    Gizmos.DrawWireSphere(current, 0.3f);
                    prev = current;
                }
            }
        }
    }
}
