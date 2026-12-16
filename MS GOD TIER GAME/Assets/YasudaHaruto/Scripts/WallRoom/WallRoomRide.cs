using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto.WallRoom
{
    /// <summary>専用シーンの進入・停車・再発進。壁の段数や攻撃判定には関与しない。</summary>
    public sealed class WallRoomRide : MonoBehaviour
    {
        [SerializeField] private CartController m_cart;
        [SerializeField] private SplineContainer m_route;
        [SerializeField] private CameraManager m_camera;
        [SerializeField] private Transform m_doorLeaf;
        [SerializeField] private Transform m_otherDoorLeaf;
        [SerializeField, Min(.1f)] private float m_doorOpenDistance = 5f;
        [SerializeField, Min(0f)] private float m_stopDistance = 4f;
        [SerializeField, Min(.1f)] private float m_speed = 3f;
        [Header("壁オバケとの対面")]
        [SerializeField, Range(15f, 60f)] private float m_distantWallFov = 33f;
        [SerializeField, Min(.1f)] private float m_dollySeconds = .85f;
        [SerializeField, Range(1, 10)] private int m_advancesPerZoom = 3;
        [SerializeField, Min(.1f)] private float m_reframeSeconds = 1.5f;
        [Tooltip("専用シーンを直接Playするときだけオン。本編では既存の区間切替を使う。")]
        [SerializeField] private bool m_startHere = true;
        [Tooltip("対面中だけ適用する照準距離。出口へ進む時に本編の既定値へ戻す。")]
        [SerializeField, Min(1f)] private float m_targetRange = 60f;
        [SerializeField] private SpiralStealthEncounter m_exitStairs;
        [SerializeField] private bool m_exitToResult;
        [SerializeField] private Transform m_exitEndCap;
        [Tooltip("廊下の遠景が出口を横切る場合だけ指定。壁戦後から帰還まで隠す。")]
        [SerializeField] private SpriteRenderer m_exitBackdrop;
        [Tooltip("別区間の蛍光投影が壁オバケの手に重なる場合のみ指定。")]
        [SerializeField] private GameObject m_overlappingDecal;
        private bool m_restoreDecal;
        private float m_exitDistance;
        private GuideReturnRide m_returnRide;
        private bool m_released;
        private bool m_doorOpening;
        private Quaternion m_closedRotation;
        private Quaternion m_otherClosedRotation;
        private int m_advancesSinceZoom;
        private float m_closeWallFov;
        private CinemachineBasicMultiChannelPerlin m_wallNoise;

        private void Start()
        {
            m_closedRotation = m_doorLeaf.localRotation;
            if (m_otherDoorLeaf) m_otherClosedRotation = m_otherDoorLeaf.localRotation;
            if (!m_startHere) return;
            m_camera.SwitchCamera("FPSCamera");
            m_cart.SetSpline(m_route, 0f, false, true);
            m_cart.SetSpeed(m_speed);
        }

        internal void PlaceAtStop()
        {
            m_cart.SetSpline(m_route, m_stopDistance, false, true);
            m_cart.SetSpeed(0f);
        }

        public bool AtStop => m_cart.CurrentSpline == m_route && m_cart.SplineOffset >= m_stopDistance;

        public void StopAndLook(GameObject target)
        {
            // 左手が通過する範囲に重なるデカールと、その子のブラックライトを一緒に退避。
            if (m_overlappingDecal && m_overlappingDecal.activeSelf)
            {
                m_restoreDecal = true;
                m_overlappingDecal.SetActive(false);
            }
            m_cart.SetSpeed(0f);
            if (TargetSelector.Instance) TargetSelector.Instance.SetTargetRange(m_targetRange);
            m_camera.SwitchCamera("BattleCamera");
            // 対面直後の間は静かにし、壁の最初の前進に合わせて地響きを始める。
            m_camera.SetRateOnTrolleyShake(0f);
            m_camera.RegisterLookTarget(target);
            m_camera.SetLookTarget(.6f);
            m_closeWallFov = m_camera.GetCameraByName("BattleCamera").GetCamera().Lens.FieldOfView;
            m_advancesSinceZoom = 0;
            m_camera.DollyCamera(m_dollySeconds, m_distantWallFov, .35f);
        }

        public void StartWallRumble()
        {
            m_camera.SetRateOnTrolleyShake(1f);
            // Happyou のワゴン内 BattleCamera は通常の揺れがゼロ。
            // 壁戦だけ、倍率を掛ける前の Perlin の標準値を使う。
            if (!RideSceneFlow.IsPresentation(gameObject.scene.path)) return;
            var battle = m_camera.GetCameraByName("BattleCamera").GetCamera();
            if (!battle || !battle.TryGetComponent(out CinemachineBasicMultiChannelPerlin noise)) return;
            if (noise.AmplitudeGain != 0f || noise.FrequencyGain != 0f) return;
            m_wallNoise = noise;
            noise.AmplitudeGain = .1f;
            noise.FrequencyGain = 1f;
        }

        internal void UpdateApproachRumble(float scale)
        {
            if (m_wallNoise) m_wallNoise.AmplitudeGain = .1f * scale;
        }

        private void StopWallRumble()
        {
            if (!m_wallNoise) return;
            m_wallNoise.AmplitudeGain = 0f;
            m_wallNoise.FrequencyGain = 0f;
            m_wallNoise = null;
        }

        private void OnDisable()
        {
            StopWallRumble();
            RestoreDecal();
        }

        private void RestoreDecal()
        {
            if (m_restoreDecal && m_overlappingDecal) m_overlappingDecal.SetActive(true);
            m_restoreDecal = false;
        }

        public void OnWallAdvanced(float approachFraction)
        {
            // 押し戻された距離も次の画角に反映する。着弾自体ではドリーを起動しない。
            if (++m_advancesSinceZoom < m_advancesPerZoom) return;
            m_advancesSinceZoom = 0;
            float fov = Mathf.Lerp(m_distantWallFov, m_closeWallFov, approachFraction);
            m_camera.DollyCamera(m_reframeSeconds, fov, Mathf.Lerp(.35f, 0f, approachFraction));
        }

        public void Resume()
        {
            RestoreDecal();
            m_released = true;
            if (m_exitToResult || m_exitStairs)
            {
                if (m_exitToResult && !m_returnRide)
                {
                    if (m_exitBackdrop) m_exitBackdrop.enabled = false;
                    m_returnRide = gameObject.AddComponent<GuideReturnRide>();
                    m_returnRide.PrepareWallExit(m_route);
                    IlluminateExit();
                }
                if (m_exitEndCap) m_exitEndCap.gameObject.SetActive(false);
                if (!m_exitToResult) m_exitStairs.AlignEntrance(m_route);
                m_exitDistance = m_route.CalculateLength();
            }
            if (TargetSelector.Instance) TargetSelector.Instance.Resetrange();
            StopWallRumble();
            m_camera.SetRateOnTrolleyShake(0f);
            // ブレンド元の戦闘カメラは壁を向いたままにする。
            // 先に姿勢を戻すと、補間の最初のフレームで視点が跳ぶ。
            m_camera.SwitchCamera("FPSCamera");
            m_cart.SetSpeed(m_speed);
        }

        private void IlluminateExit()
        {
            // 開く前の扉の手前に固定し、扉が回っても光源は動かさない。
            var lamp = new GameObject("出口の鍵と扉の照明").AddComponent<Light>();
            lamp.transform.SetParent(m_doorLeaf.parent, false);
            lamp.transform.position = m_doorLeaf.GetComponent<Renderer>().bounds.center
                - m_doorLeaf.right * 2.3f;
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, .74f, .48f);
            lamp.range = 4.5f;
            lamp.intensity = 5f;
        }

        private void Update()
        {
            if (!m_released || m_cart.CurrentSpline != m_route) return;
            if ((m_exitToResult || m_exitStairs) && m_cart.SplineOffset >= m_exitDistance - .03f)
            {
                m_released = false;
                if (m_exitToResult)
                    m_returnRide.BeginTerminalReturn(m_cart);
                else m_exitStairs.Enter();
                return;
            }
            if (!m_doorOpening)
                m_doorOpening = Vector3.Distance(m_cart.transform.position, m_doorLeaf.position) <= m_doorOpenDistance;
            if (m_doorOpening)
            {
                m_doorLeaf.localRotation = Quaternion.RotateTowards(m_doorLeaf.localRotation,
                    m_closedRotation * Quaternion.Euler(0f, 90f, 0f), 90f * Time.deltaTime);
                if (m_otherDoorLeaf)
                    m_otherDoorLeaf.localRotation = Quaternion.RotateTowards(m_otherDoorLeaf.localRotation,
                        m_otherClosedRotation * Quaternion.Euler(0f, -90f, 0f), 90f * Time.deltaTime);
            }
        }
    }
}
