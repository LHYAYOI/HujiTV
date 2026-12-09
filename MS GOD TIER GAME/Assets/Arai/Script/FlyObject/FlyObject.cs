using UnityEngine;
using UnityPipeline.System.Reflection.Metadata;

public class FlyObject : MonoBehaviour
{
    [Header("上下")]
    [Tooltip("上下の振れ幅")]
    public float m_bobHeight = 0.1f;
    [Tooltip("1秒当たりの往復回数")]
    public float m_bobFreq = 0.5f;

    [Header("傾き")]
    [Tooltip("最大の傾き")]
    public float m_tiltAngle = 15f;
    public float m_tiltFreq = 0.35f;

    [Header("回転")]
    [Tooltip("1秒当たりの回転")]
    public float m_yawSpeed = 0f;
    


    private Vector3 m_basePos;
    private Quaternion m_baseRot;
    private float m_seed;



    private void Start()
    {
        m_basePos = transform.localPosition;
        m_baseRot = transform.localRotation;
        m_seed = Random.Range(0f, 100f);
    }
    private void Update()
    {
        float t = Time.time + m_seed;
        const float TAU = Mathf.PI * 2f;

        // 上下
        float y = Mathf.Sin(t * m_bobFreq * TAU) * m_bobHeight;
        // 傾き
        float tiltX = Mathf.Sin(t * m_tiltFreq * TAU * 1.0f) * m_tiltAngle;
        float tiltZ = Mathf.Sin(t * m_tiltFreq * TAU * 0.73f + 1.3f) * m_tiltAngle;
        // 回転
        float yaw = t * m_yawSpeed;


        transform.localPosition = m_basePos + Vector3.up * y;
        transform.localRotation = m_baseRot * Quaternion.Euler(tiltX, yaw, tiltZ);
    }

}
