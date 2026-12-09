using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BunkiTargetManager : MonoBehaviour
{
    [Header("扉のターゲット")]
    [SerializeField] private List<GameObject> m_doorTargets;

    private Coroutine m_deactivateCoroutine;

    void Start()
    {
        foreach (GameObject door in m_doorTargets)
        {
            if (door != null)
            {
                door.SetActive(false);
            }
        }
    }

    public void SetActiveDoors()
    {
        if (m_deactivateCoroutine != null)
        {
            StopCoroutine(m_deactivateCoroutine);
            m_deactivateCoroutine = null;
        }

        foreach (GameObject door in m_doorTargets)
        {
            if (door != null)
            {
                door.SetActive(true);
                TargetableObject targetable = door.GetComponent<TargetableObject>();
                if (targetable != null)
                {
                    targetable.SetTargetable(true);
                }
            }
        }
    }

    public void SetInactiveDoors()
    {
        foreach (GameObject door in m_doorTargets)
        {
            if (door != null)
            {
                TargetableObject targetable = door.GetComponent<TargetableObject>();
                if (targetable != null)
                {
                    targetable.SetTargetable(false);
                }
            }
        }

        // 同一物理フレーム内の HitSender コールバックを完了させてから非アクティブ化する
        if (isActiveAndEnabled)
        {
            if (m_deactivateCoroutine != null)
            {
                StopCoroutine(m_deactivateCoroutine);
            }

            m_deactivateCoroutine = StartCoroutine(DeactivateDoorsNextFrameCoroutine());
        }
        else
        {
            DeactivateDoorsImmediate();
        }
    }

    private IEnumerator DeactivateDoorsNextFrameCoroutine()
    {
        yield return null;
        DeactivateDoorsImmediate();
        m_deactivateCoroutine = null;
    }

    private void DeactivateDoorsImmediate()
    {
        foreach (GameObject door in m_doorTargets)
        {
            if (door != null)
            {
                door.SetActive(false);
            }
        }
    }
}
