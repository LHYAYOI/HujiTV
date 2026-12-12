using UnityEngine;
using UnityEngine.Splines;
using YasudaHaruto.WallRoom;

namespace YasudaHaruto
{
    /// <summary>新しいGameScene上で通常のスポーン・停車トリガーの手前に入る。古い戦闘のコルーチンは持ち越さない。</summary>
    [DefaultExecutionOrder(50)]
    public sealed class RideCheckpoints : MonoBehaviour
    {
        [SerializeField] private CartController m_cart;
        [SerializeField] private SplineContainer m_bedroom;
        [SerializeField] private SplineController2 m_hall;
        [SerializeField] private BedroomEncounterMarker m_firstEncounter;
        [SerializeField] private BedroomBedClearance m_bedClearance;
        [SerializeField] private GimmickSplineStop m_catchBallStop;
        [SerializeField] private PageRewardBattle m_maestroSpawn;
        [SerializeField] private WallRoomBranch m_doors;

        private void Start()
        {
            var flow = RideSceneFlow.Instance;
            if (!flow || !flow.PendingStop.HasValue) return;
            var stop = flow.PendingStop.Value;
            flow.ConsumeStop();
            var server = BookNetworkServer.Instance;
            if (server && (flow.StartsNewSession || !server.IsGameStarted)) server.BeginNewRide();
            CameraManager.Instance.SwitchCamera("FPSCamera");
            switch (stop)
            {
                case RideStop.Bedroom:
                    Place(m_bedroom, 0f);
                    break;
                case RideStop.CatchBall:
                    // 距離で検出する1戦目マーカーは通過済み。2戦目の出現と注視は通常進行に任せる。
                    m_firstEncounter.enabled = false;
                    // 遮蔽物を抜けた注視範囲の内側から開始し、停止・照準は通常のマーカーに任せる。
                    Place(m_bedroom, m_catchBallStop.GimmickPoint - .8f);
                    m_bedClearance.BeginPass();
                    break;
                case RideStop.Maestro:
                    Place(m_hall.Spline, m_maestroSpawn.GimmickPoint - 5f);
                    break;
                case RideStop.Doors:
                case RideStop.Wall:
                    Place(m_doors.Spline, 0f);
                    if (stop == RideStop.Wall) m_doors.SetRoute(1);
                    break;
                case RideStop.Result:
                    m_doors.PlaceAtWallExit(m_cart);
                    gameObject.AddComponent<GuideReturnRide>().BeginTerminalReturn(m_cart);
                    break;
            }
        }

        private void Place(SplineContainer rail, float offset)
        {
            m_cart.SetSpline(rail, Mathf.Max(0, offset), false, true);
            m_cart.SetSpeed(2f);
        }
    }
}
