using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YasudaHaruto
{
    /// <summary>対象メッシュに沿った紫の光膜。開始と終了は寝室の既存イベントから受け取る。</summary>
    public sealed class BedroomLiftAura : MonoBehaviour
    {
        [SerializeField] private Transform m_subject;
        [SerializeField] private Shader m_shader;
        [SerializeField] private Material m_psyPower;
        [SerializeField, Range(0f, 1f)] private float m_peakVale = 1f;
        [SerializeField, Min(0f)] private float m_pulseRate = 1.65f;
        [SerializeField] private bool m_fitSurface;
        [SerializeField, Min(0f)] private float m_wrapSeconds;
        private Light m_light;
        private Material m_glow;
        private readonly List<Renderer> m_shells = new List<Renderer>();
        private float m_strength;
        private float m_phase;
        private float m_seed;
        private bool m_show;
        public float Intensity { get; set; } = 1f;

        public void Show()
        {
            if (!m_glow)
            {
                m_glow = m_psyPower ? new Material(m_psyPower) : new Material(m_shader);
                m_glow.SetFloat(m_psyPower ? "_Vale" : "_Strength", 0f);
                if (m_psyPower)
                {
                    m_seed = Mathf.Repeat(Time.time * 7.31f, 100f);
                    if (m_fitSurface)
                    {
                        // 額縁はモデルの拡大率が最大140倍。頂点の揺れを止め、表面から最大約4mmだけ浮かせる。
                        m_glow.SetFloat("_range", 0f);
                        m_glow.SetFloat("_width", .00003f);
                    }
                }
                foreach (var source in m_subject.GetComponentsInChildren<Renderer>())
                    AddShell(source);
                if (!m_psyPower && m_wrapSeconds > 0 && m_shells.Count > 0)
                {
                    var lamp = new GameObject("Aura light");
                    lamp.transform.SetParent(m_subject, false);
                    m_light = lamp.AddComponent<Light>();
                    m_light.color = new Color(.38f, .15f, 1);
                    m_light.range = 3.8f;
                    m_light.intensity = 0;
                }
            }
            m_show = true;
        }

        public void Hide() => m_show = false;

        private void AddShell(Renderer source)
        {
            if (!source.enabled) return;
            var skin = source as SkinnedMeshRenderer;
            var filter = source.GetComponent<MeshFilter>();
            Mesh mesh = skin ? skin.sharedMesh : filter ? filter.sharedMesh : null;
            if (!mesh || !(source is MeshRenderer || skin)) return;
            var shell = new GameObject(m_psyPower ? "PsyPower - " + source.name : "Lift aura");
            shell.layer = source.gameObject.layer;
            shell.transform.SetParent(source.transform, false);
            Renderer renderer;
            if (skin)
            {
                var copy = shell.AddComponent<SkinnedMeshRenderer>();
                copy.sharedMesh = mesh;
                copy.bones = skin.bones;
                copy.rootBone = skin.rootBone;
                copy.localBounds = skin.localBounds;
                renderer = copy;
            }
            else
            {
                shell.AddComponent<MeshFilter>().sharedMesh = mesh;
                renderer = shell.AddComponent<MeshRenderer>();
            }
            var materials = new Material[mesh.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = m_glow;
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            m_shells.Add(renderer);
        }

        private float Pulse()
        {
            if (m_pulseRate <= 0f) return 1f;
            float time = Time.time * m_pulseRate;
            float noise = Mathf.PerlinNoise(time, m_seed);
            m_phase = Mathf.Repeat(m_phase + Time.deltaTime * m_pulseRate *
                Mathf.Lerp(.55f, 1.45f, noise), 1f);
            float wave = .5f - .5f * Mathf.Cos(m_phase * Mathf.PI * 2f);
            float flicker = Mathf.PerlinNoise(time * 2.4f, m_seed + 5f);
            return Mathf.Clamp01(.18f + .77f * wave + .5f * (flicker - .5f));
        }

        private void Update()
        {
            if (!m_glow) return;
            if (!m_show && m_strength <= 0f) return;
            float duration = m_show && m_wrapSeconds > 0 ? m_wrapSeconds : 1f / 3f;
            m_strength = Mathf.MoveTowards(m_strength, m_show ? 1f : 0f, Time.deltaTime / duration);
            if (m_light)
            {
                Bounds bounds = m_shells[0].bounds;
                foreach (var shell in m_shells) bounds.Encapsulate(shell.bounds);
                float height = Mathf.Max(.01f, bounds.size.y);
                m_glow.SetVector("_Wrap", new Vector4(bounds.min.y, 1f / height, m_strength, 0));
                m_light.transform.position = bounds.center + Vector3.up * ((m_strength - .5f) * height);
                m_light.intensity = 4f * m_strength * Intensity;
            }
            if (m_psyPower)
                m_glow.SetFloat("_Vale", m_peakVale * Pulse() * Mathf.SmoothStep(0f, 1f, m_strength) * Intensity);
            else
                m_glow.SetFloat("_Strength", m_strength * Intensity);
            foreach (var shell in m_shells) shell.enabled = m_strength > 0f;
        }

        private void OnDestroy()
        {
            foreach (var shell in m_shells) if (shell) Destroy(shell.gameObject);
            if (m_glow) Destroy(m_glow);
            if (m_light) Destroy(m_light.gameObject);
        }
    }
}
