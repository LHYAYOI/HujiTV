using LightShaftLab;
using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    public sealed class HallWindowLightning : MonoBehaviour
    {
        [SerializeField] private CartController m_cart;
        [SerializeField] private SplineController2 m_hall;
        [Header("事前配置した窓の稲光（各 Light の Intensity が最大光量）")]
        [SerializeField] private Light m_flash;
        [SerializeField] private Light m_fill;
        [SerializeField] private float m_passDistance;

        [Header("未配置の旧シーン用（位置・照射先・光量）")]
        [SerializeField] private Vector3 m_window;
        [SerializeField] private Vector3 m_portrait;
        [SerializeField, Min(0f)] private float m_intensity = 235f;
        [Tooltip("同じ窓から画面左の壁・床に広がる稲光。絵への投影は別のライトで維持。")]
        [SerializeField, Min(0f)] private float m_leftFill = 125f;
        [Header("点滅")]
        [Tooltip("横軸は発光からの秒数、縦軸は額縁と左壁に共通の明るさの倍率。最後のキーで消灯。")]
        [SerializeField] private AnimationCurve m_flashPulse = new AnimationCurve(
            // 短い予光の後に暗い間を挟み、二度目だけ長く余韻を残す。
            new Keyframe(0f, .78f),
            new Keyframe(.08f, .78f),
            new Keyframe(.16f, .02f),
            new Keyframe(.27f, .02f),
            new Keyframe(.31f, 1f),
            new Keyframe(.44f, 1f),
            new Keyframe(.94f, 0f));
        [Header("SE")]
        [SerializeField] private string m_thunderSeId = "Thunder_SE";
        [SerializeField, Min(0f)] private float m_thunderSeDelay = 0f;

        private float m_flashPeak;
        private float m_fillPeak;
        private Texture2D m_cookie;
        private Texture2D m_fillCookie;
        private const float FillGain = 4f;
        private bool m_armed;
        private float m_elapsed;
        // 絵と背後の壁は同じメッシュ。奥の壁に届く手前でスポット光を打ち切る。
        private const float PortraitRange = 11.85f;
        private const float CookieGain = 8f;

        private void Awake()
        {
            // 予熱で光量を書き換える前に、シーン上の調整値を一度だけ保持する。
            if (m_flash && m_fill)
            {
                m_flashPeak = m_flash.intensity;
                m_fillPeak = m_fill.intensity;
                m_flash.gameObject.SetActive(false);
                return;
            }

            // 片側だけ参照が切れた場合にも、配置済みの光が残らないようにする。
            if (m_flash) m_flash.gameObject.SetActive(false);
            if (m_fill) m_fill.gameObject.SetActive(false);
            m_flash = m_fill = null;
            m_flashPeak = CookieGain * m_intensity;
            m_fillPeak = FillGain * m_leftFill;
        }

        private void Update()
        {
            if (m_cart.CurrentSpline != m_hall.Spline)
            {
                m_armed = false;
                if (m_flash && m_flash.gameObject.activeSelf) m_flash.gameObject.SetActive(false);
                return;
            }

            if (m_cart.SplineOffset < m_passDistance)
            {
                m_armed = true;
                // シャドウと投影テクスチャを事前に登録し、点灯した最初のフレームの色飛びを防ぐ。
                if (m_cart.SplineOffset >= m_passDistance - 1f)
                {
                    if (!m_flash) CreateLight();
                    m_flash.intensity = m_fill.intensity = .001f;
                    m_flash.gameObject.SetActive(true);
                }
                return;
            }
            else if (m_armed)
            {
                m_armed = false;
                if (!m_flash) CreateLight();
                m_flash.gameObject.SetActive(true);
                m_elapsed = 0f;
                if (AudioManager.Instance != null && !string.IsNullOrEmpty(m_thunderSeId))
                {
                    AudioManager.Instance.PlaySE(m_thunderSeId, m_flash.transform.position, m_thunderSeDelay);
                }
            }

            if (!m_flash || !m_flash.gameObject.activeSelf) return;
            if (m_flashPulse.length == 0 || m_elapsed >= m_flashPulse[m_flashPulse.length - 1].time)
            {
                m_flash.gameObject.SetActive(false);
                return;
            }

            float pulse = Mathf.Clamp01(m_flashPulse.Evaluate(m_elapsed));
            m_flash.intensity = m_flashPeak * pulse;
            m_fill.intensity = m_fillPeak * pulse;
            m_elapsed += Time.deltaTime;
        }

        private void CreateLight()
        {
            var source = new GameObject("Lightning through first hallway window");
            source.SetActive(false);
            source.transform.SetParent(transform, true);
            source.transform.SetPositionAndRotation(m_window, Quaternion.LookRotation(m_portrait - m_window));
            // 絵と同じ投影軸を使い、光の境界をスポットの円周ではなく額縁の傾きに合わせる。
            var fill = new GameObject("Window flash across left wall");
            fill.transform.SetParent(source.transform, false);
            m_fill = fill.AddComponent<Light>();
            m_fill.type = LightType.Spot;
            m_fill.range = 16f;
            m_fill.spotAngle = 108f;
            m_fill.innerSpotAngle = 94f;
            m_fill.color = new Color(.57f, .63f, 1f);

            m_flash = source.AddComponent<Light>();
            m_flash.type = LightType.Spot;
            m_flash.color = new Color(.66f, .79f, 1f);
            m_flash.range = PortraitRange;
            m_flash.spotAngle = 16f;
            m_flash.innerSpotAngle = 14f;
            // 額縁の厚みで絵に届く光が途切れないよう、窓桟の影は下の投影模様で作る。
            m_flash.shadows = LightShadows.None;
            // The glass is part of the opaque hallway mesh. Project its mullions from the inner pane.
            const int size = 128;
            m_cookie = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            m_cookie.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + .5f) / size;
                    float v = (y + .5f) / size;
                    // 窓から見ると、傾いた絵の左端は右上がりに投影される。
                    // 絵の左下と左上を光源のUVで結び、そこから絵の中央までを照らす。
                    float height = Mathf.InverseLerp(.08f, .91f, v);
                    float fromLeft = u - Mathf.Lerp(.265f, .58f, height);
                    float pane = Mathf.InverseLerp(0f, .014f, fromLeft)
                        * Mathf.InverseLerp(.215f, .184f, fromLeft)
                        * Mathf.InverseLerp(.08f, .12f, v) * Mathf.InverseLerp(.90f, .86f, v);
                    // 窓の横桟が落とす影。
                    pane *= Mathf.InverseLerp(.014f, .029f, Mathf.Abs(v - .5f));
                    // 元の18mの光と同じ画素を比較して求めた、絵の面上の光量補正。窓桟の形は共通。
                    float gain = Mathf.Exp(.293f + 4.615f * u - 3.117f * v);
                    pane *= Mathf.Clamp01(gain / CookieGain);
                    byte light = (byte)Mathf.RoundToInt(255f * pane);
                    pixels[y * size + x] = new Color32(light, light, light, light);
                }
            m_cookie.SetPixels32(pixels);
            m_cookie.Apply(false, Application.isPlaying);
            m_flash.cookie = m_cookie;
            m_fillCookie = CreateFillCookie();
            m_fill.cookie = m_fillCookie;
            var shaft = source.AddComponent<LightShaftEmitter>();
            shaft.ApplyBeamStyle(1);
            shaft.m_scattering = .008f / CookieGain;
            shaft.m_blockByWallsFlag = true;
        }

        // 広角側の各画素を絵の投影座標へ戻す。壁の遠い側ほど光量を補い、
        // 額縁の左端で滑らかに減衰させて、絵の上の窓桟の影を保つ。
        private Texture2D CreateFillCookie()
        {
            const int size = 256;
            var cookie = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            cookie.wrapMode = TextureWrapMode.Clamp;
            float scale = Mathf.Tan(m_fill.spotAngle * Mathf.Deg2Rad * .5f)
                / Mathf.Tan(m_flash.spotAngle * Mathf.Deg2Rad * .5f);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = .5f + ((y + .5f) / size - .5f) * scale;
                float edge = Mathf.Lerp(.265f, .58f, Mathf.InverseLerp(.08f, .91f, v));
                for (int x = 0; x < size; x++)
                {
                    float u = .5f + ((x + .5f) / size - .5f) * scale;
                    float distance = edge - u;
                    float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .18f, distance));
                    float gain = Mathf.Lerp(FillGain, .85f, Mathf.InverseLerp(0f, 1.65f, distance));
                    byte light = (byte)Mathf.RoundToInt(255f * fade * gain / FillGain);
                    pixels[y * size + x] = new Color32(light, light, light, light);
                }
            }
            cookie.SetPixels32(pixels);
            cookie.Apply(false, Application.isPlaying);
            return cookie;
        }

        private void OnDisable()
        {
            m_armed = false;
            if (m_flash) m_flash.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (m_cookie) Destroy(m_cookie);
            if (m_fillCookie) Destroy(m_fillCookie);
        }
    }
}
