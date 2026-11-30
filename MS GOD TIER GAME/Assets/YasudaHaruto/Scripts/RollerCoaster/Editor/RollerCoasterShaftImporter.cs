using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace YasudaHaruto.RollerCoaster.Editor
{
    [ScriptedImporter(4, "coastershaft")]
    public sealed class RollerCoasterShaftImporter : ScriptedImporter
    {
        [Serializable]
        private class Settings
        {
            public string SourceGuid;
            public int FirstWallVertex;
            public float Diameter;
        }

        public override void OnImportAsset(AssetImportContext context)
        {
            var settings = JsonUtility.FromJson<Settings>(File.ReadAllText(context.assetPath));
            string path = AssetDatabase.GUIDToAssetPath(settings.SourceGuid);
            context.DependsOnSourceAsset(path);
            var source = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var vertices = new List<Vector3>(source.vertexCount + 1024);
            var uv = new List<Vector2>(vertices.Capacity);
            source.GetVertices(vertices);
            source.GetUVs(0, uv);

            int first = settings.FirstWallVertex;
            if (source.subMeshCount != 1 || first < 0 || first + 48 > vertices.Count ||
                vertices[first + 1].y - vertices[first].y < 12 ||
                Mathf.Abs(Vector3.Distance(vertices[first], vertices[first + 4]) - 6f) > .01f)
                throw new InvalidDataException("The source enclosure shaft topology has changed.");

            // The original builder emits four shell quads followed by eight doorway surrounds.
            // Leave every triangle of the approach, the landing and the rest of the course in place.
            var triangles = new List<int>();
            source.GetTriangles(triangles, 0);
            if (triangles.RemoveAll(i => i >= first && i < first + 48) != 12 * 6)
                throw new InvalidDataException("Unexpected shaft triangle count.");

            Vector3 right = (vertices[first + 4] - vertices[first]).normalized;
            Vector3 forward = Vector3.Cross(right, Vector3.up);
            Vector3 center = (vertices[first] + vertices[first + 6]) * .5f;
            float radius = settings.Diameter * .5f;
            float halfPort = Vector3.Distance(vertices[first + 18], vertices[first + 19]) * .5f;
            if (radius <= halfPort)
                throw new InvalidDataException("Fall chamber must be wider than the tunnel.");

            // Sample both semicircles at matching X positions. Insert the exact left and right
            // jambs, so the unmodified rectangular tunnels meet real edges on the round wall.
            var angles = new SortedSet<float>();
            for (int i = 0; i <= 32; i++)
                angles.Add(Mathf.PI * (i / 32f - .5f));
            float jambAngle = Mathf.Asin(halfPort / radius);
            angles.Add(-jambAngle);
            angles.Add(jambAngle);
            float[] columns = new float[angles.Count];
            angles.CopyTo(columns);

            Vector3 entryBottom = (vertices[first + 18] + vertices[first + 19]) * .5f;
            Vector3 entryTop = (vertices[first + 28] + vertices[first + 29]) * .5f;
            Vector3 exitBottom = (vertices[first + 46] + vertices[first + 47]) * .5f;
            Vector3 exitTop = (vertices[first + 32] + vertices[first + 33]) * .5f;
            float floor = vertices[first].y;
            float roof = vertices[first + 1].y;
            float[] heights = { floor, exitBottom.y, exitTop.y, exitTop.y + 3f, entryBottom.y - 3f, entryBottom.y, roof };
            int last = columns.Length - 1;
            int[,] near = new int[heights.Length, columns.Length];
            int[,] far = new int[heights.Length, columns.Length];

            int Vertex(Vector3 position, Vector2 texture)
            {
                int index = vertices.Count;
                vertices.Add(position);
                uv.Add(texture);
                return index;
            }

            int WallVertex(int row, int column, bool entrance)
            {
                float angle = columns[column];
                float x = radius * Mathf.Sin(angle);
                float sign = entrance ? -1f : 1f;
                float z = sign * radius * Mathf.Cos(angle);
                float y = heights[row];
                Vector3 bottom = entrance ? entryBottom : exitBottom;
                Vector3 top = entrance ? entryTop : exitTop;
                Vector3 port = Vector3.Lerp(bottom, top, Mathf.InverseLerp(bottom.y, top.y, y));
                float blend = entrance ? Mathf.InverseLerp(entryBottom.y - 3f, entryBottom.y, y)
                    : 1f - Mathf.InverseLerp(exitTop.y, exitTop.y + 3f, y);
                float portZ = Vector3.Dot(port - center, forward);
                if (Mathf.Abs(angle) <= jambAngle)
                    z = Mathf.Lerp(z, portZ, blend);
                else
                {
                    float shoulder = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(halfPort, radius, Mathf.Abs(x)));
                    z += (portZ - sign * radius * Mathf.Cos(jambAngle)) * shoulder * blend;
                }
                Vector3 position = center + right * x + forward * z;
                position.y = y;
                return Vertex(position, new Vector2(radius * (entrance ? angle : Mathf.PI - angle), y - floor));
            }

            void Triangle(int a, int b, int c)
            {
                if (a != b && b != c && c != a)
                    triangles.AddRange(new[] { a, b, c });
            }
            void Quad(int a, int b, int c, int d)
            {
                Triangle(a, b, c);
                Triangle(a, c, d);
            }

            for (int row = 0; row < heights.Length; row++)
            {
                for (int col = 0; col <= last; col++)
                {
                    near[row, col] = WallVertex(row, col, true);
                    far[row, col] = WallVertex(row, col, false);
                    if (row == 0 || col == 0)
                        continue;
                    bool inDoor = columns[col - 1] >= -jambAngle && columns[col] <= jambAngle;
                    if (!(inDoor && row == heights.Length - 1))
                        Quad(near[row - 1, col - 1], near[row - 1, col], near[row, col], near[row, col - 1]);
                    if (!(inDoor && row == 2))
                        Quad(far[row - 1, col], far[row - 1, col - 1], far[row, col - 1], far[row, col]);
                }
            }

            // Separate planar UVs and normals on the caps. A strip avoids spanning either recess.
            void Cap(int row, bool ceiling)
            {
                int CapVertex(int index)
                {
                    Vector3 offset = vertices[index] - center;
                    return Vertex(vertices[index], new Vector2(Vector3.Dot(offset, right), Vector3.Dot(offset, forward)));
                }
                int n = CapVertex(near[row, 0]), f = n;
                for (int col = 1; col <= last; col++)
                {
                    int nextN = CapVertex(near[row, col]);
                    int nextF = col == last ? nextN : CapVertex(far[row, col]);
                    if (ceiling)
                        Quad(n, nextN, nextF, f);
                    else
                        Quad(n, f, nextF, nextN);
                    n = nextN;
                    f = nextF;
                }
            }
            Cap(0, false);
            Cap(heights.Length - 1, true);

            var mesh = new Mesh { name = "Game Stage Fall Chamber", indexFormat = source.indexFormat };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            context.AddObjectToAsset("Enclosure", mesh);
            context.SetMainObject(mesh);
        }
    }
}
