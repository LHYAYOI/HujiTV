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

public enum BGM_CROSSFADE_MODE_TYPE // BGMクロスフェードの方式タイプ
{
    EQUAL_POWER,     // 等パワー（Sin/Cos）同時クロスフェード
    DIP_LOGARITHMIC  // 重なり率・静寂の間を調整できる対数（dB）ディップ型クロスフェード
}

public struct BgmCrossFadeOptions // BGMクロスフェードの詳細オプション
{
    public BGM_CROSSFADE_MODE_TYPE FadeModeType;
    public float OverlapRatio;
    public float MinFadeDecibels;
    public bool UseLowPassFilterFlag;
    public float LowPassMinCutoffHz;
    public float TargetVolumeMultiplier;
    public float TargetLowPassCutoffHz;
    public float LowPassOpenCurvePower;

    public static BgmCrossFadeOptions CreateEqualPowerDefault()
    {
        return new BgmCrossFadeOptions
        {
            FadeModeType = BGM_CROSSFADE_MODE_TYPE.EQUAL_POWER,
            OverlapRatio = 1f,
            MinFadeDecibels = -40f,
            UseLowPassFilterFlag = false,
            LowPassMinCutoffHz = 700f,
            TargetVolumeMultiplier = 1f,
            TargetLowPassCutoffHz = 22000f,
            LowPassOpenCurvePower = 1f
        };
    }

    public static BgmCrossFadeOptions CreateDipLogarithmicDefault()
    {
        return new BgmCrossFadeOptions
        {
            FadeModeType = BGM_CROSSFADE_MODE_TYPE.DIP_LOGARITHMIC,
            OverlapRatio = 0.25f,
            MinFadeDecibels = -40f,
            UseLowPassFilterFlag = true,
            LowPassMinCutoffHz = 700f,
            TargetVolumeMultiplier = 1f,
            TargetLowPassCutoffHz = 22000f,
            LowPassOpenCurvePower = 1f
        };
    }
}

public class AudioManager : MonoBehaviour
{
    private const float LOW_PASS_MAX_CUTOFF_HZ = 22000f;
    private const float LOW_PASS_DISABLE_THRESHOLD_HZ = 21900f;
    private const float LOW_PASS_MIN_ALLOWED_HZ = 100f;
    private const float MAX_FADE_DELTA_TIME = 0.05f;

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
        if (clipToPlay == null)
        {
            // クリップ未設定の登録済みBGMへ切り替える場合は現行BGMを停止する
            StopBGM();
            return;
        }
        if (m_bgmSource == null) return;

        if (m_bgmSource.clip == clipToPlay && m_bgmSource.isPlaying && m_bgmFadeCoroutine == null) return;

        StopActiveBgmFadeCoroutine();
        ResetLowPassFilter(m_bgmSource);
        ResetLowPassFilter(m_bgmSubSource);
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
        PlayBGMCrossFade(id, fadeDuration, BgmCrossFadeOptions.CreateEqualPowerDefault());
    }

    // BGMシームレス再生（ディップ・対数カーブ・ローパスフィルタ連動のオプション指定版）
    public void PlayBGMCrossFade(string id, float fadeDuration, BgmCrossFadeOptions options)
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
        if (clipToPlay == null)
        {
            // クリップ未設定の登録済みBGMへ切り替える場合は現行BGMをフェードアウト停止する
            StopBGMFadeOut(fadeDuration);
            return;
        }
        if (m_bgmSource == null) return;

        EnsureBgmSubSource();

        float targetVolMultiplier = options.TargetVolumeMultiplier <= 0f
            ? 1f
            : Mathf.Clamp(options.TargetVolumeMultiplier, 0.01f, 1f);
        float incomingTargetVolume = data.m_volume * targetVolMultiplier;
        float targetCutoffHz = options.TargetLowPassCutoffHz <= 0f
            ? LOW_PASS_MAX_CUTOFF_HZ
            : Mathf.Clamp(options.TargetLowPassCutoffHz, LOW_PASS_MIN_ALLOWED_HZ, LOW_PASS_MAX_CUTOFF_HZ);
        float minCutoffHz = Mathf.Clamp(
            options.LowPassMinCutoffHz <= 0f ? 700f : options.LowPassMinCutoffHz,
            LOW_PASS_MIN_ALLOWED_HZ,
            LOW_PASS_MAX_CUTOFF_HZ);

        // すでに同じBGMがアクティブ再生中なら、再生位置を保ったまま現在音量・現在ローパス周波数から目標状態へ滑らかに遷移する
        if (m_currentBgmId == id && m_bgmSource.clip == clipToPlay && m_bgmSource.isPlaying)
        {
            float currentCutoffHz = GetCurrentLowPassCutoffHz(m_bgmSource);
            bool needVolumeChangeFlag = Mathf.Abs(m_bgmSource.volume - incomingTargetVolume) > 0.005f;
            bool needCutoffChangeFlag = Mathf.Abs(currentCutoffHz - targetCutoffHz) > 10f;

            if (m_bgmFadeCoroutine != null || needVolumeChangeFlag || needCutoffChangeFlag)
            {
                StopActiveBgmFadeCoroutine();
                float currentOutVol = m_bgmSubSource != null && m_bgmSubSource.isPlaying ? m_bgmSubSource.volume : 0f;
                float currentOutCutoffHz = GetCurrentLowPassCutoffHz(m_bgmSubSource);
                m_bgmFadeCoroutine = StartCoroutine(
                    CrossFadeBgmCoroutine(
                        m_bgmSource,
                        m_bgmSource.volume,
                        incomingTargetVolume,
                        currentCutoffHz,
                        targetCutoffHz,
                        true,
                        m_bgmSubSource,
                        currentOutVol,
                        currentOutCutoffHz,
                        fadeDuration,
                        options));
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

        float outgoingStartVolume = outgoingSource.isPlaying ? outgoingSource.volume : 0f;
        float outgoingStartCutoffHz = GetCurrentLowPassCutoffHz(outgoingSource);
        bool hasOutgoingFlag = outgoingSource != null && outgoingSource.isPlaying && outgoingStartVolume > 0.0001f;
        bool deferIncomingPlayFlag = hasOutgoingFlag
            && options.FadeModeType == BGM_CROSSFADE_MODE_TYPE.DIP_LOGARITHMIC
            && CalculateIncomingStartNormalizedTime(options.OverlapRatio) > 0.0001f;

        if (!deferIncomingPlayFlag)
        {
            incomingSource.Play();
        }

        m_currentBgmId = id;

        float incomingStartCutoffHz = options.UseLowPassFilterFlag
            ? Mathf.Min(minCutoffHz, targetCutoffHz)
            : targetCutoffHz;

        m_bgmFadeCoroutine = StartCoroutine(
            CrossFadeBgmCoroutine(
                incomingSource,
                0f,
                incomingTargetVolume,
                incomingStartCutoffHz,
                targetCutoffHz,
                !deferIncomingPlayFlag,
                outgoingSource,
                outgoingStartVolume,
                outgoingStartCutoffHz,
                fadeDuration,
                options));
    }

    // BGM停止（即時）
    public void StopBGM()
    {
        StopActiveBgmFadeCoroutine();
        ResetLowPassFilter(m_bgmSource);
        ResetLowPassFilter(m_bgmSubSource);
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
        float incomingStartCutoffHz,
        float incomingTargetCutoffHz,
        bool incomingAlreadyPlayingFlag,
        AudioSource outgoingSource,
        float outgoingStartVolume,
        float outgoingStartCutoffHz,
        float fadeDuration,
        BgmCrossFadeOptions options)
    {
        float elapsed = 0f;
        bool hasOutgoingFlag = outgoingSource != null && outgoingSource.isPlaying && outgoingStartVolume > 0.0001f;
        bool incomingStartedFlag = incomingAlreadyPlayingFlag;

        bool useDipLogFlag = options.FadeModeType == BGM_CROSSFADE_MODE_TYPE.DIP_LOGARITHMIC;
        float outEndT = hasOutgoingFlag && useDipLogFlag
            ? CalculateOutgoingEndNormalizedTime(options.OverlapRatio)
            : 1f;
        float inStartT = hasOutgoingFlag && useDipLogFlag
            ? CalculateIncomingStartNormalizedTime(options.OverlapRatio)
            : 0f;
        float minFadeDb = Mathf.Clamp(options.MinFadeDecibels, -80f, -10f);

        float minCutoffHz = Mathf.Clamp(
            options.LowPassMinCutoffHz <= 0f ? 700f : options.LowPassMinCutoffHz,
            LOW_PASS_MIN_ALLOWED_HZ,
            LOW_PASS_MAX_CUTOFF_HZ);
        float openCurvePower = options.LowPassOpenCurvePower <= 0f ? 1f : Mathf.Clamp(options.LowPassOpenCurvePower, 0.25f, 4f);
        bool keepIncomingFilterFlag = incomingTargetCutoffHz < LOW_PASS_DISABLE_THRESHOLD_HZ;
        bool needIncomingFilterFlag = options.UseLowPassFilterFlag
            || keepIncomingFilterFlag
            || incomingStartCutoffHz < LOW_PASS_DISABLE_THRESHOLD_HZ;
        bool needOutgoingFilterFlag = hasOutgoingFlag && options.UseLowPassFilterFlag;

        AudioLowPassFilter incomingFilter = needIncomingFilterFlag ? EnsureLowPassFilter(incomingSource) : null;
        AudioLowPassFilter outgoingFilter = needOutgoingFilterFlag ? EnsureLowPassFilter(outgoingSource) : null;

        if (incomingFilter != null)
        {
            incomingFilter.enabled = true;
            incomingFilter.cutoffFrequency = incomingStartCutoffHz;
        }
        else
        {
            ResetLowPassFilter(incomingSource);
        }

        if (outgoingFilter != null)
        {
            outgoingFilter.enabled = true;
            outgoingFilter.cutoffFrequency = outgoingStartCutoffHz;
        }
        else
        {
            ResetLowPassFilter(outgoingSource);
        }

        while (elapsed < fadeDuration)
        {
            float t = Mathf.Clamp01(elapsed / fadeDuration);

            if (useDipLogFlag)
            {
                // 旧曲フェードアウト（0 → outEndT）
                if (hasOutgoingFlag)
                {
                    float outProgress = outEndT > 0.0001f ? Mathf.Clamp01(t / outEndT) : 1f;
                    float outRemaining = 1f - outProgress;
                    float outGain = EvaluateLogarithmicGain(outRemaining, minFadeDb);
                    outgoingSource.volume = outgoingStartVolume * outGain;

                    if (outgoingFilter != null)
                    {
                        outgoingFilter.cutoffFrequency = EvaluateLogarithmicCutoffRangeHz(outProgress, outgoingStartCutoffHz, minCutoffHz);
                    }

                    if (outProgress >= 1f && outgoingSource.isPlaying)
                    {
                        outgoingSource.volume = 0f;
                        outgoingSource.Stop();
                        ResetLowPassFilter(outgoingSource);
                        outgoingFilter = null;
                        hasOutgoingFlag = false;
                    }
                }

                // 新曲フェードイン（inStartT → 1）
                if (t >= inStartT)
                {
                    if (!incomingStartedFlag)
                    {
                        incomingSource.volume = 0f;
                        incomingSource.Play();
                        incomingStartedFlag = true;
                    }

                    float inSpan = Mathf.Max(0.0001f, 1f - inStartT);
                    float inProgress = Mathf.Clamp01((t - inStartT) / inSpan);
                    float inGain = EvaluateLogarithmicGain(inProgress, minFadeDb);
                    incomingSource.volume = Mathf.Lerp(incomingStartVolume, incomingTargetVolume, inGain);

                    if (incomingFilter != null)
                    {
                        float filterProgress = Mathf.Pow(inProgress, openCurvePower);
                        incomingFilter.cutoffFrequency = EvaluateLogarithmicCutoffRangeHz(filterProgress, incomingStartCutoffHz, incomingTargetCutoffHz);
                    }
                }
                else
                {
                    incomingSource.volume = 0f;
                }
            }
            else
            {
                // SmoothStep 等パワー曲線（Sin/Cos）で無音や音量落ち込みを防ぎつつ入り際・消え際を滑らかにする
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                float halfPi = smoothT * Mathf.PI * 0.5f;
                float inGain = Mathf.Sin(halfPi);
                incomingSource.volume = Mathf.Lerp(incomingStartVolume, incomingTargetVolume, inGain);

                if (incomingFilter != null)
                {
                    float filterProgress = Mathf.Pow(smoothT, openCurvePower);
                    incomingFilter.cutoffFrequency = EvaluateLogarithmicCutoffRangeHz(filterProgress, incomingStartCutoffHz, incomingTargetCutoffHz);
                }

                if (hasOutgoingFlag)
                {
                    float outGain = Mathf.Cos(halfPi);
                    outgoingSource.volume = outgoingStartVolume * outGain;

                    if (outgoingFilter != null)
                    {
                        outgoingFilter.cutoffFrequency = EvaluateLogarithmicCutoffRangeHz(smoothT, outgoingStartCutoffHz, minCutoffHz);
                    }
                }
            }

            elapsed += Mathf.Min(Time.unscaledDeltaTime, MAX_FADE_DELTA_TIME);
            yield return null;
        }

        if (!incomingStartedFlag && incomingSource != null)
        {
            incomingSource.Play();
        }

        if (incomingSource != null)
        {
            incomingSource.volume = incomingTargetVolume;
            if (keepIncomingFilterFlag && incomingFilter != null)
            {
                incomingFilter.enabled = true;
                incomingFilter.cutoffFrequency = incomingTargetCutoffHz;
            }
            else
            {
                ResetLowPassFilter(incomingSource);
            }
        }

        if (outgoingSource != null)
        {
            outgoingSource.volume = 0f;
            if (outgoingSource.isPlaying)
            {
                outgoingSource.Stop();
            }
            ResetLowPassFilter(outgoingSource);
        }

        m_bgmFadeCoroutine = null;
    }

    private static float CalculateOutgoingEndNormalizedTime(float overlapRatio)
    {
        float clampedOverlap = Mathf.Clamp(overlapRatio, -0.5f, 1f);
        return Mathf.Clamp((1f + clampedOverlap) * 0.5f, 0.05f, 1f);
    }

    private static float CalculateIncomingStartNormalizedTime(float overlapRatio)
    {
        float clampedOverlap = Mathf.Clamp(overlapRatio, -0.5f, 1f);
        return Mathf.Clamp((1f - clampedOverlap) * 0.5f, 0f, 0.95f);
    }

    // 0→1 を対数（dB）ベースで連続補間する（0 で厳密に 0、1 で厳密に 1 となる正規化式）
    private static float EvaluateLogarithmicGain(float linearProgress, float minDecibels)
    {
        float p = Mathf.Clamp01(linearProgress);
        if (p <= 0f)
        {
            return 0f;
        }
        if (p >= 1f)
        {
            return 1f;
        }

        float minLinear = Mathf.Pow(10f, minDecibels / 20f);
        float rawGain = Mathf.Pow(10f, Mathf.Lerp(minDecibels, 0f, p) / 20f);
        return Mathf.Clamp01((rawGain - minLinear) / (1f - minLinear));
    }

    // 周波数を聴覚上自然なオクターブ（対数）スケールで startHz〜endHz へ補間する
    private static float EvaluateLogarithmicCutoffRangeHz(float progress, float startHz, float endHz)
    {
        float p = Mathf.Clamp01(progress);
        float safeStart = Mathf.Clamp(startHz, LOW_PASS_MIN_ALLOWED_HZ, LOW_PASS_MAX_CUTOFF_HZ);
        float safeEnd = Mathf.Clamp(endHz, LOW_PASS_MIN_ALLOWED_HZ, LOW_PASS_MAX_CUTOFF_HZ);
        if (Mathf.Approximately(safeStart, safeEnd))
        {
            return safeEnd;
        }

        return safeStart * Mathf.Pow(safeEnd / safeStart, p);
    }

    private static float GetCurrentLowPassCutoffHz(AudioSource source)
    {
        if (source == null)
        {
            return LOW_PASS_MAX_CUTOFF_HZ;
        }

        AudioLowPassFilter filter = source.GetComponent<AudioLowPassFilter>();
        if (filter != null && filter.enabled)
        {
            return Mathf.Clamp(filter.cutoffFrequency, LOW_PASS_MIN_ALLOWED_HZ, LOW_PASS_MAX_CUTOFF_HZ);
        }

        return LOW_PASS_MAX_CUTOFF_HZ;
    }

    private static AudioLowPassFilter EnsureLowPassFilter(AudioSource source)
    {
        if (source == null)
        {
            return null;
        }

        AudioLowPassFilter filter = source.GetComponent<AudioLowPassFilter>();
        if (filter == null)
        {
            filter = source.gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = LOW_PASS_MAX_CUTOFF_HZ;
            filter.lowpassResonanceQ = 1f;
            filter.enabled = false;
        }

        return filter;
    }

    private static void ResetLowPassFilter(AudioSource source)
    {
        if (source == null)
        {
            return;
        }

        AudioLowPassFilter filter = source.GetComponent<AudioLowPassFilter>();
        if (filter != null)
        {
            filter.cutoffFrequency = LOW_PASS_MAX_CUTOFF_HZ;
            filter.enabled = false;
        }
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

            elapsed += Mathf.Min(Time.unscaledDeltaTime, MAX_FADE_DELTA_TIME);
            yield return null;
        }

        if (m_bgmSource != null)
        {
            m_bgmSource.volume = 0f;
            m_bgmSource.Stop();
            ResetLowPassFilter(m_bgmSource);
        }
        if (m_bgmSubSource != null)
        {
            m_bgmSubSource.volume = 0f;
            m_bgmSubSource.Stop();
            ResetLowPassFilter(m_bgmSubSource);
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
        PlaySE(id, position, 0f);
    }

    // SE再生（位置・追加遅延指定あり）
    public void PlaySE(string id, Vector3 position, float extraDelaySeconds)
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

        StartCoroutine(PlaySECoroutine(data, clipToPlay, position, Mathf.Max(0f, extraDelaySeconds)));
    }

    // SE再生のコルーチン
    private IEnumerator PlaySECoroutine(SoundData data, AudioClip clip, Vector3 position, float extraDelaySeconds)
    {
        float totalDelay = Mathf.Max(0f, data.m_delay) + extraDelaySeconds;
        if (totalDelay > 0f)
        {
            yield return new WaitForSeconds(totalDelay);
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

    public AudioMixerGroup SeMixerGroup => m_seGroup;

    // 登録済みの SE 用 SoundData を ID から取得する（ループ SE 再生コンポーネント等向け）
    public bool TryGetSeSoundData(string id, out SoundData soundData)
    {
        if (string.IsNullOrEmpty(id))
        {
            soundData = null;
            return false;
        }

        return m_seDictionary.TryGetValue(id, out soundData);
    }
}