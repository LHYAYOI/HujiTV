using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    internal sealed class GuideTunnelShell : MonoBehaviour
    {
        private Mesh m_mesh;
        private Material m_material;

        internal void Build(SplineContainer route, float length, float endT = 1f, bool upperGate = false,
            bool closeEnd = false)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            const int sides = 20;
            int rings = Mathf.Max(1, Mathf.CeilToInt(length * endT / 1.2f));
            for (int i = 0; i <= rings; i++)
            {
                float t = endT * i / rings;
                Vector3 pos = route.EvaluatePosition(t);
                Vector3 tangent = route.EvaluateTangent(t);
                // Linear の端点では接線がゼロになる。隣の断面から進行方向を求め、
                // 入口だけ左右が逆になって内壁が通路を横切るのを防ぐ。
                if (tangent.sqrMagnitude < 1e-8f)
                {
                    float step = endT / rings;
                    tangent = route.EvaluatePosition(Mathf.Min(endT, t + step))
                            - route.EvaluatePosition(Mathf.Max(0f, t - step));
                }
                var rot = Quaternion.LookRotation(tangent, Vector3.up);
                float narrow = upperGate ? Mathf.SmoothStep(0f, 1f, 1f - (endT - t) * length / 5f) : 0f;
                for (int j = 0; j <= sides; j++)
                {
                    float angle = j * (Mathf.PI * 2f / sides);
                    var offset = new Vector3(3.6f * Mathf.Sin(angle), 2.4f - 2.7f * Mathf.Cos(angle), 0);
                    offset = Vector3.Lerp(offset, new Vector3(2.32f * Mathf.Sin(angle),
                        .41f - 2.32f * Mathf.Cos(angle), 0), narrow);
                    vertices.Add(transform.InverseTransformPoint(pos + rot * offset));
                    uv.Add(new Vector2(j / (float)sides, t * length));
                    if (i == 0 || j == 0) continue;
                    int k = vertices.Count - 1, prev = k - sides - 1;
                    triangles.Add(prev - 1); triangles.Add(k); triangles.Add(k - 1);
                    triangles.Add(prev - 1); triangles.Add(prev); triangles.Add(k);
                }
            }
            if (closeEnd)
            {
                int rim = vertices.Count - sides - 1;
                for (int j = 1; j < sides - 1; j++)
                    triangles.AddRange(new[] { rim, rim + j, rim + j + 1 });
            }
            m_mesh = new Mesh { name = "帰還トンネル・内壁と軌道" };
            m_mesh.SetVertices(vertices); m_mesh.SetUVs(0, uv); m_mesh.SetTriangles(triangles, 0);
            gameObject.AddComponent<MeshFilter>().sharedMesh = m_mesh;
            m_material = new Material(Resources.Load<Shader>("GuideReturnTunnel"));
            if (closeEnd) m_material.SetFloat("_TunnelLength", length);
            gameObject.AddComponent<MeshRenderer>().sharedMaterial = m_material;
        }

        private void OnDestroy()
        {
            if (m_mesh) Destroy(m_mesh);
            if (m_material) Destroy(m_material);
        }
    }
}
