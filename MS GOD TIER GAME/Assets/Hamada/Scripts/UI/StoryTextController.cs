using System.Collections;
using TMPro;
using UnityEngine;

public class StoryTextController : MonoBehaviour
{
    [SerializeField] TMP_Text m_text;
    [SerializeField] TextEffectController m_textEffectController;
    [SerializeField] float disappearTime = 0.5f;

    [Header("文字出現の速さ設定（個別）")]
    [Tooltip("文字が出る速さの倍率（1がデフォルト、大きいほど速い）")]
    [SerializeField, Min(0.01f)] float m_appearSpeed = 1f;
    [Tooltip("ONにするとScriptableObjectの値を上書きして1文字の時間・文字間隔を個別に指定します")]
    [SerializeField] bool m_overrideCharTiming = false;
    [SerializeField, Min(0.001f)] float m_appearDurationOfOneChar = 0.3f;
    [SerializeField, Min(0f)] float m_delayPerCharacter = 0.15f;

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
        Color color = m_text.color;
        m_text.color = new Color(color.r, color.g, color.b, 1);

        ApplySpeedSettings();
        m_textEffectController.Play();
    }

    public void Disappear() 
    {
        StartCoroutine(DisappearCoroutine());
    }

    private IEnumerator DisappearCoroutine() 
    {
        float elapsedTime = 0;

        while (elapsedTime < disappearTime) 
        {
            elapsedTime += Time.deltaTime;

            float rate = elapsedTime / disappearTime;

            Color color = m_text.color;

            m_text.color = new Color(color.r, color.g, color.b, 1 - rate);

            yield return null;
        }
    }
}
