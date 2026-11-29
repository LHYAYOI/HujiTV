using UnityEngine;

namespace YasudaHaruto.RollerCoaster
{
    public sealed class RollerCoasterStageEntry : MonoBehaviour
    {
        [SerializeField] private RollerCoasterTrialRide m_ride;
        [SerializeField] private Transform m_landingRoom;
        [SerializeField] private SplineController2 m_landingTrack;
        [SerializeField] private GameObject m_ridePresentation;

        private void Awake()
        {
            // Route selection moves the entire landing, including the mouth door and its exit track.
            if (m_landingRoom != null)
                transform.SetParent(m_landingRoom, true);
        }

        public void EnterLanding(HitData hit)
        {
            var cart = hit.GetHitObjectComponent<CartController>();
            if (cart != null && cart == m_ride.Cart)
                cart.SetSpline(m_landingTrack.Spline, 0f, m_landingTrack.LoopFlag);
        }

        public void Enter(HitData hit)
        {
            var stageCart = hit.GetHitObjectComponent<CartController>();
            if (stageCart == null || m_ride == null || stageCart != m_ride.Cart || m_ride.gameObject.activeSelf)
                return;

            m_ridePresentation.SetActive(true);
            m_ride.gameObject.SetActive(true);
        }
    }
}
