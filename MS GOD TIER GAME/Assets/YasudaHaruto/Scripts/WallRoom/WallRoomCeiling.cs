using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YasudaHaruto.WallRoom
{
    /// <summary>通路の外側に暗い裏板を一枚のメッシュで張り、直線と角の天井の隙間を隠す。</summary>
    internal static class WallRoomCeiling
    {
        public static Mesh Cover(Transform room)
        {
            var hall = room.Find("Straight hallway");
            if (!hall) return null;
            var first = hall.Find("straight 1");
            if (!first || !first.TryGetComponent<MeshRenderer>(out var renderer)) return null;

            var obj = new GameObject("Ceiling backing", typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(hall, false);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();

            // Straight の本来の天井は高さ約5.23m。裏板は数cm上に置き、普段は室内から見えない。
            AddPanel(-18.5f, 2.96f, -2.95f, 2.8f);
            AddPanel(-2.95f, 2.96f, 2.8f, 28.25f);
            AddPanel(-2.95f, 13.35f, 28.25f, 34.15f);
            AddPanel(7.45f, 13.35f, 34.15f, 44.55f);
            var mesh = new Mesh { name = "Wax corridor roof" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            var lid = obj.GetComponent<MeshRenderer>();
            lid.sharedMaterial = renderer.sharedMaterial;
            lid.shadowCastingMode = ShadowCastingMode.TwoSided;
            var color = new MaterialPropertyBlock();
            color.SetColor("_BaseColor", new Color(.035f, .018f, .03f));
            color.SetColor("_EmissionColor", Color.black);
            lid.SetPropertyBlock(color);
            return mesh;

            void AddPanel(float left, float right, float start, float end)
            {
                const float top = 5.29f;
                int a = vertices.Count;
                vertices.Add(new Vector3(left, top, start));
                vertices.Add(new Vector3(right, top, start));
                vertices.Add(new Vector3(right, top, end));
                vertices.Add(new Vector3(left, top, end));
                triangles.AddRange(new[] { a, a + 1, a + 2, a, a + 2, a + 3 });
            }
        }
    }
}
