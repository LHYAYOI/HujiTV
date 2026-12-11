using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>通過中だけベッドの下降を制限し、台車と乗客の上に狭い隙間を保つ。</summary>
    public sealed class BedroomBedClearance : MonoBehaviour
    {
        [SerializeField] private Transform m_bed;
        [SerializeField] private CartController m_cart;
        [SerializeField] private BedroomLiftAura m_bedAura;
        [SerializeField, Min(0f)] private float m_clearance = .22f;
        private Renderer[] m_bedMeshes;
        private Renderer[] m_wagonMeshes;
        private bool m_passing;
        private bool m_underBed;

        private void Start()
        {
            m_bedMeshes = m_bed.GetComponentsInChildren<MeshRenderer>();
            m_wagonMeshes = m_cart.GetComponentsInChildren<MeshRenderer>();
        }

        public void BeginPass() => m_passing = true;

        private void LateUpdate()
        {
            if (!m_passing || m_bedMeshes.Length == 0) return;
            Bounds bed = m_bedMeshes[0].bounds;
            foreach (var mesh in m_bedMeshes) bed.Encapsulate(mesh.bounds);
            Bounds wagon = new Bounds(m_cart.transform.position, new Vector3(.9f, .8f, 1.6f));
            foreach (var mesh in m_wagonMeshes)
                if (mesh.enabled && mesh.gameObject.activeInHierarchy) wagon.Encapsulate(mesh.bounds);
            var camera = Camera.main;
            if (camera) wagon.Encapsulate(camera.transform.position);

            // 手前から連続的に隙間を作り、後端が抜けるまで元の昇降に下限を設ける。
            float dx = Mathf.Max(0f, Mathf.Max(bed.min.x - wagon.max.x, wagon.min.x - bed.max.x));
            float dz = Mathf.Max(0f, Mathf.Max(bed.min.z - wagon.max.z, wagon.min.z - bed.max.z));
            float weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Max(dx, dz) / .65f);
            if (dx == 0f && dz == 0f) m_underBed = true;
            if (m_underBed && weight == 0f)
            {
                m_bedAura.Hide();
                m_passing = false;
                return;
            }
            float lift = Mathf.Max(0f, wagon.max.y + m_clearance - bed.min.y);
            m_bed.position += Vector3.up * (lift * weight);
        }
    }
}
