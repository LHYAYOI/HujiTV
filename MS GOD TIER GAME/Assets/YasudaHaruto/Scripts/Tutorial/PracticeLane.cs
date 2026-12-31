using System.Collections;
using UnityEngine;

namespace YasudaHaruto.Tutorial
{
    /// <summary>1席分の本・的・弾を管理する。的と発射位置は事前配置、弾だけ本編Prefabから発射する。</summary>
    public sealed class PracticeLane : MonoBehaviour
    {
        public Transform Book, Target, Muzzle;
        public PracticeRide Ride;
        public Transform[] Rings;
        [Min(0)] public float Drift = .12f;
        private Vector3 m_center;
        private float m_success = -10, m_depart;
        private Quaternion m_bookRest;
        private PRACTICE_STEP m_step;
        public TargetableObject Miss;
        private MagicBulletController m_shot;
        public GameObject Ghost, Check;
        public Color Tint = Color.white;
        public string Feedback { get; private set; }
        public bool Flying { get; private set; }
        private Vector3 m_rest, m_size;
        private Quaternion m_face;
        private float m_delay;

        private void Awake()
        {
            m_rest = Book.localPosition;
            m_bookRest = Book.localRotation;
            m_center = Target.localPosition;
            m_size = Target.localScale;
            m_face = Target.localRotation;
        }

        private void Update()
        {
            float t = Time.time * 1.65f + m_rest.x;
            if (m_step == PRACTICE_STEP.EXIT) m_depart += Time.deltaTime;
            float pulse = Mathf.Sin(Mathf.PI * Mathf.Clamp01((Time.time - m_success) / .68f));
            Book.localRotation = m_bookRest * Quaternion.AngleAxis(10 * pulse * Mathf.Sign(m_rest.x), Vector3.up);
            Book.localPosition = m_rest + Vector3.up * (.065f * Mathf.Sin(t) + .24f * pulse)
                + Vector3.right * (Mathf.Sign(m_rest.x) * 4 * m_depart * m_depart);
            PositionBoard();
            if (Time.time > m_delay) Feedback = null;
        }

        // 左右の看板に別々の位相を与え、当たり判定も照準も絵と一緒に動かす。
        private void PositionBoard()
        {
            if (m_step >= PRACTICE_STEP.CAVE) return;
            float phase = Time.time * 1.32f + m_center.x * 2;
            float angle = phase + .32f * Mathf.Sin(.81f * phase);
            float radius = Drift * (.85f + .15f * Mathf.Sin(1.74f * phase));
            Target.localPosition = m_center + new Vector3(
                Mathf.Cos(angle) * radius, Mathf.Sin(angle * 1.12f) * radius,
                .07f * Mathf.Sin(phase * .64f));
        }

        public void Show(PRACTICE_STEP step)
        {
            bool cave = step >= PRACTICE_STEP.CAVE;
            m_step = step;
            if (cave)
            {
                Book.gameObject.SetActive(step == PRACTICE_STEP.TARGET || step == PRACTICE_STEP.HIT);
                Target.localPosition = m_center;
            }
            m_depart = 0;
            m_success = -10;
            PositionBoard();
            foreach (var ring in Rings) ring.gameObject.SetActive(step < PRACTICE_STEP.RESIST || step == PRACTICE_STEP.TARGET);
            StopAllCoroutines();
            Flying = false;
            Feedback = null;
            ClearShot();
            Check.SetActive(false);
            Target.localScale = m_size;
            Target.localRotation = m_face;
            Target.gameObject.SetActive(step < PRACTICE_STEP.DOOR || step == PRACTICE_STEP.TARGET || step == PRACTICE_STEP.READ || step == PRACTICE_STEP.HIT);
            Ghost.SetActive(cave ? step != PRACTICE_STEP.TARGET : step >= PRACTICE_STEP.RESIST);
        }

        public void Celebrate()
        {
            Check.SetActive(true);
            m_success = Time.time;
        }

        public void Notify(string text)
        {
            Feedback = text;
            m_delay = Time.time + 1.8f;
        }

        private void OnDisable() => ClearShot();

        private void ClearShot()
        {
            if (m_shot) Destroy(m_shot.gameObject);
            m_shot = null;
            Flying = false;
        }

        public bool Arrived { get; private set; }

        public IEnumerator Shoot(PracticeEffects effects, PLAYER_SLOT seat, byte magic, MAGIC_CAST_DIRECTION direction,
            Vector3 end, bool hit, bool destroy)
        {
            Arrived = false;
            Flying = true;
            Miss.transform.position = end;
            var aim = hit ? effects.Target(seat) : Miss;
            m_shot = effects.Launch(seat, magic, direction, Muzzle, aim, hit);
            // スコア判定は本編の追尾弾が実際に的に届いたフレームで行う。
            while (m_shot && (m_shot.transform.position - aim.transform.position).sqrMagnitude > .0025f)
                yield return null;
            if (!m_shot)
            {
                if (hit) effects.FinishShot(seat, true);
                Flying = false;
                yield break;
            }
            Arrived = true;
            if (hit)
            {
                var data = new HitData();
                data.SetHitObject(aim.gameObject);
                m_shot.HitProcess(data);
            }
            else Destroy(m_shot.gameObject);
            m_shot = null;
            if (hit && Target.gameObject.activeSelf)
            {
                for (float t = 0; t < 1; t += Time.deltaTime / .32f)
                {
                    Target.localRotation = m_face * Quaternion.Euler(0, 0, 14 * Mathf.Sin(12 * t) * (1 - t));
                    if (destroy) Target.localScale = m_size * (1 + .18f * Mathf.Sin(t * Mathf.PI) - t * t);
                    yield return null;
                }
                Target.localRotation = m_face;
                if (destroy) Target.gameObject.SetActive(false);
            }
            Flying = false;
        }
    }
}
