using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>ワゴンと額縁の高低差で巡回を進める。停車中も見回りと退避時間は進む。</summary>
    public sealed class SpiralPortraitPatrol : MonoBehaviour
    {
        [SerializeField, Min(.1f), Tooltip("乗客に対する額縁の上下速度（m/秒）")]
        private float m_verticalSpeed = 1f;
        [SerializeField, Min(.1f), Tooltip("上下それぞれの折り返し点と乗客の高低差（m）")]
        private float m_patrolHeight = 12f;
        [SerializeField, Min(0f), Tooltip("折り返し点に留まる安全時間（秒）")]
        private float m_farPause = 8f;
        [SerializeField, Min(.1f), Tooltip("接近音を1回鳴らす高低差（m）")]
        private float m_warningRange = 11f;
        [SerializeField, Min(.1f), Tooltip("接近音から額縁を見せ始めるまでの最短時間（秒）")]
        private float m_cueLead = .8f;
        [SerializeField, Min(.1f), Tooltip("同じ高さで目を2往復させる時間（秒）")]
        private float m_searchDuration = 2.4f;
        [SerializeField, Min(.1f), Tooltip("入口の演出で額縁が降りてくる速さ（m/秒）")]
        private float m_introSpeed = 3f;
        [SerializeField, Min(1f), Tooltip("退避時に額縁が黒い霧に隠れる、乗客との高低差（m）")]
        private float m_hideDistance = 7f;

        public enum Reaction { NONE, INTRO_SHAKE, DISCOVERED }
        public bool IsIntroduction { get; private set; }

        private enum Phase { APPROACH, SEARCH, RETREAT, WAIT }
        private Phase m_phase;
        private SpiralPortrait m_portrait;
        private AudioClip m_cue;
        private float m_offset, m_side, m_timer;
        private bool m_warned, m_detected;
        private float m_timeSinceCue;
        private float m_hiddenTime;

        private float HideDistance => Mathf.Min(m_hideDistance, m_patrolHeight);
        // カメラは巡回軌道を追い、額縁自身の小さな浮遊は乗客から見えるように残す。
        public float PatrolAltitude(float riderEyeHeight) => riderEyeHeight + m_offset;
        // 退避する額縁だけを濃霧で見送る。非表示になったら走路の視界を戻す。
        public float FarFogWeight => m_phase == Phase.RETREAT && m_portrait.IsVisible
            ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HideDistance * .35f, HideDistance, Mathf.Abs(m_offset)))
            : 0f;
        // 接近音を合図に、同じ高さに届くまで全距離を使って徐々に濃くする。
        public float WarningWeight => m_warned && m_phase != Phase.WAIT
            ? Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(m_offset) /
                (m_phase == Phase.RETREAT ? HideDistance : m_warningRange))
            : 0f;

        // 遠くにいる間は乗客の目線を水平に保ち、警告の後で額縁を追い始める。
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
            m_offset = m_patrolHeight;
            m_side = 1f;
            IsIntroduction = true;
            m_hiddenTime = 0f;
            BeginApproach();
            m_portrait.Pose(rider.y + m_offset, rider, 0f);
        }

        private void BeginApproach()
        {
            m_phase = Phase.APPROACH;
            m_portrait.SetVisible(false);
            m_timeSinceCue = 0f;
            m_warned = false;
            m_detected = false;
        }

        /// <returns>入口の威嚇と、通常巡回の発見を区別して一度だけ通知する。</returns>
        public Reaction Advance(Vector3 rider, bool lit, float dt)
        {
            var reaction = Reaction.NONE;
            float scan = 0f;
            switch (m_phase)
            {
                case Phase.APPROACH:
                    m_offset = Mathf.MoveTowards(m_offset, 0f, (IsIntroduction ? m_introSpeed : m_verticalSpeed) * dt);
                    if (!m_warned && Mathf.Abs(m_offset) <= m_warningRange)
                    {
                        m_warned = true;
                        m_portrait.PlayApproach(m_cue);
                    }
                    if (m_warned)
                    {
                        if (m_timeSinceCue >= m_cueLead) m_portrait.SetVisible(true);
                        m_timeSinceCue += dt;
                    }
                    if (m_offset == 0f && m_timeSinceCue >= m_cueLead && m_portrait.IsVisible)
                    {
                        m_phase = Phase.SEARCH;
                        m_timer = m_searchDuration;
                    }
                    break;
                case Phase.SEARCH:
                    m_timer = Mathf.Max(0f, m_timer - dt);
                    scan = IsIntroduction ? 0f : Mathf.Sin((1f - m_timer / m_searchDuration) * Mathf.PI * 4f);
                    // 目が一往復してから、残りの見回り時間に点灯していれば一度だけ発見する。
                    if (!m_detected && (IsIntroduction || lit) && m_timer <= m_searchDuration * .5f)
                    {
                        reaction = IsIntroduction ? Reaction.INTRO_SHAKE : Reaction.DISCOVERED;
                        m_detected = true;
                    }
                    if (m_timer == 0f)
                    {
                        m_side = -m_side;
                        m_phase = Phase.RETREAT;
                    }
                    break;
                case Phase.RETREAT:
                    float end = m_side * m_patrolHeight;
                    m_offset = Mathf.MoveTowards(m_offset, end, (IsIntroduction ? m_introSpeed : m_verticalSpeed) * dt);
                    if (Mathf.Abs(m_offset) >= HideDistance) m_portrait.SetVisible(false);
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

            // カメラの向きに関係なく全レンダラー（目の反射を含む）が消えた後、一拍おいて発進する。
            if (IsIntroduction && (m_phase == Phase.RETREAT || m_phase == Phase.WAIT) && !m_portrait.IsVisible)
            {
                m_hiddenTime += dt;
                if (m_hiddenTime >= .35f) IsIntroduction = false;
            }
            m_portrait.Pose(rider.y + m_offset, rider, scan);
            return reaction;
        }
    }
}
