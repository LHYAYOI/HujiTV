using hatake;
using System.Collections;
using UnityEngine;

public class ChandelierController : MonoBehaviour
{
    [SerializeField] MAGIC_TYPE m_effectiveMagicType;
    [SerializeField] TargetableObject m_targetable;
    [SerializeField] ChandelierImpactEffect m_effect;
    [SerializeField] ChandelierBreakable m_chandelierBreakable;
    [SerializeField] ShakeObject m_shakeObject;
    [SerializeField] Rigidbody m_rigidbody;

    [SerializeField] float m_shakeIntensity = 1.0f;
    [SerializeField] float m_shakeDuration = 1.0f;

    [Header("SE")]
    [SerializeField] private string m_impactSeId = "Chandelier_SE";
    [SerializeField, Min(0f)] private float m_impactSeDelay = 0f;

    private bool m_hasBoundBreakSeFlag = false;

    private void Start()
    {
        m_chandelierBreakable.SetEffect(m_effect);
        BindBreakSeEvent();
    }

    private void OnEnable()
    {
        BindBreakSeEvent();
    }

    private void OnDisable()
    {
        UnbindBreakSeEvent();
    }

    private void BindBreakSeEvent()
    {
        if (m_hasBoundBreakSeFlag || m_chandelierBreakable == null)
        {
            return;
        }

        m_chandelierBreakable.OnBreak.AddListener(HandleChandelierBreakSe);
        m_hasBoundBreakSeFlag = true;
    }

    private void UnbindBreakSeEvent()
    {
        if (!m_hasBoundBreakSeFlag)
        {
            return;
        }

        if (m_chandelierBreakable != null)
        {
            m_chandelierBreakable.OnBreak.RemoveListener(HandleChandelierBreakSe);
        }

        m_hasBoundBreakSeFlag = false;
    }

    private void HandleChandelierBreakSe(Vector3 point, Vector3 normal, float strength)
    {
        if (AudioManager.Instance != null && !string.IsNullOrEmpty(m_impactSeId))
        {
            AudioManager.Instance.PlaySE(m_impactSeId, point, m_impactSeDelay);
        }
    }

    public void HitProcess(HitData data) 
    {
        if (data.GetHitObject.CompareTag("MagicBullet")) 
        {
            if (data.GetMagicData.MagicType == m_effectiveMagicType) 
            {
                StartCoroutine(FallRoutine());
            }
        }
    }

    private IEnumerator FallRoutine() 
    {
        m_targetable.SetTargetable(false);

        yield return m_shakeObject.ShakeCoroutine(m_shakeDuration, m_shakeIntensity);

        m_rigidbody.isKinematic = false;
        m_rigidbody.useGravity = true;

        m_chandelierBreakable.Drop();
    }
}
