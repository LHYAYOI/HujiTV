using UnityEngine;

public class TargetableObject : MonoBehaviour
{
    [SerializeField] protected bool m_IsTargetableFlag = true;

    [Header("ターゲットUI設定")]
    [SerializeField, Min(0.01f)] protected float m_targetUIScale = 1.0f;

    protected bool m_wasHit = true;

    private void OnEnable()
    {
        if (TargetSelector.Instance != null) 
        {
            TargetSelector.Instance.RegisterTarget(this);
        }
    }

    private void OnDisable()
    {
        if (TargetSelector.Instance != null)
        {
            TargetSelector.Instance.UnregisterTarget(this);
        }
    }

    private void Start()
    {
        if (TargetSelector.Instance != null)
        {
            TargetSelector.Instance.RegisterTarget(this);
        }
    }

    private void LateUpdate()
    {
        SetWasHitFlag(false);
    }

    public void SetTargetable(bool value)
    {
        m_IsTargetableFlag = value;
    }

    public bool IsTargetable()
    {
        return m_IsTargetableFlag;
    }

    public void SetWasHitFlag(bool flag) 
    {
        m_wasHit = flag;
    }

    public bool WasHit() 
    {
        return m_wasHit;
    }

    public float GetTargetUIScale()
    {
        return m_targetUIScale > 0.0f ? m_targetUIScale : 1.0f;
    }

    public void SetTargetUIScale(float scale)
    {
        m_targetUIScale = Mathf.Max(0.01f, scale);
    }
}
