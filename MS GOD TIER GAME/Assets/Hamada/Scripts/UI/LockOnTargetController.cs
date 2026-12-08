using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum LOCK_ON_SELECT_STATE
{
    NONE = 0,
    PLAYER1 = 1,
    PLAYER2 = 2,
    BOTH = 3,
}

public class LockOnTargetController : MonoBehaviour
{
    [SerializeField] Image m_targetImage;
    [SerializeField] float m_defaultRotateSpeed = 45f;
    [SerializeField] Vector2 m_defaultScale;
    [SerializeField] Color m_defaultColor;

    [Header("選択・非選択時の見た目設定")]
    [SerializeField] float m_selectedToShootScaleMultiplier = 1.5f;
    [SerializeField] float m_selectedScaleMultiplier = 1.25f;
    [SerializeField] float m_bothSelectedScaleMultiplier = 1.25f;
    [SerializeField, Range(0.0f, 1.0f)] float m_selectedAlpha = 1.0f;
    [SerializeField] float m_unselectedScaleMultiplier = 0.6f;
    [SerializeField, Range(0.0f, 1.0f)] float m_unselectedAlpha = 0.35f;
    [SerializeField] float m_focusChangeDuration = 0.15f;

    [Header("プレイヤー別選択色")]
    [SerializeField] Color m_player1SelectedColor = new Color(0.25f, 0.75f, 1.0f, 1.0f);
    [SerializeField] Color m_player2SelectedColor = new Color(1.0f, 0.35f, 0.35f, 1.0f);
    [SerializeField] Color m_bothSelectedColor = new Color(0.85f, 0.45f, 1.0f, 1.0f);

    TargetableObject m_target;

    readonly List<MagicBulletController> m_bulletControllers = new List<MagicBulletController>();

    Coroutine m_currentCoroutine;

    float m_rotateSpeed;

    bool m_isCanceling = false;
    bool m_isPlayingSelectedEffect = false;
    bool m_isAppearing = false;
    LOCK_ON_SELECT_STATE m_selectState = LOCK_ON_SELECT_STATE.NONE;

    private void Update()
    {
        //ターゲットを追従
        UpdateTargetImagePosition();

        //常に回転させる
        UpdateTargetImageRotation();

        if (Camera.main != null)
        {
            transform.LookAt(Camera.main.transform);
        }
    }

    public void Init()
    {
        m_targetImage.transform.localScale = m_defaultScale;
        m_targetImage.color = new Color(1, 1, 1, 0);
        m_rotateSpeed = m_defaultRotateSpeed;
        m_target = null;
        m_bulletControllers.Clear();
        m_isCanceling = false;
        m_isPlayingSelectedEffect = false;
        m_isAppearing = false;
        m_selectState = LOCK_ON_SELECT_STATE.NONE;
    }

    public void SetTarget(TargetableObject target)
    {
        m_target = target;
    }

    public void SetMagicBulletController(MagicBulletController bullet)
    {
        m_bulletControllers.Clear();
        AddMagicBulletController(bullet);
    }

    public void AddMagicBulletController(MagicBulletController bullet)
    {
        if (bullet != null && !m_bulletControllers.Contains(bullet))
        {
            m_bulletControllers.Add(bullet);
        }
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

        m_targetImage.transform.position = m_target.transform.position;
    }

    private void UpdateTargetImageRotation()
    {
        if (m_targetImage == null)
        {
            return;
        }

        m_targetImage.transform.Rotate(0, 0, m_rotateSpeed * Time.unscaledDeltaTime);
    }

    private Vector2 GetTargetScale(LOCK_ON_SELECT_STATE selectState)
    {
        switch (selectState)
        {
            case LOCK_ON_SELECT_STATE.PLAYER1:
            case LOCK_ON_SELECT_STATE.PLAYER2:
                return m_defaultScale * m_selectedScaleMultiplier;
            case LOCK_ON_SELECT_STATE.BOTH:
                return m_defaultScale * m_bothSelectedScaleMultiplier;
            default:
                return m_defaultScale * m_unselectedScaleMultiplier;
        }
    }

    private Color GetTargetColor(LOCK_ON_SELECT_STATE selectState)
    {
        Color baseColor;
        float alpha;

        switch (selectState)
        {
            case LOCK_ON_SELECT_STATE.PLAYER1:
                baseColor = m_player1SelectedColor;
                alpha = m_selectedAlpha;
                break;
            case LOCK_ON_SELECT_STATE.PLAYER2:
                baseColor = m_player2SelectedColor;
                alpha = m_selectedAlpha;
                break;
            case LOCK_ON_SELECT_STATE.BOTH:
                baseColor = m_bothSelectedColor;
                alpha = m_selectedAlpha;
                break;
            default:
                baseColor = m_defaultColor;
                alpha = m_unselectedAlpha;
                break;
        }

        return new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alpha);
    }

    private Color GetShootEffectStartColor(PLAYER_SLOT shooterSlot)
    {
        if (shooterSlot == PLAYER_SLOT.PLAYER1)
        {
            return GetTargetColor(LOCK_ON_SELECT_STATE.PLAYER1);
        }

        if (shooterSlot == PLAYER_SLOT.PLAYER2)
        {
            return GetTargetColor(LOCK_ON_SELECT_STATE.PLAYER2);
        }

        return m_targetImage.color;
    }

    public void AppearTargetUI(bool isSelected = true)
    {
        AppearTargetUI(isSelected ? LOCK_ON_SELECT_STATE.PLAYER1 : LOCK_ON_SELECT_STATE.NONE);
    }

    public void AppearTargetUI(LOCK_ON_SELECT_STATE selectState)
    {
        m_selectState = selectState;
        m_isCanceling = false;
        m_isPlayingSelectedEffect = false;
        m_isAppearing = true;
        m_bulletControllers.Clear();

        if (m_selectState != LOCK_ON_SELECT_STATE.NONE)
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
        SetSelectState(isSelected ? LOCK_ON_SELECT_STATE.PLAYER1 : LOCK_ON_SELECT_STATE.NONE);
    }

    //1P/2P/両方/非選択の見た目を切り替える
    public void SetSelectState(LOCK_ON_SELECT_STATE selectState)
    {
        if (m_selectState == selectState)
        {
            return;
        }

        m_selectState = selectState;

        if (m_selectState != LOCK_ON_SELECT_STATE.NONE)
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
        SelectedTargetUI(PLAYER_SLOT.NONE);
    }

    public void SelectedTargetUI(PLAYER_SLOT shooterSlot)
    {
        bool wasPlayingSelectedEffect = m_isPlayingSelectedEffect;

        m_isPlayingSelectedEffect = true;
        m_isCanceling = false;
        m_isAppearing = false;

        if (m_currentCoroutine != null)
        {
            StopCoroutine(m_currentCoroutine);
        }

        Color startColor = wasPlayingSelectedEffect || shooterSlot != PLAYER_SLOT.NONE
            ? GetShootEffectStartColor(shooterSlot)
            : m_targetImage.color;

        Vector2 startScale = wasPlayingSelectedEffect
            ? GetTargetScale(m_selectState != LOCK_ON_SELECT_STATE.NONE ? m_selectState : LOCK_ON_SELECT_STATE.PLAYER1)
            : (Vector2)m_targetImage.transform.localScale;

        m_currentCoroutine = StartCoroutine(SelectedRoutine(0.3f, startScale, startColor));
    }

    private IEnumerator AppearRoutine(float duration)
    {
        float elapsedTime = 0;

        float startSpeed = -3000;

        Vector2 startScale = new Vector2(m_defaultScale.x, m_defaultScale.y);

        Color targetColor = GetTargetColor(m_selectState);
        Color startColor = new Color(targetColor.r, targetColor.g, targetColor.b, 0);

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float rate = Mathf.Clamp01(elapsedTime / duration);

            rate = Easing.EaseOutQuad(rate);

            m_rotateSpeed = Mathf.Lerp(startSpeed, m_defaultRotateSpeed, rate);
            m_targetImage.color = Color.Lerp(startColor, GetTargetColor(m_selectState), rate);
            m_targetImage.transform.localScale = Vector2.Lerp(startScale, GetTargetScale(m_selectState), rate);

            yield return null;
        }

        m_rotateSpeed = m_defaultRotateSpeed;
        m_targetImage.color = GetTargetColor(m_selectState);
        m_targetImage.transform.localScale = GetTargetScale(m_selectState);
        m_isAppearing = false;
    }

    private IEnumerator FocusChangeRoutine(float duration)
    {
        float elapsedTime = 0;

        Vector2 startScale = m_targetImage.transform.localScale;
        Color startColor = m_targetImage.color;

        if (duration <= 0.0f)
        {
            m_targetImage.color = GetTargetColor(m_selectState);
            m_targetImage.transform.localScale = GetTargetScale(m_selectState);
            yield break;
        }

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float rate = Mathf.Clamp01(elapsedTime / duration);

            rate = Easing.EaseOutQuad(rate);

            m_targetImage.color = Color.Lerp(startColor, GetTargetColor(m_selectState), rate);
            m_targetImage.transform.localScale = Vector2.Lerp(startScale, GetTargetScale(m_selectState), rate);

            yield return null;
        }

        m_targetImage.color = GetTargetColor(m_selectState);
        m_targetImage.transform.localScale = GetTargetScale(m_selectState);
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

    private bool HasActiveBullets()
    {
        for (int i = m_bulletControllers.Count - 1; i >= 0; i--)
        {
            if (m_bulletControllers[i] == null)
            {
                m_bulletControllers.RemoveAt(i);
            }
        }

        return m_bulletControllers.Count > 0;
    }

    private IEnumerator SelectedRoutine(float duration, Vector2 startScale, Color startColor)
    {
        float elapsedTime = 0;

        Vector2 endScale = m_defaultScale * m_selectedToShootScaleMultiplier;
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

        //発射された全ての球が当たるまで待つ
        while (HasActiveBullets())
        {
            yield return null;
        }

        m_isPlayingSelectedEffect = false;
        gameObject.SetActive(false);
    }
}
