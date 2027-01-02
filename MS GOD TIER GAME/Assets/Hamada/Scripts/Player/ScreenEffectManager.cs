using System;
using System.Collections;
using Hatake.ScreenFx;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class ScreenEffectManager : MonoBehaviour
{
    public static ScreenEffectManager Instance { get; private set; }

    [Serializable]
    public sealed class LightVignetteSettings
    {
        [Header("色と明るさ")]
        public Color coreColor = new Color(1.0f, 1.0f, 1.0f, 1.0f);
        public Color tintColor = new Color(0.82f, 0.93f, 1.0f, 1.0f);
        [Range(0f, 1.5f)] public float opacity = 0.88f;
        [Range(0f, 2f)] public float glowIntensity = 0.42f;
        [Range(0.35f, 3f)] public float streakContrast = 1.15f;

        [Header("範囲と形")]
        [Range(0.1f, 1.2f)] public float innerRadius = 0.56f;
        [Range(0.4f, 1.8f)] public float outerRadius = 1.12f;
        [Range(0f, 0.5f)] public float topWeightBoost = 0.14f;
        [Range(0f, 0.5f)] public float bottomTrim = 0.15f;
        [Range(0f, 0.3f)] public float surgeExpand = 0.12f;

        [Header("うねりアニメーション")]
        [Range(0f, 0.6f)] public float waveAmplitude = 0.24f;
        [Range(0f, 2f)] public float waveDistortion = 0.95f;
        [Range(4f, 24f)] public float streakDensity = 10f;
        [Range(0f, 4f)] public float flowSpeed = 1.35f;

        [Header("再生時間")]
        [Min(0f)] public float fadeInDuration = 0.16f;
        [Min(0f)] public float holdDuration = 0.65f;
        [Min(0f)] public float fadeOutDuration = 1.15f;
    }

    [Serializable]
    public sealed class LightFlashSettings
    {
        public bool enabled = true;
        public Color color = new Color(1.0f, 0.99f, 0.96f, 1.0f);
        [Range(0f, 1f)] public float maxOpacity = 0.85f;
        [Range(0f, 1.5f)] public float additiveBoost = 0.35f;
        [Min(0f)] public float fadeInDuration = 0.04f;
        [Min(0f)] public float holdDuration = 0.05f;
        [Min(0f)] public float fadeOutDuration = 0.28f;
    }

    private const string k_lightVignetteShaderName = "Hamada/LightMagicVignette";

    private static readonly int s_vignetteParamsId = Shader.PropertyToID("_VignetteParams");
    private static readonly int s_vignetteShapeId = Shader.PropertyToID("_VignetteShape");
    private static readonly int s_vignetteWaveId = Shader.PropertyToID("_VignetteWave");
    private static readonly int s_vignetteLookId = Shader.PropertyToID("_VignetteLook");
    private static readonly int s_coreColorId = Shader.PropertyToID("_CoreColor");
    private static readonly int s_tintColorId = Shader.PropertyToID("_TintColor");
    private static readonly int s_flashParamsId = Shader.PropertyToID("_FlashParams");
    private static readonly int s_flashColorId = Shader.PropertyToID("_FlashColor");

    [SerializeField] ScreenEdgeFx m_edgeFx;

    [Header("光魔法エフェクト設定")]
    [SerializeField] Shader m_lightVignetteShader;
    [SerializeField] Camera m_targetCamera;
    [SerializeField] RenderPassEvent m_lightVignettePassEvent = RenderPassEvent.AfterRendering;
    [SerializeField] LightVignetteSettings m_lightVignette = new LightVignetteSettings();
    [SerializeField] LightFlashSettings m_lightFlash = new LightFlashSettings();

    [Header("消灯（闇）魔法エフェクト設定")]
    [SerializeField] LightVignetteSettings m_darkVignette = new LightVignetteSettings
    {
        coreColor = new Color(0.03f, 0.01f, 0.07f, 1.0f),
        tintColor = new Color(0.32f, 0.14f, 0.52f, 1.0f),
        opacity = 0.95f,
        glowIntensity = 0.06f,
        streakContrast = 1.15f,
        innerRadius = 0.52f,
        outerRadius = 1.10f,
        topWeightBoost = 0.14f,
        bottomTrim = 0.15f,
        surgeExpand = 0.12f,
        waveAmplitude = 0.24f,
        waveDistortion = 0.95f,
        streakDensity = 10f,
        flowSpeed = 1.25f,
        fadeInDuration = 0.18f,
        holdDuration = 0.70f,
        fadeOutDuration = 1.15f
    };

    Coroutine m_Coroutine;
    Coroutine m_lightVignetteCoroutine;
    Coroutine m_lightFlashCoroutine;

    LightMagicVignettePass m_lightVignettePass;
    Material m_lightVignetteMaterial;
    LightVignetteSettings m_activeVignetteSettings;
    LightFlashSettings m_activeFlashSettings;
    float m_lightVignetteWeight;
    float m_lightVignetteSurge;
    float m_lightVignetteTime;
    float m_lightFlashWeight;

    public LightVignetteSettings LightVignette => m_lightVignette;
    public LightFlashSettings LightFlash => m_lightFlash;
    public LightVignetteSettings DarkVignette => m_darkVignette;

    private void Reset()
    {
        FindLightVignetteShader();
    }

    private void OnValidate()
    {
        FindLightVignetteShader();
    }

    private void Awake()
    {
        Instance = this;

        if (m_edgeFx != null)
        {
            m_edgeFx.Grunge.weight = 0;
        }
    }

    private void OnEnable()
    {
        if (Instance == null)
        {
            Instance = this;
        }

        m_lightVignettePass = new LightMagicVignettePass();
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;

        if (m_lightVignetteCoroutine != null)
        {
            StopCoroutine(m_lightVignetteCoroutine);
            m_lightVignetteCoroutine = null;
        }

        if (m_lightFlashCoroutine != null)
        {
            StopCoroutine(m_lightFlashCoroutine);
            m_lightFlashCoroutine = null;
        }

        m_lightVignetteWeight = 0f;
        m_lightVignetteSurge = 0f;
        m_lightFlashWeight = 0f;

        if (m_lightVignetteMaterial != null)
        {
            if (Application.isPlaying)
            {
                Destroy(m_lightVignetteMaterial);
            }
            else
            {
                DestroyImmediate(m_lightVignetteMaterial);
            }

            m_lightVignetteMaterial = null;
        }

        m_lightVignettePass = null;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void DoDamageScreen()
    {
        if (m_edgeFx == null)
        {
            return;
        }

        if (m_Coroutine != null)
        {
            StopCoroutine(m_Coroutine);
        }

        m_Coroutine = StartCoroutine(ScreenDamageRoutine());
    }

    public void DoLightMagicScreen()
    {
        DoLightMagicScreen(m_lightVignette.holdDuration, m_lightVignette.fadeOutDuration);
    }

    public void DoLightMagicScreen(float holdDuration, float fadeOutDuration)
    {
        PlayVignetteEffect(m_lightVignette, m_lightFlash, holdDuration, fadeOutDuration);
    }

    public void DoDarkMagicScreen()
    {
        DoDarkMagicScreen(m_darkVignette.holdDuration, m_darkVignette.fadeOutDuration);
    }

    public void DoDarkMagicScreen(float holdDuration, float fadeOutDuration)
    {
        PlayVignetteEffect(m_darkVignette, null, holdDuration, fadeOutDuration);
    }

    private void PlayVignetteEffect(LightVignetteSettings vignetteSettings, LightFlashSettings flashSettings, float holdDuration, float fadeOutDuration)
    {
        m_activeVignetteSettings = vignetteSettings;
        m_activeFlashSettings = flashSettings;

        if (m_lightVignetteCoroutine != null)
        {
            StopCoroutine(m_lightVignetteCoroutine);
        }

        m_lightVignetteCoroutine = StartCoroutine(LightMagicVignetteRoutine(vignetteSettings, holdDuration, fadeOutDuration));

        if (flashSettings != null && flashSettings.enabled)
        {
            DoFlashScreen(flashSettings, flashSettings.fadeOutDuration);
        }
        else
        {
            if (m_lightFlashCoroutine != null)
            {
                StopCoroutine(m_lightFlashCoroutine);
                m_lightFlashCoroutine = null;
            }
            m_lightFlashWeight = 0f;
        }
    }

    public void DoLightFlashScreen(float fadeOutDuration)
    {
        m_activeFlashSettings = m_lightFlash;
        DoFlashScreen(m_lightFlash, fadeOutDuration);
    }

    private void DoFlashScreen(LightFlashSettings flashSettings, float fadeOutDuration)
    {
        if (m_lightFlashCoroutine != null)
        {
            StopCoroutine(m_lightFlashCoroutine);
        }

        m_lightFlashCoroutine = StartCoroutine(LightFlashRoutine(flashSettings, fadeOutDuration));
    }

    public void StopLightMagicScreen()
    {
        if (m_lightVignetteCoroutine != null)
        {
            StopCoroutine(m_lightVignetteCoroutine);
            m_lightVignetteCoroutine = null;
        }

        if (m_lightFlashCoroutine != null)
        {
            StopCoroutine(m_lightFlashCoroutine);
            m_lightFlashCoroutine = null;
        }

        m_lightVignetteWeight = 0f;
        m_lightVignetteSurge = 0f;
        m_lightFlashWeight = 0f;
    }

    IEnumerator ScreenDamageRoutine()
    {
        m_edgeFx.Grunge.weight = 1;

        float startWeight = m_edgeFx.Grunge.weight;

        float elapsedTime = 0;

        float duration = 1.5f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float rate = elapsedTime / duration;

            rate = Easing.EaseOutCubic(rate);

            m_edgeFx.Grunge.weight = Mathf.Lerp(startWeight, 0, rate);

            yield return null;
        }

        m_edgeFx.Grunge.weight = 0;
    }

    IEnumerator LightMagicVignetteRoutine(LightVignetteSettings settings, float holdDuration, float fadeOutDuration)
    {
        LightVignetteSettings s = settings ?? m_lightVignette;
        float startWeight = m_lightVignetteWeight;
        float fadeInDuration = Mathf.Max(0f, s.fadeInDuration);
        holdDuration = Mathf.Max(0f, holdDuration);
        fadeOutDuration = Mathf.Max(0f, fadeOutDuration);

        // 立ち上がり: サッと広がりながら強さをピークへ
        if (fadeInDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < fadeInDuration)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                m_lightVignetteTime += dt;

                float rate = Mathf.Clamp01(elapsed / fadeInDuration);
                float eased = Easing.EaseOutCubic(rate);
                m_lightVignetteWeight = Mathf.Lerp(startWeight, 1f, eased);
                m_lightVignetteSurge = s.surgeExpand * Mathf.Sin(rate * Mathf.PI);

                yield return null;
            }
        }

        m_lightVignetteWeight = 1f;
        m_lightVignetteSurge = 0f;

        // 持続: うねうね揺らめきながら光の余韻を見せる
        if (holdDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < holdDuration)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                m_lightVignetteTime += dt;
                yield return null;
            }
        }

        // フェードアウト: 滑らかに溶けるように消える
        if (fadeOutDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < fadeOutDuration)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                m_lightVignetteTime += dt;

                float rate = Mathf.Clamp01(elapsed / fadeOutDuration);
                float eased = Easing.EaseOutCubic(rate);
                m_lightVignetteWeight = Mathf.Lerp(1f, 0f, eased);
                m_lightVignetteSurge = 0f;

                yield return null;
            }
        }

        m_lightVignetteWeight = 0f;
        m_lightVignetteSurge = 0f;
        m_lightVignetteCoroutine = null;
    }

    IEnumerator LightFlashRoutine(LightFlashSettings settings, float fadeOutDuration)
    {
        LightFlashSettings s = settings ?? m_lightFlash;
        float startWeight = m_lightFlashWeight;
        float fadeInDuration = Mathf.Max(0f, s.fadeInDuration);
        float holdDuration = Mathf.Max(0f, s.holdDuration);
        fadeOutDuration = Mathf.Max(0f, fadeOutDuration);

        // 一瞬で白く立ち上げる
        if (fadeInDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < fadeInDuration)
            {
                elapsed += Time.deltaTime;
                float rate = Mathf.Clamp01(elapsed / fadeInDuration);
                m_lightFlashWeight = Mathf.Lerp(startWeight, 1f, Easing.EaseOutCubic(rate));
                yield return null;
            }
        }

        m_lightFlashWeight = 1f;

        if (holdDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < holdDuration)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        // サッと引いて後ろのうねうねビネットを残す
        if (fadeOutDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.deltaTime;
                float rate = Mathf.Clamp01(elapsed / fadeOutDuration);
                m_lightFlashWeight = Mathf.Lerp(1f, 0f, Easing.EaseOutCubic(rate));
                yield return null;
            }
        }

        m_lightFlashWeight = 0f;
        m_lightFlashCoroutine = null;
    }

    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam)
    {
        bool drawVignette = m_lightVignetteWeight > 0.001f;
        bool drawFlash = m_lightFlashWeight > 0.001f;

        if ((!drawVignette && !drawFlash) || !IsTargetCamera(cam))
        {
            return;
        }

        if (!EnsureLightVignetteResources())
        {
            return;
        }

        UpdateLightEffectMaterial(cam, drawVignette, drawFlash);

        m_lightVignettePass.renderPassEvent = m_lightVignettePassEvent;
        m_lightVignettePass.Setup(m_lightVignetteMaterial, drawVignette, drawFlash);
        cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(m_lightVignettePass);
    }

    private bool IsTargetCamera(Camera cam)
    {
        if (m_targetCamera != null)
        {
            return cam == m_targetCamera;
        }

        if (cam.cameraType != CameraType.Game)
        {
            return false;
        }

        // 本のページ撮影など RenderTexture 描画用カメラには掛けない
        if (cam.targetTexture != null)
        {
            return false;
        }

        if (!cam.TryGetComponent(out UniversalAdditionalCameraData data))
        {
            return true;
        }

        return data.renderType == CameraRenderType.Base;
    }

    private void FindLightVignetteShader()
    {
        if (m_lightVignetteShader == null)
        {
            m_lightVignetteShader = Shader.Find(k_lightVignetteShaderName);
        }
    }

    private bool EnsureLightVignetteResources()
    {
        if (m_lightVignettePass == null)
        {
            m_lightVignettePass = new LightMagicVignettePass();
        }

        if (m_lightVignetteShader == null)
        {
            m_lightVignetteShader = Shader.Find(k_lightVignetteShaderName);
        }

        if (m_lightVignetteShader == null)
        {
            return false;
        }

        if (m_lightVignetteMaterial == null || m_lightVignetteMaterial.shader != m_lightVignetteShader)
        {
            if (m_lightVignetteMaterial != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(m_lightVignetteMaterial);
                }
                else
                {
                    DestroyImmediate(m_lightVignetteMaterial);
                }
            }

            m_lightVignetteMaterial = new Material(m_lightVignetteShader)
            {
                name = "LightMagicVignette (Runtime)",
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        return true;
    }

    private void UpdateLightEffectMaterial(Camera cam, bool drawVignette, bool drawFlash)
    {
        bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;

        if (drawVignette)
        {
            LightVignetteSettings s = m_activeVignetteSettings ?? m_lightVignette;
            m_lightVignetteMaterial.SetVector(s_vignetteParamsId, new Vector4(m_lightVignetteWeight, m_lightVignetteTime, cam.aspect, 1f));
            m_lightVignetteMaterial.SetVector(s_vignetteShapeId, new Vector4(s.innerRadius, s.outerRadius, s.topWeightBoost, s.bottomTrim));
            m_lightVignetteMaterial.SetVector(s_vignetteWaveId, new Vector4(s.waveAmplitude, s.waveDistortion, s.streakDensity, s.flowSpeed));
            m_lightVignetteMaterial.SetVector(s_vignetteLookId, new Vector4(s.opacity, s.glowIntensity, s.streakContrast, m_lightVignetteSurge));
            m_lightVignetteMaterial.SetColor(s_coreColorId, linear ? s.coreColor.linear : s.coreColor);
            m_lightVignetteMaterial.SetColor(s_tintColorId, linear ? s.tintColor.linear : s.tintColor);
        }

        if (drawFlash)
        {
            LightFlashSettings f = m_activeFlashSettings ?? m_lightFlash;
            m_lightVignetteMaterial.SetVector(s_flashParamsId, new Vector4(m_lightFlashWeight, f.maxOpacity, f.additiveBoost, 0f));
            m_lightVignetteMaterial.SetColor(s_flashColorId, linear ? f.color.linear : f.color);
        }
    }
}
