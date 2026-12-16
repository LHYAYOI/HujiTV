using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    /// <summary>水平な輪を積み重ねて、糸としずくを継ぎ目のない一枚の表面にする。</summary>
    internal sealed class WallWaxMesh
    {
        private const int Sides = 16;
        private const int Rows = 16;
        private readonly Vector3[] m_vertices = new Vector3[(Rows + 1) * Sides];
        private readonly Vector3[] m_circle = new Vector3[Sides];
        private readonly Mesh m_mesh;
        private readonly Transform m_pose;

        public WallWaxMesh(Transform parent, Material material)
        {
            var obj = new GameObject("Wax drop", typeof(MeshFilter), typeof(MeshRenderer));
            m_pose = obj.transform;
            m_pose.SetParent(parent, false);
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            m_mesh = new Mesh { name = "Wall wax surface" };
            m_mesh.MarkDynamic();
            obj.GetComponent<MeshFilter>().sharedMesh = m_mesh;

            // 頂点の接続は全段階で共通。毎フレーム作り直すのは表面の座標だけ。
            var indices = new int[Rows * Sides * 6];
            for (int i = 0; i < Sides; i++)
            {
                float angle = i * (2f * Mathf.PI / Sides);
                m_circle[i] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                for (int row = 0; row < Rows; row++)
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
            for (int row = 0; row <= Rows; row++)
            {
                float t = row / (float)Rows;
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

        public void Hide() => m_pose.gameObject.SetActive(false);
        public void Release() => Object.Destroy(m_mesh);
    }
}
