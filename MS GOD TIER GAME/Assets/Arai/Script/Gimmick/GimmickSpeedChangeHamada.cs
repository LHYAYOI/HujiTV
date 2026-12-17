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
            // 既に停止中のカートは無理に動かさない
            if (Mathf.Approximately(cart.Speed, 0.0f))
            {
                return;
            }

            m_startSpeed = cart.Speed;
            m_hasStartSpeed = true;
        }
        else if (Mathf.Approximately(cart.Speed, 0.0f) && !Mathf.Approximately(m_targetSpeed, 0.0f))
        {
            // 減速範囲の途中で GimmickSplineStop 等により停止された場合は速度を上書きしない
            return;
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
