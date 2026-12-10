using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>ワゴンと額縁の高低差で巡回を進める。停車中も見回りと退避時間は進む。</summary>
    public sealed class SpiralPortraitPatrol : MonoBehaviour
    {
        [SerializeField, Min(.1f), Tooltip("乗客に対する額縁の上下速度（m/秒）")]
        private float m_verticalSpeed = 1f;
        [SerializeField, Min(.1f), Tooltip("通常巡回で上下に折り返す位置と乗客の高低差（m）")]
        private float m_patrolHeight = 12f;
        [SerializeField, Min(0f), Tooltip("折り返し点に留まる安全時間（秒）")]
        private float m_farPause = 8f;
        [SerializeField, Min(.1f), Tooltip("接近音を1回鳴らす高低差（m）")]
        private float m_warningRange = 11f;
        [SerializeField, Min(.1f), Tooltip("見回り後に下の霧へ戻る速さ（m/秒）")]
        private float m_retreatSpeed = 2.8f;
        [SerializeField, Min(.1f), Tooltip("接近音から額縁を見せ始めるまでの最短時間（秒）")]
        private float m_cueLead = .8f;
        [SerializeField, Min(.1f), Tooltip("その場で目を2往復させる時間（秒）")]
        private float m_searchDuration = 2.4f;
        [SerializeField, Min(.1f), Tooltip("入口の演出で額縁が上がってくる速さ（m/秒）")]
        private float m_introSpeed = .75f;
        [SerializeField, Min(1f), Tooltip("退避時に額縁が黒い霧に隠れる、乗客との高低差（m）")]
        private float m_hideDistance = 7f;

        [SerializeField, Min(1)] private int m_roundTrips = 2;
        [SerializeField, Min(0f)] private float m_searchPause = .6f;
        [SerializeField, Min(1f), Tooltip("最初の見回しで、目線から肖像画の中心まで下げる距離（m）")]
        private float m_introSearchDepth = 4.2f;

        public enum Reaction { NONE, DISCOVERED }
        private enum Phase { APPROACH, OPEN_EYES, SEARCH, PAUSE, SPOTTED, RAMPAGE, DEPART, WAIT }
        private Phase m_phase;
        private SpiralPortrait m_portrait;
        private AudioClip m_cue;
        private float m_offset, m_time, m_approachTime;
        private bool m_ascending, m_warned, m_spotted;
        private int m_completedTrips;
        private const float OpenSeconds = .55f;
        private const float RedTransitionSeconds = .45f;
        private const float RedHoldSeconds = .5f;
        public bool IsIntroduction { get; private set; }
        public bool IsComplete => m_completedTrips >= m_roundTrips;
        public bool CanHideForThisPass(float leadSeconds)
        {
            if (IsIntroduction || IsComplete) return false;
            if (m_phase == Phase.APPROACH)
                return Mathf.Max(Mathf.Abs(m_offset) / m_verticalSpeed, m_cueLead - m_approachTime) <= leadSeconds;
            return m_phase == Phase.OPEN_EYES || m_phase == Phase.SEARCH;
        }

        public bool HasPassed => m_phase == Phase.WAIT || IsComplete;
        private float LowerDepth => Mathf.Min(m_hideDistance, m_patrolHeight);
        public float PatrolAltitude(float eyeHeight) => eyeHeight + m_offset;
        public float WarningWeight => m_warned ? Mathf.SmoothStep(0f, 1f,
            Mathf.InverseLerp(m_warningRange, 0f, Mathf.Abs(m_offset))) : 0f;
        private float m_approachDepth;
        public float PortraitLight { get; private set; }

        public float LookWeight
        {
            get
            {
                switch (m_phase)
                {
                    case Phase.APPROACH:
                        // 上下とも、霧が光り始めると同時に視線を向ける。
                        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .18f, PortraitLight));
                    case Phase.WAIT:
                        return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.5f, 2f, m_farPause - m_time));
                    default:
                        return 1f;
                }
            }
        }
        // Reserve enough staircase for a continuously lit ride, including all inspection stops.
        public float MaximumRideSeconds => 4f + m_roundTrips * (2f * m_farPause +
            2f * m_patrolHeight * (1f / m_verticalSpeed + 1f / m_retreatSpeed) +
            2f * (OpenSeconds + m_searchDuration + Mathf.Max(m_searchPause, RedTransitionSeconds + RedHoldSeconds + SpiralPortrait.RampageSeconds) + m_cueLead + 1f));

        public void Begin(SpiralPortrait portrait, AudioClip cue, Vector3 rider)
        {
            m_portrait = portrait;
            m_cue = cue;
            m_offset = -m_patrolHeight;
            m_completedTrips = 0;
            m_ascending = true;
            IsIntroduction = true;
            StartApproach();
            PortraitLight = 0f;
            m_portrait.SetAppearance(PortraitLight, 0f);
            m_portrait.Pose(rider.y + m_offset, rider, 0f);
        }

        private void StartApproach()
        {
            m_phase = Phase.APPROACH;
            m_approachTime = 0f;
            m_approachDepth = Mathf.Abs(m_offset);
            m_warned = false;
        }

        private void StartDeparture()
        {
            m_phase = Phase.DEPART;
            m_time = 0f;
        }

        public Reaction Advance(Vector3 rider, bool lit, float dt)
        {
            var reaction = Reaction.NONE;
            float scan = 0f, eyes = 0f, alert = 0f;
            switch (m_phase)
            {
                case Phase.APPROACH:
                    m_approachTime += dt;
                    float speed = IsIntroduction ? m_introSpeed * Mathf.SmoothStep(0f, 1f, m_approachTime / 3f) : m_verticalSpeed;
                    float searchOffset = IsIntroduction ? -Mathf.Min(m_introSearchDepth, LowerDepth * .8f) : 0f;
                    m_offset = Mathf.MoveTowards(m_offset, searchOffset, speed * dt);
                    if (!m_warned && Mathf.Abs(m_offset) <= m_warningRange)
                    {
                        m_warned = true;
                        m_portrait.PlayApproach(m_cue);
                    }
                    if (m_offset == searchOffset && m_approachTime >= m_cueLead)
                    {
                        m_spotted = false;
                        m_phase = Phase.OPEN_EYES;
                        m_time = 0f;
                    }
                    break;
                case Phase.OPEN_EYES:
                    m_time += dt;
                    eyes = Mathf.SmoothStep(0f, 1f, m_time / OpenSeconds);
                    if (m_time >= OpenSeconds)
                    {
                        m_phase = Phase.SEARCH;
                        m_time = 0f;
                    }
                    break;
                case Phase.SEARCH:
                    m_time += dt;
                    eyes = 1f;
                    scan = Mathf.Clamp(1.8f * Mathf.Sin(Mathf.Clamp01(m_time / m_searchDuration) * Mathf.PI * 4f), -1f, 1f);
                    if (m_time >= m_searchDuration)
                    {
                        m_spotted = !IsIntroduction && lit;
                        m_phase = m_spotted ? Phase.SPOTTED : Phase.PAUSE;
                        m_time = 0f;
                    }
                    break;
                case Phase.PAUSE:
                    eyes = 1f;
                    m_time += dt;
                    if (m_time >= m_searchPause) StartDeparture();
                    break;
                case Phase.SPOTTED:
                    eyes = 1f;
                    m_time += dt;
                    alert = Mathf.SmoothStep(0f, 1f, m_time / RedTransitionSeconds);
                    if (m_time >= RedTransitionSeconds + RedHoldSeconds)
                    {
                        m_phase = Phase.RAMPAGE;
                        m_time = 0f;
                        reaction = Reaction.DISCOVERED;
                    }
                    break;
                case Phase.RAMPAGE:
                    eyes = alert = 1f;
                    m_time += dt;
                    if (m_time >= SpiralPortrait.RampageSeconds) StartDeparture();
                    break;
                case Phase.DEPART:
                    m_time += dt;
                    eyes = 1f - Mathf.SmoothStep(0f, 1f, m_time / OpenSeconds);
                    alert = m_spotted ? eyes : 0f;
                    float end = IsIntroduction ? -LowerDepth : (m_ascending ? m_patrolHeight : -m_patrolHeight);
                    m_offset = Mathf.MoveTowards(m_offset, end, m_retreatSpeed * Mathf.SmoothStep(0f, 1f, m_time / .4f) * dt);
                    if (m_offset == end)
                    {
                        if (IsIntroduction) IsIntroduction = false;
                        else
                        {
                            if (!m_ascending) m_completedTrips++;
                            m_ascending = !m_ascending;
                        }
                        m_phase = Phase.WAIT;
                        m_time = m_farPause;
                        m_warned = false;
                    }
                    break;
                case Phase.WAIT:
                    m_time -= dt;
                    if (m_time <= 0f && !IsComplete) StartApproach();
                    break;
            }
            float litDepth = IsIntroduction ? Mathf.Min(m_introSearchDepth, LowerDepth * .8f) : 1f;
            float farDepth = m_phase == Phase.DEPART ? (IsIntroduction ? LowerDepth : m_patrolHeight) : m_approachDepth;
            PortraitLight = m_phase == Phase.WAIT ? 0f : Mathf.InverseLerp(farDepth, litDepth, Mathf.Abs(m_offset));
            m_portrait.SetAppearance(PortraitLight, eyes, alert);
            m_portrait.Pose(rider.y + m_offset, rider, scan, m_phase == Phase.APPROACH || m_phase == Phase.DEPART);
            return reaction;
        }
    }
}
