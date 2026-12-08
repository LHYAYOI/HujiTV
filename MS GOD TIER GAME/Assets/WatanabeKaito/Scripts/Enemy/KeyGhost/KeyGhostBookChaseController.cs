using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(KeyGhostManager))]
public class KeyGhostBookChaseController : MonoBehaviour
{
    private const int CURVE_SAMPLES_PER_SEGMENT = 16; // 経路補間の1区間あたり分割数
    private const float MIN_DIRECTION_SQR_MAGNITUDE = 0.0001f; // 向き計算の最小長さ2乗

    private enum BOOK_GHOST_CHASE_STATE
    {
        IDLE,              // 本棚で出現待ち
        CHASE_MOVE,        // ①→②→③へ移動中
        CHASE_WAIT_AT_END, // ③地点でプレイヤー接近待ち
        FLEE               // バスタブ方向へ高速逃走中
    }

    [Header("追従・逃走ギミックを有効にするか")]
    [SerializeField] private bool m_enableChaseFlag = true;

    [Header("①→②→③の移動速度")]
    [SerializeField, Min(0.1f)] private float m_chaseMoveSpeed = 3.2f;

    [Header("浮遊の揺れ幅・周波数")]
    [SerializeField, Min(0f)] private float m_floatAmplitude = 0.07f;
    [SerializeField, Min(0f)] private float m_floatFrequency = 2.4f;

    [Header("③地点で逃走を開始するプレイヤーとの水平距離")]
    [SerializeField, Min(0.1f)] private float m_fleeTriggerDistance = 2.2f;

    [Header("③到着直前でも衝突回避で逃走を開始する残り距離")]
    [SerializeField, Min(0f)] private float m_earlyFleePathRemainder = 1.5f;

    [Header("バスタブ方向への高速逃走速度")]
    [SerializeField, Min(0.1f)] private float m_fleeSpeed = 9.5f;

    [Header("逃走開始時に照準ターゲット不可にするか")]
    [SerializeField] private bool m_disableTargetableOnFleeFlag = true;

    [Header("逃走後に視界外判定を開始するまでの最低時間（秒）")]
    [SerializeField, Min(0f)] private float m_minFleeDuration = 0.35f;

    [Header("逃走の最大継続時間（秒・フォールバック復帰用）")]
    [SerializeField, Min(0.5f)] private float m_maxFleeDuration = 8.0f;

    [Header("視界外判定のビューポート余白（負値で画面外へ完全に抜けた判定）")]
    [SerializeField] private float m_fleeOutOfViewMargin = -0.08f;

    [Header("視界外判定の最大距離")]
    [SerializeField, Min(1f)] private float m_fleeMaxViewDepth = 40.0f;

    [Header("カメラ追従開始・解除の補間時間（秒）")]
    [SerializeField, Min(0f)] private float m_cameraFollowTransitionDuration = 0.45f;
    [SerializeField, Min(0f)] private float m_cameraReleaseTransitionDuration = 0.65f;

    [Header("カメラ注視ターゲットの追従スムージング時間（秒・揺れ防止）")]
    [SerializeField, Min(0f)] private float m_cameraTargetSmoothTime = 0.12f;

    [Header("向きの回転補間速度")]
    [SerializeField, Min(0.1f)] private float m_rotationLerpSpeed = 8.0f;

    private KeyGhostManager m_keyGhostManager;
    private Transform m_movableTransform;
    private GameObject m_cameraLookTargetObject;
    private Vector3 m_cameraTargetVelocity;
    private Quaternion m_originalLocalRotation;
    private bool m_originalRotationSavedFlag = false;

    private readonly List<Transform> m_chaseWaypoints = new List<Transform>();
    private readonly List<Transform> m_fleeWaypoints = new List<Transform>();
    private readonly List<GameObject> m_temporarilyDisabledLookTargets = new List<GameObject>();
    private readonly List<bool> m_previousLookTargetActiveStates = new List<bool>();
    private GameObject m_postChaseLookTarget;

    private readonly List<Vector3> m_activePathPoints = new List<Vector3>();
    private readonly List<float> m_activePathDistances = new List<float>();
    private float m_activePathTotalLength = 0f;
    private float m_travelDistance = 0f;
    private float m_floatTimer = 0f;
    private float m_fleeTimer = 0f;

    private BOOK_GHOST_CHASE_STATE m_chaseState = BOOK_GHOST_CHASE_STATE.IDLE;
    private bool m_cameraTrackingActiveFlag = false;
    private bool m_gimmicksDisabledFlag = false;

    private void Awake()
    {
        m_keyGhostManager = GetComponent<KeyGhostManager>();
    }

    private void OnEnable()
    {
        if (m_keyGhostManager == null)
        {
            m_keyGhostManager = GetComponent<KeyGhostManager>();
        }

        if (m_keyGhostManager != null)
        {
            m_keyGhostManager.OnEmergedCompleted += HandleEmergedCompleted;
            m_keyGhostManager.OnDefeated += HandleDefeated;
        }
    }

    private void OnDisable()
    {
        if (m_keyGhostManager != null)
        {
            m_keyGhostManager.OnEmergedCompleted -= HandleEmergedCompleted;
            m_keyGhostManager.OnDefeated -= HandleDefeated;
        }

        RestoreDisabledLookTargets();
    }

    private void OnDestroy()
    {
        RestoreDisabledLookTargets();

        if (m_cameraLookTargetObject != null)
        {
            Destroy(m_cameraLookTargetObject);
            m_cameraLookTargetObject = null;
        }
    }

    public void ConfigureRoute(
        Transform[] chaseWaypoints,
        Transform[] fleeWaypoints,
        GameObject[] temporarilyDisabledLookTargets,
        GameObject postChaseLookTarget)
    {
        m_chaseWaypoints.Clear();
        if (chaseWaypoints != null)
        {
            for (int i = 0; i < chaseWaypoints.Length; i++)
            {
                if (chaseWaypoints[i] != null)
                {
                    m_chaseWaypoints.Add(chaseWaypoints[i]);
                }
            }
        }

        m_fleeWaypoints.Clear();
        if (fleeWaypoints != null)
        {
            for (int i = 0; i < fleeWaypoints.Length; i++)
            {
                if (fleeWaypoints[i] != null)
                {
                    m_fleeWaypoints.Add(fleeWaypoints[i]);
                }
            }
        }

        m_temporarilyDisabledLookTargets.Clear();
        if (temporarilyDisabledLookTargets != null)
        {
            for (int i = 0; i < temporarilyDisabledLookTargets.Length; i++)
            {
                if (temporarilyDisabledLookTargets[i] != null)
                {
                    m_temporarilyDisabledLookTargets.Add(temporarilyDisabledLookTargets[i]);
                }
            }
        }

        m_postChaseLookTarget = postChaseLookTarget;
    }

    private void HandleEmergedCompleted(KeyGhostManager manager)
    {
        if (!m_enableChaseFlag || m_chaseState != BOOK_GHOST_CHASE_STATE.IDLE)
        {
            return;
        }

        if (m_chaseWaypoints.Count == 0 || m_keyGhostManager == null || m_keyGhostManager.MovableObject == null)
        {
            return;
        }

        m_movableTransform = m_keyGhostManager.MovableObject.transform;
        if (!m_originalRotationSavedFlag)
        {
            m_originalLocalRotation = m_movableTransform.localRotation;
            m_originalRotationSavedFlag = true;
        }

        List<Vector3> controlPoints = new List<Vector3>(m_chaseWaypoints.Count + 1);
        controlPoints.Add(m_movableTransform.position);
        for (int i = 0; i < m_chaseWaypoints.Count; i++)
        {
            if (m_chaseWaypoints[i] != null)
            {
                controlPoints.Add(m_chaseWaypoints[i].position);
            }
        }

        if (controlPoints.Count < 2)
        {
            return;
        }

        BuildSmoothPath(controlPoints);

        m_keyGhostManager.SetExternalMovementControl(true);
        m_keyGhostManager.SetTargetableState(true);
        m_keyGhostManager.SetViewSlowStateFromExternal(true);

        DisableConflictingLookTargets();
        InitializeCameraLookTarget(m_movableTransform.position);
        StartCameraTracking();

        m_travelDistance = 0f;
        m_floatTimer = 0f;
        m_chaseState = BOOK_GHOST_CHASE_STATE.CHASE_MOVE;
    }

    private void HandleDefeated(KeyGhostManager manager)
    {
        ReleaseCameraTracking();
        RestoreDisabledLookTargets();
        m_chaseState = BOOK_GHOST_CHASE_STATE.IDLE;
    }

    private void Update()
    {
        if (m_chaseState == BOOK_GHOST_CHASE_STATE.IDLE ||
            m_keyGhostManager == null ||
            m_keyGhostManager.DefeatedFlag ||
            m_movableTransform == null)
        {
            return;
        }

        switch (m_chaseState)
        {
            case BOOK_GHOST_CHASE_STATE.CHASE_MOVE:
                UpdateChaseMove();
                break;

            case BOOK_GHOST_CHASE_STATE.CHASE_WAIT_AT_END:
                UpdateChaseWaitAtEnd();
                break;

            case BOOK_GHOST_CHASE_STATE.FLEE:
                UpdateFlee();
                break;
        }
    }

    private void UpdateChaseMove()
    {
        m_floatTimer += Time.deltaTime;
        m_travelDistance = Mathf.Min(m_travelDistance + m_chaseMoveSpeed * Time.deltaTime, m_activePathTotalLength);

        Vector3 basePos = EvaluatePathPosition(m_travelDistance);
        float floatOffset = Mathf.Sin(m_floatTimer * m_floatFrequency * Mathf.PI * 2f) * m_floatAmplitude;
        m_movableTransform.position = basePos + Vector3.up * floatOffset;
        UpdateCameraLookTargetPosition(basePos);
        UpdateExternalViewSlow();

        RotateTowardPlayer();

        float remainingDistance = m_activePathTotalLength - m_travelDistance;
        if (remainingDistance <= m_earlyFleePathRemainder && IsPlayerWithinFleeTriggerDistance(basePos))
        {
            StartFlee();
            return;
        }

        if (m_travelDistance >= m_activePathTotalLength)
        {
            m_chaseState = BOOK_GHOST_CHASE_STATE.CHASE_WAIT_AT_END;
        }
    }

    private void UpdateChaseWaitAtEnd()
    {
        m_floatTimer += Time.deltaTime;

        Vector3 endPos = EvaluatePathPosition(m_activePathTotalLength);
        float floatOffset = Mathf.Sin(m_floatTimer * m_floatFrequency * Mathf.PI * 2f) * m_floatAmplitude;
        m_movableTransform.position = endPos + Vector3.up * floatOffset;
        UpdateCameraLookTargetPosition(endPos);
        UpdateExternalViewSlow();

        RotateTowardPlayer();

        if (IsPlayerWithinFleeTriggerDistance(endPos))
        {
            StartFlee();
        }
    }

    private void StartFlee()
    {
        if (m_disableTargetableOnFleeFlag)
        {
            m_keyGhostManager.SetTargetableState(false);
        }

        ReleaseCameraTracking();
        RestoreDisabledLookTargets();

        List<Vector3> fleeControlPoints = new List<Vector3>(m_fleeWaypoints.Count + 1);
        fleeControlPoints.Add(m_movableTransform.position);
        for (int i = 0; i < m_fleeWaypoints.Count; i++)
        {
            if (m_fleeWaypoints[i] != null)
            {
                fleeControlPoints.Add(m_fleeWaypoints[i].position);
            }
        }

        if (fleeControlPoints.Count < 2)
        {
            ResetToBookshelf();
            return;
        }

        BuildSmoothPath(fleeControlPoints);
        m_travelDistance = 0f;
        m_fleeTimer = 0f;
        m_chaseState = BOOK_GHOST_CHASE_STATE.FLEE;
    }

    private void UpdateFlee()
    {
        m_fleeTimer += Time.deltaTime;

        Vector3 prevPos = m_movableTransform.position;
        m_travelDistance = Mathf.Min(m_travelDistance + m_fleeSpeed * Time.deltaTime, m_activePathTotalLength);
        Vector3 nextPos = EvaluatePathPosition(m_travelDistance);
        m_movableTransform.position = nextPos;

        Vector3 moveDelta = nextPos - prevPos;
        moveDelta.y = 0f;
        if (moveDelta.sqrMagnitude > MIN_DIRECTION_SQR_MAGNITUDE)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDelta.normalized, Vector3.up);
            m_movableTransform.rotation = Quaternion.Slerp(
                m_movableTransform.rotation,
                targetRot,
                m_rotationLerpSpeed * Time.deltaTime
            );
        }

        bool inViewFlag = m_keyGhostManager.IsVisibleInViewport(
            m_fleeOutOfViewMargin,
            m_fleeOutOfViewMargin,
            m_fleeMaxViewDepth
        );
        m_keyGhostManager.SetViewSlowStateFromExternal(inViewFlag);

        if ((m_fleeTimer >= m_minFleeDuration && !inViewFlag) ||
            m_fleeTimer >= m_maxFleeDuration)
        {
            ResetToBookshelf();
        }
    }

    private void UpdateExternalViewSlow()
    {
        if (m_keyGhostManager == null)
        {
            return;
        }

        bool inViewFlag = m_keyGhostManager.IsVisibleInViewport(0f, 0f, m_fleeMaxViewDepth);
        m_keyGhostManager.SetViewSlowStateFromExternal(inViewFlag);
    }

    private void ResetToBookshelf()
    {
        ReleaseCameraTracking();
        RestoreDisabledLookTargets();

        if (m_movableTransform != null && m_originalRotationSavedFlag)
        {
            m_movableTransform.localRotation = m_originalLocalRotation;
        }

        if (m_keyGhostManager != null)
        {
            m_keyGhostManager.ResetToHiddenState();
        }

        m_chaseState = BOOK_GHOST_CHASE_STATE.IDLE;
    }

    private bool IsPlayerWithinFleeTriggerDistance(Vector3 referencePosition)
    {
        Transform playerTransform = GetPlayerReferenceTransform();
        if (playerTransform == null)
        {
            return false;
        }

        Vector3 diff = playerTransform.position - referencePosition;
        diff.y = 0f;
        return diff.magnitude <= m_fleeTriggerDistance;
    }

    private void RotateTowardPlayer()
    {
        Transform playerTransform = GetPlayerReferenceTransform();
        if (playerTransform == null || m_movableTransform == null)
        {
            return;
        }

        Vector3 toPlayer = playerTransform.position - m_movableTransform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude <= MIN_DIRECTION_SQR_MAGNITUDE)
        {
            return;
        }

        Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
        m_movableTransform.rotation = Quaternion.Slerp(
            m_movableTransform.rotation,
            targetRot,
            m_rotationLerpSpeed * Time.deltaTime
        );
    }

    private Transform GetPlayerReferenceTransform()
    {
        if (m_keyGhostManager != null && m_keyGhostManager.TargetCamera != null)
        {
            return m_keyGhostManager.TargetCamera.transform;
        }

        return Camera.main != null ? Camera.main.transform : null;
    }

    private void InitializeCameraLookTarget(Vector3 worldPosition)
    {
        if (m_cameraLookTargetObject == null)
        {
            m_cameraLookTargetObject = new GameObject("BookGhostCameraLookTarget");
        }

        m_cameraLookTargetObject.transform.position = worldPosition;
        m_cameraTargetVelocity = Vector3.zero;
    }

    private void UpdateCameraLookTargetPosition(Vector3 targetWorldPosition)
    {
        if (m_cameraLookTargetObject == null)
        {
            return;
        }

        if (m_cameraTargetSmoothTime <= 0f)
        {
            m_cameraLookTargetObject.transform.position = targetWorldPosition;
            return;
        }

        m_cameraLookTargetObject.transform.position = Vector3.SmoothDamp(
            m_cameraLookTargetObject.transform.position,
            targetWorldPosition,
            ref m_cameraTargetVelocity,
            m_cameraTargetSmoothTime
        );
    }

    private void StartCameraTracking()
    {
        if (CameraManager.Instance == null || m_cameraLookTargetObject == null)
        {
            return;
        }

        CameraManager.Instance.RegisterLookTarget(m_cameraLookTargetObject);
        CameraManager.Instance.SetLookTarget(m_cameraFollowTransitionDuration);
        m_cameraTrackingActiveFlag = true;
    }

    private void ReleaseCameraTracking()
    {
        if (!m_cameraTrackingActiveFlag)
        {
            return;
        }

        m_cameraTrackingActiveFlag = false;

        if (CameraManager.Instance == null)
        {
            return;
        }

        if (m_postChaseLookTarget != null)
        {
            CameraManager.Instance.RegisterLookTarget(m_postChaseLookTarget);
            CameraManager.Instance.SetLookTarget(m_cameraReleaseTransitionDuration);
        }
        else
        {
            CameraManager.Instance.RegisterLookTarget(null);
            CameraManager.Instance.SetLookTarget(0f);
        }
    }

    private void DisableConflictingLookTargets()
    {
        if (m_gimmicksDisabledFlag)
        {
            return;
        }

        m_previousLookTargetActiveStates.Clear();
        for (int i = 0; i < m_temporarilyDisabledLookTargets.Count; i++)
        {
            GameObject target = m_temporarilyDisabledLookTargets[i];
            if (target == null)
            {
                m_previousLookTargetActiveStates.Add(false);
                continue;
            }

            m_previousLookTargetActiveStates.Add(target.activeSelf);
            if (target.activeSelf)
            {
                target.SetActive(false);
            }
        }

        m_gimmicksDisabledFlag = true;
    }

    private void RestoreDisabledLookTargets()
    {
        if (!m_gimmicksDisabledFlag)
        {
            return;
        }

        for (int i = 0; i < m_temporarilyDisabledLookTargets.Count; i++)
        {
            GameObject target = m_temporarilyDisabledLookTargets[i];
            if (target != null && i < m_previousLookTargetActiveStates.Count && m_previousLookTargetActiveStates[i])
            {
                target.SetActive(true);
            }
        }

        m_previousLookTargetActiveStates.Clear();
        m_gimmicksDisabledFlag = false;
    }

    private void BuildSmoothPath(List<Vector3> controlPoints)
    {
        m_activePathPoints.Clear();
        m_activePathDistances.Clear();
        m_activePathTotalLength = 0f;

        if (controlPoints.Count < 2)
        {
            return;
        }

        m_activePathPoints.Add(controlPoints[0]);
        m_activePathDistances.Add(0f);

        int segmentCount = controlPoints.Count - 1;
        for (int seg = 0; seg < segmentCount; seg++)
        {
            Vector3 p0 = seg > 0 ? controlPoints[seg - 1] : controlPoints[seg];
            Vector3 p1 = controlPoints[seg];
            Vector3 p2 = controlPoints[seg + 1];
            Vector3 p3 = seg + 2 < controlPoints.Count ? controlPoints[seg + 2] : controlPoints[seg + 1];

            for (int step = 1; step <= CURVE_SAMPLES_PER_SEGMENT; step++)
            {
                float t = (float)step / CURVE_SAMPLES_PER_SEGMENT;
                Vector3 sample = EvaluateCatmullRom(p0, p1, p2, p3, t);
                Vector3 prev = m_activePathPoints[m_activePathPoints.Count - 1];
                m_activePathTotalLength += Vector3.Distance(prev, sample);
                m_activePathPoints.Add(sample);
                m_activePathDistances.Add(m_activePathTotalLength);
            }
        }
    }

    private Vector3 EvaluatePathPosition(float distance)
    {
        if (m_activePathPoints.Count == 0)
        {
            return m_movableTransform != null ? m_movableTransform.position : transform.position;
        }

        if (distance <= 0f)
        {
            return m_activePathPoints[0];
        }

        int lastIndex = m_activePathPoints.Count - 1;
        if (distance >= m_activePathTotalLength)
        {
            return m_activePathPoints[lastIndex];
        }

        for (int i = 1; i <= lastIndex; i++)
        {
            if (m_activePathDistances[i] >= distance)
            {
                float segStart = m_activePathDistances[i - 1];
                float segEnd = m_activePathDistances[i];
                float segLen = segEnd - segStart;
                float lerpT = segLen > 0f ? (distance - segStart) / segLen : 1f;
                return Vector3.Lerp(m_activePathPoints[i - 1], m_activePathPoints[i], lerpT);
            }
        }

        return m_activePathPoints[lastIndex];
    }

    private static Vector3 EvaluateCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3
        );
    }
}
