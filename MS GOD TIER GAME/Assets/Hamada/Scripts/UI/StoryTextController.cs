using System.Collections;
using TMPro;
using UnityEngine;

public class StoryTextController : MonoBehaviour
{
    [SerializeField] TMP_Text m_text;
    [SerializeField] TextEffectController m_textEffectController;
    [SerializeField] float disappearTime = 0.5f;

    [SerializeField] bool m_lookAtCamera = false;

    [Header("文字出現の速さ設定（個別）")]
    [Tooltip("文字が出る速さの倍率（1がデフォルト、大きいほど速い）")]
    [SerializeField, Min(0.01f)] float m_appearSpeed = 1f;
    [Tooltip("ONにするとScriptableObjectの値を上書きして1文字の時間・文字間隔を個別に指定します")]
    [SerializeField] bool m_overrideCharTiming = false;
    [SerializeField, Min(0.001f)] float m_appearDurationOfOneChar = 0.3f;
    [SerializeField, Min(0f)] float m_delayPerCharacter = 0.15f;

    [Header("波打ち移動（地点A・Bを両方指定すると有効）")]

    [SerializeField] bool m_enableWaveMotion = false;
    [Tooltip("表示開始時のテキストのピボット位置")]
    [SerializeField] Transform m_pointA;
    [Tooltip("移動後のテキストのピボット位置")]
    [SerializeField] Transform m_pointB;
    [SerializeField, Min(0.01f)] float m_moveDuration = 3f;
    [Tooltip("テキストの親のローカルY方向に揺れる幅")]
    [SerializeField, Min(0f)] float m_waveAmplitude = 0.12f;
    [Tooltip("AからBへ移動する間の波の回数")]
    [SerializeField, Min(0f)] float m_waveCycles = 3f;

    [Header("壁すり抜けエフェクト")]
    [Tooltip("設定すると波打ち移動で壁から出入りするときに壁通過エフェクトを再生します")]
    [SerializeField] StoryTextWallPassEffect m_wallPassEffect;

    private Coroutine m_fade;
    private Coroutine m_motion;
    private Vector3 m_restPosition;
    private bool m_hasRestPosition;

    private void Awake()
    {
        ApplySpeedSettings();
    }

    private void OnValidate()
    {
        m_appearSpeed = Mathf.Max(0.01f, m_appearSpeed);
        m_appearDurationOfOneChar = Mathf.Max(0.001f, m_appearDurationOfOneChar);
        m_delayPerCharacter = Mathf.Max(0f, m_delayPerCharacter);
        ApplySpeedSettings();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.J))
        {
            Appear();
        }

        if (m_lookAtCamera) 
        {
            transform.LookAt(Camera.main.transform, Vector3.up);
        }
    }

    public void SetAppearSpeed(float speed)
    {
        m_appearSpeed = Mathf.Max(0.01f, speed);
        ApplySpeedSettings();
    }

    public void SetCharTimingOverride(float appearDurationOfOneChar, float delayPerCharacter)
    {
        m_overrideCharTiming = true;
        m_appearDurationOfOneChar = Mathf.Max(0.001f, appearDurationOfOneChar);
        m_delayPerCharacter = Mathf.Max(0f, delayPerCharacter);
        ApplySpeedSettings();
    }

    public void ResetCharTimingOverride()
    {
        m_overrideCharTiming = false;
        ApplySpeedSettings();
    }

    private void ApplySpeedSettings()
    {
        if (m_textEffectController == null)
        {
            return;
        }

        m_textEffectController.SetStoryTextSpeed(m_appearSpeed);
        m_textEffectController.SetStoryTextTimingOverride(
            m_overrideCharTiming,
            m_appearDurationOfOneChar,
            m_delayPerCharacter
        );
    }

    public void Appear() 
    {
        StopFade();
        ResetMotion();

        Color color = m_text.color;
        m_text.color = new Color(color.r, color.g, color.b, 1);

        ApplySpeedSettings();
        if (m_textEffectController != null)
        {
            m_textEffectController.Play();
        }

        if (m_enableWaveMotion && m_pointA && m_pointB)
            m_motion = StartCoroutine(MoveWithWave());
    }

    public bool IsDisappearing => m_fade != null;

    public void Disappear()
    {
        if (IsDisappearing) return;
        if (disappearTime <= 0f)
        {
            m_text.alpha = 0f;
            ResetMotion();
            return;
        }
        m_fade = StartCoroutine(DisappearCoroutine());
    }

    private IEnumerator MoveWithWave()
    {
        Transform target = m_text.transform;
        Transform parent = target.parent;
        // Canvasが動いても同じ経路をたどれるよう、表示開始時に親の座標系で記録する。
        Vector3 a = parent ? parent.InverseTransformPoint(m_pointA.position) : m_pointA.position;
        Vector3 b = parent ? parent.InverseTransformPoint(m_pointB.position) : m_pointB.position;
        m_restPosition = target.localPosition;
        m_hasRestPosition = true;

        StoryTextWallPassEffect wallPassEffect = ResolveWallPassEffect();
        Vector2 localMin = Vector2.zero;
        Vector2 localMax = Vector2.zero;
        bool hasLocalTextBounds = wallPassEffect != null && TryMeasureLocalTextBounds(out localMin, out localMax);

        float duration = Mathf.Max(0.01f, m_moveDuration);
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;
            float wave = Mathf.Sin(2f * Mathf.PI * m_waveCycles * t);
            float offset = m_waveAmplitude * wave * Mathf.Sin(Mathf.PI * t);
            target.localPosition = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * offset;

            if (hasLocalTextBounds && wallPassEffect != null)
            {
                Vector3 travelDirWorld = parent ? parent.TransformDirection(b - a) : (b - a);
                UpdateWallPassEffect(wallPassEffect, target, localMin, localMax, travelDirWorld);
            }

            yield return null;
        }
        target.localPosition = b;
        StopWallPassEffect();
        m_motion = null;
    }

    private bool TryMeasureLocalTextBounds(out Vector2 localMin, out Vector2 localMax)
    {
        localMin = Vector2.zero;
        localMax = Vector2.zero;
        if (m_text == null)
        {
            return false;
        }

        m_text.ForceMeshUpdate(true, true);
        TMP_TextInfo textInfo = m_text.textInfo;
        bool foundVisibleChar = false;
        float minX = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float minY = float.PositiveInfinity;
        float maxY = float.NegativeInfinity;

        if (textInfo != null)
        {
            for (int i = 0; i < textInfo.characterCount; i++)
            {
                TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
                if (!charInfo.isVisible)
                {
                    continue;
                }

                if (charInfo.bottomLeft.x < minX) minX = charInfo.bottomLeft.x;
                if (charInfo.topRight.x > maxX) maxX = charInfo.topRight.x;
                if (charInfo.bottomLeft.y < minY) minY = charInfo.bottomLeft.y;
                if (charInfo.topRight.y > maxY) maxY = charInfo.topRight.y;
                foundVisibleChar = true;
            }
        }

        if (foundVisibleChar && maxX > minX)
        {
            localMin = new Vector2(minX, minY);
            localMax = new Vector2(maxX, maxY);
            return true;
        }

        Bounds textBounds = m_text.textBounds;
        if (textBounds.size.x > 0.0001f)
        {
            localMin = new Vector2(textBounds.min.x, textBounds.min.y);
            localMax = new Vector2(textBounds.max.x, textBounds.max.y);
            return true;
        }

        return false;
    }

    private void UpdateWallPassEffect(
        StoryTextWallPassEffect wallPassEffect,
        Transform textTransform,
        Vector2 localMin,
        Vector2 localMax,
        Vector3 travelDirWorld)
    {
        float localCenterX = (localMin.x + localMax.x) * 0.5f;
        float localCenterY = (localMin.y + localMax.y) * 0.5f;

        Vector3 worldStart = textTransform.TransformPoint(new Vector3(localMin.x, localCenterY, 0f));
        Vector3 worldEnd = textTransform.TransformPoint(new Vector3(localMax.x, localCenterY, 0f));
        Vector3 worldBottom = textTransform.TransformPoint(new Vector3(localCenterX, localMin.y, 0f));
        Vector3 worldTop = textTransform.TransformPoint(new Vector3(localCenterX, localMax.y, 0f));
        float verticalHalfSpan = Vector3.Distance(worldBottom, worldTop) * 0.5f;

        wallPassEffect.CheckSegmentWallPass(
            worldStart,
            worldEnd,
            travelDirWorld,
            verticalHalfSpan);
    }

    private StoryTextWallPassEffect ResolveWallPassEffect()
    {
        if (m_wallPassEffect != null)
        {
            return m_wallPassEffect;
        }

        m_wallPassEffect = GetComponent<StoryTextWallPassEffect>();
        return m_wallPassEffect;
    }

    private void StopWallPassEffect()
    {
        if (m_wallPassEffect != null)
        {
            m_wallPassEffect.StopAllEffects();
        }
    }

    private void ResetMotion()
    {
        if (m_motion != null) StopCoroutine(m_motion);
        m_motion = null;
        StopWallPassEffect();
        if (m_hasRestPosition && m_text) m_text.transform.localPosition = m_restPosition;
        m_hasRestPosition = false;
    }

    private void StopFade()
    {
        if (m_fade != null) StopCoroutine(m_fade);
        m_fade = null;
    }

    private void OnDisable()
    {
        StopFade();
        ResetMotion();
    }

    private IEnumerator DisappearCoroutine() 
    {
        float elapsedTime = 0;

        while (elapsedTime < disappearTime) 
        {
            elapsedTime += Time.deltaTime;

            float rate = Mathf.Clamp01(elapsedTime / disappearTime);

            Color color = m_text.color;

            m_text.color = new Color(color.r, color.g, color.b, 1 - rate);

            yield return null;
        }
        m_text.alpha = 0f;
        m_fade = null;
        ResetMotion();
    }
}
