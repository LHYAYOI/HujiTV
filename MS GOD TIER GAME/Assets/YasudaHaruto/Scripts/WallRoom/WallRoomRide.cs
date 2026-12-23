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
        [Tooltip("壁戦中だけ乗車視点を上げる距離（m）")]
        [SerializeField, Min(0f)] private float m_battleEyeLift;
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
        [Header("SE")]
        [SerializeField] private string m_candleRoomSeId = "CandleRoom_SE";
        [SerializeField, Min(0f)] private float m_candleRoomFadeInSeconds = 0.6f;
        [SerializeField, Min(0f)] private float m_candleRoomFadeOutSeconds = 0.8f;
        [SerializeField] private string m_wallRumbleSeId = "WallRumble_SE";
        [SerializeField, Min(0f)] private float m_wallRumbleFadeInSeconds = 0.35f;
        [SerializeField, Min(0f)] private float m_wallRumbleFadeOutSeconds = 0.6f;
        [Tooltip("地響きクリップのループ折り返し秒数（0以下でクリップ末尾まで再生）")]
        [SerializeField, Min(0f)] private float m_wallRumbleLoopEndSeconds = 4.5f;
        [SerializeField] private string m_exitDoorCreakSeId = "DoorCreakBig_SE";
        [SerializeField, Min(0f)] private float m_exitDoorCreakSeDelay = 0f;
        [Header("WallRoom BGM")]
        [SerializeField] private string m_wallRoomBgmId = "WallRoom_BGM";
        [SerializeField, Min(0f)] private float m_wallRoomBgmFadeInSeconds = 1.5f;
        [SerializeField, Min(0f)] private float m_wallRoomEntryBgmFadeOutSeconds = 1.2f;
        [SerializeField, Min(0f)] private float m_wallRoomBgmAttackFadeOutSeconds = 0.6f;
        [SerializeField, Min(0f)] private float m_wallRoomBgmDefeatFadeOutSeconds = 1.2f;
        [Header("リザルト BGM")]
        [SerializeField] private string m_resultBgmId = "Title_BGM";
        [SerializeField, Min(0f)] private float m_resultBgmFadeInSeconds = 1.5f;
        [Tooltip("出口扉を通り抜けてから Result_BGM を開始する距離（m）")]
        [SerializeField, Min(0f)] private float m_resultBgmAfterDoorDistance = 0.5f;
        private bool m_restoreDecal;
        private float m_exitDistance;
        private GuideReturnRide m_returnRide;
        private bool m_released;
        private bool m_doorOpening;
        private bool m_hasFadedOutEntryBgmFlag;
        private bool m_hasStartedWallRoomBgmFlag;
        private bool m_hasFadedOutWallRoomBgmFlag;
        private bool m_hasStartedResultBgmFlag;
        private Quaternion m_closedRotation;
        private Quaternion m_otherClosedRotation;
        private int m_advancesSinceZoom;
        private float m_closeWallFov;
        private CinemachineCameraOffset m_battleSeat;
        private CinemachineBasicMultiChannelPerlin m_wallNoise;
        private AudioSource m_candleRoomAudioSource;
        private SoundData m_candleRoomSoundData;
        private float m_candleRoomFadeWeight;
        private AudioSource m_wallRumbleAudioSource;
        private SoundData m_wallRumbleSoundData;
        private float m_wallRumbleFadeWeight;
        private bool m_wallRumbleAudioActiveFlag;

        private Mesh m_ceilingCover;
        private WallRoomLighting m_lighting;
        [SerializeField, Tooltip("壁ルートに光が届く踊り場のスポット。乗車画面に限って抑える。")]
        private Light m_landingSpot;
        private RideNeutralSun m_wallSun;
        private SplineContainer m_entrance, m_doorway;
        private float m_entranceStart;

        // 着弾後の点滅から開扉、発進までを連続させる。照準中のプレビューでは開始しない。
        internal void BeginEntranceLighting(SplineContainer entrance, SplineContainer doorway)
        {
            m_entrance = entrance;
            m_doorway = doorway;
            m_entranceStart = Time.time;
        }

        private void UpdateWallLighting(bool inRoom)
        {
            if (!m_wallSun) return;
            // 分岐の停車線と室内の走行線の間に、扉を抜ける専用の線路がある。
            bool approaching = m_entrance && m_cart &&
                (m_cart.CurrentSpline == m_entrance || m_cart.CurrentSpline == m_doorway);
            if (!approaching && !inRoom) m_entrance = m_doorway = null;
            m_wallSun.enabled = approaching || inRoom;
            // 壁復帰チャプターのように室内から始まる場合は最初から遮光。
            const float seconds = 3.6f;
            m_wallSun.Weight = m_entrance
                ? Mathf.SmoothStep(0f, 1f, (Time.time - m_entranceStart) / seconds)
                : 1f;
        }

        private void Start()
        {
            m_lighting = GetComponentInChildren<WallRoomLighting>(true);
            // 破棄対象にするのはこのクラスが生成した旧シーン用メッシュだけ。
            if (!m_lighting) m_ceilingCover = WallRoomCeiling.Cover(transform);
            if (RideSceneFlow.UsesObservatory(gameObject.scene))
            {
                m_wallSun = gameObject.AddComponent<RideNeutralSun>();
                // この乗車カメラの描画中だけ消光する。Light 自体を無効にすると
                // URP の主光源が切り替わり、レールや燭台の陰影まで変わってしまう。
                m_wallSun.TargetColor = Color.black;
                m_wallSun.ExcludedSpot = m_landingSpot;
                m_wallSun.enabled = false;
            }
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

        // 点火中は通常の乗車視点を維持し、照準・ドリー・戦闘タイマーはまだ開始しない。
        internal void StopForLighting() => m_cart.SetSpeed(0f);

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
            var battle = m_camera.GetCameraByName("BattleCamera").GetCamera();
            m_closeWallFov = battle.Lens.FieldOfView;
            if (m_battleEyeLift > 0f && !m_battleSeat)
            {
                // ドリーの基準位置を動かさず、ズーム中も目線の高さだけを補正する。
                m_battleSeat = battle.gameObject.AddComponent<CinemachineCameraOffset>();
                m_battleSeat.Offset = Vector3.up * m_battleEyeLift;
            }
            m_advancesSinceZoom = 0;
            m_camera.DollyCamera(m_dollySeconds, m_distantWallFov, .35f);
        }

        public void StartWallRumble()
        {
            m_wallRumbleAudioActiveFlag = true;
            StartWallRoomBgmIfNeeded();
            m_camera.SetRateOnTrolleyShake(1f);
            // Happyou のワゴン内 BattleCamera は通常の揺れがゼロ。
            // 壁戦だけ、倍率を掛ける前の Perlin の標準値を使う。
            if (!RideSceneFlow.IsPresentation(gameObject.scene)) return;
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

        public void RestartWallRumbleAudio()
        {
            m_wallRumbleAudioActiveFlag = true;
            if (m_wallRumbleAudioSource != null)
            {
                m_wallRumbleAudioSource.Stop();
                m_wallRumbleAudioSource.time = 0f;
                m_wallRumbleFadeWeight = 0f;
            }
        }

        public void StopWallRumbleAudio()
        {
            m_wallRumbleAudioActiveFlag = false;
        }

        private void StopWallRumble()
        {
            m_wallRumbleAudioActiveFlag = false;
            if (!m_wallNoise) return;
            m_wallNoise.AmplitudeGain = 0f;
            m_wallNoise.FrequencyGain = 0f;
            m_wallNoise = null;
        }

        private void OnDisable()
        {
            m_entrance = m_doorway = null;
            if (m_wallSun) m_wallSun.enabled = false;
            if (m_battleSeat) Destroy(m_battleSeat);
            StopWallRumble();
            StopAllLoopSeImmediate();
            RestoreDecal();
        }

        private void OnDestroy()
        {
            if (m_ceilingCover) Destroy(m_ceilingCover);
            StopAllLoopSeImmediate();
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
            if (m_battleSeat) StartCoroutine(ReleaseBattleSeat());
            m_cart.SetSpeed(m_speed);
        }

        private System.Collections.IEnumerator ReleaseBattleSeat()
        {
            // 切替が終わるまではブレンド元の高さを維持する。
            var battle = m_battleSeat.GetComponent<CinemachineCamera>();
            yield return null;
            while (battle && CinemachineCore.IsLiveInBlend(battle)) yield return null;
            if (m_battleSeat) Destroy(m_battleSeat);
        }

        private void IlluminateExit()
        {
            if (m_lighting)
            {
                if (m_lighting.Exit) m_lighting.Exit.gameObject.SetActive(true);
                return;
            }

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
            bool inWallRoomFlag = m_cart != null && m_route != null && m_cart.CurrentSpline == m_route;

            UpdateWallLighting(inWallRoomFlag);

            if (inWallRoomFlag && !m_hasFadedOutEntryBgmFlag && !m_hasStartedWallRoomBgmFlag && !m_hasStartedResultBgmFlag)
            {
                m_hasFadedOutEntryBgmFlag = true;
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.StopBGMFadeOut(m_wallRoomEntryBgmFadeOutSeconds);
                }
            }
            UpdateLoopSeChannel(
                inWallRoomFlag,
                m_candleRoomSeId,
                m_candleRoomFadeInSeconds,
                m_candleRoomFadeOutSeconds,
                ref m_candleRoomAudioSource,
                ref m_candleRoomSoundData,
                ref m_candleRoomFadeWeight,
                Time.deltaTime);
            UpdateLoopSeChannel(
                inWallRoomFlag && m_wallRumbleAudioActiveFlag,
                m_wallRumbleSeId,
                m_wallRumbleFadeInSeconds,
                m_wallRumbleFadeOutSeconds,
                ref m_wallRumbleAudioSource,
                ref m_wallRumbleSoundData,
                ref m_wallRumbleFadeWeight,
                Time.deltaTime);

            if (inWallRoomFlag && m_wallRumbleAudioActiveFlag
                && m_wallRumbleAudioSource != null && m_wallRumbleAudioSource.isPlaying
                && m_wallRumbleLoopEndSeconds > 0f && m_wallRumbleAudioSource.clip != null)
            {
                float loopEnd = Mathf.Min(m_wallRumbleLoopEndSeconds, m_wallRumbleAudioSource.clip.length);
                if (loopEnd > 0.1f && m_wallRumbleAudioSource.time >= loopEnd)
                {
                    m_wallRumbleAudioSource.time = 0f;
                }
            }

            if (!m_released || m_cart.CurrentSpline != m_route) return;
            if ((m_exitToResult || m_exitStairs) && m_cart.SplineOffset >= m_exitDistance - .03f)
            {
                m_released = false;
                if (m_exitToResult)
                {
                    if (m_wallSun) m_wallSun.enabled = false;
                    StartResultBgmIfNeeded();
                    m_returnRide.BeginTerminalReturn(m_cart);
                }
                else m_exitStairs.Enter();
                return;
            }
            if (!m_doorOpening && Vector3.Distance(m_cart.transform.position, m_doorLeaf.position) <= m_doorOpenDistance)
            {
                m_doorOpening = true;
                if (AudioManager.Instance != null && !string.IsNullOrEmpty(m_exitDoorCreakSeId))
                {
                    AudioManager.Instance.PlaySE(m_exitDoorCreakSeId, m_doorLeaf.position, m_exitDoorCreakSeDelay);
                }
            }
            if (m_doorOpening)
            {
                m_doorLeaf.localRotation = Quaternion.RotateTowards(m_doorLeaf.localRotation,
                    m_closedRotation * Quaternion.Euler(0f, 90f, 0f), 90f * Time.deltaTime);
                if (m_otherDoorLeaf)
                    m_otherDoorLeaf.localRotation = Quaternion.RotateTowards(m_otherDoorLeaf.localRotation,
                        m_otherClosedRotation * Quaternion.Euler(0f, -90f, 0f), 90f * Time.deltaTime);

                if (m_exitToResult && !m_hasStartedResultBgmFlag && m_doorLeaf != null && m_route != null)
                {
                    Vector3 exitDirection = ((Vector3)m_route.EvaluateTangent(1f)).normalized;
                    if (exitDirection.sqrMagnitude > 0.0001f
                        && Vector3.Dot(m_cart.transform.position - m_doorLeaf.position, exitDirection) >= m_resultBgmAfterDoorDistance)
                    {
                        StartResultBgmIfNeeded();
                    }
                }
            }
        }

        public void FadeOutWallRoomBgmOnAttack()
        {
            FadeOutWallRoomBgm(m_wallRoomBgmAttackFadeOutSeconds);
        }

        public void FadeOutWallRoomBgmOnDefeat()
        {
            FadeOutWallRoomBgm(m_wallRoomBgmDefeatFadeOutSeconds);
        }

        private void FadeOutWallRoomBgm(float fadeDuration)
        {
            if (!m_hasStartedWallRoomBgmFlag || m_hasFadedOutWallRoomBgmFlag || m_hasStartedResultBgmFlag)
            {
                return;
            }

            m_hasFadedOutWallRoomBgmFlag = true;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopBGMFadeOut(fadeDuration);
            }
        }

        private void StartWallRoomBgmIfNeeded()
        {
            if (m_hasStartedWallRoomBgmFlag)
            {
                return;
            }

            m_hasStartedWallRoomBgmFlag = true;
            if (AudioManager.Instance != null && !string.IsNullOrEmpty(m_wallRoomBgmId))
            {
                AudioManager.Instance.PlayBGMCrossFade(m_wallRoomBgmId, m_wallRoomBgmFadeInSeconds);
            }
        }

        private void StartResultBgmIfNeeded()
        {
            if (m_hasStartedResultBgmFlag)
            {
                return;
            }

            m_hasStartedResultBgmFlag = true;
            if (AudioManager.Instance != null && !string.IsNullOrEmpty(m_resultBgmId))
            {
                AudioManager.Instance.PlayBGMCrossFade(m_resultBgmId, m_resultBgmFadeInSeconds);
            }
        }

        private void UpdateLoopSeChannel(
            bool shouldPlayFlag,
            string seId,
            float fadeInSeconds,
            float fadeOutSeconds,
            ref AudioSource audioSource,
            ref SoundData cachedData,
            ref float fadeWeight,
            float deltaTime)
        {
            if (shouldPlayFlag)
            {
                if (!EnsureLoopSePrepared(seId, ref audioSource, ref cachedData))
                {
                    return;
                }

                fadeWeight = fadeInSeconds <= 0.0001f
                    ? 1f
                    : Mathf.MoveTowards(fadeWeight, 1f, deltaTime / fadeInSeconds);

                if (!audioSource.isPlaying)
                {
                    audioSource.Play();
                }

                audioSource.volume = cachedData.m_volume * fadeWeight;
            }
            else if (audioSource != null && (audioSource.isPlaying || fadeWeight > 0f))
            {
                fadeWeight = fadeOutSeconds <= 0.0001f
                    ? 0f
                    : Mathf.MoveTowards(fadeWeight, 0f, deltaTime / fadeOutSeconds);

                float baseVolume = cachedData != null ? cachedData.m_volume : 1f;
                audioSource.volume = baseVolume * fadeWeight;

                if (fadeWeight <= 0f && audioSource.isPlaying)
                {
                    audioSource.Stop();
                }
            }
        }

        private bool EnsureLoopSePrepared(string seId, ref AudioSource audioSource, ref SoundData cachedData)
        {
            if (audioSource != null && cachedData != null && audioSource.clip != null)
            {
                return true;
            }

            if (AudioManager.Instance == null || string.IsNullOrEmpty(seId))
            {
                return false;
            }

            if (!AudioManager.Instance.TryGetSeSoundData(seId, out SoundData data) || data == null)
            {
                return false;
            }

            AudioClip clip = data.GetClip();
            if (clip == null)
            {
                return false;
            }

            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
            }

            cachedData = data;
            audioSource.clip = clip;
            audioSource.loop = true;
            audioSource.pitch = Mathf.Clamp(data.m_pitch, 0.1f, 3f);
            audioSource.spatialBlend = data.m_spatialBlend;
            audioSource.outputAudioMixerGroup = AudioManager.Instance.SeMixerGroup;
            audioSource.volume = 0f;
            return true;
        }

        private void StopAllLoopSeImmediate()
        {
            m_candleRoomFadeWeight = 0f;
            if (m_candleRoomAudioSource != null && m_candleRoomAudioSource.isPlaying)
            {
                m_candleRoomAudioSource.Stop();
                m_candleRoomAudioSource.volume = 0f;
            }

            m_wallRumbleFadeWeight = 0f;
            m_wallRumbleAudioActiveFlag = false;
            if (m_wallRumbleAudioSource != null && m_wallRumbleAudioSource.isPlaying)
            {
                m_wallRumbleAudioSource.Stop();
                m_wallRumbleAudioSource.volume = 0f;
            }
        }
    }
}
