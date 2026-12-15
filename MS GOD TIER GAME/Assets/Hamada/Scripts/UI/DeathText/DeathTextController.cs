using TMPro;
using UnityEngine;
using System.Collections;

public class DeathTextController : MonoBehaviour
{
    [SerializeField] TMP_Text m_text;
    [SerializeField] TextEffectController m_textEffectController;

    [SerializeField] float m_showTime = 1f;
    [SerializeField] float m_disappearTime;

    [Tooltip("ONにするとScriptableObjectの値を上書きして1文字の時間・文字間隔を個別に指定します")]
    [SerializeField] bool m_overrideCharTiming = false;
    [SerializeField, Min(0.01f)] float m_appearSpeed = 1f;
    [SerializeField, Min(0.001f)] float m_appearDurationOfOneChar = 0.3f;
    [SerializeField, Min(0f)] float m_delayPerCharacter = 0.15f;

    bool m_isUsing = false;

    private void Awake()
    {
        ApplySpeedSettings();
    }

    private void Update()
    {
        if (!m_isUsing) 
        {
            return;
        }

        //カメラの方を向く
        gameObject.transform.LookAt(Camera.main.transform);
    }

    public void SetUsingFlag(bool flag) 
    {
        m_isUsing = flag;
    }

    public bool IsUsing() 
    {
        return m_isUsing;
    }

    public void Appear(Vector3 position, Vector2 scale, DeathTextData data)
    {
        m_text.text = data.GetDeathText();

        gameObject.transform.localScale = new Vector3(scale.x, scale.y, .1f);
        gameObject.transform.position = position;

        Color color = m_text.color;
        m_text.color = new Color(color.r, color.g, color.b, 1);

        ApplySpeedSettings();

        m_textEffectController.Play();

        StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine() 
    {
        yield return new WaitForSeconds(m_showTime);

        yield return DisappearCoroutine();
    }

    private IEnumerator DisappearCoroutine()
    {
        float elapsedTime = 0;

        while (elapsedTime < m_disappearTime)
        {
            elapsedTime += Time.deltaTime;

            float rate = elapsedTime / m_disappearTime;

            Color color = m_text.color;

            m_text.color = new Color(color.r, color.g, color.b, 1 - rate);

            yield return null;
        }

        SetUsingFlag(false);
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
}
