//-----------------------------------------------
// BedRoomWakeUpLookAround.cs
// 概要：寝室開始地点（①）でトロッコを停止し、目が覚めたようにゆっくり左右キョロキョロ見回してから
//       滑らかに正面（FPSCamera方向）へ戻して発進させる演出
//-----------------------------------------------
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;

public class BedRoomWakeUpLookAround : MonoBehaviour
{
    [Serializable]
    public class LookAroundStep // 見回し1ステップ設定
    {
        [Tooltip("カメラが向く対象Transform")]
        public Transform m_target;

        [Tooltip("この対象へ視線を向ける補間時間（秒）")]
        [Min(0f)] public float m_lookDuration = 1.5f;

        [Tooltip("向き終わってから留める時間（秒）")]
        [Min(0f)] public float m_holdDuration = 0.55f;
    }

    [Header("対象トロッコ")]
    [SerializeField] private CartController m_cart;

    [Header("実行設定")]
    [Tooltip("Start時に自動でキョロキョロ演出を開始するか")]
    [SerializeField] private bool m_playOnStartFlag = true;

    [Tooltip("開始直後に止まったまま待つ初回余韻（秒）")]
    [SerializeField, Min(0f)] private float m_initialPauseDuration = 0.65f;

    [Tooltip("キョロキョロ完了後の移動再開速度（0以下ならCartControllerのBaseSpeedを使用）")]
    [SerializeField] private float m_resumeSpeed = 1.65f;

    [Tooltip("移動再開時の加速時間（秒）")]
    [SerializeField, Min(0f)] private float m_resumeAccelerationDuration = 1.1f;

    [Header("正面復帰の滑らか設定")]
    [Tooltip("見回し完了後、FPSCameraの正確な正面方向へ滑らかに補間してから切り替えるか")]
    [SerializeField] private bool m_smoothReturnToFpsForwardFlag = true;

    [Tooltip("最後の正面向きへ戻す補間時間（秒）")]
    [SerializeField, Min(0f)] private float m_returnToForwardDuration = 1.45f;

    [Tooltip("FPSCamera切替後に発進し始めるまでの微小待機（秒）")]
    [SerializeField, Min(0f)] private float m_postForwardBlendWait = 0.25f;

    [Header("見回し順（左→右など）")]
    [SerializeField] private List<LookAroundStep> m_lookSteps = new List<LookAroundStep>();

    [Header("イベントフック")]
    [SerializeField] private UnityEvent m_onLookAroundFinished;

    private bool m_startedFlag;
    private Coroutine m_routine;
    private GameObject m_dynamicForwardTarget;

    private IEnumerator Start()
    {
        if (!m_playOnStartFlag)
        {
            yield break;
        }

        // StageSpline / CartController / CameraManager の初期化完了を1フレーム待つ
        yield return null;
        StartLookAround();
    }

    private void OnDisable()
    {
        if (m_routine != null)
        {
            StopCoroutine(m_routine);
            m_routine = null;
        }
    }

    private void OnDestroy()
    {
        if (m_dynamicForwardTarget != null)
        {
            Destroy(m_dynamicForwardTarget);
            m_dynamicForwardTarget = null;
        }
    }

    public void OnStartTriggerHit(HitData hitData)
    {
        if (m_cart == null && hitData != null)
        {
            m_cart = hitData.GetHitObjectComponent<CartController>();
        }

        StartLookAround();
    }

    public void StartLookAround()
    {
        if (m_startedFlag)
        {
            return;
        }

        if (m_cart == null)
        {
            m_cart = FindFirstObjectByType<CartController>();
        }

        m_startedFlag = true;
        m_routine = StartCoroutine(LookAroundRoutine());
    }

    private IEnumerator LookAroundRoutine()
    {
        float targetResumeSpeed = m_resumeSpeed > 0f
            ? m_resumeSpeed
            : (m_cart != null && m_cart.BaseSpeed > 0f ? m_cart.BaseSpeed : 1.0f);

        if (m_cart != null)
        {
            m_cart.SetSpeed(0f);
        }

        if (CameraManager.Instance != null)
        {
            // 初回は必ず正面起点から開始する
            CameraManager.Instance.RegisterLookTarget(null);
            CameraManager.Instance.SetLookTarget(0f);
            CameraManager.Instance.ResetCameraOrientation();
            CameraManager.Instance.SwitchCamera("BattleCamera");
        }

        if (m_initialPauseDuration > 0f)
        {
            yield return new WaitForSeconds(m_initialPauseDuration);
        }

        if (CameraManager.Instance != null && m_lookSteps.Count > 0)
        {
            foreach (LookAroundStep step in m_lookSteps)
            {
                if (step == null || step.m_target == null)
                {
                    continue;
                }

                CameraManager.Instance.RegisterLookTarget(step.m_target.gameObject);
                CameraManager.Instance.SetLookTarget(step.m_lookDuration);

                float stepWait = Mathf.Max(0f, step.m_lookDuration) + Mathf.Max(0f, step.m_holdDuration);
                if (stepWait > 0f)
                {
                    yield return new WaitForSeconds(stepWait);
                }
            }

            if (m_smoothReturnToFpsForwardFlag)
            {
                // 実際のFPSCameraの正面・水平目線へ滑らかに揃えてから切り替えることで段差を防ぐ
                Transform fpsTransform = ResolveFpsCameraTransform();
                if (fpsTransform != null)
                {
                    if (m_dynamicForwardTarget == null)
                    {
                        m_dynamicForwardTarget = new GameObject("WakeUp_DynamicForwardTarget");
                    }

                    m_dynamicForwardTarget.transform.position = fpsTransform.position + fpsTransform.forward * 10f;
                    CameraManager.Instance.RegisterLookTarget(m_dynamicForwardTarget);
                    CameraManager.Instance.SetLookTarget(m_returnToForwardDuration);

                    if (m_returnToForwardDuration > 0f)
                    {
                        yield return new WaitForSeconds(m_returnToForwardDuration);
                    }
                }
            }

            CameraManager.Instance.SwitchCamera("FPSCamera");
            StartCoroutine(ResetBattleCameraAfterBlendRoutine());

            if (m_postForwardBlendWait > 0f)
            {
                yield return new WaitForSeconds(m_postForwardBlendWait);
            }
        }

        if (m_cart != null)
        {
            if (m_resumeAccelerationDuration <= 0f)
            {
                m_cart.SetSpeed(targetResumeSpeed);
            }
            else
            {
                float elapsed = 0f;
                while (elapsed < m_resumeAccelerationDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / m_resumeAccelerationDuration);
                    float smoothT = Mathf.SmoothStep(0f, 1f, t);
                    m_cart.SetSpeed(Mathf.Lerp(0f, targetResumeSpeed, smoothT));
                    yield return null;
                }

                m_cart.SetSpeed(targetResumeSpeed);
            }
        }

        m_routine = null;
        m_onLookAroundFinished?.Invoke();
    }

    private Transform ResolveFpsCameraTransform()
    {
        if (CameraManager.Instance != null)
        {
            CinemachineCamera fpsCam = CameraManager.Instance.GetCameraByName("FPSCamera").GetCamera();
            if (fpsCam != null)
            {
                return fpsCam.transform;
            }
        }

        return m_cart != null ? m_cart.transform : null;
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
                yield break;
            }

            if (CameraManager.Instance.IsCameraBlending())
            {
                break;
            }

            startWait += Time.deltaTime;
            yield return null;
        }

        float elapsed = 0f;
        const float MAX_WAIT_SECONDS = 3.0f;
        while (elapsed < MAX_WAIT_SECONDS)
        {
            if (CameraManager.Instance == null ||
                CameraManager.Instance.GetCurrentCamera().GetCameraName() == "BattleCamera")
            {
                yield break;
            }

            if (!CameraManager.Instance.IsCameraBlending())
            {
                break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (CameraManager.Instance != null &&
            CameraManager.Instance.GetCurrentCamera().GetCameraName() != "BattleCamera")
        {
            CameraManager.Instance.RegisterLookTarget(null);
            CameraManager.Instance.SetLookTarget(0f);
            CameraManager.Instance.ResetCameraOrientation();
        }
    }
}
