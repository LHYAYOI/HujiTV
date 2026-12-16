using UnityEngine;

namespace YasudaHaruto
{
    public sealed class BedroomDoorSpellGate : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float m_stopDistance = 4f;
        [SerializeField, Min(0.1f)] private float m_departureSeconds = 0.55f;
        [Tooltip("扉の中心から上にずらす注視点の高さ。0なら進入時の視点を維持する。")]
        [SerializeField, Min(0f)] private float m_lookHeight;
        [SerializeField] private DoorAutoOpen m_door;
        [SerializeField] private SplineController2 m_hallway;
        [SerializeField] private CartController m_cart;
        [Header("SE")]
        [SerializeField] private string m_doorCreakSeId = "DoorCreakBig_SE";
        [SerializeField, Min(0f)] private float m_doorCreakSeDelay = 0f;
        private GimmickSplineStop m_stop;
        private TargetableObject m_target;
        private bool m_waiting;
        private bool m_checkedStart;

        private void Start()
        {
            transform.position = m_door.GetComponentInChildren<MeshRenderer>().bounds.center;
            GetComponent<BoxCollider>().enabled = false;
            m_stop = GetComponent<GimmickSplineStop>();
            m_target = GetComponent<TargetableObject>();
            m_door.enabled = false;
        }

        private void LateUpdate()
        {
            if (m_waiting)
                return;

            Vector3 offset = transform.position - m_cart.transform.position;
            offset.y = 0f;
            // StageSpline が開始位置を適用した後に判定する。廊下の始点は扉の停止範囲内にある。
            // そこで開始した場合は出口を開き、寝室側から接近するカートだけを停止させる。
            if (!m_checkedStart)
            {
                m_checkedStart = true;
                if (m_cart.CurrentSpline == m_hallway.Spline &&
                    offset.sqrMagnitude <= m_stopDistance * m_stopDistance)
                {
                    m_door.enabled = true;
                    m_door.Open();
                    gameObject.SetActive(false);
                    return;
                }
            }
            if (offset.sqrMagnitude > m_stopDistance * m_stopDistance || m_cart.Speed <= 0f)
                return;

            var hit = new HitData();
            hit.SetHitObject(m_cart.gameObject);
            m_stop.StopHit(hit);
            if (m_cart.Speed == 0f)
            {
                // Hold the cart until the opening spell hits.
                m_cart.enabled = false;
                m_waiting = true;
                GetComponent<BoxCollider>().enabled = true;
                m_target.SetTargetable(true);
                // 照準と当たり判定は扉の中央に残し、停車中の注視点だけを上げる。
                var cameras = CameraManager.Instance;
                if (m_lookHeight > 0f && cameras)
                {
                    var focus = new GameObject("Bedroom door focus");
                    focus.transform.SetParent(transform, false);
                    focus.transform.position = transform.position + Vector3.up * m_lookHeight;
                    cameras.SwitchCamera("BattleCamera");
                    cameras.RegisterLookTarget(focus);
                    cameras.SetLookTarget(.65f);
                }
            }
        }

        public void OnSpellHit(HitData hit)
        {
            if (!m_waiting || m_door.IsOpen || hit?.GetMagicData == null ||
                hit.GetMagicData.MagicType != MAGIC_TYPE.OPEN)
                return;

            m_target.SetTargetable(false);
            var bullet = hit.GetHitObjectComponent<MagicBulletController>();
            if (bullet != null)
            {
                var impact = new HitData();
                impact.SetHitObject(gameObject);
                bullet.HitProcess(impact);
            }
            m_door.Open();
            if (AudioManager.Instance != null && !string.IsNullOrEmpty(m_doorCreakSeId))
            {
                AudioManager.Instance.PlaySE(m_doorCreakSeId, m_door.transform.position, m_doorCreakSeDelay);
            }
            m_door.enabled = true;
            m_stop.Move();
            m_cart.SetSpeed(0f);
            m_cart.enabled = true;
            // 命中を合図に乗車視点へ戻し、扉のアニメーションと並行して通常走行速度まで加速する。
            CameraManager.Instance?.SwitchCamera("FPSCamera");
            m_cart.AccelerateCart(m_departureSeconds);
            gameObject.SetActive(false);
        }
    }
}
