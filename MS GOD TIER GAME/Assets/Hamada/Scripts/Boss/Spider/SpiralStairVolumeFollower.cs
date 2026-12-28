using UnityEngine;
using UnityEngine.Splines;
using YasudaHaruto;

/// <summary>
/// 螺旋階段イベント中にトロッコが下へ降りていくのに合わせて、
/// LightMood（および子の Global Volume / LocalFogVolume 等）を Y 方向へ追従させる。
/// </summary>
public class SpiralStairVolumeFollower : MonoBehaviour
{
    [Header("追従対象・判定参照")]
    [SerializeField] private SpiralStealthEncounter m_spiralEncounter;
    [SerializeField] private CartController m_cart;
    [SerializeField] private SplineContainer m_descentSpline;
    [SerializeField] private LightMood m_lightMood;

    [Header("追従設定")]
    [Tooltip("トロッコの Y 座標からのオフセット（m）")]
    [SerializeField] private float m_yOffset = 0f;

    [Tooltip("オンなら初期位置より上へは戻らず、下方向へのみ追従する")]
    [SerializeField] private bool m_onlyMoveDownFlag = true;

    [Tooltip("螺旋階段進入時に LightMood.Apply() を確実に呼ぶか")]
    [SerializeField] private bool m_applyMoodOnEnterFlag = true;

    private float m_initialLocalY;
    private bool m_hasAppliedMood;
    private bool m_wasInSpiral;

    private void Awake()
    {
        m_initialLocalY = transform.localPosition.y;

        if (m_lightMood == null)
        {
            m_lightMood = GetComponent<LightMood>();
        }

        if (m_cart == null)
        {
            m_cart = FindFirstObjectByType<CartController>();
        }

        if (m_descentSpline == null && m_spiralEncounter != null)
        {
            m_descentSpline = m_spiralEncounter.GetComponent<SplineContainer>();
        }
    }

    private void OnEnable()
    {
        Vector3 localPos = transform.localPosition;
        localPos.y = m_initialLocalY;
        transform.localPosition = localPos;
        m_hasAppliedMood = false;
        m_wasInSpiral = false;
    }

    private void LateUpdate()
    {
        if (m_cart == null)
        {
            m_cart = FindFirstObjectByType<CartController>();
            if (m_cart == null)
            {
                return;
            }
        }

        bool inSpiral = (m_spiralEncounter != null && m_spiralEncounter.IsRunning)
            || (m_descentSpline != null && m_cart.CurrentSpline == m_descentSpline);

        if (!inSpiral)
        {
            m_wasInSpiral = false;
            return;
        }

        if (!m_wasInSpiral)
        {
            m_wasInSpiral = true;
            if (m_applyMoodOnEnterFlag && !m_hasAppliedMood && m_lightMood != null)
            {
                m_hasAppliedMood = true;
                m_lightMood.Apply();
            }
        }

        float targetWorldY = m_cart.transform.position.y + m_yOffset;
        Vector3 worldPos = transform.position;

        if (m_onlyMoveDownFlag)
        {
            float initialWorldY = transform.parent != null
                ? transform.parent.TransformPoint(new Vector3(transform.localPosition.x, m_initialLocalY, transform.localPosition.z)).y
                : m_initialLocalY;
            targetWorldY = Mathf.Min(targetWorldY, initialWorldY, worldPos.y);
        }

        worldPos.y = targetWorldY;
        transform.position = worldPos;
    }
}
