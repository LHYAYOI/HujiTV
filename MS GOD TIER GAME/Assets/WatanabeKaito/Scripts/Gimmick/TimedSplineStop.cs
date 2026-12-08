using System.Collections;
using UnityEngine;

public class TimedSplineStop : GimmickSpline
{
    [Header("停止時間（秒）")]
    [SerializeField] private float m_stopDuration = 10.0f;

    [Header("再開後の再停止防止時間（秒）")]
    [SerializeField] private float m_recastTime = 3.0f;

    [Header("ドアロック解除コントローラー（任意）")]
    [SerializeField] private Room4DoorUnlockController m_doorUnlockController;

    [Header("ロック解除済みなら停止をスキップ")]
    [SerializeField] private bool m_skipWhenUnlockedFlag = true;

    [Header("停止中にロック解除されたら即座に移動再開")]
    [SerializeField] private bool m_resumeOnUnlockFlag = true;

    [Header("移動再開時の速度（コントローラー未指定時用）")]
    [SerializeField] private float m_enterSpeed = 2.0f;

    [Header("停止時の減速時間（秒・コントローラー未指定時用）")]
    [SerializeField, Min(0f)] private float m_fallbackDecelerationDuration = 1.0f;

    [Header("再開時の加速時間（秒・コントローラー未指定時用）")]
    [SerializeField, Min(0f)] private float m_fallbackAccelerationDuration = 1.5f;

    private CartController m_cart;
    private float m_lastResumeTime = -999.0f;
    private bool m_stoppingFlag = false;
    private Coroutine m_stopCoroutine;
    private Coroutine m_fallbackSpeedCoroutine;

    private void OnEnable()
    {
        KeyGhostManager.OnAnyKeyGhostDefeated += HandleKeyGhostDefeated;
    }

    private void OnDisable()
    {
        KeyGhostManager.OnAnyKeyGhostDefeated -= HandleKeyGhostDefeated;
    }

    public void OnStopHit(HitData hitData)
    {
        if (m_stoppingFlag)
        {
            return;
        }

        if (Time.time - m_lastResumeTime < m_recastTime)
        {
            return;
        }

        if (m_skipWhenUnlockedFlag && IsDoorUnlocked())
        {
            return;
        }

        CartController cart = hitData != null ? hitData.GetHitObjectComponent<CartController>() : null;
        if (cart == null)
        {
            return;
        }

        m_cart = cart;

        if (m_fallbackSpeedCoroutine != null)
        {
            StopCoroutine(m_fallbackSpeedCoroutine);
            m_fallbackSpeedCoroutine = null;
        }

        float decelerationDuration = 0f;
        if (m_doorUnlockController != null)
        {
            decelerationDuration = m_doorUnlockController.StopDecelerationDuration;
            m_doorUnlockController.StopCart(m_cart);
        }
        else if (m_fallbackDecelerationDuration <= 0f)
        {
            m_cart.SetSpeed(0.0f);
        }
        else
        {
            decelerationDuration = m_fallbackDecelerationDuration;
            m_fallbackSpeedCoroutine = StartCoroutine(FallbackChangeSpeedCoroutine(m_cart, 0.0f, m_fallbackDecelerationDuration));
        }

        m_stoppingFlag = true;

        if (m_stopCoroutine != null)
        {
            StopCoroutine(m_stopCoroutine);
        }

        m_stopCoroutine = StartCoroutine(StopTimerCoroutine(decelerationDuration));
    }

    public void ResumeMove()
    {
        if (!m_stoppingFlag)
        {
            return;
        }

        if (m_stopCoroutine != null)
        {
            StopCoroutine(m_stopCoroutine);
            m_stopCoroutine = null;
        }

        if (m_fallbackSpeedCoroutine != null)
        {
            StopCoroutine(m_fallbackSpeedCoroutine);
            m_fallbackSpeedCoroutine = null;
        }

        if (m_cart != null)
        {
            if (m_doorUnlockController != null)
            {
                m_doorUnlockController.AccelerateCartToRoomSpeed(m_cart);
            }
            else if (m_fallbackAccelerationDuration <= 0f)
            {
                m_cart.SetSpeed(m_enterSpeed);
            }
            else
            {
                m_fallbackSpeedCoroutine = StartCoroutine(FallbackChangeSpeedCoroutine(m_cart, m_enterSpeed, m_fallbackAccelerationDuration));
            }
        }

        m_stoppingFlag = false;
        m_lastResumeTime = Time.time;
    }

    private IEnumerator FallbackChangeSpeedCoroutine(CartController cart, float targetSpeed, float duration)
    {
        float startSpeed = cart.Speed;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (cart == null)
            {
                m_fallbackSpeedCoroutine = null;
                yield break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            cart.SetSpeed(Mathf.Lerp(startSpeed, targetSpeed, smoothT));
            yield return null;
        }

        if (cart != null)
        {
            cart.SetSpeed(targetSpeed);
        }

        m_fallbackSpeedCoroutine = null;
    }

    private void HandleKeyGhostDefeated(KeyGhostManager keyGhost)
    {
        if (m_stoppingFlag && m_resumeOnUnlockFlag)
        {
            ResumeMove();
        }
    }

    private bool IsDoorUnlocked()
    {
        return m_doorUnlockController != null && m_doorUnlockController.UnlockedFlag;
    }

    private IEnumerator StopTimerCoroutine(float decelerationDuration)
    {
        if (decelerationDuration > 0f)
        {
            yield return new WaitForSeconds(decelerationDuration);
        }

        if (m_stopDuration > 0f)
        {
            yield return new WaitForSeconds(m_stopDuration);
        }

        m_stopCoroutine = null;
        ResumeMove();
    }

    private void OnDrawGizmos()
    {
        OnGizmosMyPosition();
    }
}
