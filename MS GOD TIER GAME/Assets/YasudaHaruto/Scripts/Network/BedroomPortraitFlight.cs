using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>寝室の額縁の向きだけを乗っ取り、移動・停止・戦闘進行は既存のDirectorに任せる。</summary>
    public sealed class BedroomPortraitFlight : MonoBehaviour
    {
        [SerializeField] private BedRoomPortraitDirector m_director;
        [SerializeField] private Transform m_portrait;
        [SerializeField] private Transform m_bed;
        [SerializeField, Range(0f, 10f)] private float m_flightRollDegrees = 4f;
        [SerializeField, Min(0f)] private float m_flightRollHz = 1.3f;
        private Vector3 m_previous;
        private Quaternion m_heading;
        [SerializeField, Min(.05f)] private float m_bedRiseForFullTilt = 1.2f;
        private float m_bedHeightBeforeCast;
        private bool m_casting;
        private RunAwayPortraitController m_actor;
        private BEDROOM_PORTRAIT_PHASE_TYPE m_previousPhase;

        private void Start()
        {
            m_previous = m_portrait.position;
            m_actor = m_portrait.GetComponentInChildren<RunAwayPortraitController>(true);
            m_heading = m_portrait.rotation;
        }

        public void BeginCast()
        {
            m_bedHeightBeforeCast = m_bed.position.y;
            m_casting = true;
        }

        private void LateUpdate()
        {
            Vector3 position = m_portrait.position;
            Vector3 delta = position - m_previous;
            m_previous = position;
            if (!m_portrait.gameObject.activeInHierarchy) return;
            var phase = m_director.PhaseType;
            if (m_actor && phase != m_previousPhase)
            {
                m_previousPhase = phase;
                switch (phase)
                {
                    case BEDROOM_PORTRAIT_PHASE_TYPE.ESCAPING_TO_TOP:
                    case BEDROOM_PORTRAIT_PHASE_TYPE.ESCAPING_TO_EXIT:
                        m_actor.ChangeState("RunAway");
                        break;
                    case BEDROOM_PORTRAIT_PHASE_TYPE.TOP_WALL_WAITING:
                        m_actor.ChangeState("Idle");
                        break;
                    case BEDROOM_PORTRAIT_PHASE_TYPE.LEFT_ROOM:
                        m_actor.ChangeState("Teleport");
                        break;
                }
            }
            Quaternion goal;
            Vector3 direction = Vector3.ProjectOnPlane(delta, Vector3.up);
            if (phase == BEDROOM_PORTRAIT_PHASE_TYPE.TOP_WALL_WAITING && m_casting)
            {
                // 待機中はベッドを向き、実際に上がった高さに合わせて持ち上げる姿勢を取る。
                float rise = Mathf.InverseLerp(0f, m_bedRiseForFullTilt, m_bed.position.y - m_bedHeightBeforeCast);
                direction = Vector3.ProjectOnPlane(m_bed.position - position, Vector3.up);
                if (direction.sqrMagnitude < .00001f) return;
                goal = Quaternion.LookRotation(direction) * Quaternion.Euler(-32f * rise, 0f, 0f);
                // 待機中の位置はDirectorが毎フレーム基準位置に戻すため、加算は累積しない。
                m_portrait.position = position + Vector3.up * (.35f * rise);
            }
            else if ((phase == BEDROOM_PORTRAIT_PHASE_TYPE.ESCAPING_TO_TOP ||
                      phase == BEDROOM_PORTRAIT_PHASE_TYPE.ESCAPING_TO_EXIT) && direction.sqrMagnitude > .000001f)
            {
                float roll = m_flightRollDegrees * Mathf.Sin(Time.time * (2f * Mathf.PI * m_flightRollHz));
                goal = Quaternion.LookRotation(direction) * Quaternion.Euler(14f, 0f, roll);
            }
            else
            {
                m_heading = m_portrait.rotation;
                return;
            }
            m_heading = Quaternion.Slerp(m_heading, goal, 1f - Mathf.Exp(-8f * Time.deltaTime));
            m_portrait.rotation = m_heading;
        }
    }
}
