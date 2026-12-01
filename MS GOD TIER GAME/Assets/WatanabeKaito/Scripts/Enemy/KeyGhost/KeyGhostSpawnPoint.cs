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
    }
}
