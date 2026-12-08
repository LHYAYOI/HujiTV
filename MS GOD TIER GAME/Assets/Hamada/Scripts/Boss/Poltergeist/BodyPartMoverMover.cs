using UnityEngine;

public class BodyPartMover : MonoBehaviour
{
    public enum MoveMode
    {
        Noise,
        Panting,
        HitReaction,
        Death
    }

    private enum DeathPhase
    {
        None,
        LookUp,
        Fall
    }

    public enum PantPartRole
    {
        Auto,
        Head,
        RightHand,
        LeftHand,
        Leg
    }

    [SerializeField] Animator m_animator;
    [SerializeField] GameObject m_bodyMesh;
    [SerializeField] Transform m_parent;
    [SerializeField] Transform m_anchor;

    [Header("浮遊（ノイズ）設定")]
    [SerializeField] float m_amplitudeX = 0.5f;
    [SerializeField] float m_amplitudeY = 0.5f;
    [SerializeField] float m_frequency = 0.5f;

    [Header("ゼエゼエ（息切れ）設定")]
    [SerializeField] PantPartRole m_pantPartRole = PantPartRole.Auto;
    [SerializeField] float m_pantAmplitudeX = 0.08f;
    [SerializeField] float m_pantAmplitudeY = 0.35f;
    [SerializeField] float m_pantOffsetY = -0.15f;
    [SerializeField] float m_pantFrequency = 1.6f;
    [SerializeField, Range(0.1f, 0.8f)] float m_pantInhaleRatio = 0.36f;
    [SerializeField, Range(0.0f, 0.4f)] float m_pantRestRatio = 0.14f;
    [SerializeField] float m_pantTiltAngleZ = 6.0f;
    [SerializeField] float m_pantNodAngleX = 5.0f;
    [SerializeField] float m_pantPhaseOffset = 0.0f;
    [SerializeField] float m_transitionDuration = 0.35f;

    [Header("やられ（被弾回転・バタバタ）設定")]
    [SerializeField] Transform m_spinPivot;
    [SerializeField] float m_headSpinDegrees = 720.0f;
    [SerializeField] float m_handSpinDegrees = 1080.0f;
    [SerializeField] float m_hitDecelPower = 5.0f;
    [SerializeField] float m_hitWobbleAngle = 14.0f;
    [SerializeField] float m_hitKnockbackX = 0.45f;
    [SerializeField] float m_hitKnockbackY = 0.35f;
    [SerializeField] float m_hitKnockbackZ = 0.6f;
    [SerializeField] float m_legPedalFrequency = 5.5f;
    [SerializeField] float m_legPedalAmplitudeX = 0.12f;
    [SerializeField] float m_legPedalAmplitudeY = 0.28f;
    [SerializeField] float m_legPedalAmplitudeZ = 0.25f;
    [SerializeField] float m_legPedalAngleX = 16.0f;
    [SerializeField] float m_legPedalAngleZ = 18.0f;
    [SerializeField] float m_hitToNoiseTransitionDuration = 0.4f;

    Vector3 m_startAnchorPosition;
    Quaternion m_startLocalRotation;
    Vector3 m_localSpinPivot;

    float m_seed;

    MoveMode m_moveMode = MoveMode.Noise;
    float m_blendProgress = 0.0f;
    float m_noiseRate = 1.0f;
    float m_pantRate = 0.0f;
    float m_pantTimer = 0.0f;
    float m_hitTimer = 0.0f;
    float m_hitDuration = 2.0f;
    bool m_isLegHint = false;
    bool m_isTransitioningFromHit = false;
    float m_hitTransitionTimer = 0.0f;
    Vector3 m_lastHitTotalOffset = Vector3.zero;
    Quaternion m_lastHitExtraRotation = Quaternion.identity;
    Vector3 m_hitTransitionStartOffset = Vector3.zero;
    Quaternion m_hitTransitionStartRotation = Quaternion.identity;

    DeathPhase m_deathPhase = DeathPhase.None;
    float m_deathLookUpTimer = 0.0f;
    float m_deathLookUpDuration = 0.8f;
    float m_deathBobAmplitudeY = 0.15f;
    float m_deathBobFrequency = 2.2f;
    Vector3 m_deathStartBaseOffset = Vector3.zero;
    Quaternion m_deathStartRotation = Quaternion.identity;
    Quaternion m_deathTargetRotation = Quaternion.identity;
    Vector3 m_deathCurrentBaseOffset = Vector3.zero;
    Quaternion m_deathCurrentRotation = Quaternion.identity;
    float m_deathFallVelocity = 0.0f;
    float m_deathFallGravity = 25.0f;
    float m_deathFallMovedDistance = 0.0f;
    float m_deathFallMaxDistance = 20.0f;
    Vector3 m_deathFallSpinAngularVelocity = Vector3.zero;
    Vector3 m_deathFallEulerOffset = Vector3.zero;
    bool m_isDeathLookUpFinished = false;
    bool m_isDeathFallFinished = false;

    private void Awake()
    {
        if (m_anchor != null)
        {
            m_startAnchorPosition = m_anchor.transform.localPosition;
        }

        m_startLocalRotation = transform.localRotation;
    }

    void Start()
    {
        m_seed = Random.Range(0f, 1000f);
        m_localSpinPivot = CalculateLocalVisualCenter();
    }

    void Update()
    {
        if (m_anchor == null)
        {
            return;
        }

        if (m_moveMode == MoveMode.HitReaction)
        {
            m_hitTimer += Time.deltaTime;
            CalculateHitReactionMotion(out Vector3 hitOffset, out Quaternion hitRotation);
            ApplyTransformWithPivot(hitOffset, hitRotation);
            return;
        }

        if (m_moveMode == MoveMode.Death)
        {
            UpdateDeathMotion();
            return;
        }

        UpdateModeBlend();

        Vector3 noiseOffset = CalculateNoiseOffset();
        Vector3 pantOffset = Vector3.zero;
        Vector3 pantEuler = Vector3.zero;

        if (m_pantRate > 0.0f)
        {
            m_pantTimer += Time.deltaTime;
            CalculatePantingMotion(out pantOffset, out pantEuler);
        }

        //ふわふわノイズと息遣いノイズのオフセット合成
        Vector3 finalOffset = noiseOffset * m_noiseRate + pantOffset * m_pantRate;
        Quaternion targetExtraRotation = Quaternion.Euler(pantEuler * m_pantRate);

        //ヒットリアクションから浮遊ノイズへの滑らかなトランジション
        if (m_isTransitioningFromHit)
        {
            m_hitTransitionTimer += Time.deltaTime;
            float transitionDuration = Mathf.Max(0.001f, m_hitToNoiseTransitionDuration);
            float transitionRate = Easing.Smooth01(Mathf.Clamp01(m_hitTransitionTimer / transitionDuration));

            finalOffset = Vector3.Lerp(m_hitTransitionStartOffset, finalOffset, transitionRate);
            targetExtraRotation = Quaternion.Slerp(m_hitTransitionStartRotation, targetExtraRotation, transitionRate);

            if (m_hitTransitionTimer >= transitionDuration)
            {
                m_isTransitioningFromHit = false;
            }
        }

        transform.localPosition = m_anchor.localPosition + finalOffset;
        transform.localRotation = m_startLocalRotation * targetExtraRotation;
    }

    //額縁の見た目の中心を回転軸として位置補正しながら回転させる
    private void ApplyTransformWithPivot(Vector3 offset, Quaternion extraRotation)
    {
        Quaternion finalRotation = m_startLocalRotation * extraRotation;
        Vector3 scaledPivot = Vector3.Scale(m_localSpinPivot, transform.localScale);
        Vector3 pivotCompensation = (m_startLocalRotation * scaledPivot) - (finalRotation * scaledPivot);

        m_lastHitTotalOffset = offset + pivotCompensation;
        m_lastHitExtraRotation = extraRotation;

        transform.localPosition = m_anchor.localPosition + m_lastHitTotalOffset;
        transform.localRotation = finalRotation;
    }

    //子オブジェクトのRendererから額縁のローカル中心座標を計算する
    private Vector3 CalculateLocalVisualCenter()
    {
        if (m_spinPivot != null)
        {
            return transform.InverseTransformPoint(m_spinPivot.position);
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        bool hasBounds = false;
        Bounds combinedBounds = default;

        foreach (Renderer r in renderers)
        {
            if (r == null)
            {
                continue;
            }

            if (!hasBounds)
            {
                combinedBounds = r.bounds;
                hasBounds = true;
            }
            else
            {
                combinedBounds.Encapsulate(r.bounds);
            }
        }

        if (!hasBounds)
        {
            return Vector3.zero;
        }

        return transform.InverseTransformPoint(combinedBounds.center);
    }

    //被弾時の額縁回転（頭部Z軸・手Y軸、衝撃で即減速）と足のバタバタ動きを計算
    private void CalculateHitReactionMotion(out Vector3 offset, out Quaternion rotation)
    {
        PantPartRole role = ResolvePantPartRole();
        float duration = Mathf.Max(0.1f, m_hitDuration);
        float t = Mathf.Clamp01(m_hitTimer / duration);

        //攻撃の衝撃で勢いよく回り始めてすぐに減速するカーブ
        float decelPower = Mathf.Max(1.0f, m_hitDecelPower);
        float spinProgress = 1.0f - Mathf.Pow(1.0f - t, decelPower);
        float wobbleDecay = (1.0f - t) * (1.0f - t);
        float impactEnvelope = Mathf.Sin(t * Mathf.PI) * (1.0f - t);

        if (role == PantPartRole.Head)
        {
            //頭部は額縁ごとZ軸回転＋衝撃のブレ
            float spinZ = m_headSpinDegrees * spinProgress;
            float wobbleX = Mathf.Sin(t * Mathf.PI * 5.0f) * m_hitWobbleAngle * wobbleDecay;
            float wobbleY = Mathf.Cos(t * Mathf.PI * 4.0f) * (m_hitWobbleAngle * 0.6f) * wobbleDecay;

            offset = new Vector3(0.0f, m_hitKnockbackY * impactEnvelope, m_hitKnockbackZ * impactEnvelope);
            rotation = Quaternion.Euler(wobbleX, wobbleY, spinZ);
            return;
        }

        if (role == PantPartRole.RightHand || role == PantPartRole.LeftHand)
        {
            //左右の手は額縁ごとY軸回転（左右で逆向きに吹き飛ぶ回転）＋衝撃の傾き
            float sideSign = (role == PantPartRole.RightHand) ? -1.0f : 1.0f;
            float spinY = sideSign * m_handSpinDegrees * spinProgress;
            float wobbleZ = sideSign * Mathf.Sin(t * Mathf.PI * 6.0f) * m_hitWobbleAngle * wobbleDecay;
            float wobbleX = Mathf.Sin(t * Mathf.PI * 4.0f) * (m_hitWobbleAngle * 0.5f) * wobbleDecay;

            offset = new Vector3(sideSign * m_hitKnockbackX * impactEnvelope, m_hitKnockbackY * 0.5f * impactEnvelope, m_hitKnockbackZ * impactEnvelope);
            rotation = Quaternion.Euler(wobbleX, spinY, wobbleZ);
            return;
        }

        //足は空中の見えないペダルをこぐようにバタバタ動かす
        float fadeIn = Mathf.Sin(Mathf.Clamp01(t / 0.12f) * Mathf.PI * 0.5f);
        float pedalEnvelope = fadeIn * (1.0f - Easing.EaseInQuad(t));
        float pedalCycles = m_legPedalFrequency * duration * Easing.EaseOutQuad(t);
        float phaseOffset = (m_startAnchorPosition.x > 0.1f) ? 0.5f : 0.0f;
        float angleRad = (pedalCycles + phaseOffset) * Mathf.PI * 2.0f;

        float offsetX = Mathf.Sin(angleRad) * m_legPedalAmplitudeX * pedalEnvelope;
        float offsetY = Mathf.Sin(angleRad) * m_legPedalAmplitudeY * pedalEnvelope;
        float offsetZ = Mathf.Cos(angleRad) * m_legPedalAmplitudeZ * pedalEnvelope;
        float pitchX = Mathf.Cos(angleRad) * m_legPedalAngleX * pedalEnvelope;
        float rollZ = Mathf.Sin(angleRad) * m_legPedalAngleZ * pedalEnvelope;

        offset = new Vector3(offsetX, offsetY, offsetZ);
        rotation = Quaternion.Euler(pitchX, 0.0f, rollZ);
    }

    private void UpdateModeBlend()
    {
        float targetBlend = (m_moveMode == MoveMode.Panting) ? 1.0f : 0.0f;

        if (m_transitionDuration <= 0.0f)
        {
            m_blendProgress = targetBlend;
        }
        else
        {
            float step = Time.deltaTime / m_transitionDuration;
            m_blendProgress = Mathf.MoveTowards(m_blendProgress, targetBlend, step);
        }

        m_pantRate = Easing.Smooth01(m_blendProgress);
        m_noiseRate = 1.0f - m_pantRate;
    }

    private Vector3 CalculateNoiseOffset()
    {
        float time = Time.time * m_frequency;

        // X方向のNoise
        float noiseX = Mathf.PerlinNoise(m_seed, time) * 2f - 1f;

        // Y方向のNoise
        float noiseY = Mathf.PerlinNoise(m_seed + 53.71f, time + 31.29f) * 2f - 1f;

        return new Vector3(noiseX * m_amplitudeX, noiseY * m_amplitudeY, 0f);
    }

    private void CalculatePantingMotion(out Vector3 offset, out Vector3 euler)
    {
        PantPartRole role = ResolvePantPartRole();

        float yScale = 1.0f;
        float droopScale = 1.0f;
        float sideSign = 0.0f;
        float nodScale = 0.35f;
        float rolePhaseDelay = 0.0f;

        switch (role)
        {
            case PantPartRole.RightHand:
                sideSign = -1.0f;
                break;
            case PantPartRole.LeftHand:
                sideSign = 1.0f;
                break;
            case PantPartRole.Head:
                yScale = 0.8f;
                droopScale = 0.85f;
                nodScale = 1.0f;
                rolePhaseDelay = 0.06f;
                break;
            case PantPartRole.Leg:
                yScale = 0.45f;
                droopScale = 0.35f;
                nodScale = 0.35f;
                rolePhaseDelay = 0.15f;
                break;
        }

        float cycle = Mathf.Repeat(m_pantTimer * m_pantFrequency - rolePhaseDelay + m_pantPhaseOffset, 1.0f);
        float breath = EvaluateBreathWave(cycle);

        // 息を吸う時に肩（額縁）が上がり、吐く時にぐったり落ちる
        float offsetX = -sideSign * breath * m_pantAmplitudeX;
        float offsetY = (m_pantOffsetY * droopScale) + (breath * m_pantAmplitudeY * yScale);

        // 吸気ですくめて、呼気で外側に傾く（額縁ごと肩で息をする表現）
        float tiltZ = sideSign * breath * m_pantTiltAngleZ;
        float nodX = breath * m_pantNodAngleX * nodScale;

        offset = new Vector3(offsetX, offsetY, 0.0f);
        euler = new Vector3(nodX, 0.0f, tiltZ);
    }

    // 0..1の呼吸サイクルを「素早く吸って、重く吐き、一瞬脱力する」波形(-1..+1)に変換
    private float EvaluateBreathWave(float cycle)
    {
        float inhaleRatio = Mathf.Clamp(m_pantInhaleRatio, 0.1f, 0.85f);
        float restRatio = Mathf.Clamp(m_pantRestRatio, 0.0f, 0.9f - inhaleRatio);
        float exhaleRatio = Mathf.Max(0.05f, 1.0f - inhaleRatio - restRatio);

        float breath01;

        if (cycle < inhaleRatio)
        {
            float t = cycle / inhaleRatio;
            breath01 = Easing.EaseInOutSine(t);
        }
        else if (cycle < inhaleRatio + exhaleRatio)
        {
            float t = (cycle - inhaleRatio) / exhaleRatio;
            breath01 = 1.0f - Easing.EaseInOutQuad(t);
        }
        else
        {
            breath01 = 0.0f;
        }

        return breath01 * 2.0f - 1.0f;
    }

    //体のパーツ検索
    private PantPartRole ResolvePantPartRole()
    {
        if (m_pantPartRole != PantPartRole.Auto)
        {
            return m_pantPartRole;
        }

        if (m_isLegHint)
        {
            return PantPartRole.Leg;
        }

        if (m_startAnchorPosition.x < -0.1f)
        {
            return PantPartRole.RightHand;
        }

        if (m_startAnchorPosition.x > 0.1f)
        {
            return PantPartRole.LeftHand;
        }

        return PantPartRole.Head;
    }

    public void SetMoveMode(MoveMode mode, bool resetPantPhase = true)
    {
        m_moveMode = mode;

        if (mode == MoveMode.Panting)
        {
            m_isTransitioningFromHit = false;

            if (resetPantPhase)
            {
                m_pantTimer = 0.0f;
            }
        }
    }

    public void SetPanting(bool isPanting, bool resetPantPhase = true)
    {
        SetMoveMode(isPanting ? MoveMode.Panting : MoveMode.Noise, resetPantPhase);
    }

    public void StartHitReaction(float duration)
    {
        m_hitDuration = Mathf.Max(0.1f, duration);
        m_hitTimer = 0.0f;
        m_blendProgress = 0.0f;
        m_pantRate = 0.0f;
        m_noiseRate = 1.0f;
        m_isTransitioningFromHit = false;
        m_lastHitTotalOffset = Vector3.zero;
        m_lastHitExtraRotation = Quaternion.identity;
        m_moveMode = MoveMode.HitReaction;
    }

    public void StopHitReaction(bool useTransition = false)
    {
        if (m_moveMode != MoveMode.HitReaction)
        {
            return;
        }

        m_moveMode = MoveMode.Noise;
        m_blendProgress = 0.0f;
        m_pantRate = 0.0f;
        m_noiseRate = 1.0f;

        if (useTransition && m_hitToNoiseTransitionDuration > 0.0f)
        {
            m_isTransitioningFromHit = true;
            m_hitTransitionTimer = 0.0f;
            m_hitTransitionStartOffset = m_lastHitTotalOffset;
            m_hitTransitionStartRotation = m_lastHitExtraRotation;
        }
        else
        {
            m_isTransitioningFromHit = false;
            transform.localRotation = m_startLocalRotation;
        }
    }

    public void SetIsLegHint(bool isLeg)
    {
        m_isLegHint = isLeg;
    }

    public void SetPantFrequency(float frequency)
    {
        m_pantFrequency = Mathf.Max(0.0f, frequency);
    }

    public void SetAnchorPosition(Vector3 position)
    {
        m_anchor.localPosition = position;
    }

    public void SetMeshActiveFlag(bool flag) 
    {
        m_bodyMesh.SetActive(flag);
    }

    public MoveMode GetMoveMode()
    {
        return m_moveMode;
    }

    public float GetPantRate()
    {
        return m_pantRate;
    }

    public Vector3 GetAnchorPosition() 
    {
        return m_anchor.localPosition;
    }

    public Vector3 GetAnchorStartPosition() 
    {
        return m_startAnchorPosition;
    }

    //撃破演出（上方向を向く・下へ自由落下する）の毎フレーム更新
    private void UpdateDeathMotion()
    {
        if (m_deathPhase == DeathPhase.LookUp)
        {
            m_deathLookUpTimer += Time.deltaTime;

            float lookUpProgress = 1.0f;
            Vector3 baseOffset;
            if (m_deathLookUpDuration <= 0.001f)
            {
                baseOffset = Vector3.zero;
                m_deathCurrentRotation = m_deathTargetRotation;
                m_isDeathLookUpFinished = true;
            }
            else
            {
                lookUpProgress = Mathf.Clamp01(m_deathLookUpTimer / m_deathLookUpDuration);
                float rate = Easing.EaseInOutCubic(lookUpProgress);

                baseOffset = Vector3.Lerp(m_deathStartBaseOffset, Vector3.zero, rate);
                m_deathCurrentRotation = Quaternion.Slerp(m_deathStartRotation, m_deathTargetRotation, rate);

                if (lookUpProgress >= 1.0f)
                {
                    m_isDeathLookUpFinished = true;
                }
            }

            //上を向くにつれて縦揺れが弱まり、上を向ききったら完全に止まる
            float bobFadeIn = Easing.Smooth01(Mathf.Clamp01(lookUpProgress / 0.15f));
            float remaining = 1.0f - lookUpProgress;
            float bobEnvelope = bobFadeIn * remaining * remaining;
            float bobY = Mathf.Sin((m_deathLookUpTimer * m_deathBobFrequency + m_seed * 0.17f) * Mathf.PI * 2.0f) * m_deathBobAmplitudeY * bobEnvelope;
            Vector3 localUp = transform.parent != null ? transform.parent.InverseTransformDirection(Vector3.up) : Vector3.up;
            m_deathCurrentBaseOffset = baseOffset + localUp * bobY;

            ApplyTransformWithPivot(m_deathCurrentBaseOffset, m_deathCurrentRotation);
            return;
        }

        if (m_deathPhase == DeathPhase.Fall)
        {
            if (m_isDeathFallFinished)
            {
                return;
            }

            float dt = Time.deltaTime;
            m_deathFallVelocity += m_deathFallGravity * dt;
            float step = m_deathFallVelocity * dt;
            m_deathFallMovedDistance += step;

            Vector3 localDown = transform.parent != null ? transform.parent.InverseTransformDirection(Vector3.down) : Vector3.down;
            m_deathCurrentBaseOffset += localDown * step;
            m_deathFallEulerOffset += m_deathFallSpinAngularVelocity * dt;

            Quaternion fallRotation = m_deathCurrentRotation * Quaternion.Euler(m_deathFallEulerOffset);
            ApplyTransformWithPivot(m_deathCurrentBaseOffset, fallRotation);

            if (m_deathFallMovedDistance >= m_deathFallMaxDistance)
            {
                m_isDeathFallFinished = true;
            }
        }
    }

    //撃破演出：額縁を上方向へ傾ける処理を開始する
    public void StartDeathLookUp(float duration, float lookUpAngleX, float tiltAngleZ, float yawAngleY, float bobAmplitudeY = 0.15f, float bobFrequency = 2.2f)
    {
        if (m_anchor == null)
        {
            return;
        }

        m_isTransitioningFromHit = false;
        m_moveMode = MoveMode.Death;
        m_deathPhase = DeathPhase.LookUp;
        m_deathLookUpTimer = 0.0f;
        m_deathLookUpDuration = Mathf.Max(0.0f, duration);
        m_deathBobAmplitudeY = bobAmplitudeY;
        m_deathBobFrequency = Mathf.Max(0.0f, bobFrequency);
        m_isDeathLookUpFinished = false;
        m_isDeathFallFinished = false;

        //現在の姿勢から継ぎ目なく上向き回転へ移行するため、現在のオフセットと回転を取得
        Quaternion currentExtraRotation = Quaternion.Inverse(m_startLocalRotation) * transform.localRotation;
        Vector3 scaledPivot = Vector3.Scale(m_localSpinPivot, transform.localScale);
        Vector3 currentPivotComp = (m_startLocalRotation * scaledPivot) - (transform.localRotation * scaledPivot);

        m_deathStartBaseOffset = (transform.localPosition - m_anchor.localPosition) - currentPivotComp;
        m_deathStartRotation = currentExtraRotation;
        m_deathTargetRotation = Quaternion.Euler(lookUpAngleX, yawAngleY, tiltAngleZ);
        m_deathCurrentBaseOffset = m_deathStartBaseOffset;
        m_deathCurrentRotation = m_deathStartRotation;
    }

    //撃破演出：額縁を重力加速で下方向へ落下させる処理を開始する
    public void StartDeathFall(float gravity, float initialVelocityY, float fallSpinSpeed, float maxFallDistance)
    {
        if (m_anchor == null)
        {
            return;
        }

        if (m_moveMode != MoveMode.Death)
        {
            Quaternion currentExtraRotation = Quaternion.Inverse(m_startLocalRotation) * transform.localRotation;
            Vector3 scaledPivot = Vector3.Scale(m_localSpinPivot, transform.localScale);
            Vector3 currentPivotComp = (m_startLocalRotation * scaledPivot) - (transform.localRotation * scaledPivot);
            m_deathCurrentBaseOffset = (transform.localPosition - m_anchor.localPosition) - currentPivotComp;
            m_deathCurrentRotation = currentExtraRotation;
        }

        m_isTransitioningFromHit = false;
        m_moveMode = MoveMode.Death;
        m_deathPhase = DeathPhase.Fall;
        m_deathFallGravity = Mathf.Max(0.1f, gravity);
        m_deathFallVelocity = -initialVelocityY;
        m_deathFallMovedDistance = 0.0f;
        m_deathFallMaxDistance = Mathf.Max(0.5f, maxFallDistance);
        m_deathFallEulerOffset = Vector3.zero;
        m_isDeathFallFinished = false;

        PantPartRole role = ResolvePantPartRole();
        float sideSign = (role == PantPartRole.RightHand) ? -1.0f : ((role == PantPartRole.LeftHand) ? 1.0f : ((m_seed % 2.0f >= 1.0f) ? 1.0f : -1.0f));
        m_deathFallSpinAngularVelocity = new Vector3(fallSpinSpeed * 0.6f, sideSign * fallSpinSpeed * 0.25f, sideSign * fallSpinSpeed);
    }

    public bool IsDeathLookUpFinished()
    {
        return m_isDeathLookUpFinished;
    }

    public bool IsDeathFallFinished()
    {
        return m_isDeathFallFinished;
    }

    public PantPartRole GetResolvedPartRole()
    {
        return ResolvePantPartRole();
    }

    public Animator GetAnimator()
    {
        return m_animator;
    }
}
