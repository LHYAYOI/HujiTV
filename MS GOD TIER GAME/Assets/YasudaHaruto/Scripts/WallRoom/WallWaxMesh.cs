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
        private Color32[] m_flow;
        private readonly MeshRenderer m_renderer;

        // 影や別カメラから見えている場合も、描画に必要な更新を残す。
        public bool IsRendered => m_renderer.isVisible;
        private readonly Transform m_pose;

        public WallWaxMesh(Transform parent, Material material, int rows = 16)
        {
            m_rows = rows;
            m_vertices = new Vector3[(rows + 1) * Sides];
            var obj = new GameObject("Wax drop", typeof(MeshFilter), typeof(MeshRenderer));
            m_pose = obj.transform;
            m_pose.SetParent(parent, false);
            m_renderer = obj.GetComponent<MeshRenderer>();
            m_renderer.sharedMaterial = material;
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
            // 壁と共通の URP/Lit は頂点色を読まない。専用シェーダーでは従来の膨らみ情報を渡す。
            if (m_renderer.sharedMaterial.shader.name != "Universal Render Pipeline/Lit")
                m_flow = new Color32[m_vertices.Length];
            var uv = new Vector2[m_vertices.Length];
            float u = .792f + .005f * Mathf.Sin(seed);
            for (int row = 0; row <= m_rows; row++)
                for (int i = 0; i < Sides; i++)
                    uv[row * Sides + i] = new Vector2(u + .005f * m_circle[i].z,
                        Mathf.Lerp(.136f, .075f, row / (float)m_rows));
            m_mesh.uv = uv;
        }

        public void DrawRunoff(WallWaxRunoff.Source source, Vector3 offset, bool right, float radius, float phase, float seed)
        {
            const float floor = WallWaxRunoff.Source.Floor;
            // 発生点を上下しても床の高さと壁の段差は固定する。
            float top = source.Top + offset.y;
            if (top <= floor)
            {
                Hide();
                return;
            }
            if (!m_pose.gameObject.activeSelf) m_pose.gameObject.SetActive(true);
            const int footRows = 8;
            // 流れていない場所には細い管を残さない。先端へ向かって面を実際に引き延ばす。
            float travel = Mathf.Clamp01(phase / .79f);
            float settle = Mathf.InverseLerp(.79f, 1f, phase);
            float front = Mathf.Lerp(top, floor, travel * (.59f + .41f * travel));
            float growth = Mathf.SmoothStep(0f, 1f, phase / .10f);
            float drain = Mathf.SmoothStep(0f, 1f, settle);
            float length = top - front;
            float sign = right ? -1f : 1f;
            float halfWidth = radius * (source.IsSill ? 1.65f : 1.95f);
            float head = Mathf.Min(length * .4f, radius * 2.05f);
            int last = m_rows - footRows;
            for (int row = 0; row <= m_rows; row++)
            {
                // 最後の数段を丸い先端に集中させ、長く伸びても滑らかにする。
                float y = row <= last
                    ? Mathf.Lerp(top, front + head, row / (float)last)
                    : Mathf.Lerp(front + head, front, (row - last) / (float)footRows);

                float depth = top - y;
                float behind = (y - front) / radius;
                float rim = Mathf.Sqrt(Mathf.Clamp01(behind * (2f - Mathf.Min(1f, behind))));
                float lip = Mathf.SmoothStep(1f, 0f, depth / .46f);
                float swell = Mathf.SmoothStep(1f, 0f, behind / 3f);
                float ripple = Mathf.Sin(depth * 3.2f - phase * 9f + seed);
                float wave = Mathf.Sin(depth * 1.9f + seed);
                float fade = 1f - Mathf.SmoothStep(0f, 1f, drain * 1.4f - .4f * swell);
                float width = halfWidth * growth * fade * rim *
                    (.71f + .41f * lip + .43f * swell + .15f * ripple + .08f * wave);
                float thickness = radius * growth * fade * rim * (.64f + .58f * swell + .15f * ripple);
                float center = source.Z + offset.z + .035f * wave + .016f * ripple;

                // 到着後だけ裾を床面に広げ、溜まりを残して上から薄く消す。
                float foot = Mathf.SmoothStep(1f, 0f, (y - floor) / (radius * 1.6f));
                float pool = foot * (1f - drain);
                width += halfWidth * pool * .65f;
                thickness += radius * pool;
                float join = Mathf.SmoothStep(0f, 1f, depth / .10f);
                float surface = source.Surface(y, right) + offset.x;
                float x = surface + sign * (thickness * .11f - radius * (1f - join));
                int start = row * Sides;
                for (int i = 0; i < Sides; i++)
                {
                    var dir = m_circle[i];
                    // 移動中の膨らみと先端を、左右共通の材質に渡す。
                    if (m_flow != null)
                        m_flow[start + i] = new Color(.5f + .5f * ripple, swell,
                            Mathf.Clamp01(dir.x * sign), 1f);
                    float bulge = 1f + .17f * dir.z * wave;
                    m_vertices[start + i] = new Vector3(x + dir.x * thickness * bulge,
                        y, center + width * dir.z);
                }
            }
            m_mesh.vertices = m_vertices;
            m_mesh.RecalculateNormals();
            if (m_flow != null) m_mesh.colors32 = m_flow;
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
