using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>立てた額縁と静止した頭部を一緒に浮かせ、索敵中だけ左右の眼球を動かす。</summary>
    public sealed class SpiralPortrait : MonoBehaviour
    {

        [SerializeField] private Transform leftEye, rightEye;
        [SerializeField] private Material eyeGlint;
        [SerializeField, Min(0f), Tooltip("浮遊の中心から上下それぞれに動く距離（m）")]
        private float m_hoverAmplitude = .28f;
        [SerializeField, Min(.1f), Tooltip("上下に一往復する時間（秒）")]
        private float m_hoverPeriod = 1.85f;
        [SerializeField, Range(0f, 1f), Tooltip("額縁が近づく合図の音量。距離による減衰はこの音量にかかります。")]
        private float m_approachVolume = 0.25f;
        private float m_travelHover;
        private Transform leftGlint, rightGlint;
        private Quaternion leftRest, rightRest;
        private Vector3 shaftCenter;
        public Vector3 ShaftCenter => shaftCenter;
        private float angryUntil;
        public const float RampageSeconds = 1.3f;
        private AudioSource voice;
        private AudioLowPassFilter filter;

        private void Awake()
        {
            shaftCenter = transform.position;
            leftGlint = CreateGlint();
            rightGlint = CreateGlint();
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
            if (clip) voice.PlayOneShot(clip, m_approachVolume);
        }
        public void StartRampage() => angryUntil = Time.time + RampageSeconds;

        public void Pose(float altitude, Vector3 rider, float scan, bool travelling = false)
        {
            Vector3 center = shaftCenter;
            center.y = altitude;
            Vector3 facing = Vector3.ProjectOnPlane(rider - center, Vector3.up);
            if (facing.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(facing);
            float t = Time.time;
            float anger = Mathf.Clamp01((angryUntil - t) * 3f);
            m_travelHover = Mathf.MoveTowards(m_travelHover, travelling ? 1f : 0f, Time.deltaTime * 2f);
            float hover = m_hoverAmplitude * (1f + .5f * m_travelHover) * Mathf.Sin(t * (2f * Mathf.PI / m_hoverPeriod));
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
