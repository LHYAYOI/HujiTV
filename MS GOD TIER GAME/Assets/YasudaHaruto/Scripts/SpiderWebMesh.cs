using System.Collections.Generic;
using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>ローカルXY面に張る装飾用の巣。角型は左上、全周型は中心が原点。</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SpiderWebMesh : MonoBehaviour
    {
        [Tooltip("角型は原点から右・下に広がります。オフで全周型。")]
        [SerializeField] private bool m_corner = true;
        [SerializeField, Min(.05f)] private float m_width = 1.4f;
        [SerializeField, Min(.05f)] private float m_height = 1f;
        [Tooltip("外周より手前または奥へ中心をずらす距離")]
        [SerializeField] private float m_depth;
        [SerializeField, Range(4, 32)] private int m_spokes = 9;
        [SerializeField, Range(2, 20)] private int m_rings = 7;
        [SerializeField, Range(.001f, .03f)] private float m_threadWidth = .007f;
        [SerializeField, Range(0f, .45f)] private float m_sag = .14f;
        [SerializeField, Range(0f, .4f)] private float m_irregularity = .15f;
        [SerializeField, Range(0f, .6f)] private float m_missingThreads = .06f;
        [SerializeField] private int m_seed = 42;
        [SerializeField] private Color m_color = new Color(.83f, .88f, 1f, .72f);

        private Mesh m_mesh;
        private void OnEnable() => Rebuild();

#if UNITY_EDITOR
        private bool m_dirty;

        private void OnValidate() => m_dirty = true;
        private void Update()
        {
            if (m_dirty) Rebuild();
        }

#endif
        private void OnDisable()
        {
            if (!m_mesh) return;
            if (TryGetComponent(out MeshFilter filter) && filter.sharedMesh == m_mesh)
                filter.sharedMesh = null;
            if (Application.isPlaying) Destroy(m_mesh);
            else DestroyImmediate(m_mesh);
            m_mesh = null;
        }

        public void Rebuild()
        {
#if UNITY_EDITOR
            m_dirty = false;
#endif
            if (!isActiveAndEnabled) return;
            if (!m_mesh)
            {
                m_mesh = new Mesh { name = "Spider web", hideFlags = HideFlags.HideAndDontSave };
                GetComponent<MeshFilter>().sharedMesh = m_mesh;
            }
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            var colors = new List<Color32>();
            var uvs = new List<Vector2>();
            var random = new System.Random(m_seed);
            float Noise() => (float)random.NextDouble() * 2f - 1f;

            // 糸を両面描画の細い帯にまとめる。各帯の両端は放射糸の実際の節点を共有する。
            void Thread(Vector3 a, Vector3 b, Vector3 bend, float width, int steps)
            {
                Color tint = m_color;
                tint.a *= .9f + .1f * Noise();
                for (int j = 0; j <= steps; j++)
                {
                    float t = (float)j / steps;
                    Vector3 p = Vector3.Lerp(a, b, t) + bend * (4f * t * (1f - t));
                    Vector3 side = Vector3.Cross(Vector3.forward, b - a + bend * (4f - 8f * t)).normalized * (.5f * width);
                    int k = vertices.Count;
                    vertices.Add(p - side);
                    vertices.Add(p + side);
                    colors.Add(tint);
                    colors.Add(tint);
                    uvs.Add(new Vector2(0f, t));
                    uvs.Add(new Vector2(1f, t));
                    if (j == 0) continue;
                    indices.Add(k - 2); indices.Add(k - 1); indices.Add(k);
                    indices.Add(k); indices.Add(k - 1); indices.Add(k + 1);
                }
            }

            int sectors = m_corner ? m_spokes - 1 : m_spokes;
            var knots = new Vector3[m_spokes, m_rings + 1];
            Vector3 center = Vector3.forward * m_depth;
            for (int i = 0; i < m_spokes; i++)
            {
                bool edge = m_corner && (i == 0 || i == sectors);
                float angle = (i + (edge ? 0 : Noise() * m_irregularity)) / sectors * Mathf.PI * (m_corner ? .5f : 2f);
                Vector3 end = new Vector3(Mathf.Cos(angle) * m_width, -Mathf.Sin(angle) * m_height, 0f);
                if (!m_corner) end *= .5f;
                if (!edge) end *= 1f - m_irregularity * (.5f + .5f * Noise());
                Thread(center, end, Vector3.zero, m_threadWidth * 1.3f, 1);
                for (int r = 1; r <= m_rings; r++)
                    knots[i, r] = Vector3.Lerp(center, end, (r + Noise() * m_irregularity) / (m_rings + .75f));
            }
            for (int i = 0; i < sectors; i++)
            {
                for (int r = 1; r <= m_rings; r++)
                {
                    if (random.NextDouble() < m_missingThreads) continue;
                    Vector3 a = knots[i, r], b = knots[(i + 1) % m_spokes, r];
                    Vector3 inward = (center - (a + b) * .5f).normalized;
                    Vector3 bend = (inward + Vector3.down * .28f) * (Vector3.Distance(a, b) * m_sag);
                    Thread(a, b, bend, m_threadWidth, 6);
                }
            }
            m_mesh.Clear();
            m_mesh.SetVertices(vertices);
            m_mesh.SetUVs(0, uvs);
            m_mesh.SetColors(colors);
            m_mesh.SetTriangles(indices, 0);
        }
    }
}

