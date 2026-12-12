using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YasudaHaruto
{
    /// <summary>対象メッシュに沿った紫の光膜。開始と終了は寝室の既存イベントから受け取る。</summary>
    public sealed class BedroomLiftAura : MonoBehaviour
    {
        [SerializeField] private Transform m_subject;
        [SerializeField] private Shader m_shader;
        private Material m_glow;
        private readonly List<Renderer> m_shells = new List<Renderer>();
        private float m_strength;
        private bool m_show;

        public void Show()
        {
            if (!m_glow)
            {
                m_glow = new Material(m_shader);
                m_glow.SetFloat("_Strength", 0f);
                foreach (var source in m_subject.GetComponentsInChildren<Renderer>())
                    AddShell(source);
            }
            m_show = true;
        }

        public void Hide() => m_show = false;

        private void AddShell(Renderer source)
        {
            if (!source.enabled) return;
            var skin = source as SkinnedMeshRenderer;
            var filter = source.GetComponent<MeshFilter>();
            Mesh mesh = skin ? skin.sharedMesh : filter ? filter.sharedMesh : null;
            if (!mesh || !(source is MeshRenderer || skin)) return;
            var shell = new GameObject("Lift aura");
            shell.transform.SetParent(source.transform, false);
            Renderer renderer;
            if (skin)
            {
                var copy = shell.AddComponent<SkinnedMeshRenderer>();
                copy.sharedMesh = mesh;
                copy.bones = skin.bones;
                copy.rootBone = skin.rootBone;
                copy.localBounds = skin.localBounds;
                renderer = copy;
            }
            else
            {
                shell.AddComponent<MeshFilter>().sharedMesh = mesh;
                renderer = shell.AddComponent<MeshRenderer>();
            }
            var materials = new Material[mesh.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = m_glow;
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            m_shells.Add(renderer);
        }

        private void Update()
        {
            if (!m_glow) return;
            m_strength = Mathf.MoveTowards(m_strength, m_show ? 1f : 0f, Time.deltaTime * 3f);
            m_glow.SetFloat("_Strength", m_strength);
            foreach (var shell in m_shells) shell.enabled = m_strength > 0f;
        }

        private void OnDestroy()
        {
            foreach (var shell in m_shells) if (shell) Destroy(shell.gameObject);
            if (m_glow) Destroy(m_glow);
        }
    }
}
