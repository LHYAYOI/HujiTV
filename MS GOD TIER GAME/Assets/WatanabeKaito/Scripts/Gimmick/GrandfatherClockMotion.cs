//-----------------------------------------------
// GrandfatherClockMotion.cs
// 制作日：2026/12/16
// 概要：置き時計（clock）の長針・短針の回転と振り子の往復運動を、非均一スケールによる歪みなく実行時ピボット経由で駆動するコンポーネント
//-----------------------------------------------
using UnityEngine;

public class GrandfatherClockMotion : MonoBehaviour
{
    [Header("対象パーツ参照")]
    [Tooltip("長針（分針）の Transform（例：clockhand）")]
    [SerializeField] private Transform m_minuteHand;

    [Tooltip("短針（時針）の Transform（例：clockhand1）")]
    [SerializeField] private Transform m_hourHand;

    [Tooltip("振り子の Transform（例：polySurface1625）")]
    [SerializeField] private Transform m_pendulum;

    [Header("回転支点設定（clock ローカル座標）")]
    [Tooltip("長針・短針の回転中心（文字盤の中心ピン位置）")]
    [SerializeField] private Vector3 m_handPivotLocalPosition = new Vector3(0f, 7.80f, 2.63f);

    [Tooltip("振り子の回転支点（振り子ロッド上端位置）")]
    [SerializeField] private Vector3 m_pendulumPivotLocalPosition = new Vector3(0f, 4.95f, -0.04f);

    [Header("針の回転設定")]
    [Tooltip("ONで時計回り、OFFで反時計回り")]
    [SerializeField] private bool m_clockwiseFlag = true;

    [Tooltip("長針の回転速度（度/秒。既定 24 = 15秒で1周）")]
    [SerializeField] private float m_minuteHandDegreesPerSecond = 24f;

    [Tooltip("短針の回転速度（度/秒。既定 2 = 長針の 1/12 速度）")]
    [SerializeField] private float m_hourHandDegreesPerSecond = 2f;

    [Header("振り子設定")]
    [Tooltip("振り子の最大振れ角（片側・度）")]
    [SerializeField, Range(0f, 45f)] private float m_pendulumMaxAngle = 10f;

    [Tooltip("振り子が1往復する周期（秒。既定 2.0 = 1秒で片道）")]
    [SerializeField, Min(0.1f)] private float m_pendulumPeriod = 2.0f;

    [Tooltip("振り子の初期位相オフセット（ラジアン）")]
    [SerializeField] private float m_pendulumPhaseOffsetRad = 0f;

    private GameObject m_pivotRoot;
    private Transform m_minuteHandPivot;
    private Transform m_hourHandPivot;
    private Transform m_pendulumPivot;

    private float m_minuteAngle = 0f;
    private float m_hourAngle = 0f;
    private float m_pendulumElapsed = 0f;
    private bool m_initializedFlag = false;

    private void Awake()
    {
        SetupRuntimePivots();
    }

    private void OnEnable()
    {
        if (m_pivotRoot != null)
        {
            m_pivotRoot.SetActive(true);
        }
    }

    private void OnDisable()
    {
        if (m_pivotRoot != null)
        {
            m_pivotRoot.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (m_pivotRoot != null)
        {
            Destroy(m_pivotRoot);
            m_pivotRoot = null;
        }
    }

    private void Update()
    {
        if (!m_initializedFlag)
        {
            return;
        }

        float dt = Time.deltaTime;
        float directionSign = m_clockwiseFlag ? 1f : -1f;

        if (m_minuteHandPivot != null)
        {
            m_minuteAngle = Mathf.Repeat(m_minuteAngle + directionSign * m_minuteHandDegreesPerSecond * dt, 360f);
            m_minuteHandPivot.localRotation = Quaternion.Euler(0f, 0f, m_minuteAngle);
        }

        if (m_hourHandPivot != null)
        {
            m_hourAngle = Mathf.Repeat(m_hourAngle + directionSign * m_hourHandDegreesPerSecond * dt, 360f);
            m_hourHandPivot.localRotation = Quaternion.Euler(0f, 0f, m_hourAngle);
        }

        if (m_pendulumPivot != null && m_pendulumPeriod > 0.001f)
        {
            m_pendulumElapsed += dt;
            float phase = (m_pendulumElapsed / m_pendulumPeriod) * Mathf.PI * 2f + m_pendulumPhaseOffsetRad;
            float pendulumAngle = Mathf.Sin(phase) * m_pendulumMaxAngle;
            m_pendulumPivot.localRotation = Quaternion.Euler(0f, 0f, pendulumAngle);
        }
    }

    private void SetupRuntimePivots()
    {
        if (m_initializedFlag)
        {
            return;
        }

        m_initializedFlag = true;

        if (m_minuteHand == null)
        {
            m_minuteHand = transform.Find("clockhand");
        }

        if (m_hourHand == null)
        {
            m_hourHand = transform.Find("clockhand1");
        }

        if (m_pendulum == null)
        {
            m_pendulum = transform.Find("polySurface1625");
        }

        // 親の非均一スケールによる回転歪みを防ぐため、均一スケール(1,1,1)の実行時ピボットルートを作成
        m_pivotRoot = new GameObject($"{gameObject.name}_MotionPivots");
        m_pivotRoot.transform.SetParent(transform.parent, false);
        m_pivotRoot.transform.position = transform.position;
        m_pivotRoot.transform.rotation = transform.rotation;
        m_pivotRoot.transform.localScale = Vector3.one;

        Vector3 handPivotWorldPos = transform.TransformPoint(m_handPivotLocalPosition);
        Vector3 pendulumPivotWorldPos = transform.TransformPoint(m_pendulumPivotLocalPosition);

        m_minuteHandPivot = CreateAndBindPivot("MinuteHandPivot", handPivotWorldPos, m_minuteHand);
        m_hourHandPivot = CreateAndBindPivot("HourHandPivot", handPivotWorldPos, m_hourHand);
        m_pendulumPivot = CreateAndBindPivot("PendulumPivot", pendulumPivotWorldPos, m_pendulum);
    }

    private Transform CreateAndBindPivot(string pivotName, Vector3 pivotWorldPosition, Transform targetPart)
    {
        if (targetPart == null || m_pivotRoot == null)
        {
            return null;
        }

        GameObject pivotObj = new GameObject(pivotName);
        pivotObj.transform.SetParent(m_pivotRoot.transform, false);
        pivotObj.transform.position = pivotWorldPosition;
        pivotObj.transform.rotation = transform.rotation;
        pivotObj.transform.localScale = Vector3.one;

        targetPart.SetParent(pivotObj.transform, true);
        return pivotObj.transform;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 handPivotWorld = transform.TransformPoint(m_handPivotLocalPosition);
        Vector3 pendulumPivotWorld = transform.TransformPoint(m_pendulumPivotLocalPosition);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(handPivotWorld, 0.03f);
        Gizmos.DrawLine(handPivotWorld, handPivotWorld + transform.forward * 0.15f);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(pendulumPivotWorld, 0.03f);
        Gizmos.DrawLine(pendulumPivotWorld, pendulumPivotWorld + transform.forward * 0.15f);
    }
}
