//-----------------------------------------------
// BedRoomOscillatingBedGate.cs
// 概要：寝室⑤の上下運動するベッドの制御と、手前の停止地点での自動タイミング通り抜け制御
//-----------------------------------------------
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class BedRoomOscillatingBedGate : GimmickSpline
{
    [Header("上下運動するベッド")]
    [SerializeField] private Transform m_bedTransform;

    [Tooltip("最下点から最上点までの上昇高さ（m）")]
    [SerializeField, Min(0.5f)] private float m_liftHeight = 3.2f;

    [Tooltip("1往復（下→上→下）にかける周期（秒）")]
    [SerializeField, Min(0.5f)] private float m_cycleDuration = 3.6f;

    [Tooltip("上下運動の初期位相（0〜1：0=最下点、0.5=最上点）")]
    [SerializeField, Range(0f, 1f)] private float m_initialPhase = 0.0f;

    [Tooltip("常時上下運動するか（魔法演出差し込み時はfalseにしてStartOscillationで開始可能）")]
    [SerializeField] private bool m_oscillateOnStartFlag = true;

    [Header("停止・自動タイミング通過設定")]
    [Tooltip("停止時の減速時間（秒）")]
    [SerializeField, Min(0f)] private float m_stopDecelerationDuration = 0.35f;

    [Tooltip("停止してから最低限待つ時間（秒・上下運動をプレイヤーに視認させる）")]
    [SerializeField, Min(0f)] private float m_minStopWaitSeconds = 0.7f;

    [Tooltip("停止後にベッド昇降を何往復見届けてから通過許可するか（1.0で一往復見てから次に上がったタイミングで通過）")]
    [SerializeField, Min(0f)] private float m_requiredFullCyclesBeforePass = 1.0f;

    [Tooltip("自動発進を許可する位相の開始（0〜1：0.32付近＝上昇して開き切る直前）")]
    [SerializeField, Range(0f, 1f)] private float m_passWindowPhaseMin = 0.28f;

    [Tooltip("自動発進を許可する位相の終了（0〜1：0.50＝最上点）")]
    [SerializeField, Range(0f, 1f)] private float m_passWindowPhaseMax = 0.50f;

    [Tooltip("通り抜け時の加速先スピード（m/s）")]
    [SerializeField, Min(0.5f)] private float m_passSpeed = 2.4f;

    [Tooltip("通り抜け加速にかける時間（秒）")]
    [SerializeField, Min(0f)] private float m_passAccelerationDuration = 0.25f;

    [Tooltip("通り抜けブースト維持時間（秒）後に元の速度へ戻す")]
    [SerializeField, Min(0f)] private float m_passBoostDuration = 1.6f;

    [Tooltip("元の速度へ戻す減速時間（秒）")]
    [SerializeField, Min(0f)] private float m_returnSpeedDuration = 0.45f;

    [Header("イベントフック（将来の魔法演出・SE差し込み用）")]
    [SerializeField] private UnityEvent m_onGateStopped;
    [SerializeField] private UnityEvent m_onGatePassStarted;

    private Vector3 m_baseBedPosition;
    private bool m_hasBasePositionFlag;
    private bool m_oscillatingFlag;
    private float m_phase;
    private bool m_passedFlag;
    private Coroutine m_gateCoroutine;

    public float CurrentPhase => m_phase;
    public bool SafeToPassFlag => m_phase >= m_passWindowPhaseMin && m_phase <= m_passWindowPhaseMax;

    private void Start()
    {
        if (m_bedTransform != null)
        {
            m_baseBedPosition = m_bedTransform.position;
            m_hasBasePositionFlag = true;
        }

        m_phase = m_initialPhase;
        m_oscillatingFlag = m_oscillateOnStartFlag;
        ApplyBedHeight();
    }

    private void Update()
    {
        if (!m_oscillatingFlag || !m_hasBasePositionFlag || m_bedTransform == null)
        {
            return;
        }

        m_phase = Mathf.Repeat(m_phase + Time.deltaTime / Mathf.Max(0.1f, m_cycleDuration), 1f);
        ApplyBedHeight();
    }

    private void OnDisable()
    {
        if (m_gateCoroutine != null)
        {
            StopCoroutine(m_gateCoroutine);
            m_gateCoroutine = null;
        }
    }

    public void StartOscillation()
    {
        m_oscillatingFlag = true;
    }

    public void OnGateStopHit(HitData hitData)
    {
        if (m_passedFlag)
        {
            return;
        }

        CartController cart = hitData != null ? hitData.GetHitObjectComponent<CartController>() : null;
        if (cart == null)
        {
            return;
        }

        m_passedFlag = true;
        m_oscillatingFlag = true;

        if (m_gateCoroutine != null)
        {
            StopCoroutine(m_gateCoroutine);
        }

        m_gateCoroutine = StartCoroutine(StopAndPassRoutine(cart));
    }

    private void ApplyBedHeight()
    {
        if (m_bedTransform == null || !m_hasBasePositionFlag)
        {
            return;
        }

        // phase 0=最下点(0), 0.5=最上点(1), 1=最下点(0) の滑らかなコサイン波
        float heightRate = 0.5f * (1f - Mathf.Cos(m_phase * Mathf.PI * 2f));
        m_bedTransform.position = m_baseBedPosition + Vector3.up * (heightRate * m_liftHeight);
    }

    private IEnumerator StopAndPassRoutine(CartController cart)
    {
        float enterSpeed = cart.Speed > 0.05f ? cart.Speed : (cart.BaseSpeed > 0f ? cart.BaseSpeed : 1.0f);

        // 1. 停止地点で減速停止
        if (m_stopDecelerationDuration <= 0f)
        {
            cart.SetSpeed(0f);
        }
        else
        {
            float decelElapsed = 0f;
            float startSpeed = cart.Speed;
            while (decelElapsed < m_stopDecelerationDuration)
            {
                if (cart == null)
                {
                    yield break;
                }

                decelElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(decelElapsed / m_stopDecelerationDuration);
                cart.SetSpeed(Mathf.Lerp(startSpeed, 0f, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }

            cart.SetSpeed(0f);
        }

        m_onGateStopped?.Invoke();

        // 2. 停止後にベッド昇降を規定往復数（既定1.0往復）見届け、次に上に上がった安全タイミングを待機
        float waitElapsed = 0f;
        float observedCycles = 0f;
        float safeCycleDuration = Mathf.Max(0.1f, m_cycleDuration);
        while (waitElapsed < m_minStopWaitSeconds ||
               observedCycles < m_requiredFullCyclesBeforePass ||
               !SafeToPassFlag)
        {
            float dt = Time.deltaTime;
            waitElapsed += dt;
            if (m_oscillatingFlag)
            {
                observedCycles += dt / safeCycleDuration;
            }
            yield return null;
        }

        // 3. 安全ウィンドウに入ったら一気に加速してベッド下を通り抜ける
        m_onGatePassStarted?.Invoke();

        if (m_passAccelerationDuration <= 0f)
        {
            cart.SetSpeed(m_passSpeed);
        }
        else
        {
            float accelElapsed = 0f;
            while (accelElapsed < m_passAccelerationDuration)
            {
                if (cart == null)
                {
                    yield break;
                }

                accelElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(accelElapsed / m_passAccelerationDuration);
                cart.SetSpeed(Mathf.Lerp(0f, m_passSpeed, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }

            cart.SetSpeed(m_passSpeed);
        }

        if (m_passBoostDuration > 0f)
        {
            yield return new WaitForSeconds(m_passBoostDuration);
        }

        // 4. 通り抜け後は元の移動速度へ戻す
        if (cart != null && cart.Speed > 0.05f)
        {
            if (m_returnSpeedDuration <= 0f)
            {
                cart.SetSpeed(enterSpeed);
            }
            else
            {
                float retElapsed = 0f;
                float currentSpeed = cart.Speed;
                while (retElapsed < m_returnSpeedDuration)
                {
                    if (cart == null || cart.Speed <= 0.05f)
                    {
                        break;
                    }

                    retElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(retElapsed / m_returnSpeedDuration);
                    cart.SetSpeed(Mathf.Lerp(currentSpeed, enterSpeed, Mathf.SmoothStep(0f, 1f, t)));
                    yield return null;
                }

                if (cart != null && cart.Speed > 0.05f)
                {
                    cart.SetSpeed(enterSpeed);
                }
            }
        }

        m_gateCoroutine = null;
    }

    private void OnDrawGizmos()
    {
        OnGizmosMyPosition();

        if (m_bedTransform != null)
        {
            Gizmos.color = Color.magenta;
            Vector3 start = Application.isPlaying && m_hasBasePositionFlag ? m_baseBedPosition : m_bedTransform.position;
            Gizmos.DrawLine(start, start + Vector3.up * m_liftHeight);
            Gizmos.DrawWireSphere(start + Vector3.up * m_liftHeight, 0.25f);
        }
    }
}
