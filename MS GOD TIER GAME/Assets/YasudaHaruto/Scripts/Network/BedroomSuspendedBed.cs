using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace YasudaHaruto
{
    public sealed class BedroomSuspendedBed : MonoBehaviour
    {
        [SerializeField] private BedRoomPortraitDirector m_director;
        [SerializeField] private BedroomBedClearance m_clearance;
        [SerializeField] private BedroomLiftAura m_aura;
        [SerializeField] private BedroomLiftAura m_portraitAura;
        [SerializeField] private Transform m_portrait;
        [SerializeField] private Transform m_bedExit;
        [SerializeField, Min(.5f)] private float m_departureDelay = .9f;
        [SerializeField] private Transform m_bed;
        [SerializeField] private CartController m_cart;
        [SerializeField] private GameObject m_dust;
        [SerializeField, Min(.1f)] private float m_height = 3.2f;
        [SerializeField, Range(0f, 2f)] private float m_impactStrength = 1f;
        [Header("SE 設定")]
        [SerializeField] private string m_pictureMagicSeId = "PictureMagic_SE";
        [SerializeField] private string m_bedLiftSeId = "Bed_SE";
        private CinemachineBrain m_brain;
        private float m_impactStart;
        private bool m_started;
        private bool m_holding;

        // 注視が落ち着くのを待ち、停車中に額縁からベッドへ光を移す。
        public void BeginLift()
        {
            if (m_started) return;
            m_started = true;
            StartCoroutine(HoldUntilDeparture());
            StartCoroutine(Lift());
        }

        private IEnumerator HoldUntilDeparture()
        {
            if (!m_cart.enabled) yield break;
            m_cart.enabled = false;
            m_holding = true;
            while (m_director.PhaseType != BEDROOM_PORTRAIT_PHASE_TYPE.ESCAPING_TO_EXIT &&
                   m_director.PhaseType != BEDROOM_PORTRAIT_PHASE_TYPE.LEFT_ROOM)
                yield return null;
            // Director が速度を戻した後も、額縁を一拍先行させる。
            yield return new WaitForSeconds(m_departureDelay);
            ReleaseCart();
        }

        private void OnDisable()
        {
            ReleaseCart();
            CinemachineCore.CameraUpdatedEvent.RemoveListener(ShakeOnImpact);
        }

        // ブレンド中も最終的な乗車カメラに着地の衝撃を加える。前フレームの揺れは持ち越さない。
        private void ShakeOnImpact(CinemachineBrain brain)
        {
            if (brain != m_brain) return;
            float t = Time.time - m_impactStart;
            if (t >= .9f)
            {
                CinemachineCore.CameraUpdatedEvent.RemoveListener(ShakeOnImpact);
                return;
            }
            float weight = m_impactStrength * Mathf.Pow(1f - t / .9f, 2);
            float hit = Mathf.Cos(t * 32f) * weight;
            var rotation = brain.State.GetFinalOrientation();
            var offset = new Vector3(.026f * Mathf.Sin(t * 32f) * weight, -.105f * hit, 0);
            brain.OutputCamera.transform.SetPositionAndRotation(brain.State.GetFinalPosition() + rotation * offset,
                rotation * Quaternion.Euler(4.2f * hit, .75f * weight * Mathf.Sin(t * 43f), -.85f * hit));
        }

        private void ReleaseCart()
        {
            if (m_holding && m_cart) m_cart.enabled = true;
            m_holding = false;
        }

        private IEnumerator Lift()
        {
            Vector3 floor = m_bed.position;
            Quaternion rest = m_bed.rotation;
            Vector3 top = floor + Vector3.up * m_height;
            m_clearance.WatchPass(m_bedExit);
            yield return new WaitForSeconds(.85f);
            m_portraitAura.Show();
            PlaySeIfConfigured(m_pictureMagicSeId, m_portrait != null ? m_portrait.position : transform.position);
            yield return new WaitForSeconds(.82f);
            m_aura.Show();
            yield return new WaitForSeconds(.65f);
            PlaySeIfConfigured(m_bedLiftSeId, m_bed != null ? m_bed.position : transform.position);
            for (float t = 0; t < 1.15f; t += Time.deltaTime)
            {
                m_bed.position = Vector3.Lerp(floor, top, Mathf.SmoothStep(0, 1, t / 1.15f));
                yield return null;
            }
            m_bed.position = top;
            while (m_director.PhaseType != BEDROOM_PORTRAIT_PHASE_TYPE.LEFT_ROOM &&
                   (m_director.PhaseType != BEDROOM_PORTRAIT_PHASE_TYPE.ESCAPING_TO_EXIT ||
                    !m_clearance.Passed(m_portrait.position, .35f)))
                yield return null;

            // 額縁が抜けた後は高さを固定し、傾きと光だけを不安定にする。
            for (float t = 0; !m_clearance.HasCleared; t += Time.deltaTime)
            {
                float strain = Mathf.SmoothStep(0, 1, t / .65f);
                m_bed.rotation = rest * Quaternion.Euler(
                    strain * 2.8f * Mathf.Sin(t * 17), 0, strain * 3.6f * Mathf.Sin(t * 24));
                float pulse = .5f + .25f * (Mathf.Sin(t * 24) + Mathf.Sin(t * 37));
                m_aura.Intensity = Mathf.Lerp(1f, .1f + .42f * pulse, strain);
                yield return null;
            }

            m_aura.Hide();
            m_aura.Intensity = 0;
            // 視点が抜けた時点で最初の衝撃を出し、次の反動に着地を合わせる。
            var camera = Camera.main;
            if (camera && camera.TryGetComponent(out m_brain) && m_brain.isActiveAndEnabled)
            {
                m_impactStart = Time.time;
                CinemachineCore.CameraUpdatedEvent.AddListener(ShakeOnImpact);
            }
            else CameraManager.Instance?.ShakeCameraInVHF(.9f, 4.2f * m_impactStrength, .75f, .85f);

            Quaternion tilt = m_bed.rotation;
            const float fallSeconds = .39f;
            for (float t = 0; t < fallSeconds; t += Time.deltaTime)
            {
                float u = t / fallSeconds;
                m_bed.SetPositionAndRotation(Vector3.Lerp(top, floor, u * u), Quaternion.Slerp(tilt, rest, u));
                yield return null;
            }
            m_bed.SetPositionAndRotation(floor, rest);
            // 床には着地煙を残し、左右に分かれた煙が後方から視界の下端へ追いつく。
            var origin = m_clearance.FloorCenter;
            Destroy(Instantiate(m_dust, origin, m_cart.transform.rotation), 4f);
            var eye = camera ? camera.transform : m_cart.transform;
            for (int side = -1; side <= 1; side += 2)
                StartCoroutine(Trail(eye, origin, side));
        }

        private IEnumerator Trail(Transform eye, Vector3 origin, int side)
        {
            var cloud = Instantiate(m_dust, origin, eye.rotation);
            cloud.transform.localScale *= .42f;
            Destroy(cloud, 3.5f);
            for (float t = 0; t < .85f && eye && cloud; t += Time.deltaTime)
            {
                float u = t / .85f;
                Vector3 rear = eye.position - eye.forward * 1.1f - eye.up * .95f + eye.right * side;
                Vector3 front = eye.position + eye.forward * 2.1f - eye.up * .83f + eye.right * (side * 1.28f);
                cloud.transform.position = u < .4f ? Vector3.Lerp(origin, rear, u / .4f)
                    : Vector3.Lerp(rear, front, (u - .4f) / .6f);
                yield return null;
            }
        }

        private static void PlaySeIfConfigured(string seId, Vector3 position)
        {
            if (string.IsNullOrEmpty(seId) || AudioManager.Instance == null)
            {
                return;
            }

            AudioManager.Instance.PlaySE(seId, position);
        }
    }
}
