//-----------------------------------------------
// BedRoomCameraLookZone.cs
// 概要：スプライン区間進入時にBattleCameraを正面リセットしてから対象へ滑らかに注視し、
//       区間退出時にFPSCamera復帰後の古いLookAtをクリアして後ろ向き事故を防ぐ共通ギミック
//-----------------------------------------------
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class BedRoomCameraLookZone : GimmickSpline
{
    private static BedRoomCameraLookZone g_activeZone;

    [Header("対象区間・注視設定")]
    [SerializeField] private GimmickSplineRange m_range;
    [SerializeField] private Transform m_lookTarget;

    [Tooltip("注視対象へカメラを向ける補間時間（秒）")]
    [SerializeField, Min(0f)] private float m_lookDuration = 1.0f;

    [Tooltip("BattleCameraへ新規切替する前にカメラ姿勢を正面へ揃えてから注視開始するか")]
    [SerializeField] private bool m_resetOrientationBeforeLookFlag = true;

    [Tooltip("区間退出時にFPSCameraへ戻し、ブレンド完了後にBattleCameraのLookAtをクリアするか")]
    [SerializeField] private bool m_returnToFpsOnExitFlag = true;

    [Header("イベントフック（時計アニメ再生などの同期用）")]
    [SerializeField] private UnityEvent m_onZoneEntered;
    [SerializeField] private UnityEvent m_onLookArrived;
    [SerializeField] private UnityEvent m_onZoneExited;

    private bool m_inRangeFlag;
    private Coroutine m_lookArrivedCoroutine;
    private Coroutine m_resetAfterBlendCoroutine;

    private void Awake()
    {
        FindSplineController();

        if (m_range != null)
        {
            m_range.OnInRange += HandleInRange;
            m_range.OnOutRange += HandleOutRange;
        }
    }

    private void OnDestroy()
    {
        if (m_range != null)
        {
            m_range.OnInRange -= HandleInRange;
            m_range.OnOutRange -= HandleOutRange;
        }

        if (g_activeZone == this)
        {
            g_activeZone = null;
        }
    }

    private void OnDisable()
    {
        if (m_lookArrivedCoroutine != null)
        {
            StopCoroutine(m_lookArrivedCoroutine);
            m_lookArrivedCoroutine = null;
        }

        if (m_resetAfterBlendCoroutine != null)
        {
            StopCoroutine(m_resetAfterBlendCoroutine);
            m_resetAfterBlendCoroutine = null;
        }
    }

    private void HandleInRange(CartController cart, float rate)
    {
        if (m_inRangeFlag)
        {
            return;
        }

        m_inRangeFlag = true;
        g_activeZone = this;

        if (m_resetAfterBlendCoroutine != null)
        {
            StopCoroutine(m_resetAfterBlendCoroutine);
            m_resetAfterBlendCoroutine = null;
        }

        if (CameraManager.Instance != null && m_lookTarget != null)
        {
            bool alreadyBattleCameraFlag = CameraManager.Instance.GetCurrentCamera().GetCameraName() == "BattleCamera";

            if (!alreadyBattleCameraFlag && m_resetOrientationBeforeLookFlag)
            {
                // 古いLookAt（後方ターゲット等）が残らないよう先に正面へリセットしてから注視開始する
                CameraManager.Instance.RegisterLookTarget(null);
                CameraManager.Instance.SetLookTarget(0f);
                CameraManager.Instance.ResetCameraOrientation();
            }

            CameraManager.Instance.RegisterLookTarget(m_lookTarget.gameObject);
            CameraManager.Instance.SetLookTarget(m_lookDuration);

            if (!alreadyBattleCameraFlag)
            {
                CameraManager.Instance.SwitchCamera("BattleCamera");
            }
        }

        m_onZoneEntered?.Invoke();

        if (m_lookArrivedCoroutine != null)
        {
            StopCoroutine(m_lookArrivedCoroutine);
        }

        m_lookArrivedCoroutine = StartCoroutine(LookArrivedRoutine());
    }

    private void HandleOutRange()
    {
        if (!m_inRangeFlag)
        {
            return;
        }

        m_inRangeFlag = false;

        if (m_lookArrivedCoroutine != null)
        {
            StopCoroutine(m_lookArrivedCoroutine);
            m_lookArrivedCoroutine = null;
        }

        m_onZoneExited?.Invoke();

        if (m_returnToFpsOnExitFlag && g_activeZone == this)
        {
            g_activeZone = null;

            if (CameraManager.Instance != null)
            {
                CameraManager.Instance.SwitchCamera("FPSCamera");

                if (m_resetAfterBlendCoroutine != null)
                {
                    StopCoroutine(m_resetAfterBlendCoroutine);
                }

                m_resetAfterBlendCoroutine = StartCoroutine(ResetBattleCameraAfterBlendRoutine());
            }
        }
    }

    private IEnumerator LookArrivedRoutine()
    {
        if (m_lookDuration > 0f)
        {
            yield return new WaitForSeconds(m_lookDuration);
        }

        if (m_inRangeFlag)
        {
            m_onLookArrived?.Invoke();
        }

        m_lookArrivedCoroutine = null;
    }

    private IEnumerator ResetBattleCameraAfterBlendRoutine()
    {
        float startWait = 0f;
        const float MAX_START_WAIT = 0.25f;
        while (startWait < MAX_START_WAIT)
        {
            if (CameraManager.Instance == null ||
                CameraManager.Instance.GetCurrentCamera().GetCameraName() == "BattleCamera")
            {
                m_resetAfterBlendCoroutine = null;
                yield break;
            }

            if (CameraManager.Instance.IsCameraBlending())
            {
                break;
            }

            startWait += Time.deltaTime;
            yield return null;
        }

        float blendWait = 0f;
        const float MAX_BLEND_WAIT = 3.5f;
        while (blendWait < MAX_BLEND_WAIT)
        {
            if (CameraManager.Instance == null ||
                CameraManager.Instance.GetCurrentCamera().GetCameraName() == "BattleCamera")
            {
                m_resetAfterBlendCoroutine = null;
                yield break;
            }

            if (!CameraManager.Instance.IsCameraBlending())
            {
                break;
            }

            blendWait += Time.deltaTime;
            yield return null;
        }

        if (CameraManager.Instance != null &&
            CameraManager.Instance.GetCurrentCamera().GetCameraName() != "BattleCamera")
        {
            CameraManager.Instance.RegisterLookTarget(null);
            CameraManager.Instance.SetLookTarget(0f);
            CameraManager.Instance.ResetCameraOrientation();
        }

        m_resetAfterBlendCoroutine = null;
    }

    private void OnDrawGizmos()
    {
        OnGizmosMyPosition();

        if (m_lookTarget != null)
        {
            Gizmos.color = Color.skyBlue;
            Gizmos.DrawLine(transform.position, m_lookTarget.position);
            Gizmos.DrawWireSphere(m_lookTarget.position, 0.2f);
        }
    }
}
