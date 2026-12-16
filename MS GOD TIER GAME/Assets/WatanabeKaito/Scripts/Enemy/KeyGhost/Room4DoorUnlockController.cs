using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

public class Room4DoorUnlockController : MonoBehaviour
{
    [Header("ドア設定")]
    [SerializeField] private Transform m_doorTransform;
    [SerializeField] private GameObject m_lockObject;
    [SerializeField] private float m_openAngle = 95.0f;
    [SerializeField] private float m_openDuration = 2.5f;
    [SerializeField] private bool m_useMinZEdgeHingeFlag = true;
    [SerializeField] private float m_swingSign = 1.0f;

    [Header("接近時の自動開放設定")]
    [SerializeField] private bool m_autoOpenByDistanceFlag = false;
    [SerializeField] private Transform m_cartTransform;
    [SerializeField] private float m_openTriggerDistance = 5.5f;

    [Header("ドア前停止・開放演出設定")]
    [SerializeField, Min(0f)] private float m_openStartDelay = 0.3f;
    [SerializeField, Min(0f)] private float m_moveAfterOpenDelay = 0.4f;
    [SerializeField] private GameObject m_doorForwardLookTarget;
    [SerializeField, Min(0f)] private float m_doorForwardLookDuration = 0.8f;
    [SerializeField] private GameObject m_roomBattleCameraGimmick;

    [Header("次のルート切替設定")]
    [SerializeField] private SplineController2 m_exitSplineController;
    [SerializeField] private float m_switchOffset = 0.0f;
    [SerializeField] private bool m_teleportFlag = false;

    [Header("部屋内のトロッコ速度設定")]
    [SerializeField] private float m_roomCartSpeed = 2.0f;
    [SerializeField, Min(0f)] private float m_stopDecelerationDuration = 1.0f;
    [SerializeField, Min(0f)] private float m_resumeAccelerationDuration = 1.5f;

    [Header("カギオバケ視界内での減速設定")]
    [SerializeField, Min(0f)] private float m_viewSlowCartSpeed = 0.5f;
    [SerializeField, Min(0f)] private float m_viewSlowDecelerationDuration = 0.6f;
    [SerializeField, Min(0f)] private float m_viewSlowRestoreDuration = 0.8f;
    [SerializeField] private bool m_skipViewSlowWhenUnlockedFlag = true;

    [Header("SE")]
    [SerializeField] private string m_doorCreakSeId = "DoorCreakBig_SE";
    [SerializeField, Min(0f)] private float m_doorCreakSeDelay = 0f;

    private Vector3 m_closedLocalPosition;
    private Quaternion m_closedLocalRotation;
    private Vector3 m_hingeLocalPosition;
    private Vector3 m_hingeAxisLocal;
    private Vector3 m_doorCenterLocalOffset;
    private bool m_hingeInitializedFlag = false;

    private bool m_unlockedFlag = false;
    private bool m_doorOpenStartedFlag = false;
    private bool m_exitSequenceStartedFlag = false;
    private bool m_routeSwitchedFlag = false;
    private Coroutine m_openCoroutine;
    private Coroutine m_speedChangeCoroutine;
    private Coroutine m_exitSequenceCoroutine;

    private CartController m_cartController;
    private readonly HashSet<KeyGhostManager> m_activeSlowKeyGhosts = new HashSet<KeyGhostManager>();
    private bool m_viewSlowActiveFlag = false;

    public bool UnlockedFlag => m_unlockedFlag;
    public float RoomCartSpeed => m_roomCartSpeed;
    public float StopDecelerationDuration => m_stopDecelerationDuration;
    public float ResumeAccelerationDuration => m_resumeAccelerationDuration;

    private void Awake()
    {
        InitializeDoorHinge();
        m_cartController = ResolveCartController();
    }

    private void OnEnable()
    {
        KeyGhostManager.OnAnyKeyGhostDefeated += HandleKeyGhostDefeated;
        KeyGhostManager.OnAnyKeyGhostViewSlowChanged += HandleKeyGhostViewSlowChanged;
    }

    private void OnDisable()
    {
        KeyGhostManager.OnAnyKeyGhostDefeated -= HandleKeyGhostDefeated;
        KeyGhostManager.OnAnyKeyGhostViewSlowChanged -= HandleKeyGhostViewSlowChanged;
        m_activeSlowKeyGhosts.Clear();
        m_viewSlowActiveFlag = false;
    }

    private void Update()
    {
        if (!m_autoOpenByDistanceFlag || !m_unlockedFlag || m_doorOpenStartedFlag || m_doorTransform == null)
        {
            return;
        }

        Transform target = m_cartTransform;
        if (target == null && Camera.main != null)
        {
            target = Camera.main.transform;
        }

        if (target == null)
        {
            return;
        }

        Vector3 doorWorldCenter = GetDoorWorldCenter();
        Vector3 offset = target.position - doorWorldCenter;
        offset.y = 0f;

        if (offset.magnitude <= m_openTriggerDistance)
        {
            StartOpenDoor();
        }
    }

    private void HandleKeyGhostDefeated(KeyGhostManager keyGhost)
    {
        if (keyGhost != null && keyGhost.UnlockDoorOnDefeatFlag)
        {
            UnlockDoor();
        }
    }

    public void UnlockDoor()
    {
        if (m_unlockedFlag)
        {
            return;
        }

        m_unlockedFlag = true;

        if (m_lockObject != null)
        {
            m_lockObject.SetActive(false);
        }

        if (m_skipViewSlowWhenUnlockedFlag && m_viewSlowActiveFlag && !m_exitSequenceStartedFlag && !m_routeSwitchedFlag)
        {
            m_activeSlowKeyGhosts.Clear();
            m_viewSlowActiveFlag = false;
            RestoreCartSpeedFromViewSlow();
        }
    }

    private void HandleKeyGhostViewSlowChanged(KeyGhostManager keyGhost, bool inViewFlag)
    {
        if (keyGhost == null)
        {
            return;
        }

        if (inViewFlag)
        {
            if (m_exitSequenceStartedFlag || m_routeSwitchedFlag)
            {
                return;
            }

            if (m_skipViewSlowWhenUnlockedFlag && m_unlockedFlag)
            {
                return;
            }

            m_activeSlowKeyGhosts.Add(keyGhost);
        }
        else
        {
            m_activeSlowKeyGhosts.Remove(keyGhost);
        }

        m_activeSlowKeyGhosts.RemoveWhere(ghost => ghost == null || ghost.DefeatedFlag);

        bool shouldSlowFlag = m_activeSlowKeyGhosts.Count > 0 &&
                              !m_exitSequenceStartedFlag &&
                              !m_routeSwitchedFlag &&
                              !(m_skipViewSlowWhenUnlockedFlag && m_unlockedFlag);

        if (shouldSlowFlag == m_viewSlowActiveFlag)
        {
            return;
        }

        m_viewSlowActiveFlag = shouldSlowFlag;

        if (m_viewSlowActiveFlag)
        {
            ApplyViewSlowSpeed();
        }
        else
        {
            RestoreCartSpeedFromViewSlow();
        }
    }

    private void ApplyViewSlowSpeed()
    {
        CartController cart = ResolveCartController();
        if (cart == null)
        {
            return;
        }

        CancelSpeedChange();

        if (m_viewSlowDecelerationDuration <= 0f)
        {
            cart.SetSpeed(m_viewSlowCartSpeed);
            return;
        }

        m_speedChangeCoroutine = StartCoroutine(
            ChangeSpeedCoroutine(cart, m_viewSlowCartSpeed, m_viewSlowDecelerationDuration, false)
        );
    }

    private void RestoreCartSpeedFromViewSlow()
    {
        CartController cart = ResolveCartController();
        if (cart == null)
        {
            return;
        }

        CancelSpeedChange();

        if (m_viewSlowRestoreDuration <= 0f)
        {
            cart.SetSpeed(m_roomCartSpeed);
            return;
        }

        m_speedChangeCoroutine = StartCoroutine(
            ChangeSpeedCoroutine(cart, m_roomCartSpeed, m_viewSlowRestoreDuration, true)
        );
    }

    private CartController ResolveCartController()
    {
        if (m_cartController != null)
        {
            return m_cartController;
        }

        if (m_cartTransform != null)
        {
            m_cartController = m_cartTransform.GetComponent<CartController>();
            if (m_cartController != null)
            {
                return m_cartController;
            }
        }

        m_cartController = FindFirstObjectByType<CartController>();
        return m_cartController;
    }

    public void OnDoorApproachHit(HitData hitData)
    {
        if (!m_unlockedFlag || m_doorOpenStartedFlag)
        {
            return;
        }

        StartOpenDoor();
    }

    public void OnExitSwitchHit(HitData hitData)
    {
        if (!m_unlockedFlag ||
            m_exitSequenceStartedFlag ||
            m_routeSwitchedFlag ||
            m_exitSplineController == null ||
            m_exitSplineController.Spline == null)
        {
            return;
        }

        CartController cart = hitData != null ? hitData.GetHitObjectComponent<CartController>() : null;
        if (cart == null)
        {
            return;
        }

        m_cartController = cart;
        m_activeSlowKeyGhosts.Clear();
        m_viewSlowActiveFlag = false;
        m_exitSequenceStartedFlag = true;

        if (m_exitSequenceCoroutine != null)
        {
            StopCoroutine(m_exitSequenceCoroutine);
        }

        m_exitSequenceCoroutine = StartCoroutine(ExitDoorSequenceCoroutine(cart));
    }

    private IEnumerator ExitDoorSequenceCoroutine(CartController cart)
    {
        // ドア手前の見上げ位置で滑らかに減速停止
        StopCart(cart);
        while (m_speedChangeCoroutine != null)
        {
            yield return null;
        }

        if (m_openStartDelay > 0f)
        {
            yield return new WaitForSeconds(m_openStartDelay);
        }

        // ドアがゆっくり開く様子を見せる
        if (!m_doorOpenStartedFlag)
        {
            StartOpenDoor();
        }

        while (m_openCoroutine != null)
        {
            yield return null;
        }

        if (m_moveAfterOpenDelay > 0f)
        {
            yield return new WaitForSeconds(m_moveAfterOpenDelay);
        }

        // 開いたドアの先（次のルート）へ切り替えて滑らかに発進
        if (cart != null && m_exitSplineController != null && m_exitSplineController.Spline != null)
        {
            // Sp_Room側のSetBattleCameraがスプライン切替時の区間外判定でFPSCameraへ戻すのを防ぐ
            if (m_roomBattleCameraGimmick != null)
            {
                m_roomBattleCameraGimmick.SetActive(false);
            }

            if (m_doorForwardLookTarget != null && CameraManager.Instance != null)
            {
                CameraManager.Instance.SwitchCamera("BattleCamera");
                CameraManager.Instance.RegisterLookTarget(m_doorForwardLookTarget);
                CameraManager.Instance.SetLookTarget(m_doorForwardLookDuration);
            }

            m_routeSwitchedFlag = true;
            float switchOffset = FindClosestSplineOffset(m_exitSplineController.Spline, cart.transform.position);
            cart.SetSpline(
                m_exitSplineController.Spline,
                switchOffset,
                m_exitSplineController.LoopFlag,
                m_teleportFlag
            );
            AccelerateCartToRoomSpeed(cart);
        }

        m_exitSequenceCoroutine = null;
    }

    private float FindClosestSplineOffset(SplineContainer spline, Vector3 worldPosition)
    {
        if (spline == null)
        {
            return m_switchOffset;
        }

        float totalLength = spline.CalculateLength();
        if (totalLength <= 0f)
        {
            return m_switchOffset;
        }

        const int SAMPLE_COUNT = 120;
        float bestOffset = Mathf.Clamp(m_switchOffset, 0f, totalLength);
        float bestSqrDistance = float.MaxValue;

        for (int i = 0; i <= SAMPLE_COUNT; i++)
        {
            float t = (float)i / SAMPLE_COUNT;
            float offset = t * totalLength;
            if (offset < m_switchOffset)
            {
                continue;
            }

            Vector3 samplePos = (Vector3)spline.EvaluatePosition(t);
            float sqrDistance = (samplePos - worldPosition).sqrMagnitude;
            if (sqrDistance < bestSqrDistance)
            {
                bestSqrDistance = sqrDistance;
                bestOffset = offset;
            }
        }

        return bestOffset;
    }

    public void StartOpenDoor()
    {
        if (m_doorOpenStartedFlag || m_doorTransform == null)
        {
            return;
        }

        if (!m_hingeInitializedFlag)
        {
            InitializeDoorHinge();
        }

        m_doorOpenStartedFlag = true;

        if (AudioManager.Instance != null && !string.IsNullOrEmpty(m_doorCreakSeId))
        {
            AudioManager.Instance.PlaySE(m_doorCreakSeId, GetDoorWorldCenter(), m_doorCreakSeDelay);
        }

        if (m_openCoroutine != null)
        {
            StopCoroutine(m_openCoroutine);
        }

        m_openCoroutine = StartCoroutine(OpenDoorCoroutine());
    }

    public void OnEnterRoomHit(HitData hitData)
    {
        CartController cart = hitData != null ? hitData.GetHitObjectComponent<CartController>() : null;
        if (cart == null)
        {
            return;
        }

        m_cartController = cart;
        m_activeSlowKeyGhosts.Clear();
        m_viewSlowActiveFlag = false;
        CancelSpeedChange();
        cart.SetSpeed(m_roomCartSpeed);
    }

    public void StopCart(CartController cart)
    {
        CancelSpeedChange();
        if (cart == null)
        {
            return;
        }

        if (m_stopDecelerationDuration <= 0f)
        {
            cart.SetSpeed(0.0f);
            return;
        }

        m_speedChangeCoroutine = StartCoroutine(ChangeSpeedCoroutine(cart, 0.0f, m_stopDecelerationDuration, false));
    }

    public void AccelerateCartToRoomSpeed(CartController cart)
    {
        if (cart == null)
        {
            return;
        }

        CancelSpeedChange();

        if (m_resumeAccelerationDuration <= 0f)
        {
            cart.SetSpeed(m_roomCartSpeed);
            return;
        }

        m_speedChangeCoroutine = StartCoroutine(ChangeSpeedCoroutine(cart, m_roomCartSpeed, m_resumeAccelerationDuration, true));
    }

    private void CancelSpeedChange()
    {
        if (m_speedChangeCoroutine != null)
        {
            StopCoroutine(m_speedChangeCoroutine);
            m_speedChangeCoroutine = null;
        }
    }

    private IEnumerator ChangeSpeedCoroutine(CartController cart, float targetSpeed, float duration, bool trackRoomSpeedFlag)
    {
        float startSpeed = cart.Speed;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (cart == null)
            {
                m_speedChangeCoroutine = null;
                yield break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            float goalSpeed = trackRoomSpeedFlag ? m_roomCartSpeed : targetSpeed;
            cart.SetSpeed(Mathf.Lerp(startSpeed, goalSpeed, smoothT));
            yield return null;
        }

        if (cart != null)
        {
            cart.SetSpeed(trackRoomSpeedFlag ? m_roomCartSpeed : targetSpeed);
        }

        m_speedChangeCoroutine = null;
    }

    private void InitializeDoorHinge()
    {
        if (m_doorTransform == null)
        {
            return;
        }

        m_closedLocalPosition = m_doorTransform.localPosition;
        m_closedLocalRotation = m_doorTransform.localRotation;

        MeshFilter meshFilter = m_doorTransform.GetComponent<MeshFilter>();
        if (meshFilter != null && meshFilter.sharedMesh != null)
        {
            Bounds meshBounds = meshFilter.sharedMesh.bounds;
            float hingeZ = m_useMinZEdgeHingeFlag ? meshBounds.min.z : meshBounds.max.z;
            Vector3 hingeInDoorLocal = new Vector3(meshBounds.center.x, meshBounds.center.y, hingeZ);
            Vector3 hingeWorld = m_doorTransform.TransformPoint(hingeInDoorLocal);
            Vector3 axisWorld = m_doorTransform.TransformDirection(Vector3.up);

            Transform parent = m_doorTransform.parent;
            m_hingeLocalPosition = parent != null ? parent.InverseTransformPoint(hingeWorld) : hingeWorld;
            m_hingeAxisLocal = (parent != null ? parent.InverseTransformDirection(axisWorld) : axisWorld).normalized;
            m_doorCenterLocalOffset = meshBounds.center;
        }
        else
        {
            m_hingeLocalPosition = m_closedLocalPosition;
            m_hingeAxisLocal = Vector3.up;
            m_doorCenterLocalOffset = Vector3.zero;
        }

        m_hingeInitializedFlag = true;
    }

    private Vector3 GetDoorWorldCenter()
    {
        if (m_doorTransform == null)
        {
            return transform.position;
        }

        if (!m_hingeInitializedFlag)
        {
            InitializeDoorHinge();
        }

        return m_doorTransform.TransformPoint(m_doorCenterLocalOffset);
    }

    private IEnumerator OpenDoorCoroutine()
    {
        float targetAngle = m_openAngle * m_swingSign;

        if (m_openDuration <= 0f)
        {
            ApplyDoorAngle(targetAngle);
            m_openCoroutine = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < m_openDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / m_openDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            ApplyDoorAngle(targetAngle * smoothT);
            yield return null;
        }

        ApplyDoorAngle(targetAngle);
        m_openCoroutine = null;
    }

    private void ApplyDoorAngle(float angle)
    {
        Quaternion rotation = Quaternion.AngleAxis(angle, m_hingeAxisLocal);
        m_doorTransform.localPosition = m_hingeLocalPosition + rotation * (m_closedLocalPosition - m_hingeLocalPosition);
        m_doorTransform.localRotation = rotation * m_closedLocalRotation;
    }
}
