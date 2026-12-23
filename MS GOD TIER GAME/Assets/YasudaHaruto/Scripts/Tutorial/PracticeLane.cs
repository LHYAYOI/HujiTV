using System.Collections;
using UnityEngine;

namespace YasudaHaruto.Tutorial
{
    /// <summary>1席分の本・的・弾を管理する。的と発射位置は事前配置、弾だけ本編Prefabから発射する。</summary>
    public sealed class PracticeLane : MonoBehaviour
    {
        public Transform Book, Target, Muzzle;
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
            m_size = Target.localScale;
            m_face = Target.localRotation;
        }

        private void Update()
        {
            float t = Time.time * 1.65f + m_rest.x;
            Book.localPosition = m_rest + Vector3.up * (.065f * Mathf.Sin(t));
            if (Time.time > m_delay) Feedback = null;
        }

        public void Show(PRACTICE_STEP step)
        {
            StopAllCoroutines();
            Flying = false;
            Feedback = null;
            ClearShot();
            Check.SetActive(false);
            Target.localScale = m_size;
            Target.localRotation = m_face;
            Target.gameObject.SetActive(step < PRACTICE_STEP.DOOR);
            Ghost.SetActive(step >= PRACTICE_STEP.RESIST);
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
