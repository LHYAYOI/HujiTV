using UnityEngine;

namespace YasudaHaruto.RollerCoaster
{
    public sealed class RollerCoasterStageEntry : MonoBehaviour
    {
        [SerializeField] private RollerCoasterTrialRide m_ride;
        [SerializeField] private Transform m_landingRoom;
        [SerializeField] private SplineController2 m_landingTrack;
        [SerializeField] private GameObject m_ridePresentation;
        [SerializeField] private bool m_seamlessEntry;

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
            var cart = hit.GetHitObjectComponent<CartController>();
            if (cart == null || m_ride == null || cart != m_ride.Cart || m_ride.gameObject.activeSelf)
                return;

            if (!m_seamlessEntry)
            {
                m_ridePresentation.SetActive(true);
                m_ride.gameObject.SetActive(true);
                return;
            }

            var course = m_ride.Course;
            if (course == null || course.Spline == null || course.Spline.Spline.Count < 2 || cart.Speed <= 0f)
            {
                Debug.LogError("コースター入口の走行方向と経路を確認してください。", this);
                return;
            }

            // 進入時のカメラと照明のまま、走行とコース上のギミックだけを開始する。
            var passengers = Resources.Load<RollerCoasterPassengers>("CoasterPassengers");
            if (passengers != null && m_ride.TryGetComponent<RollerCoasterStoryboard>(out var story))
                passengers.Configure(story);
            m_ride.PrepareStageRide();
            m_ride.gameObject.SetActive(true);
            m_ride.StartRide();
        }
    }
}
