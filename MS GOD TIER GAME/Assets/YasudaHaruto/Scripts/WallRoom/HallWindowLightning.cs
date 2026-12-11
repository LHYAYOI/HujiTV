using LightShaftLab;
using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    public sealed class HallWindowLightning : MonoBehaviour
    {
        [SerializeField] private CartController m_cart;
        [SerializeField] private SplineController2 m_hall;
        [SerializeField] private Vector3 m_window;
        [SerializeField] private Vector3 m_portrait;
        [SerializeField] private float m_passDistance;
        [SerializeField, Min(0f)] private float m_intensity = 235f;
        private Light m_flash;
        private Texture2D m_cookie;
        private bool m_armed;
        private float m_elapsed;
        // 絵と背後の壁は同じメッシュ。奥の壁に届く手前でスポット光を打ち切る。
        private const float PortraitRange = 11.85f;
        private const float CookieGain = 8f;

        private void Update()
        {
            if (m_cart.CurrentSpline != m_hall.Spline)
            {
                m_armed = false;
                if (m_flash) m_flash.gameObject.SetActive(false);
                return;
            }

            if (m_cart.SplineOffset < m_passDistance) m_armed = true;
            else if (m_armed)
            {
                m_armed = false;
                if (!m_flash) CreateLight();
                m_flash.gameObject.SetActive(true);
                m_elapsed = 0f;
            }

            if (!m_flash || !m_flash.gameObject.activeSelf) return;
            float echo = Mathf.Max(0f, 1f - Mathf.Abs(m_elapsed - .44f) / .22f);
            m_flash.intensity = CookieGain * m_intensity * (Mathf.Exp(-Mathf.Max(0f, m_elapsed - .12f) * 8f) + .50f * echo);
            m_elapsed += Time.deltaTime;
            if (m_elapsed >= .9f) m_flash.gameObject.SetActive(false);
        }

        private void CreateLight()
        {
            var source = new GameObject("Lightning through first hallway window");
            source.SetActive(false);
            source.transform.SetParent(transform, true);
            source.transform.SetPositionAndRotation(m_window, Quaternion.LookRotation(m_portrait - m_window));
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
            m_cookie.Apply(false, true);
            m_flash.cookie = m_cookie;
            var shaft = source.AddComponent<LightShaftEmitter>();
            shaft.ApplyBeamStyle(1);
            shaft.m_scattering = .008f / CookieGain;
            shaft.m_blockByWallsFlag = true;
        }

        private void OnDisable()
        {
            m_armed = false;
            if (m_flash) m_flash.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (m_cookie) Destroy(m_cookie);
        }
    }
}
