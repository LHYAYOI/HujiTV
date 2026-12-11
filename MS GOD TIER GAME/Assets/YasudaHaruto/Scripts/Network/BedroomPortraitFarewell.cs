using System.Collections;
using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>退出経路の終点でベッドの向こうに額縁が見えるのを待ち、光の粒に包んで消す。</summary>
    public sealed class BedroomPortraitFarewell : MonoBehaviour
    {
        [SerializeField] private BedRoomPortraitDirector m_director;
        [SerializeField] private Transform m_portrait;
        [SerializeField] private Transform m_bed;
        [SerializeField] private ParticleSystem m_sparkleTemplate;
        [SerializeField, Min(.1f)] private float m_vanishSeconds = .65f;

        public void OnGatePassStarted() => StartCoroutine(VanishDuringPass());

        private IEnumerator VanishDuringPass()
        {
            var bedMesh = m_bed.GetComponentInChildren<MeshRenderer>();
            while (m_director.PhaseType != BEDROOM_PORTRAIT_PHASE_TYPE.LEFT_ROOM)
                yield return null;

            // ベッドが下がって視線を遮っている間も、ワゴンとベッドは通常通り動き続ける。
            Vector3 center = m_portrait.position + Vector3.down * .4f;
            while (!IsVisibleFromWagon(center + Vector3.up * .6f, bedMesh) ||
                   !IsVisibleFromWagon(center - Vector3.up * .6f, bedMesh))
                yield return null;

            // 元の魔法粒子は術の後始末で非表示になる。退場の粒子は独立して最後まで残す。
            var sparks = Instantiate(m_sparkleTemplate, center, Quaternion.identity);
            sparks.gameObject.SetActive(true);
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = sparks.emission;
            emission.enabled = false;
            sparks.Play();
            for (int i = 0; i < 40; i++)
            {
                Vector3 spread = Random.insideUnitSphere;
                var particle = new ParticleSystem.EmitParams
                {
                    position = spread * .35f,
                    velocity = spread * 1.3f + Vector3.up * .55f,
                    startLifetime = Random.Range(.65f, 1.2f),
                    startSize = Random.Range(.10f, .24f),
                    startColor = Color.Lerp(new Color(.83f, .56f, 1f), Color.white, Random.value)
                };
                sparks.Emit(particle, 1);
            }
            Destroy(sparks.gameObject, 1.5f);

            Vector3 size = m_portrait.localScale;
            Vector3 origin = m_portrait.position;
            for (float t = 0f; t < m_vanishSeconds; t += Time.deltaTime)
            {
                float scale = 1f - Mathf.SmoothStep(0f, 1f, t / m_vanishSeconds);
                m_portrait.localScale = size * scale;
                m_portrait.position = Vector3.Lerp(center, origin, scale);
                yield return null;
            }
            m_portrait.gameObject.SetActive(false);
        }

        private static bool IsVisibleFromWagon(Vector3 center, Renderer bedMesh)
        {
            Camera camera = Camera.main;
            if (!camera) return false;
            Vector3 screen = camera.WorldToViewportPoint(center);
            if (screen.z <= 0f || screen.x < .08f || screen.x > .92f || screen.y < .1f || screen.y > .9f)
                return false;

            Vector3 line = center - camera.transform.position;
            var ray = new Ray(camera.transform.position, line.normalized);
            return !bedMesh || !bedMesh.bounds.IntersectRay(ray, out float distance) || distance >= line.magnitude;
        }
    }
}
