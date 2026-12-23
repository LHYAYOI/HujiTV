using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto.RollerCoaster
{
    public sealed class RollerCoasterStageEntry : MonoBehaviour
    {
        [SerializeField] private RollerCoasterTrialRide m_ride;
        [SerializeField] private Transform m_landingRoom;
        [SerializeField] private SplineController2 m_landingTrack;
        [SerializeField] private GameObject m_ridePresentation;
        [SerializeField] private bool m_seamlessEntry;
        [SerializeField, Tooltip("踊り場の走行区間に重なる、別の部屋の背景物")]
        private GameObject[] m_overlappingScenery;
        private readonly List<GameObject> m_hiddenScenery = new List<GameObject>();
        private bool m_onLandingRoute;

        [Header("蜘蛛の部屋への出口")]
        [SerializeField, Tooltip("踊り場の子に置いた出口。配置済みの場合はシーン上の位置と向きをそのまま使う。")]
        private SplineContainer m_exitTunnel;
        [Header("出口が未配置のシーン用")]
        [SerializeField] private SplineContainer m_exitTunnelPrefab;
        [SerializeField] private Vector3 m_exitSocketLocal;
        [Header("出口の走行設定")]
        [SerializeField, Min(0f)] private float m_rejoinDistance = 44f;
        [SerializeField, Min(.1f)] private float m_exitSpeed = 2.4f;
        private RollerCoasterExitMouth m_exitMouth;
        private Light m_transferSun;
        private Quaternion m_originalSunRotation;

        // 出口区間は元コースと方角が異なる。板に触れたフレームで主光も同じだけ回し、
        // 停車中は光を動かさず、残りの板を通過する距離を使って元の向きへ戻す。
        private IEnumerator MatchExitLighting(CartController cart, Quaternion transferRotation)
        {
            var sun = RenderSettings.sun;
            if (sun == null || !sun.isActiveAndEnabled)
                yield break;

            m_transferSun = sun;
            m_originalSunRotation = sun.transform.rotation;
            var matchedRotation = transferRotation * m_originalSunRotation;
            float startDistance = cart.SplineOffset;
            const float blendDistance = 20f;
            while (m_transferSun != null && cart.SplineOffset < startDistance + blendDistance)
            {
                float progress = Mathf.Clamp01((cart.SplineOffset - startDistance) / blendDistance);
                sun.transform.rotation = Quaternion.Slerp(matchedRotation, m_originalSunRotation,
                    Mathf.SmoothStep(0f, 1f, progress));
                yield return null;
            }
            RestoreSun();
        }

        private void RestoreSun()
        {
            if (m_transferSun != null)
                m_transferSun.transform.rotation = m_originalSunRotation;
            m_transferSun = null;
        }

        private void LateUpdate()
        {
            if (m_overlappingScenery == null || m_overlappingScenery.Length == 0) return;
            var spline = m_ride.Cart.CurrentSpline;
            bool onRoute = m_landingTrack.gameObject.activeInHierarchy && spline &&
                spline.transform.IsChildOf(m_landingRoom);
            if (onRoute == m_onLandingRoute) return;
            if (!onRoute) { RestoreScenery(); return; }
            m_onLandingRoute = true;
            foreach (var scenery in m_overlappingScenery)
            {
                if (!scenery || !scenery.activeSelf) continue;
                m_hiddenScenery.Add(scenery);
                scenery.SetActive(false);
            }
        }

        private void RestoreScenery()
        {
            foreach (var scenery in m_hiddenScenery)
                if (scenery) scenery.SetActive(true);
            m_hiddenScenery.Clear();
            m_onLandingRoute = false;
        }

        private void OnDisable()
        {
            RestoreScenery();
            RestoreSun();
        }

        private void Awake()
        {
            // Route selection moves the entire landing, including the mouth door and its exit track.
            if (m_landingRoom != null)
                transform.SetParent(m_landingRoom, true);

            // 旧シーンだけ、分岐で動く踊り場の下に出口を補う。
            if (m_exitTunnel == null && m_exitTunnelPrefab != null && m_landingRoom != null)
            {
                m_exitTunnel = Instantiate(m_exitTunnelPrefab, m_landingRoom, false);
                m_exitTunnel.transform.localPosition = m_exitSocketLocal;
            }

            if (m_exitTunnel != null)
                m_exitMouth = m_exitTunnel.GetComponentInChildren<RollerCoasterExitMouth>(true);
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
            var story = m_ride.GetComponent<RollerCoasterStoryboard>();
            if (passengers != null && story != null)
                passengers.Configure(story);
            m_ride.PrepareStageRide();
            m_ride.gameObject.SetActive(true);
            m_ride.StartRide();
            if (m_exitTunnel != null && m_landingTrack != null && story != null)
                StartCoroutine(ReturnThroughWall(cart, story));
        }

        private IEnumerator ReturnThroughWall(CartController cart, RollerCoasterStoryboard story)
        {
            if (m_exitMouth) m_exitMouth.ResetClosed();
            var boards = m_ride.GetComponent<RollerCoasterBreakthroughSequence>();
            var route = m_ride.Course.Spline;
            route.Evaluate(0, 1f, out var end, out var forward, out var up);
            m_exitTunnel.Evaluate(0, 0f, out var socket, out var exitForward, out var exitUp);
            // 走行終点の座標系を、蜘蛛の部屋につながるトンネル入口へ重ねる。
            var source = Matrix4x4.TRS(end, Quaternion.LookRotation(forward, up), Vector3.one);
            var destination = Matrix4x4.TRS(socket, Quaternion.LookRotation(exitForward, exitUp), Vector3.one);
            var transfer = destination * source.inverse;
            var copies = boards.CopyBoards(transfer, m_exitTunnel.transform);

            // 最初の板が視界を占める接触フレームで移る。破壊は同じフレームのLateUpdateで一度だけ実行。
            float firstBoard = 0f;
            foreach (var board in copies)
                firstBoard = Mathf.Max(firstBoard, board.MetersBeforeEdge);
            float crossing = story.Markers[10] - (firstBoard + RollerCoasterBreakthroughSequence.ContactLead) / story.Length;
            while (m_ride.Progress < crossing)
                yield return null;
            boards.UseExitBoards(copies);
            m_ride.TransferStageRide(transfer);

            StartCoroutine(MatchExitLighting(cart, transfer.rotation));

            // 破片・落下・着地後の再発進は、引き続き元の走行時計で更新する。
            while (story.LandingRecovery < 1f)
                yield return null;
            if (m_exitMouth) m_exitMouth.BeginOpening(cart.transform);
            while (m_ride.StageEndOvershoot < 0f)
                yield return null;
            float exitOffset = m_ride.StageEndOvershoot;
            m_ride.gameObject.SetActive(false);
            cart.SetSpline(m_exitTunnel, exitOffset, false, true);
            cart.SetSpeed(m_exitSpeed);
            foreach (var copy in copies)
                Destroy(copy.Root.gameObject);
            // 出口線は蜘蛛の停止・注視トリガーの横を通り、その先で扉への経路に接続する。
            float length = m_exitTunnel.CalculateLength();
            while (cart.SplineOffset < length)
                yield return null;
            cart.SetSpline(m_landingTrack.Spline, m_rejoinDistance + cart.SplineOffset - length,
                m_landingTrack.LoopFlag, true);
        }
    }
}
