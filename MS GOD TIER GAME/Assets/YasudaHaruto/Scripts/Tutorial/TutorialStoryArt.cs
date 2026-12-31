using UnityEngine;

namespace YasudaHaruto.Tutorial
{
    /// <summary>絵本の挿絵と練習中の案内を配置する。入力や進行状態は PracticeRoom が管理する。</summary>
    public sealed class TutorialStoryArt : MonoBehaviour
    {
        private PracticeRoom m_room;
        private Material m_paper, m_bed, m_sky;
        private GameObject m_skyObject;
        private MaterialPropertyBlock m_block;

        private static Texture2D Picture(string name) => Resources.Load<Texture2D>("TutorialArt/" + name);

        public void Install(CaveStory story)
        {
            m_block = new MaterialPropertyBlock();
            m_room = GetComponentInParent<PracticeRoom>();
            if (!m_room) m_room = transform.root.GetComponentInChildren<PracticeRoom>(true);
            var shader = Shader.Find("YasudaHaruto/Tutorial/StoryPaper");
            if (!shader) return;
            m_paper = new Material(shader);
            m_bed = new Material(m_paper);
            foreach (var bed in story.Beds)
            {
                if (!bed) continue;
                var center = bed.TransformPoint(Vector3.right * .35f);
                foreach (var r in bed.GetComponentsInChildren<Renderer>(true))
                    if (!r.GetComponentInParent<ParticleSystem>() && r.transform.name != "Sleep ZZZ")
                        r.enabled = false;
                var surface = BedSurface(bed, Picture("Bed"));
                surface.GetPropertyBlock(m_block);
                m_block.SetVector("_BedOpening", new Vector4(center.x, center.y, center.z, story.HoleRadius));
                surface.SetPropertyBlock(m_block);
            }

            if (story.Vase)
            {
                foreach (var r in story.Vase.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                var vase = Quad(story.Vase, "Painted vase", Picture("Vase"), new Vector2(2.8f, 2.05f));
                vase.transform.localPosition = new Vector3(0, .3f, -.25f);
            }
            DecorateArch(story.Entrance);
            DecorateArch(story.ExitArch);

            foreach (var lane in new[] { m_room ? m_room.Left : null, m_room ? m_room.Right : null })
            {
                if (!lane || !lane.Target) continue;
                var frame = Quad(lane.Target, "Gilded frame", Picture("Frame"), new Vector2(2.45f, 2.45f));
                // Face の中心と同じ平面付近に置き、斜めから見た際の視差を抑える。
                // 挿絵の透明な内周の中心を的の中心に合わせる。
                frame.transform.localPosition = new Vector3(0, -.0063f, -.055f);
                // 的の表示状態と一緒に有効・無効になる。
            }

            var skyShader = Shader.Find("YasudaHaruto/Tutorial/Midnight");
            if (skyShader)
            {
                m_sky = new Material(skyShader);
                m_skyObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                m_skyObject.name = "Tutorial night sky";
                m_skyObject.layer = 30;
                m_skyObject.transform.localScale = Vector3.one * 28;
                Destroy(m_skyObject.GetComponent<Collider>());
                m_skyObject.GetComponent<Renderer>().sharedMaterial = m_sky;
            }
        }

        private MeshRenderer Quad(Transform parent, string name, Texture2D texture, Vector2 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.layer = 30;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(size.x, size.y, 1);
            var r = go.GetComponent<MeshRenderer>();
            var mat = new Material(m_paper);
            mat.mainTexture = texture;
            r.sharedMaterial = mat;
            return r;
        }

        private MeshRenderer BedSurface(Transform bed, Texture2D texture)
        {
            var go = new GameObject("Painted quilt", typeof(MeshFilter), typeof(MeshRenderer));
            go.layer = 30;
            go.transform.SetParent(bed, false);
            var mesh = new Mesh { name = "Quilt surface" };
            mesh.vertices = new[] { new Vector3(-2.15f,.98f,-1.2f), new Vector3(-2.15f,.98f,1.2f),
                new Vector3(2.15f,.98f,1.2f), new Vector3(2.15f,.98f,-1.2f) };
            mesh.uv = new[] { new Vector2(0,1), new Vector2(1,1), new Vector2(1,0), new Vector2(0,0) };
            mesh.triangles = new[] { 0,1,2,0,2,3 };
            mesh.RecalculateBounds();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mat = new Material(m_bed);
            mat.mainTexture = texture;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return r;
        }

        private void DecorateArch(Transform arch)
        {
            if (!arch) return;
            var parts = arch.GetComponentsInChildren<Renderer>(true);
            if (parts.Length == 0) return;
            Bounds bounds = parts[0].bounds;
            foreach (var r in parts) bounds.Encapsulate(r.bounds);
            foreach (var r in parts) r.enabled = false;
            var picture = Quad(arch, "Illustrated book arch", Picture("Arch"),
                new Vector2(bounds.size.x * 1.14f, bounds.size.y * 1.12f));
            picture.transform.position = bounds.center + Vector3.back * .25f;
        }

        private void LateUpdate()
        {
            if (!m_room || !m_room.View) return;
            var eye = m_room.View.transform;
            if (m_skyObject) m_skyObject.transform.position = eye.position;

        }

        private void OnDestroy()
        {
            if (m_skyObject) Destroy(m_skyObject);
            if (m_sky) Destroy(m_sky);
            if (m_paper) Destroy(m_paper);
            if (m_bed) Destroy(m_bed);
        }
    }
}
