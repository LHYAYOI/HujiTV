using UnityEngine;
using UnityEngine.Splines;
using YasudaHaruto;

/// <summary>
/// クモ部屋のイベント（撃破または時間切れ攻撃＆退場）終了後に
/// ボス部屋（螺旋階段: SpiralStealthEncounter）を有効化・位置合わせして接続する。
/// </summary>
public class SpiderExitToSpiral : MonoBehaviour
{
    [Header("接続先（螺旋階段）")]
    [Tooltip("接続する螺旋階段の SpiralStealthEncounter（SP_08_Spiral_Descent）")]
    [SerializeField] private SpiralStealthEncounter m_exitStairs;

    [Tooltip("初期非表示にしておき、クモ戦完了時に表示（生成）する螺旋階段ルート（未指定なら descent の親）")]
    [SerializeField] private GameObject m_spiralRoomRoot;

    [Header("走行スプライン・トロッコ")]
    [SerializeField] private SplineContainer m_approachSpline;
    [SerializeField] private CartController m_cart;

    [Header("出口扉（door14）開閉設定")]
    [SerializeField] private Transform m_exitDoor;
    [Tooltip("ドアの回転軸（ワールド基準で開口部右端など）。未指定なら m_exitDoor の Renderer 境界から自動計算")]
    [SerializeField] private Transform m_doorHingeOverride;
    [SerializeField, Min(0.5f)] private float m_doorOpenDistance = 7.0f;
    [SerializeField] private float m_doorOpenAngle = -95.0f;
    [SerializeField, Min(10f)] private float m_doorOpenSpeed = 85.0f;
    [SerializeField] private string m_doorCreakSeId = "DoorCreakBig_SE";
    [SerializeField, Min(0f)] private float m_doorCreakSeDelay = 0.0f;

    [Header("遷移設定")]
    [Tooltip("スプライン終端の何メートル手前で螺旋階段へ進入するか")]
    [SerializeField, Min(0.01f)] private float m_enterMargin = 0.08f;

    private bool m_isActivated;
    private bool m_hasEnteredSpiral;
    private bool m_doorOpeningStarted;
    private float m_exitLength;
    private float m_openedAngle;
    private Vector3 m_doorPivotWorld;
    private Vector3 m_doorOpenCheckPos;
    private bool m_hasDoorPivot;

    private void Awake()
    {
        if (m_cart == null)
        {
            m_cart = FindFirstObjectByType<CartController>();
        }

        if (m_spiralRoomRoot == null && m_exitStairs != null && m_exitStairs.transform.parent != null)
        {
            m_spiralRoomRoot = m_exitStairs.transform.parent.gameObject;
        }
    }

    private void Start()
    {
        // ゲーム開始時はボス部屋（螺旋階段）を非表示にしておく
        if (!m_isActivated && m_spiralRoomRoot != null && m_spiralRoomRoot.activeSelf)
        {
            m_spiralRoomRoot.SetActive(false);
        }
    }

    /// <summary>
    /// SpiderStealthBattleController.m_onEncounterCompleted から呼び出す。
    /// クモ撃破・時間切れ攻撃のどちらで終了しても螺旋階段を出現させ、出口と接続する。
    /// </summary>
    [ContextMenu("デバッグ: 螺旋階段を生成して接続")]
    public void ActivateAndConnectSpiral()
    {
        if (m_isActivated)
        {
            return;
        }

        m_isActivated = true;

        if (m_cart == null)
        {
            m_cart = FindFirstObjectByType<CartController>();
        }

        if (m_approachSpline == null && m_cart != null)
        {
            m_approachSpline = m_cart.CurrentSpline;
        }

        if (m_approachSpline != null)
        {
            m_exitLength = m_approachSpline.CalculateLength();
        }

        // 螺旋階段の入口を Path_06_Landing_Main 終端に位置・向き合わせしてから有効化する
        if (m_exitStairs != null && m_approachSpline != null)
        {
            m_exitStairs.AlignEntrance(m_approachSpline);
        }

        if (m_spiralRoomRoot == null && m_exitStairs != null && m_exitStairs.transform.parent != null)
        {
            m_spiralRoomRoot = m_exitStairs.transform.parent.gameObject;
        }

        if (m_spiralRoomRoot != null && !m_spiralRoomRoot.activeSelf)
        {
            m_spiralRoomRoot.SetActive(true);
        }

        CacheDoorPivot();
    }

    private void CacheDoorPivot()
    {
        if (m_exitDoor == null)
        {
            return;
        }

        if (m_doorHingeOverride != null)
        {
            m_doorPivotWorld = m_doorHingeOverride.position;
            m_doorOpenCheckPos = m_doorHingeOverride.position;
            m_hasDoorPivot = true;
            return;
        }

        Renderer[] renderers = m_exitDoor.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            m_doorPivotWorld = m_exitDoor.position;
            m_doorOpenCheckPos = m_exitDoor.position;
            m_hasDoorPivot = true;
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        // 開口部右端（doorhandle4 側を基準に奥側へ開く）をピボットにする
        m_doorOpenCheckPos = bounds.center;
        Vector3 rightEdge = new Vector3(Mathf.Min(bounds.max.x, bounds.center.x + 0.55f), bounds.center.y, bounds.center.z);
        m_doorPivotWorld = rightEdge;
        m_hasDoorPivot = true;
    }

    private void Update()
    {
        if (!m_isActivated || m_hasEnteredSpiral || m_cart == null || m_approachSpline == null)
        {
            return;
        }

        if (m_cart.CurrentSpline != m_approachSpline)
        {
            return;
        }

        UpdateExitDoor();

        if (m_exitLength > 0f && m_cart.SplineOffset >= m_exitLength - m_enterMargin)
        {
            m_hasEnteredSpiral = true;
            if (m_exitStairs != null)
            {
                m_exitStairs.Enter();
            }
        }
    }

    private void UpdateExitDoor()
    {
        if (m_exitDoor == null || !m_hasDoorPivot)
        {
            return;
        }

        if (!m_doorOpeningStarted)
        {
            float distance = Vector3.Distance(m_cart.transform.position, m_doorOpenCheckPos);
            if (distance <= m_doorOpenDistance)
            {
                m_doorOpeningStarted = true;
                if (AudioManager.Instance != null && !string.IsNullOrEmpty(m_doorCreakSeId))
                {
                    AudioManager.Instance.PlaySE(m_doorCreakSeId, m_doorOpenCheckPos, m_doorCreakSeDelay);
                }
            }
        }

        if (!m_doorOpeningStarted)
        {
            return;
        }

        if (Mathf.Approximately(m_openedAngle, m_doorOpenAngle))
        {
            return;
        }

        float nextAngle = Mathf.MoveTowards(m_openedAngle, m_doorOpenAngle, m_doorOpenSpeed * Time.deltaTime);
        float delta = nextAngle - m_openedAngle;
        m_openedAngle = nextAngle;
        m_exitDoor.RotateAround(m_doorPivotWorld, Vector3.up, delta);
    }
}
