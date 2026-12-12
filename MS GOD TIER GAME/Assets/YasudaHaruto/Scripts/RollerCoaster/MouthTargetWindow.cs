using UnityEngine;

namespace YasudaHaruto
{
    // 部屋の表示と照準を分離し、踊り場の停車直前だけ口を狙えるようにする。
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(TargetableObject))]
    public sealed class MouthTargetWindow : MonoBehaviour
    {
        [SerializeField] private CartController m_cart;
        [SerializeField] private GimmickSplineStop m_stop;
        [SerializeField, Min(0f)] private float m_approachDistance = 2.7f;
        private TargetableObject m_target;
        private bool m_hit;

        private void Awake() => m_target = GetComponent<TargetableObject>();

        private void Update()
        {
            float remaining = m_stop.GimmickPoint - m_cart.SplineOffset;
            bool eligible = !m_hit && m_cart.CurrentSpline && m_cart.CurrentSpline == m_stop.Spline
                && remaining <= m_approachDistance && remaining >= -1f;
            if (m_target.IsTargetable() != eligible) m_target.SetTargetable(eligible);
        }

        public void OnMouthHit()
        {
            m_hit = true;
            m_target.SetTargetable(false);
        }

        private void OnDisable()
        {
            m_hit = false;
            if (m_target) m_target.SetTargetable(false);
        }
    }
}
