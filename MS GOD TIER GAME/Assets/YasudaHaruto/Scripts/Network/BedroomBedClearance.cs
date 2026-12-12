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
        public bool HasCleared { get; private set; }
        private Vector3 m_passDirection;
        private float m_farEdge;
        public Vector3 FloorCenter { get; private set; }

        // 通過判定面は持ち上げる前に固定する。ベッドの揺れで通過時刻が変わらない。
        public void WatchPass(Transform exit)
        {
            Bounds bed = new Bounds(m_bed.position, Vector3.zero);
            if (m_bedMeshes.Length > 0)
            {
                bed = m_bedMeshes[0].bounds;
                foreach (var mesh in m_bedMeshes) bed.Encapsulate(mesh.bounds);
            }
            FloorCenter = new Vector3(bed.center.x, bed.min.y, bed.center.z);
            m_passDirection = Vector3.ProjectOnPlane(exit.position - FloorCenter, Vector3.up).normalized;
            m_farEdge = Vector3.Dot(bed.center, m_passDirection) + Radius(bed);
            m_underBed = HasCleared = false;
            BeginPass();
        }

        private float Radius(Bounds bounds) => Mathf.Abs(m_passDirection.x) * bounds.extents.x
            + Mathf.Abs(m_passDirection.z) * bounds.extents.z;

        public bool Passed(Vector3 center, float rear) =>
            Vector3.Dot(center, m_passDirection) - rear >= m_farEdge;

        private void Start()
        {
            m_bedMeshes = m_bed.GetComponentsInChildren<MeshRenderer>();
            m_wagonMeshes = m_cart.GetComponentsInChildren<MeshRenderer>();
        }

        public void BeginPass() => m_passing = true;

        private void LateUpdate()
        {
            if (!m_passing) return;
            var camera = Camera.main;
            if (m_passDirection != Vector3.zero)
            {
                // 乗客が抜けた瞬間に反応する。後端の装飾や車両に追従する演出は含めない。
                HasCleared = Passed(m_cart.transform.position, 0f) &&
                    (!camera || Passed(camera.transform.position, 0f));
                m_passing = !HasCleared;
                return;
            }
            Bounds wagon = new Bounds(m_cart.transform.position, new Vector3(.9f, .8f, 1.6f));
            foreach (var mesh in m_wagonMeshes)
                if (mesh && mesh.enabled && mesh.gameObject.activeInHierarchy) wagon.Encapsulate(mesh.bounds);
            if (camera) wagon.Encapsulate(camera.transform.position);
            if (m_bedMeshes.Length == 0) return;
            Bounds bed = m_bedMeshes[0].bounds;
            foreach (var mesh in m_bedMeshes) bed.Encapsulate(mesh.bounds);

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
