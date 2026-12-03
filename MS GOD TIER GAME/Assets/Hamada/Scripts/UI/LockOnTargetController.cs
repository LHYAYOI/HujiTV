using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class LockOnTargetController : MonoBehaviour
{
    [SerializeField] Image m_targetImage;
    [SerializeField] float m_defaultRotateSpeed = 45f;
    [SerializeField] Vector2 m_defaultScale;
    [SerializeField] Color m_defaultColor;

    [Header("選択・非選択時の見た目設定")]
    [SerializeField] float m_selectedScaleMultiplier = 1.25f;
    [SerializeField, Range(0.0f, 1.0f)] float m_selectedAlpha = 1.0f;
    [SerializeField] float m_unselectedScaleMultiplier = 0.6f;
    [SerializeField, Range(0.0f, 1.0f)] float m_unselectedAlpha = 0.35f;
    [SerializeField] float m_focusChangeDuration = 0.15f;

    TargetableObject m_target;

    MagicBulletController m_bulletController;

    Coroutine m_currentCoroutine;

    float m_rotateSpeed;

    bool m_isCanceling = false;
    bool m_isPlayingSelectedEffect = false;
    bool m_isAppearing = false;
    bool m_isSelected = false;

    private void Update()
    {
        //ターゲットを追従
        UpdateTargetImagePosition();

        //常に回転させる
        UpdateTargetImageRotation();
    }

    public void Init()
    {
        m_targetImage.transform.localScale = m_defaultScale;
        m_targetImage.color = new Color(1, 1, 1, 0);
        m_rotateSpeed = m_defaultRotateSpeed;
        m_target = null;
        m_isCanceling = false;
        m_isPlayingSelectedEffect = false;
        m_isAppearing = false;
        m_isSelected = false;
    }

    public void SetTarget(TargetableObject target)
    {
        m_target = target;
    }

    public void SetMagicBulletController(MagicBulletController bullet)
    {
        m_bulletController = bullet;
    }

    public TargetableObject GetTarget()
    {
        return m_target;
    }

    public bool IsCanceling()
    {
        return m_isCanceling;
    }

    public bool IsPlayingSelectedEffect()
    {
        return m_isPlayingSelectedEffect;
    }

    private void UpdateTargetImagePosition()
    {
        if (m_target == null || m_targetImage == null || Camera.main == null)
        {
            return;
        }

        Vector3 screenPos = Camera.main.WorldToScreenPoint(m_target.transform.position);
        m_targetImage.transform.position = screenPos;
    }

    private void UpdateTargetImageRotation()
    {
        if (m_targetImage == null)
        {
            return;
        }

        m_targetImage.transform.Rotate(0, 0, m_rotateSpeed * Time.unscaledDeltaTime);
    }

    private Vector2 GetTargetScale(bool isSelected)
    {
        float multiplier = isSelected ? m_selectedScaleMultiplier : m_unselectedScaleMultiplier;
        return m_defaultScale * multiplier;
    }

    private Color GetTargetColor(bool isSelected)
    {
        float alpha = isSelected ? m_selectedAlpha : m_unselectedAlpha;
        return new Color(m_defaultColor.r, m_defaultColor.g, m_defaultColor.b, m_defaultColor.a * alpha);
    }

    public void AppearTargetUI(bool isSelected = true)
    {
        m_isSelected = isSelected;
        m_isCanceling = false;
        m_isPlayingSelectedEffect = false;
        m_isAppearing = true;

        if (m_isSelected)
        {
            transform.SetAsLastSibling();
        }

        if (m_currentCoroutine != null)
        {
            StopCoroutine(m_currentCoroutine);
        }

        m_currentCoroutine = StartCoroutine(AppearRoutine(0.3f));
    }

    //選択中・非選択中の見た目を切り替える
    public void SetSelected(bool isSelected)
    {
        if (m_isSelected == isSelected)
        {
            return;
        }

        m_isSelected = isSelected;

        if (m_isSelected)
        {
            transform.SetAsLastSibling();
        }

        if (m_isCanceling || m_isPlayingSelectedEffect || m_isAppearing)
        {
            return;
        }

        if (m_currentCoroutine != null)
        {
            StopCoroutine(m_currentCoroutine);
        }

        m_currentCoroutine = StartCoroutine(FocusChangeRoutine(m_focusChangeDuration));
    }

    public void CancelTargetUI()
    {
        if (m_isCanceling || m_isPlayingSelectedEffect)
        {
            return;
        }

        m_isCanceling = true;
        m_isAppearing = false;

        if (m_currentCoroutine != null)
        {
            StopCoroutine(m_currentCoroutine);
        }

        m_currentCoroutine = StartCoroutine(CancellationRoutine(0.3f));
    }

    public void SelectedTargetUI()
    {
        if (m_isPlayingSelectedEffect)
        {
            return;
        }

        m_isPlayingSelectedEffect = true;
        m_isCanceling = false;
        m_isAppearing = false;

        if (m_currentCoroutine != null)
        {
            StopCoroutine(m_currentCoroutine);
        }

        m_currentCoroutine = StartCoroutine(SelectedRoutine(0.3f));
    }

    private IEnumerator AppearRoutine(float duration)
    {
        float elapsedTime = 0;

        float startSpeed = -3000;

        Vector2 startScale = new Vector2(2.0f, 2.0f);

        Color startColor = new Color(m_defaultColor.r, m_defaultColor.g, m_defaultColor.b, 0);

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float rate = Mathf.Clamp01(elapsedTime / duration);

            rate = Easing.EaseOutQuad(rate);

            m_rotateSpeed = Mathf.Lerp(startSpeed, m_defaultRotateSpeed, rate);
            m_targetImage.color = Color.Lerp(startColor, GetTargetColor(m_isSelected), rate);
            m_targetImage.transform.localScale = Vector2.Lerp(startScale, GetTargetScale(m_isSelected), rate);

            yield return null;
        }

        m_rotateSpeed = m_defaultRotateSpeed;
        m_targetImage.color = GetTargetColor(m_isSelected);
        m_targetImage.transform.localScale = GetTargetScale(m_isSelected);
        m_isAppearing = false;
    }

    private IEnumerator FocusChangeRoutine(float duration)
    {
        float elapsedTime = 0;

        Vector2 startScale = m_targetImage.transform.localScale;
        Color startColor = m_targetImage.color;

        if (duration <= 0.0f)
        {
            m_targetImage.color = GetTargetColor(m_isSelected);
            m_targetImage.transform.localScale = GetTargetScale(m_isSelected);
            yield break;
        }

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float rate = Mathf.Clamp01(elapsedTime / duration);

            rate = Easing.EaseOutQuad(rate);

            m_targetImage.color = Color.Lerp(startColor, GetTargetColor(m_isSelected), rate);
            m_targetImage.transform.localScale = Vector2.Lerp(startScale, GetTargetScale(m_isSelected), rate);

            yield return null;
        }

        m_targetImage.color = GetTargetColor(m_isSelected);
        m_targetImage.transform.localScale = GetTargetScale(m_isSelected);
    }

    private IEnumerator CancellationRoutine(float duration)
    {
        float elapsedTime = 0;

        Color startColor = m_targetImage.color;
        Color endColor = new Color(startColor.r, startColor.g, startColor.b, 0);

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float rate = Mathf.Clamp01(elapsedTime / duration);

            rate = Easing.EaseOutQuad(rate);

            m_targetImage.color = Color.Lerp(startColor, endColor, rate);

            yield return null;
        }

        m_isCanceling = false;
        gameObject.SetActive(false);
    }

    private IEnumerator SelectedRoutine(float duration)
    {
        float elapsedTime = 0;

        Vector2 startScale = m_targetImage.transform.localScale;
        Vector2 endScale = new Vector2(2.0f, 2.0f);

        Color startColor = m_targetImage.color;
        Color endColor = new Color(startColor.r, startColor.g, startColor.b, 0);

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float rate = Mathf.Clamp01(elapsedTime / duration);

            rate = Easing.EaseOutQuad(rate);

            m_targetImage.color = Color.Lerp(startColor, endColor, rate);
            m_targetImage.transform.localScale = Vector2.Lerp(startScale, endScale, rate);

            yield return null;
        }

        //球が当たるまで待つ
        while (m_bulletController != null)
        {
            yield return null;
        }

        m_isPlayingSelectedEffect = false;
        gameObject.SetActive(false);
    }
}
