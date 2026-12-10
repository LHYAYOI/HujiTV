using UnityEditor;
using UnityEngine;

namespace YasudaHaruto.Editor
{
    // Ojisan uses one skinned mesh. Its third material contains both pupils.
    internal sealed class StealthOjisanImporter : AssetPostprocessor
    {
        // Version the dedicated FBX through its importer userData so an eye
        // revision does not invalidate every other model in the project.
        public override uint GetVersion() => 2;

        private void OnPostprocessModel(GameObject model)
        {
            if (assetPath != "Assets/YasudaHaruto/Data/StealthOjisan.fbx") return;
            var mesh = model.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
            var pupils = new System.Collections.Generic.HashSet<int>(mesh.GetTriangles(2));
            var vertices = mesh.vertices;
            var centers = new Bounds[2];
            var found = new bool[2];
            foreach (int vertex in pupils)
            {
                Vector3 p = vertices[vertex];
                int eye = p.x < 0f ? 0 : 1;
                if (!found[eye]) centers[eye] = new Bounds(p, Vector3.zero);
                centers[eye].Encapsulate(p);
                found[eye] = true;
            }
            // With the frame upright, local -Y faces the rider. The source pupils
            // sit behind the painted surface and disappear behind it on side glances.
            float width = mesh.bounds.size.x;
            foreach (int vertex in pupils)
            {
                Vector3 p = vertices[vertex];
                Vector3 center = centers[p.x < 0f ? 0 : 1].center;
                p.x = center.x + (p.x - center.x) * 1.6f;
                p.z = center.z + (p.z - center.z) * 1.35f;
                p.y = mesh.bounds.min.y + (p.y - center.y);
                vertices[vertex] = p;
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            float travel = width * .028f;
            var offsets = new Vector3[mesh.vertexCount];
            foreach (int vertex in pupils) offsets[vertex] = Vector3.left * travel;
            mesh.AddBlendShapeFrame("GazeLeft", 100f, offsets, null, null);
            foreach (int vertex in pupils) offsets[vertex] = Vector3.right * travel;
            mesh.AddBlendShapeFrame("GazeRight", 100f, offsets, null, null);
            // Z is vertical on the framed portrait. Close the luminous eyes
            // towards their lower edge, leaving a thin slit in each socket.
            foreach (int vertex in pupils)
            {
                Vector3 p = vertices[vertex];
                Bounds eye = centers[p.x < 0f ? 0 : 1];
                offsets[vertex] = Vector3.forward * ((eye.center.z - eye.extents.z * .65f - p.z) * .96f)
                    + Vector3.up * (width * .035f);
            }
            mesh.AddBlendShapeFrame("EyesClosed", 100f, offsets, null, null);
        }
    }
}
