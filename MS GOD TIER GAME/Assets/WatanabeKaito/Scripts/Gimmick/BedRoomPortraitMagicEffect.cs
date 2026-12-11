//-----------------------------------------------
// BedRoomPortraitMagicEffect.cs
// 概要：額縁（④）から上下運動ベッド（⑤）へキラキラ魔法パーティクルを飛ばし、
//       着弾後にベッドへキラキラオーラをまとわせて昇降開始イベントを発火する演出クラス
//-----------------------------------------------
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class BedRoomPortraitMagicEffect : MonoBehaviour
{
    [Header("演出対象")]
    [SerializeField] private Transform m_portraitOrigin;
    [SerializeField] private Transform m_targetBed;

    [Header("キラキラ魔法パーティクル（差し替え可）")]
    [Tooltip("額縁の周囲で魔法発動時に光るキラキラパーティクル")]
    [SerializeField] private ParticleSystem m_castSparkles;

    [Tooltip("額縁からベッドへ弧を描いて飛ぶキラキラ軌跡パーティクル")]
    [SerializeField] private ParticleSystem m_magicStream;

    [Tooltip("魔法着弾後にベッド周囲で輝き続けるキラキラオーラ（ベッドに追従）")]
    [SerializeField] private ParticleSystem m_bedAuraSparkles;

    [Header("位置オフセット・タイミング設定")]
    [SerializeField] private Vector3 m_originOffset = new Vector3(0f, 0.25f, 0f);
    [SerializeField] private Vector3 m_targetBedOffset = new Vector3(0f, 0.35f, 0f);

    [Tooltip("額縁で魔法を溜めてキラキラが出始めてから発射するまでの時間（秒）")]
    [SerializeField, Min(0f)] private float m_castWarmupDuration = 0.35f;

    [Tooltip("魔法パーティクルが額縁からベッドへ届くまでの飛行時間（秒）")]
    [SerializeField, Min(0.1f)] private float m_streamFlightDuration = 0.65f;

    [Tooltip("飛行軌跡のアーチ高さ（m）")]
    [SerializeField, Min(0f)] private float m_streamArcHeight = 1.15f;

    [Tooltip("魔法着弾後にベッドがキラキラ光ってから昇降開始するまでの時間（秒）")]
    [SerializeField, Min(0f)] private float m_bedSparkleBeforeOscillateDuration = 0.45f;

    [Tooltip("ベッド昇降開始後にキラキラの放出を止めるまでの時間（秒）")]
    [SerializeField, Min(0f)] private float m_bedSparkleDurationAfterOscillate = 0.85f;

    [Tooltip("ベッドが昇降を始めた後、魔法パーティクルを消去（非表示化）するか")]
    [SerializeField] private bool m_clearParticlesOnBedStartFlag = true;

    [Tooltip("魔法着弾時にベッド昇降を開始させるコールバックイベント")]
    [SerializeField] private UnityEvent m_onMagicHitBed;

    private bool m_playingFlag;
    private bool m_auraFollowingBedFlag;
    private Coroutine m_magicCoroutine;
    private Coroutine m_cleanupCoroutine;

    private void Start()
    {
        StopParticleQuiet(m_castSparkles);
        StopParticleQuiet(m_magicStream);
        StopParticleQuiet(m_bedAuraSparkles);
    }

    private void LateUpdate()
    {
        if (m_auraFollowingBedFlag && m_bedAuraSparkles != null && m_targetBed != null)
        {
            m_bedAuraSparkles.transform.position = m_targetBed.position + m_targetBedOffset;
        }
    }

    private void OnDisable()
    {
        if (m_magicCoroutine != null)
        {
            StopCoroutine(m_magicCoroutine);
            m_magicCoroutine = null;
        }

        if (m_cleanupCoroutine != null)
        {
            StopCoroutine(m_cleanupCoroutine);
            m_cleanupCoroutine = null;
        }

        m_playingFlag = false;
        m_auraFollowingBedFlag = false;
    }

    public void PlayMagicCast(Action onHitBedCompleted = null)
    {
        if (m_playingFlag)
        {
            return;
        }

        m_playingFlag = true;
        if (m_magicCoroutine != null)
        {
            StopCoroutine(m_magicCoroutine);
        }

        m_magicCoroutine = StartCoroutine(PlayMagicCastRoutine(onHitBedCompleted));
    }

    private IEnumerator PlayMagicCastRoutine(Action onHitBedCompleted)
    {
        Vector3 originPos = m_portraitOrigin != null
            ? m_portraitOrigin.position + m_originOffset
            : transform.position;

        // 1. 額縁の周囲でキラキラ魔法を発動
        if (m_castSparkles != null)
        {
            m_castSparkles.transform.position = originPos;
            m_castSparkles.Clear(true);
            m_castSparkles.Play(true);
        }

        if (m_castWarmupDuration > 0f)
        {
            float warmupElapsed = 0f;
            while (warmupElapsed < m_castWarmupDuration)
            {
                if (m_castSparkles != null && m_portraitOrigin != null)
                {
                    m_castSparkles.transform.position = m_portraitOrigin.position + m_originOffset;
                }

                warmupElapsed += Time.deltaTime;
                yield return null;
            }
        }

        // 2. 額縁からベッドへキラキラ軌跡パーティクルを飛ばす
        Vector3 startPos = m_portraitOrigin != null
            ? m_portraitOrigin.position + m_originOffset
            : originPos;
        Vector3 endPos = m_targetBed != null
            ? m_targetBed.position + m_targetBedOffset
            : startPos + Vector3.forward * 3f;

        if (m_magicStream != null)
        {
            m_magicStream.transform.position = startPos;
            m_magicStream.Clear(true);
            m_magicStream.Play(true);
        }

        float flightElapsed = 0f;
        while (flightElapsed < m_streamFlightDuration)
        {
            flightElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(flightElapsed / m_streamFlightDuration);
            float easedT = Mathf.SmoothStep(0f, 1f, t);

            if (m_targetBed != null)
            {
                endPos = m_targetBed.position + m_targetBedOffset;
            }

            Vector3 pos = Vector3.Lerp(startPos, endPos, easedT);
            pos.y += Mathf.Sin(Mathf.PI * easedT) * m_streamArcHeight;

            if (m_magicStream != null)
            {
                m_magicStream.transform.position = pos;
            }

            yield return null;
        }

        // 3. 着弾：飛翔パーティクルを止め、まずベッド周囲をキラキラさせる
        if (m_magicStream != null)
        {
            m_magicStream.transform.position = endPos;
            m_magicStream.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        if (m_castSparkles != null)
        {
            m_castSparkles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        if (m_bedAuraSparkles != null)
        {
            m_bedAuraSparkles.gameObject.SetActive(true);
            m_bedAuraSparkles.transform.position = endPos;
            m_bedAuraSparkles.Clear(true);
            m_bedAuraSparkles.Play(true);
            m_auraFollowingBedFlag = true;
        }

        if (m_bedSparkleBeforeOscillateDuration > 0f)
        {
            yield return new WaitForSeconds(m_bedSparkleBeforeOscillateDuration);
        }

        // 4. ベッドがキラキラ光った後に昇降開始を発火
        m_onMagicHitBed?.Invoke();
        onHitBedCompleted?.Invoke();

        // 5. 昇降開始後しばらくキラキラさせたあと自然に消して非表示化
        if (m_clearParticlesOnBedStartFlag)
        {
            if (m_cleanupCoroutine != null)
            {
                StopCoroutine(m_cleanupCoroutine);
            }

            m_cleanupCoroutine = StartCoroutine(FadeOutAndHideParticlesRoutine());
        }

        m_playingFlag = false;
        m_magicCoroutine = null;
    }

    private IEnumerator FadeOutAndHideParticlesRoutine()
    {
        if (m_bedSparkleDurationAfterOscillate > 0f)
        {
            yield return new WaitForSeconds(m_bedSparkleDurationAfterOscillate);
        }

        if (m_bedAuraSparkles != null)
        {
            m_bedAuraSparkles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        // 放出済みのキラキラ粒子が自然に消え切るまで待機してから完全に非表示化
        float waitElapsed = 0f;
        const float MAX_FADE_WAIT_SECONDS = 3.0f;
        while (waitElapsed < MAX_FADE_WAIT_SECONDS)
        {
            bool anyAliveFlag =
                (m_castSparkles != null && m_castSparkles.IsAlive(true)) ||
                (m_magicStream != null && m_magicStream.IsAlive(true)) ||
                (m_bedAuraSparkles != null && m_bedAuraSparkles.IsAlive(true));

            if (!anyAliveFlag)
            {
                break;
            }

            waitElapsed += Time.deltaTime;
            yield return null;
        }

        ClearAndDisableAllParticles();
        m_cleanupCoroutine = null;
    }

    public void ClearAndDisableAllParticles()
    {
        m_auraFollowingBedFlag = false;
        StopParticleAndHide(m_castSparkles);
        StopParticleAndHide(m_magicStream);
        StopParticleAndHide(m_bedAuraSparkles);
    }

    private static void StopParticleAndHide(ParticleSystem ps)
    {
        if (ps != null)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.gameObject.SetActive(false);
        }
    }

    private static void StopParticleQuiet(ParticleSystem ps)
    {
        if (ps != null)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
