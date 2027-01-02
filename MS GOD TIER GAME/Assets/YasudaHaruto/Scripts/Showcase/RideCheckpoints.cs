using Unity.Cinemachine;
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
        [SerializeField] private Texture2D m_titleLogo;
        [SerializeField] private Texture2D m_departArt;
        [SerializeField] private Texture2D m_spiralArt;
        [Tooltip("タイトルで V を押すとループ再生、もう一度 V または Esc で停止")]
        [SerializeField] private UnityEngine.Video.VideoClip m_digestClip;
        internal UnityEngine.Video.VideoClip DigestClip => m_digestClip;
        [SerializeField] private bool m_startAtTitle = true;
        [Tooltip("宇宙のターミナル、帰着トンネル、壁お化けの追加演出を使う")]
        [SerializeField] private bool m_useObservatoryPresentation;

        [Tooltip("タイトルとリザルトで共用するシーン配置済みの駅。旧シーンでは未指定。")]
        [SerializeField] private TerminalTrack m_station;
        internal TerminalTrack Station => m_station;
        [SerializeField] private Tutorial.PracticeRoom m_practice;
        internal Tutorial.PracticeRoom Practice => m_practice;
        [Tooltip("タイトル準備中に音声データだけ読み込む。再生とフェードは寝室の AreaBgmTrigger が担当。")]
        [SerializeField] private SoundData m_bedroomBgm;

        internal bool StartsAtTitle => m_startAtTitle && m_titleLogo && m_cart && m_bedroom;
        internal bool UseObservatoryPresentation => m_useObservatoryPresentation;
        [SerializeField] private BedroomWakeUpEntry m_wakeUp;
        [SerializeField] private SplineContainer m_bedroom;
        [SerializeField] private SplineController2 m_hall;
        [SerializeField] private AreaBgmTrigger m_hallEntryMusic;
        [SerializeField, Min(0f)] private float m_maestroLeadIn = 5f;
        [SerializeField] private BedroomEncounterMarker m_firstEncounter;
        [SerializeField] private BedroomBedClearance m_bedClearance;
        [SerializeField] private GimmickSplineStop m_catchBallStop;
        [SerializeField] private PageRewardBattle m_maestroSpawn;
        [SerializeField] private WallRoomBranch m_doors;
        [Tooltip("分岐・壁戦へ直接移動したときに適用する、指揮者戦終了時と同じフォグ設定")]
        [SerializeField] private GimmickSplineFogSetter m_maestroCompletionFog;

        [SerializeField, Range(0, .15f)] private float m_wagonLift;

        private void Awake()
        {
            // Editor では配置を見せ、実行時は出発・帰還の準備が整うまで消灯する。
            if (m_station) m_station.gameObject.SetActive(false);
            if (m_wagonLift > 0 && m_cart && m_cart.transform.Find("wagon") is Transform wagon)
                wagon.localPosition += Vector3.up * m_wagonLift;

            // 途中開始時は AreaBgmTrigger.Start より先に寝室の自動再生を止める。
            var flow = RideSceneFlow.Instance;
            if (!m_titleLogo || !flow || !(flow.PendingStop >= RideStop.Hall)) return;
            var bedroomMusic = m_bedroom.GetComponentInParent<AreaBgmTrigger>();
            if (bedroomMusic) bedroomMusic.enabled = false;
        }

        private void Start()
        {
            // 発表シーンの通常乗車カメラだけ目線を上げる。車体・当たり判定と専用カメラは動かさない。
            // 正面の本まで約37cm、縦画角60度で画面下の占有率が約32%から16%になる。
            if (m_titleLogo && CameraManager.Instance)
            {
                var view = CameraManager.Instance.GetCameraByName("FPSCamera").GetCamera();
                if (view)
                {
                    var seat = view.gameObject.AddComponent<CinemachineCameraOffset>();
                    seat.Offset = Vector3.up * (.069f + m_wagonLift * .5f);
                }
            }

            var flow = RideSceneFlow.Instance;
            if (flow && StartsAtTitle)
            {
                flow.SetStationArt(m_titleLogo, m_departArt, m_spiralArt);
                if (!flow.PendingStop.HasValue)
                {
                    // 進入時の初回デコードでワゴンを止めない。章移動時・読み込み済みの場合は何もしない。
                    var music = m_bedroomBgm ? m_bedroomBgm.m_clip : null;
                    if (music && music.loadState == AudioDataLoadState.Unloaded && !music.LoadAudioData())
                        Debug.LogWarning("寝室BGMの先読みに失敗したため、進入時に通常読み込みします。", this);
                    flow.Park(m_cart, m_bedroom, m_wakeUp);
                    return;
                }
            }
            if (!flow || !flow.PendingStop.HasValue) return;
            var stop = flow.PendingStop.Value;
            flow.ConsumeStop();
            if (m_titleLogo && stop >= RideStop.Hall)
            {
                // 廊下冒頭は寝室出口と同じ曲。大量出現直前は無音、指揮者戦は出現後の曲から始める。
                if (stop == RideStop.Hall && m_hallEntryMusic)
                    m_hallEntryMusic.TriggerBgm();
                else if (stop == RideStop.Maestro)
                {
                    var spawn = m_hall.GetComponentInChildren<HallwaySimultaneousSpawnTrigger>(true);
                    if (spawn && spawn.TryGetComponent(out AreaBgmTrigger music)) music.TriggerBgm();
                    else Debug.LogWarning("廊下のBGMトリガーが見つかりません。", this);
                }
                else if (stop != RideStop.Result && AudioManager.Instance) AudioManager.Instance.StopBGMFadeOut(1.5f);
            }
            var server = BookNetworkServer.Instance;
            if (server && (flow.StartsNewSession || !server.IsGameStarted)) server.BeginNewRide();
            CameraManager.Instance.SwitchCamera("FPSCamera");
            switch (stop)
            {
                case RideStop.Bedroom:
                    Place(m_bedroom, 0f);
                    break;
                case RideStop.Voices:
                    // 「…話し声？」の Enter は寝室の12.5m。暗転が明けてから通過する。
                    Place(m_bedroom, 10f);
                    break;
                case RideStop.CatchBall:
                    // 距離で検出する1戦目マーカーは通過済み。2戦目の出現と注視は通常進行に任せる。
                    m_firstEncounter.enabled = false;
                    // 遮蔽物を抜けた注視範囲の内側から開始し、停止・照準は通常のマーカーに任せる。
                    Place(m_bedroom, m_catchBallStop.GimmickPoint - .8f);
                    m_bedClearance.BeginPass();
                    break;
                case RideStop.Hall:
                case RideStop.HallCrowd:
                    var crowd = m_hall.GetComponentInChildren<HallwaySimultaneousSpawnTrigger>(true);
                    Place(m_hall.Spline, stop == RideStop.HallCrowd && crowd ? crowd.GimmickPoint - 3f : 0f);
                    if (crowd) crowd.StartPrewarm();
                    break;
                case RideStop.Maestro:
                    Place(m_hall.Spline, m_maestroSpawn.GimmickPoint - m_maestroLeadIn);
                    break;
                case RideStop.Doors:
                case RideStop.Wall:
                    // 戦闘完了通知を経由しないため、分岐を描画する前に霧だけを終了時の濃度にする。
                    if (m_maestroCompletionFog) m_maestroCompletionFog.SetDensity(null, 1f);
                    Place(m_doors.Spline, 0f);
                    if (stop == RideStop.Wall) m_doors.SetRoute(1);
                    break;
                case RideStop.WallReturned:
                    m_doors.BeginWallReturn();
                    break;
                case RideStop.Spider:
                    if (m_maestroCompletionFog) m_maestroCompletionFog.SetDensity(null, 1f);
                    m_doors.PlaceAtSpiderRoom(m_cart);
                    break;
                case RideStop.Portrait:
                    if (m_maestroCompletionFog) m_maestroCompletionFog.SetDensity(null, 1f);
                    PlaceAtPortrait();
                    break;
                case RideStop.Boss:
                    if (m_maestroCompletionFog) m_maestroCompletionFog.SetDensity(null, 1f);
                    PlaceAtPreBoss();
                    break;
                case RideStop.Result:
                    var result = gameObject.AddComponent<GuideReturnRide>();
                    if (m_titleLogo) result.BeginResultPreview(m_cart);
                    else
                    {
                        m_doors.PlaceAtWallExit(m_cart);
                        result.BeginTerminalReturn(m_cart);
                    }
                    break;
            }
        }

        private void PlaceAtPortrait()
        {
            var spiral = ActivateSpiralEncounter("肖像画戦");
            if (spiral) spiral.JumpToPortrait();
        }

        private void PlaceAtPreBoss()
        {
            var spiral = ActivateSpiralEncounter("ボス戦");
            if (spiral) spiral.JumpToPreBoss();
        }

        private SpiralStealthEncounter ActivateSpiralEncounter(string label)
        {
            var spiral = FindFirstObjectByType<SpiralStealthEncounter>(FindObjectsInactive.Include);
            if (!spiral)
            {
                Debug.LogError($"{label}用の螺旋階段（SpiralStealthEncounter）が見つかりません。", this);
                return null;
            }

            for (Transform current = spiral.transform; current != null; current = current.parent)
            {
                if (!current.gameObject.activeSelf)
                {
                    current.gameObject.SetActive(true);
                }
            }

            return spiral;
        }

        private void Place(SplineContainer rail, float offset)
        {
            m_cart.SetSpline(rail, Mathf.Max(0, offset), false, true);
            m_cart.SetSpeed(2f);
        }
    }
}
