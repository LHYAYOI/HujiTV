using UnityEngine;
using UnityEngine.Timeline;

[RequireComponent(typeof(Light))]
public class LightShake : MonoBehaviour
{
    [Header("揺らぎ（ベースに対する割合）")]
    [Range(0f, 1f)] public float m_shakeAmount = 0.2f;   // ±20%
    public float m_speed = 3f;

    [Header("ときどき起きる大きめのゆらぎ")]
    public float m_gustPerSecond = 0.5f;                   // 1秒あたりの発生確率
    [Range(0f, 1f)] public float m_gustStrength = 0.35f;   // どれだけ暗くなるか
    public float m_gustRecover = 3f;                       // 戻る速さ

    Light m_light;
    float m_baseIntensity;
    float m_lastApplied;
    float m_seed;
    float m_gust;



    void Awake()
    {
        m_light = GetComponent<Light>();
        m_seed = Random.value * 1000f;   
    }

    void OnEnable()
    {
        m_baseIntensity = m_light.intensity;   // デフォルト値を保持
        m_lastApplied = m_light.intensity;
    }

    void LateUpdate()
    {
        // ① 自分が前に入れた値と違う → 誰かが変えた → それを新しいベースにする
        if (!Mathf.Approximately(m_light.intensity, m_lastApplied))
        {
            m_baseIntensity = m_light.intensity;
        }


        // ② ノイズで揺らぎを作る（-1〜1）
        float t = Time.time * m_speed + m_seed;

        float slow = Mathf.PerlinNoise(t, 0f) * 2f - 1f;
        float slowWeight = .6f;

        float fastSpeedMultiplier = 3.1f;
        float fastNoiseRow = 7.3f;
        float fast = Mathf.PerlinNoise(t * fastSpeedMultiplier, fastNoiseRow) * 2f - 1f ;
        float n = slow * slowWeight + fast * (1f - slowWeight);

        // ③ たまに大きくゆらぐ
        if (Random.value < m_gustPerSecond * Time.deltaTime)
        {
            m_gust = m_gustStrength * Random.Range(0.5f, 1f);
        }
        m_gust = Mathf.MoveTowards(m_gust, 0f, m_gustRecover * Time.deltaTime);

        float factor = Mathf.Max(0f, 1f + n * m_shakeAmount - m_gust);

        // ④ ベース × 倍率 を適用
        m_light.intensity = m_baseIntensity * factor;
        m_lastApplied = m_light.intensity;  
    }

    void OnDisable()
    {
        // 止めたらベースの値に戻す
        if (m_light != null)
        {
            m_light.intensity = m_baseIntensity;
        }
    }
}