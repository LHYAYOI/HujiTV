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
    [SerializeField] float m_defaultRotateSpeed = -55f;
    [SerializeField] Vector2 m_defaultScale = new Vector2(0.1f, 0.1f);
    [SerializeField] Color m_defaultColor = Color.white;

    [Header("スプライト設定")]
    [SerializeField] Sprite m_unselectedSprite;
    [SerializeField] Sprite m_selectedSprite;

    [Header("選択・非選択時の見た目設定")]
    [SerializeField] float m_selectedToShootScaleMultiplier = 2.4f;
    [SerializeField] float m_selectedScaleMultiplier = 1.25f;
    [SerializeField] float m_bothSelectedScaleMultiplier = 1.25f;
    [SerializeField, Range(0.0f, 1.0f)] float m_selectedAlpha = 1.0f;
    [SerializeField] float m_unselectedScaleMultiplier = 1.0f;
    [SerializeField, Range(0.0f, 1.0f)] float m_unselectedAlpha = 0.65f;
    [SerializeField] float m_focusChangeDuration = 0.15f;

    [Header("1P・2P重複ロックオン時のサイズ設定")]
    [SerializeField] float m_overlapPlayer1ScaleMultiplier = 1.55f;
    [SerializeField] float m_overlapPlayer2ScaleMultiplier = 0.9f;

    [Header("動画準拠アニメーション設定")]
    [SerializeField] float m_unselectedRotateSpeed = 50.0f;
    [SerializeField] float m_unselectedPulseAmplitude = 0.1f;
    [SerializeField] float m_unselectedPulseFrequency = 0.7f;
    [SerializeField] float m_lockOnStartScaleMultiplier = 1.55f;
    [SerializeField] float m_lockOnTransitionDuration = 0.18f;
    [SerializeField] float m_lockOnSpinBurstSpeed = -360.0f;
    [SerializeField] float m_reselectPopMultiplier = 1.12f;
    [SerializeField] float m_shootFlashDuration = 0.08f;
    [SerializeField] float m_shootExpandDuration = 0.28f;
    [SerializeField, Range(0.0f, 1.0f)] float m_shootFlashBrightness = 0.35f;
    [SerializeField] float m_shootRotateSpeed = -120.0f;

    [Header("グロー発光設定")]
    [SerializeField] bool m_controlEmissionByState = true;
    [SerializeField] float m_selectedEmissionIntensity = 3.88f;
    [SerializeField] float m_unselectedEmissionIntensity = 1.1f;
    [SerializeField] float m_shootFlashEmissionIntensity = 5.5f;

    [Header("プレイヤー別選択色")]
    [SerializeField] Color m_player1SelectedColor = new Color(0.25f, 0.75f, 1.0f, 1.0f);
    [SerializeField] Color m_player2SelectedColor = new Color(1.0f, 0.35f, 0.35f, 1.0f);
    [SerializeField] Color m_bothSelectedColor = new Color(0.85f, 0.45f, 1.0f, 1.0f);

    static readonly int s_emissionIntensityId = Shader.PropertyToID("_EmissionIntensity");

    TargetableObject m_target;

    readonly List<MagicBulletController> m_bulletControllers = new List<MagicBulletController>();

    Coroutine m_currentCoroutine;
    Material m_runtimeMaterial;
    float m_currentEmissionIntensity;

    float m_rotateSpeed;
    float m_currentZAngle;

    bool m_isCanceling = false;
    bool m_isPlayingSelectedEffect = false;
    bool m_isAppearing = false;
    bool m_isTransitioning = false;
    bool m_isOverlapping = false;
    LOCK_ON_SELECT_STATE m_selectState = LOCK_ON_SELECT_STATE.NONE;

    private void Update()
    {
        //ターゲットを追従
        UpdateTargetImagePosition();

        //ターゲット固有サイズおよび未選択マーカーの呼吸アニメーション反映
        UpdateSteadyScale();

        //カメラ正面へ向けた上でZ軸回転を適用
        UpdateBillboardAndRotation();
    }

    private void OnDestroy()
    {
        if (m_runtimeMaterial != null)
        {
            Destroy(m_runtimeMaterial);
            m_runtimeMaterial = null;
        }
    }

    public void Init()
    {
        EnsureRuntimeMaterial();
        m_selectState = LOCK_ON_SELECT_STATE.NONE;
        ApplySpriteForState(m_selectState);
        SetEmissionIntensity(GetTargetEmissionIntensity(m_selectState));
        SetImageScale(m_defaultScale * m_unselectedScaleMultiplier);
        if (m_targetImage != null)
        {
            m_targetImage.color = new Color(m_defaultColor.r, m_defaultColor.g, m_defaultColor.b, 0.0f);
        }

        m_rotateSpeed = m_unselectedRotateSpeed;
        m_currentZAngle = 0.0f;
        m_target = null;
        m_bulletControllers.Clear();
        m_isCanceling = false;
        m_isPlayingSelectedEffect = false;
        m_isAppearing = false;
        m_isTransitioning = false;
        m_isOverlapping = false;
    }

    public void SetTarget(TargetableObject target)
    {
        m_target = target;
        UpdateTargetImagePosition();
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

    public LOCK_ON_SELECT_STATE GetSelectState()
    {
        return m_selectState;
    }

    public bool IsOverlapping()
    {
        return m_isOverlapping;
    }

    private static bool IsSelectedState(LOCK_ON_SELECT_STATE selectState)
    {
        return selectState != LOCK_ON_SELECT_STATE.NONE;
    }

    private float GetSteadyRotateSpeed(LOCK_ON_SELECT_STATE selectState)
    {
        return IsSelectedState(selectState) ? m_defaultRotateSpeed : m_unselectedRotateSpeed;
    }

    private float GetTargetEmissionIntensity(LOCK_ON_SELECT_STATE selectState)
    {
        return IsSelectedState(selectState) ? m_selectedEmissionIntensity : m_unselectedEmissionIntensity;
    }

    private void EnsureRuntimeMaterial()
    {
        if (!m_controlEmissionByState || m_targetImage == null || m_runtimeMaterial != null)
        {
            return;
        }

        Material sourceMaterial = m_targetImage.material;
        if (sourceMaterial == null || !sourceMaterial.HasProperty(s_emissionIntensityId))
        {
            return;
        }

        m_runtimeMaterial = new Material(sourceMaterial);
        m_runtimeMaterial.name = sourceMaterial.name + " (Instance)";
        m_targetImage.material = m_runtimeMaterial;
        m_currentEmissionIntensity = m_runtimeMaterial.GetFloat(s_emissionIntensityId);
    }

    private void SetEmissionIntensity(float intensity)
    {
        if (!m_controlEmissionByState)
        {
            return;
        }

        EnsureRuntimeMaterial();
        m_currentEmissionIntensity = intensity;

        if (m_runtimeMaterial != null)
        {
            m_runtimeMaterial.SetFloat(s_emissionIntensityId, intensity);
        }
    }

    private void ApplySpriteForState(LOCK_ON_SELECT_STATE selectState)
    {
        if (m_targetImage == null)
        {
            return;
        }

        Sprite targetSprite = IsSelectedState(selectState) ? m_selectedSprite : m_unselectedSprite;
        if (targetSprite != null && m_targetImage.sprite != targetSprite)
        {
            m_targetImage.sprite = targetSprite;
        }
    }

    private void SetImageScale(Vector2 scale)
    {
        if (m_targetImage == null)
        {
            return;
        }

        m_targetImage.transform.localScale = new Vector3(scale.x, scale.y, 1.0f);
    }

    private float GetUnselectedPulseFactor()
    {
        if (Mathf.Abs(m_unselectedPulseAmplitude) <= 0.0001f || m_unselectedPulseFrequency <= 0.0f)
        {
            return 1.0f;
        }

        return 1.0f + Mathf.Sin(Time.unscaledTime * m_unselectedPulseFrequency * Mathf.PI * 2.0f) * m_unselectedPulseAmplitude;
    }

    private void UpdateSteadyScale()
    {
        if (m_isAppearing || m_isTransitioning || m_isCanceling || m_isPlayingSelectedEffect)
        {
            return;
        }

        Vector2 targetScale = GetTargetScale(m_selectState);
        if (m_selectState == LOCK_ON_SELECT_STATE.NONE)
        {
            targetScale *= GetUnselectedPulseFactor();
        }

        SetImageScale(targetScale);
    }

    private void UpdateTargetImagePosition()
    {
        if (m_target == null || m_targetImage == null || Camera.main == null)
        {
            return;
        }

        m_targetImage.transform.position = m_target.transform.position;
    }

    private void UpdateBillboardAndRotation()
    {
        m_currentZAngle = Mathf.Repeat(m_currentZAngle + m_rotateSpeed * Time.unscaledDeltaTime, 360.0f);

        if (Camera.main != null)
        {
            transform.LookAt(Camera.main.transform);

            if (m_targetImage != null && m_targetImage.transform == transform)
            {
                transform.Rotate(0.0f, 0.0f, m_currentZAngle, Space.Self);
            }
            else if (m_targetImage != null)
            {
                m_targetImage.transform.localRotation = Quaternion.Euler(0.0f, 0.0f, m_currentZAngle);
            }
        }
        else if (m_targetImage != null)
        {
            m_targetImage.transform.localRotation = Quaternion.Euler(0.0f, 0.0f, m_currentZAngle);
        }
    }

    private Vector2 GetBaseScaleForTarget()
    {
        float targetScaleMultiplier = m_target != null ? m_target.GetTargetUIScale() : 1.0f;
        return m_defaultScale * targetScaleMultiplier;
    }

    private Vector2 GetTargetScale(LOCK_ON_SELECT_STATE selectState)
    {
        Vector2 baseScale = GetBaseScaleForTarget();

        switch (selectState)
        {
            case LOCK_ON_SELECT_STATE.PLAYER1:
                return baseScale * (m_isOverlapping ? m_overlapPlayer1ScaleMultiplier : m_selectedScaleMultiplier);
            case LOCK_ON_SELECT_STATE.PLAYER2:
                return baseScale * (m_isOverlapping ? m_overlapPlayer2ScaleMultiplier : m_selectedScaleMultiplier);
            case LOCK_ON_SELECT_STATE.BOTH:
                return baseScale * m_bothSelectedScaleMultiplier;
            default:
                return baseScale * m_unselectedScaleMultiplier;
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

        return m_targetImage != null ? m_targetImage.color : m_defaultColor;
    }

    public void AppearTargetUI(bool isSelected = true)
    {
        AppearTargetUI(isSelected ? LOCK_ON_SELECT_STATE.PLAYER1 : LOCK_ON_SELECT_STATE.NONE, false);
    }

    public void AppearTargetUI(LOCK_ON_SELECT_STATE selectState, bool isOverlapping = false)
    {
        m_selectState = selectState;
        m_isOverlapping = isOverlapping && IsSelectedState(selectState);
        m_isCanceling = false;
        m_isPlayingSelectedEffect = false;
        m_isAppearing = true;
        m_isTransitioning = false;
        m_bulletControllers.Clear();

        ApplySpriteForState(m_selectState);

        if (IsSelectedState(m_selectState))
        {
            transform.SetAsLastSibling();
        }

        if (m_currentCoroutine != null)
        {
            StopCoroutine(m_currentCoroutine);
        }

        float duration = IsSelectedState(m_selectState) ? m_lockOnTransitionDuration : 0.22f;
        m_currentCoroutine = StartCoroutine(AppearRoutine(duration));
    }

    //選択中・非選択中の見た目を切り替える
    public void SetSelected(bool isSelected)
    {
        SetSelectState(isSelected ? LOCK_ON_SELECT_STATE.PLAYER1 : LOCK_ON_SELECT_STATE.NONE, false);
    }

    //1P/2P/非選択の見た目と重複ロックオン時のサイズを切り替える
    public void SetSelectState(LOCK_ON_SELECT_STATE selectState, bool isOverlapping = false)
    {
        bool normalizedOverlap = isOverlapping && IsSelectedState(selectState);

        if (m_selectState == selectState && m_isOverlapping == normalizedOverlap)
        {
            return;
        }

        bool wasSelected = IsSelectedState(m_selectState);
        bool isNowSelected = IsSelectedState(selectState);
        bool stateChanged = m_selectState != selectState;

        m_selectState = selectState;
        m_isOverlapping = normalizedOverlap;

        if (isNowSelected)
        {
            transform.SetAsLastSibling();
        }

        if (m_isCanceling || m_isPlayingSelectedEffect)
        {
            return;
        }

        //出現中に未選択⇔選択が切り替わった場合はスプライトと専用演出へ即時切り替え
        if (m_isAppearing && wasSelected == isNowSelected)
        {
            return;
        }

        m_isAppearing = false;

        if (m_currentCoroutine != null)
        {
            StopCoroutine(m_currentCoroutine);
        }

        ApplySpriteForState(m_selectState);

        if (!wasSelected && isNowSelected)
        {
            //未選択（UI_Target Marker）→選択（UI_TargetSelector）：大きく出てスッと締まるロックオン演出
            m_currentCoroutine = StartCoroutine(LockOnSnapRoutine(m_lockOnTransitionDuration));
        }
        else if (wasSelected && !isNowSelected)
        {
            //選択（UI_TargetSelector）→未選択（UI_Target Marker）へ戻す
            m_currentCoroutine = StartCoroutine(UnlockToMarkerRoutine(m_focusChangeDuration));
        }
        else
        {
            //選択中のプレイヤー切り替え、または重複サイズ（外側/内側）への滑らかな補間
            m_currentCoroutine = StartCoroutine(FocusChangeRoutine(m_focusChangeDuration, stateChanged));
        }
    }

    public void CancelTargetUI()
    {
        if (m_isCanceling || m_isPlayingSelectedEffect)
        {
            return;
        }

        m_isCanceling = true;
        m_isAppearing = false;
        m_isTransitioning = false;

        if (m_currentCoroutine != null)
        {
            StopCoroutine(m_currentCoroutine);
        }

        m_currentCoroutine = StartCoroutine(CancellationRoutine(0.25f));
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
        m_isTransitioning = false;

        if (m_currentCoroutine != null)
        {
            StopCoroutine(m_currentCoroutine);
        }

        if (shooterSlot == PLAYER_SLOT.PLAYER1)
        {
            m_selectState = LOCK_ON_SELECT_STATE.PLAYER1;
        }
        else if (shooterSlot == PLAYER_SLOT.PLAYER2)
        {
            m_selectState = LOCK_ON_SELECT_STATE.PLAYER2;
        }

        ApplySpriteForState(LOCK_ON_SELECT_STATE.PLAYER1);

        Color startColor = wasPlayingSelectedEffect || shooterSlot != PLAYER_SLOT.NONE
            ? GetShootEffectStartColor(shooterSlot)
            : (m_targetImage != null ? m_targetImage.color : m_defaultColor);

        Vector2 startScale = wasPlayingSelectedEffect
            ? GetTargetScale(IsSelectedState(m_selectState) ? m_selectState : LOCK_ON_SELECT_STATE.PLAYER1)
            : (m_targetImage != null ? (Vector2)m_targetImage.transform.localScale : GetTargetScale(LOCK_ON_SELECT_STATE.PLAYER1));

        m_currentCoroutine = StartCoroutine(SelectedRoutine(startScale, startColor));
    }

    private IEnumerator AppearRoutine(float duration)
    {
        float elapsedTime = 0.0f;
        bool isSelected = IsSelectedState(m_selectState);

        float startSpeed = isSelected ? m_lockOnSpinBurstSpeed : m_unselectedRotateSpeed;
        float endSpeed = GetSteadyRotateSpeed(m_selectState);

        Vector2 endBaseScale = GetTargetScale(m_selectState);
        Vector2 startScale = isSelected
            ? endBaseScale * m_lockOnStartScaleMultiplier
            : endBaseScale * 1.25f;

        Color targetColor = GetTargetColor(m_selectState);
        Color startColor = new Color(targetColor.r, targetColor.g, targetColor.b, 0.0f);

        m_rotateSpeed = startSpeed;
        SetEmissionIntensity(GetTargetEmissionIntensity(m_selectState));
        SetImageScale(startScale);
        if (m_targetImage != null)
        {
            m_targetImage.color = startColor;
        }

        float safeDuration = Mathf.Max(0.01f, duration);

        while (elapsedTime < safeDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / safeDuration);
            float eased = Easing.EaseOutCubic(t);

            m_rotateSpeed = Mathf.Lerp(startSpeed, endSpeed, eased);
            SetEmissionIntensity(GetTargetEmissionIntensity(m_selectState));
            if (m_targetImage != null)
            {
                m_targetImage.color = Color.Lerp(startColor, GetTargetColor(m_selectState), eased);
            }

            Vector2 currentEndScale = GetTargetScale(m_selectState);
            if (!IsSelectedState(m_selectState))
            {
                currentEndScale *= GetUnselectedPulseFactor();
            }

            SetImageScale(Vector2.Lerp(startScale, currentEndScale, eased));

            yield return null;
        }

        m_rotateSpeed = GetSteadyRotateSpeed(m_selectState);
        SetEmissionIntensity(GetTargetEmissionIntensity(m_selectState));
        if (m_targetImage != null)
        {
            m_targetImage.color = GetTargetColor(m_selectState);
        }

        Vector2 finalScale = GetTargetScale(m_selectState);
        if (!IsSelectedState(m_selectState))
        {
            finalScale *= GetUnselectedPulseFactor();
        }
        SetImageScale(finalScale);

        m_isAppearing = false;
    }

    //未選択（UI_Target Marker）→選択（UI_TargetSelector）へのロックオン演出
    private IEnumerator LockOnSnapRoutine(float duration)
    {
        m_isTransitioning = true;
        float elapsedTime = 0.0f;

        Vector2 targetScale = GetTargetScale(m_selectState);
        Vector2 startScale = targetScale * m_lockOnStartScaleMultiplier;
        Color targetColor = GetTargetColor(m_selectState);
        Color startColor = new Color(targetColor.r, targetColor.g, targetColor.b, targetColor.a * 0.55f);

        float startSpeed = m_lockOnSpinBurstSpeed;
        float endSpeed = GetSteadyRotateSpeed(m_selectState);
        float startEmission = m_currentEmissionIntensity;
        float endEmission = GetTargetEmissionIntensity(m_selectState);

        m_rotateSpeed = startSpeed;
        SetImageScale(startScale);
        if (m_targetImage != null)
        {
            m_targetImage.color = startColor;
        }

        float safeDuration = Mathf.Max(0.01f, duration);

        while (elapsedTime < safeDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / safeDuration);
            float eased = Easing.EaseOutCubic(t);

            m_rotateSpeed = Mathf.Lerp(startSpeed, endSpeed, eased);
            SetEmissionIntensity(Mathf.Lerp(startEmission, endEmission, eased));
            if (m_targetImage != null)
            {
                m_targetImage.color = Color.Lerp(startColor, GetTargetColor(m_selectState), eased);
            }
            SetImageScale(Vector2.Lerp(startScale, GetTargetScale(m_selectState), eased));

            yield return null;
        }

        m_rotateSpeed = endSpeed;
        SetEmissionIntensity(endEmission);
        if (m_targetImage != null)
        {
            m_targetImage.color = GetTargetColor(m_selectState);
        }
        SetImageScale(GetTargetScale(m_selectState));
        m_isTransitioning = false;
    }

    //選択（UI_TargetSelector）→未選択（UI_Target Marker）への復帰演出
    private IEnumerator UnlockToMarkerRoutine(float duration)
    {
        m_isTransitioning = true;
        float elapsedTime = 0.0f;

        Vector2 startScale = m_targetImage != null ? (Vector2)m_targetImage.transform.localScale : GetTargetScale(LOCK_ON_SELECT_STATE.NONE);
        Color targetColor = GetTargetColor(m_selectState);
        Color startColor = new Color(targetColor.r, targetColor.g, targetColor.b, targetColor.a * 0.5f);
        float startSpeed = m_rotateSpeed;
        float endSpeed = GetSteadyRotateSpeed(m_selectState);
        float startEmission = m_currentEmissionIntensity;
        float endEmission = GetTargetEmissionIntensity(m_selectState);

        if (duration <= 0.0f)
        {
            m_rotateSpeed = endSpeed;
            SetEmissionIntensity(endEmission);
            if (m_targetImage != null)
            {
                m_targetImage.color = targetColor;
            }
            SetImageScale(GetTargetScale(m_selectState) * GetUnselectedPulseFactor());
            m_isTransitioning = false;
            yield break;
        }

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);
            float eased = Easing.EaseOutQuad(t);

            m_rotateSpeed = Mathf.Lerp(startSpeed, endSpeed, eased);
            SetEmissionIntensity(Mathf.Lerp(startEmission, endEmission, eased));
            if (m_targetImage != null)
            {
                m_targetImage.color = Color.Lerp(startColor, GetTargetColor(m_selectState), eased);
            }

            Vector2 endScale = GetTargetScale(m_selectState) * GetUnselectedPulseFactor();
            SetImageScale(Vector2.Lerp(startScale, endScale, eased));

            yield return null;
        }

        m_rotateSpeed = endSpeed;
        SetEmissionIntensity(endEmission);
        if (m_targetImage != null)
        {
            m_targetImage.color = GetTargetColor(m_selectState);
        }
        SetImageScale(GetTargetScale(m_selectState) * GetUnselectedPulseFactor());
        m_isTransitioning = false;
    }

    //選択中プレイヤー切り替え・重複ロックオン時のサイズ補間
    private IEnumerator FocusChangeRoutine(float duration, bool applyReselectPop)
    {
        m_isTransitioning = true;
        float elapsedTime = 0.0f;

        Vector2 targetScale = GetTargetScale(m_selectState);
        Vector2 startScale = applyReselectPop
            ? targetScale * m_reselectPopMultiplier
            : (m_targetImage != null ? (Vector2)m_targetImage.transform.localScale : targetScale);
        Color startColor = m_targetImage != null ? m_targetImage.color : GetTargetColor(m_selectState);

        m_rotateSpeed = GetSteadyRotateSpeed(m_selectState);
        SetEmissionIntensity(GetTargetEmissionIntensity(m_selectState));

        if (duration <= 0.0f)
        {
            if (m_targetImage != null)
            {
                m_targetImage.color = GetTargetColor(m_selectState);
            }
            SetImageScale(targetScale);
            m_isTransitioning = false;
            yield break;
        }

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);
            float eased = Easing.EaseOutQuad(t);

            if (m_targetImage != null)
            {
                m_targetImage.color = Color.Lerp(startColor, GetTargetColor(m_selectState), eased);
            }
            SetImageScale(Vector2.Lerp(startScale, GetTargetScale(m_selectState), eased));

            yield return null;
        }

        if (m_targetImage != null)
        {
            m_targetImage.color = GetTargetColor(m_selectState);
        }
        SetImageScale(GetTargetScale(m_selectState));
        m_isTransitioning = false;
    }

    private IEnumerator CancellationRoutine(float duration)
    {
        float elapsedTime = 0.0f;

        Color startColor = m_targetImage != null ? m_targetImage.color : Color.clear;
        Color endColor = new Color(startColor.r, startColor.g, startColor.b, 0.0f);
        Vector2 startScale = m_targetImage != null ? (Vector2)m_targetImage.transform.localScale : GetBaseScaleForTarget();
        Vector2 endScale = startScale * 0.85f;

        float safeDuration = Mathf.Max(0.01f, duration);

        while (elapsedTime < safeDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / safeDuration);
            float eased = Easing.EaseOutQuad(t);

            if (m_targetImage != null)
            {
                m_targetImage.color = Color.Lerp(startColor, endColor, eased);
            }
            SetImageScale(Vector2.Lerp(startScale, endScale, eased));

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

    //魔法発射時の演出：一瞬明るく光って少し締まったあと、大きく広がりながらフェードアウト
    private IEnumerator SelectedRoutine(Vector2 startScale, Color startColor)
    {
        m_rotateSpeed = m_shootRotateSpeed;

        //1. 発射瞬間のフラッシュ演出
        float flashDuration = Mathf.Max(0.0f, m_shootFlashDuration);
        float baseSelectedEmission = m_selectedEmissionIntensity;
        Color flashColor = Color.Lerp(startColor, new Color(1.0f, 1.0f, 1.0f, startColor.a), m_shootFlashBrightness);
        Vector2 flashScale = startScale * 1.08f;

        if (flashDuration > 0.0f)
        {
            float flashElapsed = 0.0f;
            while (flashElapsed < flashDuration)
            {
                flashElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(flashElapsed / flashDuration);
                float eased = Easing.EaseOutQuad(t);

                SetEmissionIntensity(Mathf.Lerp(baseSelectedEmission, m_shootFlashEmissionIntensity, eased));
                if (m_targetImage != null)
                {
                    m_targetImage.color = Color.Lerp(startColor, flashColor, eased);
                }
                SetImageScale(Vector2.Lerp(startScale, flashScale, eased));

                yield return null;
            }
        }
        else
        {
            SetEmissionIntensity(m_shootFlashEmissionIntensity);
        }

        //2. 大きく外へ広がりながら透明になって消える演出
        float expandDuration = Mathf.Max(0.01f, m_shootExpandDuration);
        float expandElapsed = 0.0f;
        Vector2 expandStartScale = flashDuration > 0.0f ? flashScale : startScale;
        Vector2 endScale = Vector2.Max(expandStartScale * 1.4f, GetBaseScaleForTarget() * m_selectedToShootScaleMultiplier);
        Color expandStartColor = flashDuration > 0.0f ? flashColor : startColor;
        Color endColor = new Color(startColor.r, startColor.g, startColor.b, 0.0f);

        while (expandElapsed < expandDuration)
        {
            expandElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(expandElapsed / expandDuration);
            float eased = Easing.EaseOutCubic(t);

            SetEmissionIntensity(Mathf.Lerp(m_shootFlashEmissionIntensity, baseSelectedEmission, eased));
            if (m_targetImage != null)
            {
                m_targetImage.color = Color.Lerp(expandStartColor, endColor, eased);
            }
            SetImageScale(Vector2.Lerp(expandStartScale, endScale, eased));

            yield return null;
        }

        SetEmissionIntensity(baseSelectedEmission);

        if (m_targetImage != null)
        {
            m_targetImage.color = endColor;
        }
        SetImageScale(endScale);

        //発射された全ての球が当たるまで待つ
        while (HasActiveBullets())
        {
            yield return null;
        }

        m_isPlayingSelectedEffect = false;
        gameObject.SetActive(false);
    }
}
