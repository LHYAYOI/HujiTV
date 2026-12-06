using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>立てた額縁と静止した頭部を一緒に浮かせ、索敵中だけ左右の眼球を動かす。</summary>
    public sealed class SpiralPortrait : MonoBehaviour
    {

        [SerializeField] private Transform leftEye, rightEye;
        [SerializeField] private Material eyeGlint;
        [SerializeField, Min(0f), Tooltip("浮遊の中心から上下それぞれに動く距離（m）")]
        private float m_hoverAmplitude = .5f;
        [SerializeField, Min(.1f), Tooltip("上下に一往復する時間（秒）")]
        private float m_hoverPeriod = 2.4f;
        private Transform leftGlint, rightGlint;
        private Quaternion leftRest, rightRest;
        private Vector3 shaftCenter;
        private float angryUntil;
        private AudioSource voice;
        private AudioLowPassFilter filter;

        private Renderer[] m_renderers;
        public bool IsVisible { get; private set; } = true;

        public void SetVisible(bool visible)
        {
            if (IsVisible == visible) return;
            IsVisible = visible;
            foreach (var surface in m_renderers)
                surface.forceRenderingOff = !visible;
        }

        private void Awake()
        {
            shaftCenter = transform.position;
            leftGlint = CreateGlint();
            rightGlint = CreateGlint();
            m_renderers = GetComponentsInChildren<Renderer>(true);
            leftRest = leftEye.localRotation;
            rightRest = rightEye.localRotation;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.loop = false;
            voice.spatialBlend = 1f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 4f;
            voice.maxDistance = 21f;
            voice.dopplerLevel = 0f;
            filter = gameObject.AddComponent<AudioLowPassFilter>();
        }

        // 暗い眼窩でも目線が読めるように、小さな反射光を配置する。
        private Transform CreateGlint()
        {
            var glint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glint.name = "Eye glint";
            glint.GetComponent<Collider>().enabled = false;
            glint.GetComponent<Renderer>().sharedMaterial = eyeGlint;
            glint.transform.SetParent(transform, false);
            glint.transform.localScale = new Vector3(.115f, .045f, .035f);
            return glint.transform;
        }

        public void PlayApproach(AudioClip clip)
        {
            if (clip) voice.PlayOneShot(clip);
        }
        public void StartRampage() => angryUntil = Time.time + 1.3f;

        public void Pose(float altitude, Vector3 rider, float scan)
        {
            Vector3 center = shaftCenter;
            center.y = altitude;
            Vector3 facing = Vector3.ProjectOnPlane(rider - center, Vector3.up);
            if (facing.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(facing);
            float t = Time.time;
            float anger = Mathf.Clamp01((angryUntil - t) * 3f);
            float hover = m_hoverAmplitude * Mathf.Sin(t * (2f * Mathf.PI / m_hoverPeriod));
            transform.position = center + Vector3.up * (hover + anger * .4f * Mathf.Abs(Mathf.Sin(t * 12f)))
                + transform.right * (.08f * Mathf.Sin(t) + anger * .28f * Mathf.Sin(t * 15f));
            transform.Rotate(0f, 0f, anger * 10f * Mathf.Sin(t * 13f));
            leftEye.rotation = Quaternion.AngleAxis(scan * 28f, transform.up) * leftEye.parent.rotation * leftRest;
            rightEye.rotation = Quaternion.AngleAxis(scan * 28f, transform.up) * rightEye.parent.rotation * rightRest;
            Vector3 highlightOffset = transform.forward * .19f + transform.right * (scan * .07f);
            leftGlint.position = leftEye.position + highlightOffset;
            rightGlint.position = rightEye.position + highlightOffset;
            float near = 1f - Mathf.InverseLerp(5f, 17f, Vector3.Distance(transform.position, rider));
            filter.cutoffFrequency = Mathf.Lerp(950f, 17000f, near * near);
        }
    }
}
