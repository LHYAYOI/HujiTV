//-----------------------------------------------
// AudioManager.cs
// 制作日：2026/09/15
// 制作者：渡辺開斗
// 概要：音の管理クラス
//-----------------------------------------------
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using static UnityEngine.Analytics.IAnalytic;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("AudioMixer")]
    [SerializeField] private AudioMixer m_audioMixer;
    [SerializeField] private AudioMixerGroup m_bgmGroup;
    [SerializeField] private AudioMixerGroup m_seGroup;

    [Header("BGMのAudioSource")]
    [SerializeField] private AudioSource m_bgmSource;

    [Header("BGMのSoundData")]
    [SerializeField] private List<SoundData> m_bgmDataList = new List<SoundData>();

    [Header("SEのAudioSource")]
    [SerializeField] private AudioSource m_seSource;

    [Header("SEのSoundData")]
    [SerializeField] private List<SoundData> m_seDataList = new List<SoundData>();

    // BGMとSEの辞書
    private Dictionary<string, SoundData> m_bgmDictionary = new Dictionary<string, SoundData>();
    private Dictionary<string, SoundData> m_seDictionary = new Dictionary<string, SoundData>();

    // クールダウン管理用の辞書（SEの連打防止）
    private Dictionary<string, float> lastPlayTimeDict = new Dictionary<string, float>();

    // シームレスなクロスフェード用の2つ目のBGM AudioSource・制御参照
    private AudioSource m_bgmSubSource;
    private Coroutine m_bgmFadeCoroutine;
    private string m_currentBgmId = string.Empty;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitializeAutoLoad()
    {
        // インスタンスがまだ存在しない場合のみ生成
        if (Instance == null)
        {
            // Resourcesフォルダ内にあるAudioManagerプレハブを読み込む
            GameObject prefab = Resources.Load<GameObject>("AudioManager");
            if (prefab != null)
            {
                Instantiate(prefab);
            }
        }
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeSoundDictionaries();
            EnsureBgmSubSource();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // BGMとSEの辞書を初期化
    private void InitializeSoundDictionaries()
    {
        foreach (var bgm in m_bgmDataList)
        {
            if (bgm != null && !string.IsNullOrEmpty(bgm.m_id) && !m_bgmDictionary.ContainsKey(bgm.m_id))
            {
                m_bgmDictionary.Add(bgm.m_id, bgm);
            }
        }
        foreach (var se in m_seDataList)
        {
            if (se != null && !string.IsNullOrEmpty(se.m_id) && !m_seDictionary.ContainsKey(se.m_id))
            {
                m_seDictionary.Add(se.m_id, se);
            }
        }
    }

    // BGM再生（即時切り替え）
    public void PlayBGM(string id)
    {
        if (!m_bgmDictionary.TryGetValue(id, out SoundData data))
        {
            return;
        }

        AudioClip clipToPlay = data.GetClip();
        if (clipToPlay == null || m_bgmSource == null) return;

        if (m_bgmSource.clip == clipToPlay && m_bgmSource.isPlaying && m_bgmFadeCoroutine == null) return;

        StopActiveBgmFadeCoroutine();
        if (m_bgmSubSource != null && m_bgmSubSource.isPlaying)
        {
            m_bgmSubSource.Stop();
            m_bgmSubSource.volume = 0f;
        }

        m_bgmSource.clip = clipToPlay;
        m_bgmSource.volume = data.m_volume;
        m_bgmSource.pitch = data.m_pitch;
        m_bgmSource.loop = true; // BGMは強制ループ
        m_bgmSource.outputAudioMixerGroup = m_bgmGroup;
        m_bgmSource.Play();
        m_currentBgmId = id;
    }

    // BGMシームレス再生（等パワークロスフェード切り替え／未再生時はフェードイン）
    public void PlayBGMCrossFade(string id, float fadeDuration = 1.5f)
    {
        if (fadeDuration <= 0.01f)
        {
            PlayBGM(id);
            return;
        }

        if (!m_bgmDictionary.TryGetValue(id, out SoundData data))
        {
            return;
        }

        AudioClip clipToPlay = data.GetClip();
        if (clipToPlay == null || m_bgmSource == null) return;

        EnsureBgmSubSource();

        // すでに同じBGMがアクティブ再生中なら、フェード途中だった場合のみ目標音量へ戻す
        if (m_currentBgmId == id && m_bgmSource.clip == clipToPlay && m_bgmSource.isPlaying)
        {
            if (m_bgmFadeCoroutine != null || Mathf.Abs(m_bgmSource.volume - data.m_volume) > 0.005f)
            {
                StopActiveBgmFadeCoroutine();
                float currentOutVol = m_bgmSubSource != null && m_bgmSubSource.isPlaying ? m_bgmSubSource.volume : 0f;
                m_bgmFadeCoroutine = StartCoroutine(
                    CrossFadeBgmCoroutine(m_bgmSource, m_bgmSource.volume, data.m_volume, m_bgmSubSource, currentOutVol, fadeDuration));
            }
            return;
        }

        StopActiveBgmFadeCoroutine();

        // 現在再生中のソースをフェードアウト側（m_bgmSubSource）へ入れ替え、新BGMをアクティブ側（m_bgmSource）で開始
        AudioSource outgoingSource = m_bgmSource;
        AudioSource incomingSource = m_bgmSubSource;
        m_bgmSource = incomingSource;
        m_bgmSubSource = outgoingSource;

        if (incomingSource.isPlaying)
        {
            incomingSource.Stop();
        }

        incomingSource.clip = clipToPlay;
        incomingSource.volume = 0f;
        incomingSource.pitch = data.m_pitch;
        incomingSource.loop = true;
        incomingSource.outputAudioMixerGroup = m_bgmGroup;
        incomingSource.Play();

        float outgoingStartVolume = outgoingSource.isPlaying ? outgoingSource.volume : 0f;
        m_currentBgmId = id;

        m_bgmFadeCoroutine = StartCoroutine(
            CrossFadeBgmCoroutine(incomingSource, 0f, data.m_volume, outgoingSource, outgoingStartVolume, fadeDuration));
    }

    // BGM停止（即時）
    public void StopBGM()
    {
        StopActiveBgmFadeCoroutine();
        m_currentBgmId = string.Empty;

        if (m_bgmSource != null)
        {
            m_bgmSource.Stop();
        }
        if (m_bgmSubSource != null)
        {
            m_bgmSubSource.Stop();
        }
    }

    // BGMフェードアウト停止
    public void StopBGMFadeOut(float fadeDuration = 1.5f)
    {
        if (fadeDuration <= 0.01f)
        {
            StopBGM();
            return;
        }

        StopActiveBgmFadeCoroutine();
        m_currentBgmId = string.Empty;

        bool primaryPlayingFlag = m_bgmSource != null && m_bgmSource.isPlaying;
        bool subPlayingFlag = m_bgmSubSource != null && m_bgmSubSource.isPlaying;
        if (!primaryPlayingFlag && !subPlayingFlag)
        {
            return;
        }

        m_bgmFadeCoroutine = StartCoroutine(FadeOutAllBgmCoroutine(fadeDuration));
    }

    private void EnsureBgmSubSource()
    {
        if (m_bgmSubSource != null || m_bgmSource == null)
        {
            return;
        }

        GameObject subObj = new GameObject("BGM_Sub");
        subObj.transform.SetParent(m_bgmSource.transform.parent != null ? m_bgmSource.transform.parent : transform, false);

        m_bgmSubSource = subObj.AddComponent<AudioSource>();
        m_bgmSubSource.playOnAwake = false;
        m_bgmSubSource.loop = true;
        m_bgmSubSource.spatialBlend = m_bgmSource.spatialBlend;
        m_bgmSubSource.outputAudioMixerGroup = m_bgmGroup;
        m_bgmSubSource.volume = 0f;
    }

    private void StopActiveBgmFadeCoroutine()
    {
        if (m_bgmFadeCoroutine != null)
        {
            StopCoroutine(m_bgmFadeCoroutine);
            m_bgmFadeCoroutine = null;
        }
    }

    private IEnumerator CrossFadeBgmCoroutine(
        AudioSource incomingSource,
        float incomingStartVolume,
        float incomingTargetVolume,
        AudioSource outgoingSource,
        float outgoingStartVolume,
        float fadeDuration)
    {
        float elapsed = 0f;
        bool hasOutgoingFlag = outgoingSource != null && outgoingSource.isPlaying && outgoingStartVolume > 0.0001f;

        while (elapsed < fadeDuration)
        {
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float halfPi = t * Mathf.PI * 0.5f;

            // 等パワー曲線（Sin/Cos）で切り替え中の音量落ち込みを防ぐ
            float inGain = Mathf.Sin(halfPi);
            incomingSource.volume = Mathf.Lerp(incomingStartVolume, incomingTargetVolume, inGain);

            if (hasOutgoingFlag)
            {
                float outGain = Mathf.Cos(halfPi);
                outgoingSource.volume = outgoingStartVolume * outGain;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        incomingSource.volume = incomingTargetVolume;
        if (outgoingSource != null)
        {
            outgoingSource.volume = 0f;
            if (outgoingSource.isPlaying)
            {
                outgoingSource.Stop();
            }
        }

        m_bgmFadeCoroutine = null;
    }

    private IEnumerator FadeOutAllBgmCoroutine(float fadeDuration)
    {
        float startVolPrimary = m_bgmSource != null && m_bgmSource.isPlaying ? m_bgmSource.volume : 0f;
        float startVolSub = m_bgmSubSource != null && m_bgmSubSource.isPlaying ? m_bgmSubSource.volume : 0f;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float gain = Mathf.Cos(t * Mathf.PI * 0.5f);

            if (m_bgmSource != null && m_bgmSource.isPlaying)
            {
                m_bgmSource.volume = startVolPrimary * gain;
            }
            if (m_bgmSubSource != null && m_bgmSubSource.isPlaying)
            {
                m_bgmSubSource.volume = startVolSub * gain;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (m_bgmSource != null)
        {
            m_bgmSource.volume = 0f;
            m_bgmSource.Stop();
        }
        if (m_bgmSubSource != null)
        {
            m_bgmSubSource.volume = 0f;
            m_bgmSubSource.Stop();
        }

        m_bgmFadeCoroutine = null;
    }


    // SE再生（位置指定なし）
    public void PlaySE(string id)
    {
        PlaySE(id, transform.position);
    }

    // SE再生（位置指定あり）
    public void PlaySE(string id, Vector3 position)
    {
        if (!m_seDictionary.TryGetValue(id, out SoundData data))
        {
            return;
        }

        // クールダウン（連打防止）チェック
        if (data.m_cooldown > 0f)
        {
            if (lastPlayTimeDict.TryGetValue(id, out float lastTime))
            {
                if (Time.time - lastTime < data.m_cooldown) return;
            }
            lastPlayTimeDict[id] = Time.time;
        }

        AudioClip clipToPlay = data.GetClip();
        if (clipToPlay == null) return;

        StartCoroutine(PlaySECoroutine(data, clipToPlay, position));
    }

    // SE再生のコルーチン
    private IEnumerator PlaySECoroutine(SoundData data, AudioClip clip, Vector3 position)
    {
        if (data.m_delay > 0f)
        {
            yield return new WaitForSeconds(data.m_delay);
        }

        GameObject seObj = new GameObject($"SE_{data.m_id}");
        seObj.transform.position = position;

        AudioSource source = seObj.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = data.m_volume;
        source.loop = data.m_loop;
        source.spatialBlend = data.m_spatialBlend;
        source.outputAudioMixerGroup = m_seGroup;

        float randomPitch = Random.Range(-data.m_pitchVariance, data.m_pitchVariance);
        source.pitch = Mathf.Clamp(data.m_pitch + randomPitch, 0.1f, 3f);

        source.Play();

        if (!data.m_loop)
        {
            float playDuration = clip.length / Mathf.Abs(source.pitch);
            Destroy(seObj, playDuration);
        }
    }

    // BGMの全体音量を設定する（0.0〜1.0）
    public void SetBgmVolume(float volume)
    {
        // 0.0〜1.0 の値を、AudioMixerのデシベル表記(-80dB〜0dB)に変換する
        float decibel = Mathf.Log10(Mathf.Clamp(volume, 0.0001f, 1f)) * 20f;

        // Exposeしたパラメータ名 "BGM_Volume" を指定して適用
        m_audioMixer.SetFloat("BGM_Volume", decibel);
    }

    // SEの全体音量を設定する（0.0〜1.0）
    public void SetSeVolume(float volume)
    {
        // 0.0〜1.0 の値を、AudioMixerのデシベル表記(-80dB〜0dB)に変換する
        float decibel = Mathf.Log10(Mathf.Clamp(volume, 0.0001f, 1f)) * 20f;

        // Exposeしたパラメータ名 "SE_Volume" を指定して適用
        m_audioMixer.SetFloat("SE_Volume", decibel);
    }
}