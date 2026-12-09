using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>ワゴンと額縁の高低差で巡回を進める。停車中も見回りと退避時間は進む。</summary>
    public sealed class SpiralPortraitPatrol : MonoBehaviour
    {
        [SerializeField, Min(.1f), Tooltip("乗客に対する額縁の上下速度（m/秒）")]
        private float m_verticalSpeed = 1f;
        [SerializeField, Min(.1f), Tooltip("下方の待機位置と乗客の高低差（m）")]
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

        public enum Reaction { NONE, INTRO_SHAKE, DISCOVERED }
        public bool IsIntroduction { get; private set; }

        private enum Phase { APPROACH, SEARCH, INSPECT_LIGHT, RAMPAGE, RETREAT, WAIT }
        private Phase m_phase;
        private SpiralPortrait m_portrait;
        private AudioClip m_cue;
        private float m_offset, m_holdAltitude, m_timer;
        private bool m_warned;
        private Reaction m_lightReaction;
        private float m_timeSinceCue;
        private float m_hiddenTime, m_introApproachTime;

        private float HideDistance => Mathf.Min(m_hideDistance, m_patrolHeight);
        // カメラは巡回軌道を追い、額縁自身の小さな浮遊は乗客から見えるように残す。
        public float PatrolAltitude(float riderEyeHeight) => riderEyeHeight + m_offset;
        // 接近音を合図に、同じ高さに届くまで全距離を使って徐々に濃くする。
        public float WarningWeight => m_warned && m_phase != Phase.WAIT
            ? Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(m_offset) /
                (m_phase == Phase.RETREAT ? HideDistance : m_warningRange))
            : 0f;

        public float LookWeight => Mathf.SmoothStep(0f, 1f,
            Mathf.InverseLerp(m_warningRange, m_warningRange * .5f, Mathf.Abs(m_offset)));

        private void OnValidate()
        {
            m_warningRange = Mathf.Max(.1f, m_warningRange);
            m_patrolHeight = Mathf.Max(m_warningRange + .1f, m_patrolHeight);
        }

        public void Begin(SpiralPortrait portrait, AudioClip cue, Vector3 rider)
        {
            m_portrait = portrait;
            m_cue = cue;
            m_offset = -m_patrolHeight;
            IsIntroduction = true;
            m_hiddenTime = 0f;
            m_introApproachTime = 0f;
            BeginApproach();
            m_portrait.SetAppearance(0f, 0f);
            m_portrait.Pose(rider.y + m_offset, rider, 0f);
        }

        private void BeginApproach()
        {
            m_phase = Phase.APPROACH;
            m_timeSinceCue = 0f;
            m_warned = false;
            m_lightReaction = Reaction.NONE;
        }

        // Hold each sideways glance briefly so it reads from the moving cart.
        private float ScanEyes() => Mathf.Clamp(1.8f * Mathf.Sin(
            (1f - m_timer / m_searchDuration) * Mathf.PI * 4f), -1f, 1f);

        /// <returns>入口の威嚇、灯りへの反応、発見を区別して通知する。</returns>
        public Reaction Advance(Vector3 rider, bool lit, float dt)
        {
            var reaction = Reaction.NONE;
            float scan = 0f;
            switch (m_phase)
            {
                case Phase.APPROACH:
                    float speed = m_verticalSpeed;
                    if (IsIntroduction)
                    {
                        m_introApproachTime += dt;
                        speed = m_introSpeed * Mathf.SmoothStep(0f, 1f, m_introApproachTime / 3f);
                    }
                    m_offset = Mathf.MoveTowards(m_offset, 0f, speed * dt);
                    if (!m_warned && Mathf.Abs(m_offset) <= m_warningRange)
                    {
                        m_warned = true;
                        m_portrait.PlayApproach(m_cue);
                    }
                    if (m_warned) m_timeSinceCue += dt;
                    if (m_offset == 0f && m_timeSinceCue >= m_cueLead)
                    {
                        m_phase = Phase.SEARCH;
                        m_timer = m_searchDuration;
                    }
                    break;
                case Phase.SEARCH:
                    m_timer = Mathf.Max(0f, m_timer - dt);
                    scan = ScanEyes();
                    if (!lit && m_timer == 0f) m_phase = Phase.RETREAT;
                    break;
                case Phase.INSPECT_LIGHT:
                    // 走行中も目線の高さで見回し終えてから、発見の反応を返す。
                    m_offset = 0f;
                    m_timer = Mathf.Max(0f, m_timer - dt);
                    scan = ScanEyes();
                    if (m_timer == 0f)
                    {
                        reaction = m_lightReaction;
                        m_holdAltitude = rider.y;
                        m_phase = Phase.RAMPAGE;
                        m_timer = SpiralPortrait.RampageSeconds;
                    }
                    break;
                case Phase.RAMPAGE:
                    m_offset = m_holdAltitude - rider.y;
                    m_timer = Mathf.Max(0f, m_timer - dt);
                    if (m_timer == 0f) m_phase = Phase.RETREAT;
                    break;
                case Phase.RETREAT:
                    float end = -m_patrolHeight;
                    // 見回しや威嚇が終わった直後だけ加速し、霧までは一定速度で降りる。
                    m_timer += dt;
                    float retreatSpeed = m_retreatSpeed * Mathf.SmoothStep(0f, 1f, m_timer / .4f);
                    m_offset = Mathf.MoveTowards(m_offset, end, retreatSpeed * dt);
                    if (m_offset == end)
                    {
                        m_phase = Phase.WAIT;
                        m_timer = m_farPause;
                    }
                    break;
                case Phase.WAIT:
                    m_timer -= dt;
                    if (m_timer <= 0f && !IsIntroduction) BeginApproach();
                    break;
            }

            if (lit && m_phase == Phase.SEARCH)
            {
                m_lightReaction = IsIntroduction ? Reaction.INTRO_SHAKE : Reaction.DISCOVERED;
                m_phase = Phase.INSPECT_LIGHT;
                m_timer = m_searchDuration;
                scan = 0f;
            }

            if (IsIntroduction && (m_phase == Phase.RETREAT || m_phase == Phase.WAIT) && m_offset <= -HideDistance)
            {
                m_hiddenTime += dt;
                if (m_hiddenTime >= .35f) IsIntroduction = false;
            }
            float lightLevel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-HideDistance, -2f, m_offset));
            float eyeOpenness = m_phase == Phase.APPROACH || m_phase == Phase.WAIT
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2.8f, -.9f, m_offset)) : 1f;
            m_portrait.SetAppearance(lightLevel, eyeOpenness);
            m_portrait.Pose(rider.y + m_offset, rider, scan, m_phase == Phase.APPROACH || m_phase == Phase.RETREAT);
            return reaction;
        }
    }
}
