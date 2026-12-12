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
        if (m_enableWaveMotion && m_pointA && m_pointB)
            m_motion = StartCoroutine(MoveWithWave());

        Color color = m_text.color;
        m_text.color = new Color(color.r, color.g, color.b, 1);

        ApplySpeedSettings();
        m_textEffectController.Play();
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
        float duration = Mathf.Max(0.01f, m_moveDuration);
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;
            float wave = Mathf.Sin(2f * Mathf.PI * m_waveCycles * t);
            float offset = m_waveAmplitude * wave * Mathf.Sin(Mathf.PI * t);
            target.localPosition = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * offset;
            yield return null;
        }
        target.localPosition = b;
        m_motion = null;
    }

    private void ResetMotion()
    {
        if (m_motion != null) StopCoroutine(m_motion);
        m_motion = null;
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
