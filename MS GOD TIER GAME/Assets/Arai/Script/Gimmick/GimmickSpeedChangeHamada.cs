using UnityEngine;

public class GimmickSpeedChangeHamada : GimmickSpline
{
    [SerializeField] private GimmickSplineRange m_range;
    [SerializeField] private float m_targetSpeed;

    private float m_startSpeed;
    private bool m_hasStartSpeed;

    private void Awake()
    {
        FindSplineController();

        if (m_range != null)
        {
            m_range.OnEnterRange += OnEnterRange;
            m_range.OnInRange += SpeedChange;
            m_range.OnOutRange += OnOutRange;
        }
    }

    private void OnDestroy()
    {
        if (m_range != null)
        {
            m_range.OnEnterRange -= OnEnterRange;
            m_range.OnInRange -= SpeedChange;
            m_range.OnOutRange -= OnOutRange;
        }
    }

    private void OnEnterRange()
    {
        m_hasStartSpeed = false;
    }

    public void SpeedChange(CartController cart, float rate)
    {
        if (cart == null || float.IsNaN(rate))
        {
            return;
        }

        if (!m_hasStartSpeed)
        {
            m_startSpeed = cart.Speed;
            m_hasStartSpeed = true;
        }

        float sign = Mathf.Sign(m_startSpeed);
        float from = m_startSpeed;
        float to = m_targetSpeed * sign;
        float spd = Mathf.Lerp(from, to, rate);
        cart.SetSpeed(spd);
    }

    private void OnOutRange()
    {
        m_hasStartSpeed = false;
    }
}
