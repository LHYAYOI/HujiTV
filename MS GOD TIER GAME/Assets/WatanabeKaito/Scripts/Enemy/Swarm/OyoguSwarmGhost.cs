using System.Collections;
using UnityEngine;

public class OyoguSwarmGhost : MonoBehaviour
{
    [Header("親のアニメーター")]
    [SerializeField] private Animator m_parentAnimator;

    [Header("死亡用アニメーター（単一Animator統一時は親と同一）")]
    [SerializeField] private Animator m_deadAnimator;

    [Header("突撃アニメーションステート名")]
    [SerializeField]
    private string[] m_chargeStates =
    {
        "move_over",
        "move_under",
        "move_left",
        "move_right"
    };

    [Header("縮小にかかる時間（秒）")]
    [SerializeField] private float m_shrinkDuration = 1.0f;

    private bool m_isDyingFlag = false;

    private void Awake()
    {
        if (m_parentAnimator == null)
        {
            m_parentAnimator = GetComponent<Animator>();
        }

        // 別個の死亡用Animatorが設定されている旧構成のみ初期無効化する
        if (m_deadAnimator != null && m_deadAnimator != m_parentAnimator)
        {
            m_deadAnimator.enabled = false;
        }
    }

    // 同一Avatarの単一Animatorで突撃アニメーションをランダム再生する
    public void PlayRandomChargeAnimation(float crossFadeDuration = 0.25f)
    {
        if (m_isDyingFlag || m_parentAnimator == null || m_chargeStates == null || m_chargeStates.Length == 0)
        {
            return;
        }

        int index = Random.Range(0, m_chargeStates.Length);
        string stateName = m_chargeStates[index];
        if (!string.IsNullOrEmpty(stateName))
        {
            m_parentAnimator.CrossFadeInFixedTime($"Base Layer.{stateName}", crossFadeDuration, 0, 0f);
        }
    }

    public void DeadAnimation()
    {
        if (m_isDyingFlag)
        {
            return;
        }

        m_isDyingFlag = true;

        Animator targetAnimator = m_deadAnimator != null ? m_deadAnimator : m_parentAnimator;
        if (m_deadAnimator != null && m_deadAnimator != m_parentAnimator)
        {
            if (m_parentAnimator != null)
            {
                m_parentAnimator.enabled = false;
            }
            m_deadAnimator.enabled = true;
        }

        if (targetAnimator != null)
        {
            targetAnimator.SetTrigger("tDead");
        }

        StartCoroutine(ShrinkCoroutine());
    }

    // 縮小して消滅する
    private IEnumerator ShrinkCoroutine()
    {
        Vector3 originalScale = transform.localScale;
        float elapsed = 0f;

        if (m_shrinkDuration <= 0f)
        {
            transform.localScale = Vector3.zero;

            Destroy(gameObject);

            yield break;
        }

        while (elapsed < m_shrinkDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / m_shrinkDuration
            );

            float easedT = Easing.EaseInSine(t);

            transform.localScale = Vector3.Lerp(
                originalScale,
                Vector3.zero,
                easedT
            );

            yield return null;
        }

        transform.localScale = Vector3.zero;

        Destroy(gameObject);
    }
}
