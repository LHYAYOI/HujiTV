using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class SpiderEggEmissionPulse : MonoBehaviour
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [Header("周期設定（個体ごとにランダム決定）")]
    [Tooltip("1周期の長さ（秒）の最小・最大")]
    [SerializeField] private Vector2 m_cycleDurationRange = new Vector2(1.8f, 4.5f);

    [Tooltip("開始タイミング（位相）をランダムにずらすか")]
    [SerializeField] private bool m_randomizePhase = true;

    [Header("エミッション強度倍率（元マテリアルのEmissionColor基準）")]
    [SerializeField, Min(0f)] private float m_minIntensityScale = 0.15f;
    [SerializeField, Min(0f)] private float m_maxIntensityScale = 1.4f;

    [Tooltip("光り方のカーブ（1=サイン波、大きいほどパッと光ってゆっくり暗くなる）")]
    [SerializeField, Range(0.5f, 4f)] private float m_pulseSharpness = 1.5f;

    private Renderer m_renderer;
    private MaterialPropertyBlock m_propertyBlock;
    private Color m_baseEmissionColor;
    private float m_cycleDuration;
    private float m_phaseOffset;
    private bool m_hasEmissionProperty;

    private void Awake()
    {
        m_renderer = GetComponent<Renderer>();
        m_propertyBlock = new MaterialPropertyBlock();

        if (m_renderer != null && m_renderer.sharedMaterial != null && m_renderer.sharedMaterial.HasProperty(EmissionColorId))
        {
            m_baseEmissionColor = m_renderer.sharedMaterial.GetColor(EmissionColorId);
            m_hasEmissionProperty = true;
        }

        float minDuration = Mathf.Max(0.1f, Mathf.Min(m_cycleDurationRange.x, m_cycleDurationRange.y));
        float maxDuration = Mathf.Max(minDuration, Mathf.Max(m_cycleDurationRange.x, m_cycleDurationRange.y));
        m_cycleDuration = Random.Range(minDuration, maxDuration);
        m_phaseOffset = m_randomizePhase ? Random.Range(0f, Mathf.PI * 2f) : 0f;
    }

    private void Update()
    {
        if (!m_hasEmissionProperty || m_renderer == null)
        {
            return;
        }

        float angularSpeed = (Mathf.PI * 2f) / m_cycleDuration;
        float wave = (Mathf.Sin(Time.time * angularSpeed + m_phaseOffset) + 1f) * 0.5f;
        float shapedWave = Mathf.Pow(wave, m_pulseSharpness);
        float scale = Mathf.Lerp(m_minIntensityScale, m_maxIntensityScale, shapedWave);

        Color emissionColor = m_baseEmissionColor * scale;
        emissionColor.a = m_baseEmissionColor.a;

        m_renderer.GetPropertyBlock(m_propertyBlock);
        m_propertyBlock.SetColor(EmissionColorId, emissionColor);
        m_renderer.SetPropertyBlock(m_propertyBlock);
    }
}
