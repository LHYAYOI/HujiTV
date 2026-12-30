using UnityEngine;
using UnityEngine.Splines;

/// <summary>
/// トロッコが走行しているスプラインの少し先の位置を参照し、
/// カーブや坂で曲がっていく方向へカメラの視線を自然に先読みさせる。
/// </summary>
public class CameraCurveLookAhead : MonoBehaviour
{
    [Header("参照")]
    [Tooltip("未指定の場合は親オブジェクトから自動取得します")]
    [SerializeField] private CartController m_cartController;
    [Tooltip("未指定の場合は同一オブジェクトから自動取得します")]
    [SerializeField] private CinemachineRotationExtension m_rotationExtension;

    [Header("先読み設定")]
    [Tooltip("現在位置から何メートル先のスプライン位置を見るか")]
    [SerializeField, Min(0.2f)] private float m_lookAheadDistance = 4.0f;
    [Tooltip("左右（Yaw）の先読み倍率")]
    [SerializeField, Range(0f, 3f)] private float m_yawMultiplier = 1.0f;
    [Tooltip("左右（Yaw）の最大角度（度）")]
    [SerializeField, Range(0f, 60f)] private float m_maxYawAngle = 25.0f;
    [Tooltip("上下（Pitch）の先読み倍率（0で上下には振らない）")]
    [SerializeField, Range(0f, 2f)] private float m_pitchMultiplier = 0.35f;
    [Tooltip("上下（Pitch）の最大角度（度）")]
    [SerializeField, Range(0f, 45f)] private float m_maxPitchAngle = 12.0f;

    [Header("追従の滑らかさ・停止時")]
    [Tooltip("視線が先読み方向へ追従する速さ（大きいほど機敏）")]
    [SerializeField, Min(0.1f)] private float m_smoothSpeed = 4.0f;
    [Tooltip("停止中（この速度以下）は正面へ戻すか")]
    [SerializeField] private bool m_returnToCenterWhenStopped = true;
    [SerializeField, Min(0f)] private float m_minMoveSpeed = 0.05f;

    private Vector3 m_currentOffsetEuler;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnDisable()
    {
        m_currentOffsetEuler = Vector3.zero;
        if (m_rotationExtension != null)
        {
            m_rotationExtension.SetLookAheadRotationOffset(Vector3.zero);
        }
    }

    private void LateUpdate()
    {
        ResolveReferences();
        if (m_rotationExtension == null)
        {
            return;
        }

        Vector3 targetEuler = ComputeTargetEuler();
        float blend = 1f - Mathf.Exp(-m_smoothSpeed * Time.deltaTime);
        m_currentOffsetEuler = Vector3.Lerp(m_currentOffsetEuler, targetEuler, blend);
        m_rotationExtension.SetLookAheadRotationOffset(m_currentOffsetEuler);
    }

    private void ResolveReferences()
    {
        if (m_cartController == null)
        {
            m_cartController = GetComponentInParent<CartController>();
        }

        if (m_rotationExtension == null)
        {
            m_rotationExtension = GetComponent<CinemachineRotationExtension>();
        }
    }

    private Vector3 ComputeTargetEuler()
    {
        if (m_cartController == null)
        {
            return Vector3.zero;
        }

        SplineContainer spline = m_cartController.CurrentSpline;
        if (spline == null)
        {
            return Vector3.zero;
        }

        if (m_returnToCenterWhenStopped && (!m_cartController.IsMoving || Mathf.Abs(m_cartController.Speed) <= m_minMoveSpeed))
        {
            return Vector3.zero;
        }

        float length = spline.CalculateLength();
        if (length <= 0.01f)
        {
            return Vector3.zero;
        }

        float currentOffset = Mathf.Clamp(m_cartController.SplineOffset, 0f, length);
        float futureOffset = Mathf.Clamp(currentOffset + m_lookAheadDistance, 0f, length);
        if (futureOffset - currentOffset < 0.1f)
        {
            return Vector3.zero;
        }

        Vector3 futurePos = spline.EvaluatePosition(futureOffset / length);
        Vector3 toFuture = futurePos - m_cartController.transform.position;
        if (toFuture.sqrMagnitude < 0.0001f)
        {
            return Vector3.zero;
        }

        Vector3 localDir = m_cartController.transform.InverseTransformDirection(toFuture.normalized);
        float forwardZ = Mathf.Max(0.001f, localDir.z);

        float rawYaw = Mathf.Atan2(localDir.x, forwardZ) * Mathf.Rad2Deg;
        float targetYaw = Mathf.Clamp(rawYaw * m_yawMultiplier, -m_maxYawAngle, m_maxYawAngle);

        float horiz = Mathf.Sqrt(localDir.x * localDir.x + localDir.z * localDir.z);
        float rawPitch = -Mathf.Atan2(localDir.y, Mathf.Max(0.001f, horiz)) * Mathf.Rad2Deg;
        float targetPitch = Mathf.Clamp(rawPitch * m_pitchMultiplier, -m_maxPitchAngle, m_maxPitchAngle);

        return new Vector3(targetPitch, targetYaw, 0f);
    }
}
