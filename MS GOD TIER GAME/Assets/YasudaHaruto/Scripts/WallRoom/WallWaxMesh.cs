using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    /// <summary>水平な輪を積み重ねて、糸としずくを継ぎ目のない一枚の表面にする。</summary>
    internal sealed class WallWaxMesh
    {
        private const int Sides = 16;
        private readonly int m_rows;
        private readonly Vector3[] m_vertices;
        private readonly Vector3[] m_circle = new Vector3[Sides];
        private readonly Mesh m_mesh;
        private readonly Transform m_pose;

        public WallWaxMesh(Transform parent, Material material, int rows = 16)
        {
            m_rows = rows;
            m_vertices = new Vector3[(rows + 1) * Sides];
            var obj = new GameObject("Wax drop", typeof(MeshFilter), typeof(MeshRenderer));
            m_pose = obj.transform;
            m_pose.SetParent(parent, false);
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            m_mesh = new Mesh { name = "Wall wax surface" };
            m_mesh.MarkDynamic();
            obj.GetComponent<MeshFilter>().sharedMesh = m_mesh;

            // 頂点の接続は全段階で共通。毎フレーム作り直すのは表面の座標だけ。
            var indices = new int[m_rows * Sides * 6];
            for (int i = 0; i < Sides; i++)
            {
                float angle = i * (2f * Mathf.PI / Sides);
                m_circle[i] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                for (int row = 0; row < m_rows; row++)
                {
                    int a = row * Sides + i;
                    int b = row * Sides + (i + 1) % Sides;
                    int k = a * 6;
                    indices[k] = a;
                    indices[k + 1] = b;
                    indices[k + 2] = a + Sides;
                    indices[k + 3] = b;
                    indices[k + 4] = b + Sides;
                    indices[k + 5] = a + Sides;
                }
            }
            m_mesh.vertices = m_vertices;
            m_mesh.triangles = indices;
            Hide();
        }

        // 糸の根元はボーン、下の膨らみは重心に固定。切れた後は糸の部分だけを縮める。
        public void Draw(Vector3 center, Vector3 root, float radius, float height,
            float thread, float tension, float spread)
        {
            if (!m_pose.gameObject.activeSelf) m_pose.gameObject.SetActive(true);
            m_pose.position = center;
            Vector3 offset = root - center;
            float neck = Mathf.Lerp(.52f, .045f, tension);
            for (int row = 0; row <= m_rows; row++)
            {
                float t = row / (float)m_rows;
                float angle = Mathf.PI * t;
                float y = Mathf.Cos(angle);
                float width = Mathf.Sin(angle);
                Vector3 axis = Vector3.up * (height * y);

                // 上半分の数段を糸に使う。落下中は断面を滑らかに球へ戻す。
                if (thread > 0f)
                {
                    float u = Mathf.Clamp01(t / .375f);
                    float bulb = Mathf.Clamp01((t - .375f) / .625f);
                    float cone = Mathf.Lerp(.68f, neck, Mathf.SmoothStep(0f, 1f, u));
                    float profile = Mathf.Lerp(cone, 0f, bulb) + Mathf.Sin(bulb * Mathf.PI);
                    Vector3 stem = Vector3.Lerp(offset, Vector3.up * height, u);
                    stem.y += height * (Mathf.Cos(bulb * Mathf.PI) - 1f);
                    axis = Vector3.Lerp(axis, stem, thread);
                    width = Mathf.Lerp(width, profile, thread);
                }

                for (int i = 0; i < Sides; i++)
                {
                    Vector3 dir = m_circle[i];
                    // 着地時だけ輪郭に偏りを付け、真円の板に見えるのを防ぐ。
                    float rim = 1f + spread * (.17f * dir.x + .12f * dir.x * dir.z * dir.z * 3f);
                    dir.z *= 1f - .22f * spread;
                    m_vertices[row * Sides + i] = axis + dir * (rim * radius * width);
                }
            }
            m_mesh.vertices = m_vertices;
            m_mesh.RecalculateNormals();
            m_mesh.RecalculateBounds();
        }

        // nagarouka_BaseColor 内の既存のロウの領域を使う。模様は流れに合わせて伸縮させない。
        public void SetRunoffUV(float seed)
        {
            var uv = new Vector2[m_vertices.Length];
            float u = .792f + .005f * Mathf.Sin(seed);
            for (int row = 0; row <= m_rows; row++)
                for (int i = 0; i < Sides; i++)
                    uv[row * Sides + i] = new Vector2(u + .005f * m_circle[i].z,
                        Mathf.Lerp(.136f, .075f, row / (float)m_rows));
            m_mesh.uv = uv;
        }

        public void DrawRunoff(WallWaxRunoff.Source source, bool right, float radius, float phase, float seed)
        {
            if (!m_pose.gameObject.activeSelf) m_pose.gameObject.SetActive(true);
            float z = source.Z;
            // Straight の床面に達してからだけ滴をつぶす。下端は床の内側で閉じる。
            const float floor = -2.60006f;
            const int footRows = 8;
            float travel = Mathf.Clamp01(phase / .89f);
            float settle = Mathf.SmoothStep(0f, 1f, (phase - .89f) / .11f);
            float front = Mathf.Lerp(source.Top, floor + radius * .55f, travel * (.66f + .34f * travel));
            float pulse = Mathf.SmoothStep(0f, 1f, phase * 8f) * (1f - settle);
            float spread = Mathf.Sin(settle * Mathf.PI);
            for (int row = 0; row <= m_rows; row++)
            {
                int last = m_rows - footRows;
                float y = row <= last
                    ? Mathf.Lerp(source.Top, floor + .13f, row / (float)last)
                    : Mathf.Lerp(floor + .13f, floor - .01f, (row - last) / (float)footRows);
                float v = (y - front) / radius;
                float bulb = Mathf.Clamp01(1f - v * v * .46f);
                float wet = pulse * Mathf.SmoothStep(0f, 1f, (v + 1.35f) * .65f);
                float lip = Mathf.SmoothStep(1f, 0f, (source.Top - y) * 2.85f);
                float strand = .32f + .05f * Mathf.Sin(y * 10f + seed) + lip * .41f;
                float foot = Mathf.SmoothStep(1f, 0f, (y - floor) / (radius * .95f));
                float size = radius * (strand + .20f * wet + .82f * bulb * pulse + foot * (.8f + .65f * spread));
                if (row == m_rows) size = 0f;
                float center = z + .014f * Mathf.Sin(y * 4f + seed) + .006f * Mathf.Sin(y * 9f - seed);
                // 根元を壁に埋め、古いロウから厚みが徐々に立ち上がるようにする。
                float join = Mathf.SmoothStep(0f, 1f, (source.Top - y) / (source.IsSill ? .09f : .07f));
                float x = source.Surface(y, right) + (right ? -1f : 1f) *
                    (size * .20f - radius * 1.1f * (1f - join));
                for (int i = 0; i < Sides; i++)
                {
                    var dir = m_circle[i];
                    m_vertices[row * Sides + i] = new Vector3(x + size * dir.x * .83f, y, center + size * dir.z);
                }
            }
            m_mesh.vertices = m_vertices;
            m_mesh.RecalculateNormals();
            m_mesh.RecalculateTangents();
            m_mesh.RecalculateBounds();
        }

        public void Hide()
        {
            if (m_pose) m_pose.gameObject.SetActive(false);
        }
        public void Release()
        {
            if (m_pose) Object.Destroy(m_pose.gameObject);
            Object.Destroy(m_mesh);
        }
    }
}
