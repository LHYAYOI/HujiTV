//-----------------------------------------------
// CartMoveLoopSePlayer.cs
// 制作日：2026/12/16
// 概要：CartController が実際に移動している間だけ、指定した SE をループ再生するコンポーネント
//-----------------------------------------------
using UnityEngine;
using YasudaHaruto;

public class CartMoveLoopSePlayer : MonoBehaviour
{
    private const float MIN_VALID_DELTA_TIME = 0.0001f;
    private const float TELEPORT_SPEED_THRESHOLD = 100.0f;

    [Header("監視対象")]
    [Tooltip("移動状態を監視する CartController（未設定時は同一 GameObject から自動取得）")]
    [SerializeField] private CartController m_cartController;

    [Header("再生 SE 設定")]
    [Tooltip("AudioManager の m_seDataList に登録された SE の ID")]
    [SerializeField] private string m_seId = "Wagon02_SE";

    [Tooltip("移動中とみなす最小速度（m/s）")]
    [SerializeField, Min(0.001f)] private float m_minMoveSpeed = 0.05f;

    [Tooltip("上下ホバー揺れで誤再生しないよう水平（XZ）速度で移動判定を行うか")]
    [SerializeField] private bool m_useHorizontalSpeedFlag = true;

    [Tooltip("音量倍率（SoundData.m_volume に乗算）")]
    [SerializeField, Range(0f, 2f)] private float m_volumeMultiplier = 1.0f;

    [Header("フェード・停止猶予設定")]
    [Tooltip("移動開始時のフェードイン時間（秒）")]
    [SerializeField, Min(0f)] private float m_fadeInDuration = 0.15f;

    [Tooltip("停止時のフェードアウト時間（秒）")]
    [SerializeField, Min(0f)] private float m_fadeOutDuration = 0.25f;

    [Tooltip("瞬間的な速度 0 揺らぎで音が途切れないようにする停止猶予時間（秒）")]
    [SerializeField, Min(0f)] private float m_stopGraceDuration = 0.08f;

    [Tooltip("停止時に Pause（途中から再開）ではなく Stop（先頭から再生）にするか")]
    [SerializeField] private bool m_restartFromBeginningOnMoveFlag = false;

    private AudioSource m_loopAudioSource;
    private SoundData m_cachedSoundData;
    private Vector3 m_lastPosition;
    private bool m_hasLastPositionFlag = false;
    private bool m_sourcePreparedFlag = false;
    private bool m_pausedFlag = false;
    private float m_fadeWeight = 0f;
    private float m_stoppedElapsed = 0f;

    private void Awake()
    {
        if (m_cartController == null)
        {
            m_cartController = GetComponent<CartController>();
        }
    }

    private void OnEnable()
    {
        m_lastPosition = transform.position;
        m_hasLastPositionFlag = true;
        m_stoppedElapsed = m_stopGraceDuration;
    }

    private void OnDisable()
    {
        StopLoopImmediate();
    }

    private void OnDestroy()
    {
        StopLoopImmediate();
    }

    private void LateUpdate()
    {
        float deltaTime = Time.deltaTime;
        Vector3 currentPosition = transform.position;

        if (!m_hasLastPositionFlag)
        {
            m_lastPosition = currentPosition;
            m_hasLastPositionFlag = true;
            return;
        }

        Vector3 displacement = currentPosition - m_lastPosition;
        m_lastPosition = currentPosition;

        float measuredDistance = m_useHorizontalSpeedFlag
            ? new Vector3(displacement.x, 0f, displacement.z).magnitude
            : displacement.magnitude;

        float actualSpeed = deltaTime > MIN_VALID_DELTA_TIME
            ? measuredDistance / deltaTime
            : 0f;

        bool cartObjectActiveFlag = m_cartController != null && m_cartController.gameObject.activeInHierarchy;
        bool waitingAtTitleFlag = RideSceneFlow.Instance != null && RideSceneFlow.Instance.IsAtTitle;
        bool rawMovingFlag = deltaTime > MIN_VALID_DELTA_TIME
            && cartObjectActiveFlag
            && !waitingAtTitleFlag
            && actualSpeed > m_minMoveSpeed
            && actualSpeed < TELEPORT_SPEED_THRESHOLD;

        if (rawMovingFlag)
        {
            m_stoppedElapsed = 0f;
        }
        else
        {
            m_stoppedElapsed += Time.unscaledDeltaTime;
        }

        bool shouldPlayFlag = rawMovingFlag || (m_fadeWeight > 0f && m_stoppedElapsed < m_stopGraceDuration);
        UpdateLoopAudio(shouldPlayFlag, Time.unscaledDeltaTime);
    }

    private bool EnsureAudioSourcePrepared()
    {
        if (m_sourcePreparedFlag && m_loopAudioSource != null && m_cachedSoundData != null)
        {
            return true;
        }

        if (AudioManager.Instance == null || string.IsNullOrEmpty(m_seId))
        {
            return false;
        }

        if (!AudioManager.Instance.TryGetSeSoundData(m_seId, out SoundData data) || data == null)
        {
            return false;
        }

        AudioClip clip = data.GetClip();
        if (clip == null)
        {
            return false;
        }

        if (m_loopAudioSource == null)
        {
            m_loopAudioSource = gameObject.AddComponent<AudioSource>();
            m_loopAudioSource.playOnAwake = false;
        }

        m_cachedSoundData = data;
        m_loopAudioSource.clip = clip;
        m_loopAudioSource.loop = true;
        m_loopAudioSource.pitch = Mathf.Clamp(data.m_pitch, 0.1f, 3f);
        m_loopAudioSource.spatialBlend = data.m_spatialBlend;
        m_loopAudioSource.outputAudioMixerGroup = AudioManager.Instance.SeMixerGroup;
        m_loopAudioSource.volume = 0f;
        m_sourcePreparedFlag = true;
        return true;
    }

    private void UpdateLoopAudio(bool shouldPlayFlag, float unscaledDeltaTime)
    {
        if (shouldPlayFlag)
        {
            if (!EnsureAudioSourcePrepared())
            {
                return;
            }

            if (m_fadeInDuration <= MIN_VALID_DELTA_TIME)
            {
                m_fadeWeight = 1f;
            }
            else
            {
                m_fadeWeight = Mathf.MoveTowards(m_fadeWeight, 1f, unscaledDeltaTime / m_fadeInDuration);
            }

            if (!m_loopAudioSource.isPlaying)
            {
                if (m_pausedFlag && !m_restartFromBeginningOnMoveFlag)
                {
                    m_loopAudioSource.UnPause();
                }
                else
                {
                    m_loopAudioSource.Play();
                }

                m_pausedFlag = false;
            }

            ApplyCurrentVolume();
            return;
        }

        if (m_loopAudioSource == null || m_cachedSoundData == null)
        {
            m_fadeWeight = 0f;
            return;
        }

        if (m_fadeOutDuration <= MIN_VALID_DELTA_TIME)
        {
            m_fadeWeight = 0f;
        }
        else
        {
            m_fadeWeight = Mathf.MoveTowards(m_fadeWeight, 0f, unscaledDeltaTime / m_fadeOutDuration);
        }

        ApplyCurrentVolume();

        if (m_fadeWeight <= 0f && m_loopAudioSource.isPlaying)
        {
            if (m_restartFromBeginningOnMoveFlag)
            {
                m_loopAudioSource.Stop();
                m_pausedFlag = false;
            }
            else
            {
                m_loopAudioSource.Pause();
                m_pausedFlag = true;
            }
        }
    }

    private void ApplyCurrentVolume()
    {
        if (m_loopAudioSource == null || m_cachedSoundData == null)
        {
            return;
        }

        m_loopAudioSource.volume = m_cachedSoundData.m_volume * m_volumeMultiplier * m_fadeWeight;
    }

    private void StopLoopImmediate()
    {
        m_fadeWeight = 0f;
        m_pausedFlag = false;
        if (m_loopAudioSource != null)
        {
            m_loopAudioSource.volume = 0f;
            if (m_loopAudioSource.isPlaying)
            {
                m_loopAudioSource.Stop();
            }
        }
    }
}
