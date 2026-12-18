using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    /// <summary>駅モデルの座標で定義した同じ軌道を、乗車用スプラインと左右のレールに使う。</summary>
    public sealed partial class TerminalTrack : MonoBehaviour
    {
        [SerializeField] private Mesh m_stationTile;
        [SerializeField] private Material m_stationRailMaterial;
        [SerializeField] private Material m_railMetal;
        [SerializeField] private Material m_sleeperWood;
        // ホームの開放端から溝（底面 y=-2.84）に入り、正面の円形ゲートを見ながら停車する。
        private static readonly Vector3[] Stops =
        {
            new(.01f, -2.53f, -14.3f), new(.01f, -2.53f, -10f), new(.01f, -2.53f, -5f)
        };
        private Mesh m_trackMesh;
        private Spline m_returnTrack;
        private Vector3[] m_approach = Stops;
        public Vector3 Berth => transform.TransformPoint(m_approach[m_approach.Length - 1]);
        // 待機列の床とレール上面をそろえ、車体だけを約3.6秒周期で上下させる。
        private const float PlatformHeight = -.19f;
        public Vector3 HoverOffset => Vector3.up * (.105f + .065f * Mathf.Sin(Time.time * (2f * Mathf.PI / 3.6f)));
        public Vector3 Departure => -transform.forward;
        // ホーム端は停車位置から9.35m。入口の縁が手前へ0.9m張り出しても柵の奥に収める。
        private const float TunnelEntrance = 10.5f;
        private const float TunnelLength = 30f - TunnelEntrance;
        public const float FadeStart = TunnelEntrance + 1f;
        private Light[] m_platformLights;
        private float[] m_baseIntensity;
        private Light m_exitLight;

        // 上部ゲートからの帰着とタイトルで同じホーム灯を使い、トンネル内は元の照度に戻す。
        private void PreparePlatformLights()
        {
            if (m_platformLights != null) return;
            m_platformLights = GetComponentsInChildren<Light>();
            if (m_observatory)
            {
                // 往復ホームでは照度を維持し、暗転は乗車画面のフェードに任せる。
                ArrangePlatformLights();
                return;
            }
            m_baseIntensity = new float[m_platformLights.Length];
            for (int i = 0; i < m_platformLights.Length; i++)
                m_baseIntensity[i] = m_platformLights[i].intensity;

            m_exitLight = new GameObject("ホーム出口灯").AddComponent<Light>();
            m_exitLight.transform.SetParent(transform, false);
            m_exitLight.transform.localPosition = m_approach[m_approach.Length - 1] + new Vector3(0, 3.8f, -7f);
            m_exitLight.type = LightType.Point;
            m_exitLight.color = new Color(1f, .88f, .74f);
            m_exitLight.range = 10f;
            SetPlatformBrightness(1f);
        }

        public void SetPlatformBrightness(float weight)
        {
            if (!m_exitLight) return;
            for (int i = 0; i < m_platformLights.Length; i++)
                m_platformLights[i].intensity = m_baseIntensity[i] * Mathf.Lerp(1f, 4f, weight);
            m_exitLight.intensity = 24f * weight;
            m_exitLight.enabled = weight > 0f;
        }

        // 帰着時も次の出発時もホームの開放端から同じ内壁が見えるようにする。
        private void BuildDepartureTunnel()
        {
            var tunnel = new GameObject("出発トンネル").AddComponent<SplineContainer>();
            tunnel.transform.SetParent(transform, false);
            var start = m_approach[m_approach.Length - 1] + Vector3.back * TunnelEntrance;
            var spline = new Spline();
            spline.Add(new BezierKnot((float3)start), TangentMode.Linear);
            spline.Add(new BezierKnot((float3)(start + Vector3.back * TunnelLength)), TangentMode.Linear);
            tunnel.Spline = spline;
            tunnel.gameObject.AddComponent<GuideTunnelShell>().Build(tunnel, TunnelLength, closeEnd: true);
        }

        // FBXの円筒は奥端 z=12.06 から飾り枠 z=4.72 まで。枠の内側を水平に通り、
        // 飾り枠を抜けてからホームに降り、切れている側へ向いて停車する。
        public void UseUpperGate()
        {
            float offset = 0f;
            foreach (var filter in GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.sharedMesh) continue;
                var bounds = filter.sharedMesh.bounds;
                Vector3 span = filter.transform.TransformVector(Vector3.forward * bounds.size.z);
                if (span.magnitude < 20f) continue;
                var center = transform.InverseTransformPoint(filter.transform.TransformPoint(bounds.center));
                offset = center.z + 1.14263f;
                break;
            }
            m_approach = new Vector3[]
            {
                new(.01f, 1.35f, 12.06f), new(.01f, 1.35f, 7f),
                new(.01f, 1.35f, 4.15f), new(.01f, 1.18f, 2.7f),
                new(.01f, PlatformHeight + .15f, -1.25f), new(.01f, PlatformHeight, -2.5f),
                new(.01f, PlatformHeight, -3f), new(.01f, PlatformHeight, -5f)
            };
            for (int i = 0; i < m_approach.Length; i++) m_approach[i].z += offset;
            m_observatory = RideSceneFlow.UsesObservatory(gameObject.scene);
            PreparePlatformLights();
        }

        public void DockAt(Vector3 mouth, Vector3 heading)
        {
            transform.rotation = Quaternion.LookRotation(m_approach == Stops ? heading : -heading, Vector3.up);
            transform.position += mouth - transform.TransformPoint(m_approach[0]);
        }

        public void AppendTo(Spline route)
        {
            // 帰着時だけ、上部ゲートまでの走行点を駅ローカルへ移して同じ軌道に含める。
            if (m_approach != Stops && route.Count > 0)
            {
                m_returnTrack = new Spline();
                foreach (var knot in route)
                {
                    Vector3 local = transform.InverseTransformPoint((Vector3)knot.Position);
                    m_returnTrack.Add(new BezierKnot((float3)local), TangentMode.AutoSmooth);
                }
            }
            foreach (var point in m_approach)
                route.Add(new BezierKnot((float3)transform.TransformPoint(point)), TangentMode.AutoSmooth);
        }

        private void Start()
        {
            if (m_observatory) BuildObservatory();
            else if (m_approach != Stops) BuildDepartureTunnel();
            var center = m_returnTrack ?? new Spline();
            // タイトル単独時だけ、ゲートの奥に短い引き込み線を作る。
            if (m_approach != Stops && m_returnTrack == null)
                center.Add(new BezierKnot((float3)(m_approach[0] + Vector3.forward * 6f)),
                    m_observatory ? TangentMode.AutoSmooth : TangentMode.Linear);
            foreach (var point in m_approach) center.Add(new BezierKnot((float3)point), TangentMode.AutoSmooth);
            // 停車したワゴンの前にも軌道が続いて見えるようにする。
            Vector3 extension = m_approach == Stops ? new Vector3(.01f, -2.53f, 3.6f)
                : m_approach[m_approach.Length - 1] + Vector3.back * (TunnelEntrance + TunnelLength);
            if (m_observatory)
            {
                for (int i = 1; i <= 36; i++)
                    center.Add(new BezierKnot((float3)LocalExit(i)), TangentMode.AutoSmooth);
            }
            else center.Add(new BezierKnot((float3)extension), TangentMode.Linear);
            if (m_observatory && m_stationTile && m_stationRailMaterial)
            {
                BuildModelTrack(center);
                return;
            }
            float widthScale = m_observatory ? .6f : 1f;
            var vertices = new List<Vector3>();
            var rails = new List<int>();
            var sleepers = new List<int>();
            int count = Mathf.CeilToInt(center.GetLength() / .25f);
            for (int i = 0; i <= count; i++)
            {
                float t = i / (float)count;
                Vector3 pos = center.EvaluatePosition(t);
                var frame = Quaternion.LookRotation(center.EvaluateTangent(t), Vector3.up);
                for (int side = -1; side <= 1; side += 2)
                {
                    int index = vertices.Count;
                    AddSection(vertices, pos, frame, side * .93f * widthScale, .14f, .16f);
                    if (i > 0) Bridge(rails, index - 8, index);
                }
            }
            int ties = Mathf.CeilToInt(center.GetLength() / .82f);
            for (int i = 0; i <= ties; i++)
            {
                float t = i / (float)ties;
                Vector3 pos = center.EvaluatePosition(t);
                var frame = Quaternion.LookRotation(center.EvaluateTangent(t), Vector3.up);
                int index = vertices.Count;
                var basePos = pos - frame * Vector3.up * .16f;
                AddSection(vertices, basePos - frame * Vector3.forward * .11f, frame, 0f, 2.45f * widthScale, .14f);
                AddSection(vertices, basePos + frame * Vector3.forward * .11f, frame, 0f, 2.45f * widthScale, .14f);
                Bridge(sleepers, index, index + 4);
                sleepers.AddRange(new[]{index,index+2,index+1,index,index+3,index+2,
                    index+4,index+5,index+6,index+4,index+6,index+7});
            }
            m_trackMesh = new Mesh { name = "ターミナルの軌道", subMeshCount = 2 };
            m_trackMesh.SetVertices(vertices);
            m_trackMesh.SetTriangles(rails, 0);
            m_trackMesh.SetTriangles(sleepers, 1);
            m_trackMesh.RecalculateNormals();
            gameObject.AddComponent<MeshFilter>().sharedMesh = m_trackMesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[]{m_railMetal, m_sleeperWood};
        }

        // レール頭頂をワゴンの走行位置にそろえる。断面を連結して降り勾配の継ぎ目をふさぐ。
        private static void AddSection(List<Vector3> vertices, Vector3 pos, Quaternion frame,
            float x, float width, float height)
        {
            float left = x - width / 2f, right = x + width / 2f;
            vertices.Add(pos + frame * new Vector3(left, 0, 0));
            vertices.Add(pos + frame * new Vector3(left, -height, 0));
            vertices.Add(pos + frame * new Vector3(right, -height, 0));
            vertices.Add(pos + frame * new Vector3(right, 0, 0));
        }

        private static void Bridge(List<int> faces, int a, int b)
        {
            for (int j = 0; j < 4; j++)
            {
                int k = (j + 1) % 4;
                faces.Add(a+j); faces.Add(a+k); faces.Add(b+k);
                faces.Add(a+j); faces.Add(b+k); faces.Add(b+j);
            }
        }

        // 通常線と同じ RailStraight を幅60%で分割済み。帰還地点によって変わる軌道に沿わせる。
        private void BuildModelTrack(Spline center)
        {
            var bounds = m_stationTile.bounds;
            int tiles = Mathf.Max(1, Mathf.RoundToInt(center.GetLength() / bounds.size.z));
            var source = m_stationTile.vertices;
            var normals = m_stationTile.normals;
            var uv = m_stationTile.uv;
            var indices = m_stationTile.triangles;
            var positions = new Vector3[source.Length * tiles];
            var directions = new Vector3[positions.Length];
            var coords = new Vector2[positions.Length];
            var triangles = new int[indices.Length * tiles];
            var frames = new Dictionary<float, Pose>();
            for (int tile = 0; tile < tiles; tile++)
            {
                frames.Clear();
                int first = tile * source.Length;
                for (int i = 0; i < source.Length; i++)
                {
                    Vector3 point = source[i];
                    if (!frames.TryGetValue(point.z, out var pose))
                    {
                        float t = (tile + Mathf.InverseLerp(bounds.min.z, bounds.max.z, point.z)) / tiles;
                        center.Evaluate(t, out var position, out var tangent, out _);
                        pose = new Pose(position, Quaternion.LookRotation(tangent, Vector3.up));
                        frames.Add(point.z, pose);
                    }
                    // レール上面を元の走行高に合わせる。
                    point.y -= bounds.max.y;
                    point.z = 0f;
                    positions[first + i] = pose.position + pose.rotation * point;
                    directions[first + i] = pose.rotation * normals[i];
                    coords[first + i] = uv[i];
                }
                for (int i = 0; i < indices.Length; i++)
                    triangles[tile * indices.Length + i] = first + indices[i];
            }
            m_trackMesh = new Mesh { name = "帰還線とホームの軌道" };
            if (positions.Length > 65535) m_trackMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m_trackMesh.vertices = positions;
            m_trackMesh.normals = directions;
            m_trackMesh.uv = coords;
            m_trackMesh.triangles = triangles;
            m_trackMesh.RecalculateTangents();
            gameObject.AddComponent<MeshFilter>().sharedMesh = m_trackMesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial = m_stationRailMaterial;
        }

        private void OnDestroy()
        {
            if (m_stationVolume && m_stationVolume.HasInstantiatedProfile())
            {
                var profile = m_stationVolume.profile;
                foreach (var component in profile.components) Destroy(component);
                Destroy(profile);
            }
            if (m_trackMesh) Destroy(m_trackMesh);
            if (m_gateMaterial) Destroy(m_gateMaterial);
            if (m_starMaterial) Destroy(m_starMaterial);
            if (m_beamMaterial) Destroy(m_beamMaterial);
            if (m_channelMaterial) Destroy(m_channelMaterial);
        }
    }
}
