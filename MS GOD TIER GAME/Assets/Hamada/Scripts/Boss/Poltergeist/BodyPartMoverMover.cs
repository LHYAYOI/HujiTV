using UnityEngine;

public class BodyPartMover : MonoBehaviour
{
    public enum MoveMode
    {
        Noise,
        Panting
    }

    public enum PantPartRole
    {
        Auto,
        Head,
        RightHand,
        LeftHand,
        Leg
    }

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

    Vector3 m_startAnchorPosition;
    Quaternion m_startLocalRotation;

    float m_seed;

    MoveMode m_moveMode = MoveMode.Noise;
    float m_blendProgress = 0.0f;
    float m_noiseRate = 1.0f;
    float m_pantRate = 0.0f;
    float m_pantTimer = 0.0f;
    bool m_isLegHint = false;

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
    }

    void Update()
    {
        if (m_anchor == null)
        {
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

        transform.localPosition = m_anchor.localPosition + finalOffset;
        transform.localRotation = m_startLocalRotation * Quaternion.Euler(pantEuler * m_pantRate);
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

        if (mode == MoveMode.Panting && resetPantPhase)
        {
            m_pantTimer = 0.0f;
        }
    }

    public void SetPanting(bool isPanting, bool resetPantPhase = true)
    {
        SetMoveMode(isPanting ? MoveMode.Panting : MoveMode.Noise, resetPantPhase);
    }

    public void SetIsLegHint(bool isLeg)
    {
        m_isLegHint = isLeg;
    }

    public void SetPantFrequency(float frequency)
    {
        m_pantFrequency = Mathf.Max(0.0f, frequency);
    }

    public MoveMode GetMoveMode()
    {
        return m_moveMode;
    }

    public float GetPantRate()
    {
        return m_pantRate;
    }

    public void SetAnchorPosition(Vector3 position) 
    {
        m_anchor.localPosition = position;
    }

    public Vector3 GetAnchorPosition() 
    {
        return m_anchor.localPosition;
    }

    public Vector3 GetAnchorStartPosition() 
    {
        return m_startAnchorPosition;
    }
}
