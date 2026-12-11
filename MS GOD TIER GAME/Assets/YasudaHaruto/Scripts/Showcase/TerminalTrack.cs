using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    /// <summary>駅モデルの座標で定義した同じ軌道を、乗車用スプラインと左右のレールに使う。</summary>
    public sealed class TerminalTrack : MonoBehaviour
    {
        [SerializeField] private Material m_railMetal;
        [SerializeField] private Material m_sleeperWood;
        // ホームの開放端から溝（底面 y=-2.84）に入り、正面の円形ゲートを見ながら停車する。
        private static readonly Vector3[] Stops =
        {
            new(.01f, -2.53f, -14.3f), new(.01f, -2.53f, -10f), new(.01f, -2.53f, -5f)
        };
        private Mesh m_trackMesh;
        public Vector3 Berth => transform.TransformPoint(Stops[Stops.Length - 1]);

        public void DockAt(Vector3 mouth, Vector3 heading)
        {
            transform.rotation = Quaternion.LookRotation(heading, Vector3.up);
            transform.position += mouth - transform.TransformPoint(Stops[0]);
        }

        public void AppendTo(Spline route)
        {
            foreach (var point in Stops)
                route.Add(new BezierKnot((float3)transform.TransformPoint(point)), TangentMode.AutoSmooth);
        }

        private void Awake()
        {
            var center = new Spline();
            foreach (var point in Stops) center.Add(new BezierKnot((float3)point), TangentMode.AutoSmooth);
            // 停車したワゴンの前にも軌道が続いて見えるようにする。
            center.Add(new BezierKnot(new float3(.01f, -2.53f, 3.6f)), TangentMode.Linear);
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
                    AddSection(vertices, pos, frame, side * .93f, .14f, .16f);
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
                AddSection(vertices, basePos - frame * Vector3.forward * .11f, frame, 0f, 2.45f, .14f);
                AddSection(vertices, basePos + frame * Vector3.forward * .11f, frame, 0f, 2.45f, .14f);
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

        private void OnDestroy() { if (m_trackMesh) Destroy(m_trackMesh); }
    }
}
