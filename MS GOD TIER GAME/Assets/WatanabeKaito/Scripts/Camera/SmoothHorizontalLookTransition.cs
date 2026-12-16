//-----------------------------------------------
// SmoothHorizontalLookTransition.cs
// 制作日：2026/12/15
// 概要：カメラ位置を基準に水平角（Yaw）と仰角（Pitch）を極座標で補間し、
//       天井への跳ね上がりや急加速なしに滑らか・平行に振り向かせるコンポーネント
//-----------------------------------------------
using Unity.Cinemachine;
using UnityEngine;

public class SmoothHorizontalLookTransition : MonoBehaviour
{
    private const float MIN_DIRECTION_SQR_MAGNITUDE = 0.0001f;

    [Header("注視対象設定")]
    [Tooltip("振り向き完了後に注視する対象（未設定時は子オブジェクトの LookTarget 等を割り当て）")]
    [SerializeField] private Transform m_target;

    [Tooltip("振り向きにかける時間（秒）")]
    [SerializeField, Min(0.05f)] private float m_duration = 2.2f;

    [Header("平行回転カーブ設定")]
    [Tooltip("仰角（見上げ／見下げ）を目標高さへ水平に収束させる速さ倍率（1.0=水平回転と同じ、1.5=先に平行へ戻す）")]
    [SerializeField, Range(0.5f, 3.0f)] private float m_pitchSettleRate = 1.5f;

    [Tooltip("仮想注視アンカーをカメラから離す距離（m）")]
    [SerializeField, Min(1.0f)] private float m_anchorDistance = 10.0f;

    [Header("発火設定")]
    [Tooltip("一度だけ発火させるか")]
    [SerializeField] private bool m_triggerOnceFlag = true;

    private CinemachineCamera m_battleCamera;
    private GameObject m_runtimeAnchor;
    private bool m_hasTriggeredFlag = false;
    private bool m_transitionActiveFlag = false;
    private float m_elapsed = 0f;
    private float m_startYaw = 0f;
    private float m_startPitch = 0f;
    private float m_initialDeltaYaw = 0f;

    private void OnDisable()
    {
        m_transitionActiveFlag = false;
    }

    private void OnDestroy()
    {
        m_transitionActiveFlag = false;
        if (m_runtimeAnchor != null)
        {
            Destroy(m_runtimeAnchor);
            m_runtimeAnchor = null;
        }
    }

    private void LateUpdate()
    {
        if (!m_transitionActiveFlag)
        {
            return;
        }

        if (m_battleCamera == null || m_target == null || m_runtimeAnchor == null)
        {
            m_transitionActiveFlag = false;
            return;
        }

        // 後続のカメラ制御（ステルス戦闘等）が LookAt を引き継いだ場合は即座に譲る
        if (m_battleCamera.LookAt != m_runtimeAnchor.transform)
        {
            m_transitionActiveFlag = false;
            return;
        }

        m_elapsed += Time.deltaTime;
        float duration = Mathf.Max(0.05f, m_duration);
        float t = Mathf.Clamp01(m_elapsed / duration);

        float yawT = EvaluateEaseInOutCubic(t);
        float pitchT = EvaluateEaseInOutCubic(Mathf.Clamp01(t * m_pitchSettleRate));

        Vector3 camPos = m_battleCamera.transform.position;
        Vector3 targetVec = m_target.position - camPos;
        if (targetVec.sqrMagnitude <= MIN_DIRECTION_SQR_MAGNITUDE)
        {
            FinishTransition();
            return;
        }

        Vector3 targetDir = targetVec.normalized;
        float rawTargetYaw = Mathf.Atan2(targetDir.x, targetDir.z) * Mathf.Rad2Deg;
        float targetPitch = Mathf.Asin(Mathf.Clamp(targetDir.y, -0.999f, 0.999f)) * Mathf.Rad2Deg;

        // 開始時の回転方向を維持したまま最新の目標方位へ連続展開し、移動中の反転を防ぐ
        float referenceEndYaw = m_startYaw + m_initialDeltaYaw;
        float unwrappedTargetYaw = referenceEndYaw + Mathf.DeltaAngle(referenceEndYaw, rawTargetYaw);

        float currentYaw = Mathf.Lerp(m_startYaw, unwrappedTargetYaw, yawT);
        float currentPitch = Mathf.Lerp(m_startPitch, targetPitch, pitchT);

        Vector3 lookDir = DirectionFromYawPitch(currentYaw, currentPitch);
        m_runtimeAnchor.transform.position = camPos + lookDir * m_anchorDistance;

        if (t >= 1f)
        {
            FinishTransition();
        }
    }

    // HitReceiverController.m_onHit（引数なし）接続用
    public void StartHorizontalLook()
    {
        if (m_triggerOnceFlag && m_hasTriggeredFlag)
        {
            return;
        }

        if (m_target == null || CameraManager.Instance == null)
        {
            return;
        }

        CinemachineCamera battleCamera = CameraManager.Instance.GetCameraByName("BattleCamera").GetCamera();
        if (battleCamera == null)
        {
            return;
        }

        m_hasTriggeredFlag = true;
        m_battleCamera = battleCamera;

        Vector3 camPos = battleCamera.transform.position;
        Vector3 startDir = ResolveCurrentLookDirection(battleCamera, camPos);
        Vector3 initialTargetVec = m_target.position - camPos;
        Vector3 initialTargetDir = initialTargetVec.sqrMagnitude > MIN_DIRECTION_SQR_MAGNITUDE
            ? initialTargetVec.normalized
            : startDir;

        m_startYaw = Mathf.Atan2(startDir.x, startDir.z) * Mathf.Rad2Deg;
        m_startPitch = Mathf.Asin(Mathf.Clamp(startDir.y, -0.999f, 0.999f)) * Mathf.Rad2Deg;

        float initialEndYaw = Mathf.Atan2(initialTargetDir.x, initialTargetDir.z) * Mathf.Rad2Deg;
        m_initialDeltaYaw = Mathf.DeltaAngle(m_startYaw, initialEndYaw);
        m_elapsed = 0f;

        if (m_runtimeAnchor == null)
        {
            m_runtimeAnchor = new GameObject($"{gameObject.name}_HorizontalLookAnchor");
        }

        m_runtimeAnchor.transform.position = camPos + startDir * m_anchorDistance;

        // 既存の CameraLookTargetChanger 側トランジションを安全に停止し、LookAt をアンカーへ切り替える
        CameraManager.Instance.RegisterLookTarget(null);
        CameraManager.Instance.SetLookTarget(0f);

        battleCamera.LookAt = m_runtimeAnchor.transform;

        if (CameraManager.Instance.GetCurrentCamera().GetCameraName() != "BattleCamera")
        {
            CameraManager.Instance.SwitchCamera("BattleCamera");
        }

        m_transitionActiveFlag = true;
    }

    // HitReceiverController.m_onHit（HitData 引数）接続用
    public void StartHorizontalLookOnHit(HitData hitData)
    {
        StartHorizontalLook();
    }

    private void FinishTransition()
    {
        m_transitionActiveFlag = false;

        if (m_battleCamera != null && m_target != null)
        {
            m_battleCamera.LookAt = m_target;
        }
    }

    private static Vector3 ResolveCurrentLookDirection(CinemachineCamera battleCamera, Vector3 camPos)
    {
        if (battleCamera.LookAt != null)
        {
            Vector3 toLookAt = battleCamera.LookAt.position - camPos;
            if (toLookAt.sqrMagnitude > MIN_DIRECTION_SQR_MAGNITUDE)
            {
                return toLookAt.normalized;
            }
        }

        Vector3 forward = battleCamera.transform.forward;
        return forward.sqrMagnitude > MIN_DIRECTION_SQR_MAGNITUDE ? forward.normalized : Vector3.forward;
    }

    private static Vector3 DirectionFromYawPitch(float yawDeg, float pitchDeg)
    {
        float yawRad = yawDeg * Mathf.Deg2Rad;
        float pitchRad = pitchDeg * Mathf.Deg2Rad;
        float cosPitch = Mathf.Cos(pitchRad);

        return new Vector3(
            Mathf.Sin(yawRad) * cosPitch,
            Mathf.Sin(pitchRad),
            Mathf.Cos(yawRad) * cosPitch);
    }

    private static float EvaluateEaseInOutCubic(float t)
    {
        float clamped = Mathf.Clamp01(t);
        return clamped < 0.5f
            ? 4f * clamped * clamped * clamped
            : 1f - Mathf.Pow(-2f * clamped + 2f, 3f) * 0.5f;
    }
}
