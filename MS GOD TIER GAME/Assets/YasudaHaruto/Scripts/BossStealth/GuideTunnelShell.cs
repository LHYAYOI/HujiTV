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
            // 20角形の出口とFBX側の開口は頂点配置が違う。内側から外側へ返して全周を重ねる。
            bool joinStation = upperGate && RideSceneFlow.UsesObservatory(gameObject.scene);
            int last = joinStation ? rings + 1 : rings;
            for (int i = 0; i <= last; i++)
            {
                float t = endT * Mathf.Min(i, rings) / rings;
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
                float gateRadius = 2.32f;
                if (joinStation && i >= rings)
                {
                    gateRadius = i == rings ? 2.12f : 2.46f;
                    if (i > rings) pos += rot * Vector3.forward * .36f;
                }
                for (int j = 0; j <= sides; j++)
                {
                    float angle = j * (Mathf.PI * 2f / sides);
                    var offset = new Vector3(3.6f * Mathf.Sin(angle), 2.4f - 2.7f * Mathf.Cos(angle), 0);
                    // 左右のレールと枕木の端が丸い床に埋まらないよう、帰着側の底だけを下げる。
                    if (upperGate) offset.y -= .24f * Mathf.Max(0f, Mathf.Cos(angle));
                    offset = Vector3.Lerp(offset, new Vector3(gateRadius * Mathf.Sin(angle),
                        .41f - gateRadius * Mathf.Cos(angle), 0), narrow);
                    vertices.Add(transform.InverseTransformPoint(pos + rot * offset));
                    uv.Add(new Vector2(j / (float)sides, t * length + (i > rings ? .36f : 0f)));
                    if (i == 0 || j == 0) continue;
                    int k = vertices.Count - 1, prev = k - sides - 1;
                    triangles.Add(prev - 1); triangles.Add(k); triangles.Add(k - 1);
                    triangles.Add(prev - 1); triangles.Add(prev); triangles.Add(k);
                }
            }
            if (closeEnd)
            {
                // 出発側の先頭リングを共有し、ホームの開放端までベル状に広げる。
                // UV.y の負側は入口の縁と石積み。ワゴンの通路を塞がない。
                int previous = 0;
                void Flare(float radius, float height, float depth, float distance)
                {
                    int ring = vertices.Count;
                    for (int j = 0; j <= sides; j++)
                    {
                        float angle = j * (Mathf.PI * 2f / sides);
                        Vector3 point = vertices[j];
                        point.x -= (radius - 3.6f) * Mathf.Sin(angle);
                        point.y -= (height - 2.7f) * Mathf.Cos(angle);
                        point.z += depth;
                        vertices.Add(point);
                        uv.Add(new Vector2(j / (float)sides, -distance));
                        if (j == 0) continue;
                        triangles.Add(previous + j - 1); triangles.Add(ring + j - 1); triangles.Add(ring + j);
                        triangles.Add(previous + j - 1); triangles.Add(ring + j); triangles.Add(previous + j);
                    }
                    previous = ring;
                }
                int rim = vertices.Count - sides - 1;
                Flare(3.72f, 2.82f, .48f, .5f);
                Flare(4.1f, 3.2f, .85f, 1f);
                Flare(4.38f, 3.48f, .9f, 1.3f);
                Flare(4.5f, 3.6f, .8f, 1.45f);
                // 外周はホームの側壁と本棚の奥へ返し、手前に張り出させない。
                Flare(7f, 5.8f, -.65f, 4f);
                Flare(12f, 10f, -1.5f, 9f);
                for (int j = 1; j < sides - 1; j++)
                    triangles.AddRange(new[] { rim, rim + j, rim + j + 1 });
            }
            m_mesh = new Mesh { name = "帰還トンネル・内壁と軌道" };
            m_mesh.SetVertices(vertices); m_mesh.SetUVs(0, uv); m_mesh.SetTriangles(triangles, 0);
            gameObject.AddComponent<MeshFilter>().sharedMesh = m_mesh;
            m_material = new Material(Resources.Load<Shader>("GuideReturnTunnel"));
            if (upperGate) m_material.SetFloat("_TrackMesh", 1f);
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
