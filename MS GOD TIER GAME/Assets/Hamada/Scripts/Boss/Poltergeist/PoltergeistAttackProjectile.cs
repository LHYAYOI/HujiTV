using UnityEngine;

/// <summary>
/// ポルターガイストの攻撃用投射物（弧を描く軌道で飛び、プレイヤーにダメージを与える）
/// </summary>
public class PoltergeistAttackProjectile : MonoBehaviour
{
    [Header("回転演出設定")]
    [SerializeField] private bool m_enableRandomSpin = true;
    [SerializeField] private float m_minRotationSpeed = 180f;
    [SerializeField] private float m_maxRotationSpeed = 540f;

    private Vector3 m_startPosition;
    private Vector3 m_targetPosition;
    private Vector3 m_initialVelocity;
    private float m_gravity;
    private float m_flightDuration;
    private float m_elapsedTime;

    private byte m_damage = 1;

    private Vector3 m_spinAxis;
    private float m_spinSpeed;

    /// 指定した目標地点へ弧を描く軌道で発射する
    public void Launch(
        Vector3 startPosition,
        Vector3 targetPosition,
        float flightDuration,
        float arcHeight,
        byte damage,
        Transform actualTarget = null)
    {
        m_startPosition = startPosition;
        m_targetPosition = targetPosition;
        m_flightDuration = Mathf.Max(0.05f, flightDuration);
        m_damage = damage;

        transform.position = startPosition;

        // t=0でstartPosition、t=0.5で中間点+arcHeight、t=1でtargetPositionを正確に通る放物線
        // P(tau) = start + v0 * tau - 0.5 * g * tau^2 * up
        float clampedArcHeight = Mathf.Max(0f, arcHeight);
        m_gravity = 8f * clampedArcHeight / (m_flightDuration * m_flightDuration);
        m_initialVelocity = (m_targetPosition - m_startPosition) / m_flightDuration
            + Vector3.up * (4f * clampedArcHeight / m_flightDuration);

        m_elapsedTime = 0f;

        if (m_enableRandomSpin)
        {
            m_spinAxis = Random.onUnitSphere;
            m_spinSpeed = Random.Range(m_minRotationSpeed, m_maxRotationSpeed);
        }
    }

    private void Update()
    {
        Vector3 previousPosition = transform.position;
        m_elapsedTime += Time.deltaTime;

        Vector3 currentPosition = EvaluatePosition(m_elapsedTime);
        transform.position = currentPosition;

        if (m_enableRandomSpin)
        {
            transform.Rotate(m_spinAxis, m_spinSpeed * Time.deltaTime, Space.Self);
        }
        else
        {
            Vector3 velocity = currentPosition - previousPosition;
            if (velocity.sqrMagnitude > 0.00001f)
            {
                transform.rotation = Quaternion.LookRotation(velocity.normalized);
            }
        }
    }

    private Vector3 EvaluatePosition(float elapsedSeconds)
    {
        return m_startPosition + m_initialVelocity * elapsedSeconds - Vector3.up * (0.5f * m_gravity * elapsedSeconds * elapsedSeconds);
    }

    public void HitProcess(HitData data)
    {
        Debug.Log("プロセス");

        if (data == null || data.GetHitObject == null)
        {
            return;
        }

        Debug.Log("プロセス２");

        if (data.GetHitObject.CompareTag("Player"))
        {
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.TakeDamage(m_damage);
            }

            Debug.Log("プロセス３");

            Destroy(gameObject);
        }
    }
}
