using UnityEngine;

namespace YasudaHaruto
{
    public sealed class BedroomDoorSpellGate : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float m_stopDistance = 4f;
        [SerializeField, Min(0.1f)] private float m_departureSeconds = 0.55f;
        [Header("寝室出口の目印")]
        [Tooltip("停車中に見る位置。照準・衝突判定は扉の中央のまま。")]
        [SerializeField] private Transform m_focus;
        [Tooltip("扉が開いた時の床霧と煙の発生位置。流れる向きは扉側で決定する。")]
        [SerializeField] private Transform m_fogOrigin;
        [Tooltip("注視点の指定がない場合の扉中央からの高さ。0なら進入時の視点を維持する。")]
        [SerializeField, Min(0f)] private float m_lookHeight;
        [SerializeField] private DoorAutoOpen m_door;
        [SerializeField] private SplineController2 m_hallway;
        [SerializeField] private CartController m_cart;
        [Header("SE")]
        [SerializeField] private string m_doorCreakSeId = "DoorCreakBig_SE";
        [SerializeField, Min(0f)] private float m_doorCreakSeDelay = 0f;
        [Header("Open spell")]
        [SerializeField] private Material m_glowMaterial;
        [SerializeField, Min(0)] private float m_glowIntensity = 3.5f;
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
                    OpenDoor();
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
                if (cameras && (m_focus || m_lookHeight > 0f))
                {
                    if (!m_focus)
                    {
                        m_focus = new GameObject("Bedroom door focus").transform;
                        m_focus.SetParent(transform, false);
                        m_focus.position = transform.position + Vector3.up * m_lookHeight;
                    }

                    cameras.SwitchCamera("BattleCamera");
                    cameras.RegisterLookTarget(m_focus.gameObject);
                    cameras.SetLookTarget(.65f);
                }
            }
        }

        private void OpenDoor()
        {
            // DoorAutoOpen は Open 内で開く方向に合わせて霧を置き直す。
            // その直後に共通の親を移し、床霧と煙の相対位置・向きはそのまま保つ。
            m_door.Open();
            if (!m_fogOrigin) return;

            var smoke = m_door.GetComponentInChildren<LightShaftLab.DoorSmoke>(true);
            if (smoke) smoke.transform.position = m_fogOrigin.position;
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
            OpenDoor();
            // このゲートは直後に無効になるため、扉側で開度に同期する。
            if (m_glowMaterial) m_door.StartCoroutine(GlowOnOpen());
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

        private System.Collections.IEnumerator GlowOnOpen()
        {
            var slots = new System.Collections.Generic.List<(MeshRenderer renderer, int index)>();
            foreach (var part in m_door.GetComponentsInChildren<MeshRenderer>())
            {
                var materials = part.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] == m_glowMaterial) slots.Add((part, i));
            }
            var block = new MaterialPropertyBlock();
            int emission = Shader.PropertyToID("_EmissionColor");
            while (m_door)
            {
                float t = m_door.Progress;
                float glow = Mathf.SmoothStep(0, 1, t / .14f)
                    * (1f - Mathf.SmoothStep(0, 1, (t - .55f) / .45f));
                foreach (var (part, index) in slots)
                {
                    if (!part) continue;
                    part.GetPropertyBlock(block, index);
                    block.SetColor(emission, Color.white * (glow * m_glowIntensity));
                    part.SetPropertyBlock(block, index);
                }
                if (t >= 1f) yield break;
                yield return null;
            }
        }
    }
}
