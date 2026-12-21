using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    /// <summary>壁の論理段数と進行を管理する。補間中も着弾を受け付け、時計はリセットしない。</summary>
    public sealed class WallGhostEncounter : MonoBehaviour
    {
        public const int AttackStep = 6;
        private const float AdvanceStep = 1f / 3f;
        private const int RequiredFireHits = 5;
        private enum Phase { Approach, Intro, FirstStep, Defend, Repelled, Contact, Attack, FinishAttack, Recovery, Retreat, Corner, Done, Lighting }

        [SerializeField] private WallRoomRide m_ride;
        [SerializeField] private WallGhostPresentation m_wall;
        [SerializeField, Min(.1f)] private float m_introSeconds = 1.2f;
        [SerializeField, Min(.1f)] private float m_advanceInterval = 3f;
        [Tooltip("既存attackクリップの一撃目が着地する時刻")]
        [SerializeField, Min(0f)] private float m_impactDelay = 2.8f;
        [SerializeField, Min(0f)] private float m_postAttackPause = .7f;
        [SerializeField, Min(.1f)] private float m_inkSeconds = 5f;
        [SerializeField] private BookDrippingInk m_screenInk;
        [SerializeField] private Color32 m_waxColor = new Color32(250, 226, 179, 255);
        [Header("SE")]
        [SerializeField] private string m_wallCloseSeId = "WallClose_SE";
        [SerializeField, Min(0f)] private float m_wallCloseSeDelay = 0f;
        [SerializeField] private string m_wallAttackSeId = "WallAttack_SE";
        [SerializeField, Min(0f)] private float m_wallAttackSeDelay = 0f;
        [Tooltip("入口から奥の燭台まで順番に火を灯す時間（秒）")]
        [SerializeField, Min(.1f)] private float m_ignitionSeconds = 2.4f;
        private WallCandleSequence m_candles;
        private Phase m_phase;
        private int m_fireHits;
        private float Step { get; set; } = 2f - AdvanceStep;
        private float m_timer;
        private readonly System.Collections.Generic.HashSet<int> m_countedShots = new();

        internal void StartAtReturn()
        {
            m_candles?.IgniteAll();
            m_ride.PlaceAtStop();
            Step = 0f;
            m_phase = Phase.Retreat;
            m_timer = .55f; // チャプターの暗転明けに点灯
        }

        private void Start()
        {
            m_wall.Place(Step);
            m_candles = new WallCandleSequence(transform);
            // 壁撃退後のチャプターから始める場合は点火待ちを行わない。
            if (m_phase == Phase.Retreat) m_candles.IgniteAll();
        }

        private void LateUpdate()
        {
            if (!RideSceneFlow.UsesObservatory(gameObject.scene)) return;
            if (m_phase == Phase.FirstStep || m_phase == Phase.Defend || m_phase == Phase.Contact)
                m_ride.UpdateApproachRumble(m_wall.ApproachShakeScale);
        }

        private void Update()
        {
            m_timer -= Time.deltaTime;
            switch (m_phase)
            {
                case Phase.Approach:
                    if (!m_ride.AtStop) return;
                    if (m_candles.HasCandles)
                    {
                        m_ride.StopForLighting();
                        m_candles.Begin(transform);
                        m_phase = Phase.Lighting;
                        return;
                    }
                    goto case Phase.Lighting;
                case Phase.Lighting:
                    if (m_candles.HasCandles && !m_candles.Tick(Mathf.Max(.1f, m_ignitionSeconds))) return;
                    m_ride.StopAndLook(m_wall.LookPoint);
                    m_wall.StartCeilingDust();
                    m_timer = m_introSeconds;
                    m_phase = Phase.Intro;
                    break;
                case Phase.Intro:
                    if (m_timer > 0f) return;
                    Advance();
                    m_ride.StartWallRumble();
                    m_phase = Phase.FirstStep;
                    break;
                case Phase.FirstStep:
                    if (m_wall.IsMoving) return;
                    m_wall.SetTarget(true);
                    m_timer = m_advanceInterval;
                    m_phase = Phase.Defend;
                    break;
                case Phase.Defend:
                    if (m_timer > 0f || m_wall.IsMoving) return;
                    m_timer = m_advanceInterval;
                    Advance();
                    m_ride.OnWallAdvanced(Mathf.InverseLerp(2f, AttackStep, Step));
                    if (Step >= AttackStep)
                    {
                        m_wall.SetTarget(false);
                        m_phase = Phase.Contact;
                    }
                    break;
                case Phase.Repelled:
                    if (m_timer <= 0f) m_phase = Phase.Retreat;
                    break;
                case Phase.Recovery:
                    if (m_timer <= 0f) BeginRetreat();
                    break;
                case Phase.Contact:
                    if (m_wall.IsMoving) return;
                    if (RideSceneFlow.UsesObservatory(gameObject.scene)) m_ride.UpdateApproachRumble(1f);
                    m_ride.StopWallRumbleAudio();
                    m_wall.Attack();
                    PlayWallAttackSe();
                    m_phase = Phase.Attack;
                    break;
                case Phase.Attack:
                    if (!m_wall.HasReachedImpact(m_impactDelay)) return;
                    m_wall.ShakeOnPlayerHit();
                    m_screenInk.ShowTinted(m_inkSeconds, m_waxColor);
                    if (BookNetworkServer.Instance)
                        BookNetworkServer.Instance.SendTemporaryInk(m_inkSeconds, m_waxColor);
                    m_phase = Phase.FinishAttack;
                    break;
                case Phase.FinishAttack:
                    if (m_wall.IsAttackPlaying) return;
                    m_timer = m_postAttackPause;
                    m_phase = Phase.Recovery;
                    break;
                case Phase.Retreat:
                    if (m_wall.IsMoving || m_timer > 0f) return;
                    m_wall.StopCeilingDust();
                    m_ride.StopWallRumbleAudio();
                    m_ride.FadeOutWallRoomBgmOnDefeat();
                    m_wall.RevealCorner();
                    m_timer = .85f;
                    m_phase = Phase.Corner;
                    break;
                case Phase.Corner:
                    if (m_timer > 0f) return;
                    m_ride.Resume();
                    m_phase = Phase.Done;
                    break;
            }
        }

        /// <summary>照準用コライダーの HitReceiverController.OnHit から呼ぶ。</summary>
        public void ReceiveHit(HitData hit)
        {
            if (hit?.GetMagicData == null) return;
            // 同じ弾が動いているコライダーに再進入しても、一発につき一度だけ数える。
            if (hit.GetHitObject && !m_countedShots.Add(hit.GetHitObject.GetInstanceID())) return;

            // 壁の判定は受信専用なので、弾側にも着弾を返してルーン表示・破棄まで完了させる。
            // 退場中に届いた弾や、火以外の弾にも同じ後始末が必要。
            var bullet = hit.GetHitObjectComponent<MagicBulletController>();
            if (bullet)
            {
                foreach (var particle in bullet.GetComponentsInChildren<ParticleController>())
                    if (particle.GetParticleType() == ParticleController.PARTICLE_TYPE.TRAIL)
                        particle.MakeParticlesDestroyable(1f);
                var impact = new HitData();
                impact.SetHitObject(m_wall.LookPoint);
                bullet.HitProcess(impact);
            }
            if (m_phase != Phase.Defend || hit.GetMagicData.MagicType != MAGIC_TYPE.FIRE) return;

            m_wall.Flinch();
            // 前進中は現在位置、後退中の連射は直前の押し戻し先から残り回数で等分する。
            int remaining = RequiredFireHits - m_fireHits;
            Step = Mathf.Min(Step, m_wall.Position) * (remaining - 1) / remaining;
            if (++m_fireHits == RequiredFireHits)
            {
                m_wall.MoveTo(0);
                m_wall.SetTarget(false);
                m_ride.RestartWallRumbleAudio();
                EncounterDefeatRecord.Record(ENCOUNTER_SPECIES.WALL);
                if (RideSceneFlow.UsesObservatory(gameObject.scene)) m_ride.UpdateApproachRumble(1f);
                m_phase = Phase.Repelled;
                m_timer = .35f;
            }
            else
                m_wall.MoveTo(Step);
        }

        private void Advance()
        {
            Step = Mathf.Min(AttackStep, Step + AdvanceStep);
            m_wall.MoveTo(Step);
            PlayWallCloseSe();
        }

        private void PlayWallCloseSe()
        {
            if (AudioManager.Instance == null || string.IsNullOrEmpty(m_wallCloseSeId)) return;
            Vector3 sePosition = m_wall != null && m_wall.LookPoint != null ? m_wall.LookPoint.transform.position : transform.position;
            AudioManager.Instance.PlaySE(m_wallCloseSeId, sePosition, m_wallCloseSeDelay);
        }

        private void PlayWallAttackSe()
        {
            if (AudioManager.Instance == null || string.IsNullOrEmpty(m_wallAttackSeId)) return;
            Vector3 sePosition = m_wall != null && m_wall.LookPoint != null ? m_wall.LookPoint.transform.position : transform.position;
            AudioManager.Instance.PlaySE(m_wallAttackSeId, sePosition, m_wallAttackSeDelay);
        }

        private void BeginRetreat()
        {
            m_wall.SetTarget(false);
            m_wall.MoveTo(0);
            m_ride.RestartWallRumbleAudio();
            m_ride.FadeOutWallRoomBgmOnAttack();
            m_phase = Phase.Retreat;
        }
    }
}
