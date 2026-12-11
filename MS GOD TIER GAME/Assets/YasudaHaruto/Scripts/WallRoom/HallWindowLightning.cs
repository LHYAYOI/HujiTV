using LightShaftLab;
using Unity.Cinemachine;
using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    public sealed class HallWindowLightning : MonoBehaviour
    {
        [SerializeField] private CartController m_cart;
        [SerializeField] private SplineController2 m_hall;
        [SerializeField] private Vector3 m_window;
        [SerializeField] private Vector3 m_door;
        [SerializeField] private float m_passDistance;
        private Light m_flash;
        private Texture2D m_cookie;
        private bool m_armed;
        private float m_elapsed;

        private void OnEnable() => CinemachineCore.CameraUpdatedEvent.AddListener(FrameDoor);

        private void FrameDoor(CinemachineBrain brain)
        {
            if (!m_cart || !m_hall || m_cart.CurrentSpline != m_hall.Spline || brain.OutputCamera != Camera.main) return;
            float offset = m_cart.SplineOffset - m_passDistance;
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2.5f, -.4f, offset))
                * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.5f, 1f, offset));
            if (weight <= 0f) return;
            Transform camera = brain.OutputCamera.transform;
            var look = Quaternion.LookRotation(m_door - camera.position, Vector3.up);
            camera.rotation = Quaternion.Slerp(brain.State.GetFinalOrientation(), look, weight);
        }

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
            m_flash.intensity = 235f * (Mathf.Exp(-Mathf.Max(0f, m_elapsed - .12f) * 8f) + .50f * echo);
            m_elapsed += Time.deltaTime;
            if (m_elapsed >= .9f) m_flash.gameObject.SetActive(false);
        }

        private void CreateLight()
        {
            var source = new GameObject("Lightning through first hallway window");
            source.SetActive(false);
            source.transform.SetParent(transform, true);
            source.transform.SetPositionAndRotation(m_window, Quaternion.LookRotation(m_door - m_window));
            m_flash = source.AddComponent<Light>();
            m_flash.type = LightType.Spot;
            m_flash.color = new Color(.66f, .79f, 1f);
            m_flash.range = 18f;
            m_flash.spotAngle = 28f;
            m_flash.innerSpotAngle = 24f;
            m_flash.shadows = LightShadows.Soft;
            // The glass is part of the opaque hallway mesh. Project its mullions from the inner pane.
            const int size = 64;
            m_cookie = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            m_cookie.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = Mathf.Abs((x + .5f) / size - .5f);
                    float v = Mathf.Abs((y + .5f) / size - .5f);
                    float pane = Mathf.InverseLerp(.032f, .042f, u) * Mathf.InverseLerp(.030f, .040f, v);
                    pane *= Mathf.InverseLerp(.43f, .39f, u) * Mathf.InverseLerp(.46f, .42f, v);
                    byte light = (byte)Mathf.RoundToInt(255f * pane);
                    pixels[y * size + x] = new Color32(light, light, light, light);
                }
            m_cookie.SetPixels32(pixels);
            m_cookie.Apply(false, true);
            m_flash.cookie = m_cookie;
            var shaft = source.AddComponent<LightShaftEmitter>();
            shaft.ApplyBeamStyle(1);
            shaft.m_scattering = .13f;
            shaft.m_blockByWallsFlag = true;
        }

        private void OnDisable()
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(FrameDoor);
            m_armed = false;
            if (m_flash) m_flash.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (m_cookie) Destroy(m_cookie);
        }
    }
}
