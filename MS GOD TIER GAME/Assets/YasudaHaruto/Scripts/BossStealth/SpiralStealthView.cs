using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>乗車位置から吹き抜けをのぞくカメラ。霧の設定は区間の終了時に元に戻す。</summary>
    internal sealed class SpiralStealthView : MonoBehaviour
    {
        private CinemachineCamera view;
        private bool fog;
        private FogMode mode;
        private Color color;
        private float fogStart, fogEnd, shakeUntil;
        private bool initialized;

        public void Begin()
        {
            fog = RenderSettings.fog;
            mode = RenderSettings.fogMode;
            color = RenderSettings.fogColor;
            fogStart = RenderSettings.fogStartDistance;
            fogEnd = RenderSettings.fogEndDistance;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.008f, .008f, .012f);
            RenderSettings.fogStartDistance = 5f;
            RenderSettings.fogEndDistance = 21f;
            view = new GameObject("Staircase rider camera").AddComponent<CinemachineCamera>();
            view.transform.SetParent(transform, true);
            view.Priority = 1000;
            var lens = view.Lens;
            lens.FieldOfView = 65f;
            view.Lens = lens;
            initialized = true;
        }

        public void SetFarFog(float distanceWeight) =>
            // 手前5mは透明に保ち、吹き抜けの奥だけ、数秒かけて霧の厚みを変える。
            RenderSettings.fogEndDistance = Mathf.MoveTowards(RenderSettings.fogEndDistance,
                Mathf.Lerp(21f, 14f, distanceWeight), Time.deltaTime * 1.5f);

        private const float ShakeSeconds = 1.15f;
        private const float DustEmissionSeconds = 2.5f;
        private const float DustMaxLifetime = 3.4f;

        public void Shake(GameObject dustPrefab)
        {
            shakeUntil = Time.time + ShakeSeconds;
            if (!dustPrefab) return;
            var dust = Instantiate(dustPrefab, DustSourcePosition(), Quaternion.identity);
            // 共用の煙素材は水色に発光する。階段で発生した粒子だけを薄い土色にする。
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_EmissionColor", new Color(.48f, .36f, .24f, .8f));
            tint.SetColor("_EdgeColor", new Color(.30f, .22f, .15f));
            // 煙の輪郭を時間とともに不均一に崩す。模様は既存シェーダーのノイズを使う。
            tint.SetVector("_NoiseScroll", new Vector4(.32f, -.18f, 0f, 0f));
            tint.SetFloat("_NoiseInfluence", .62f);
            tint.SetFloat("_DissolveSoftness", .19f);
            foreach (var emitter in dust.GetComponentsInChildren<ParticleSystem>())
            {
                // この素材は子の Smoke だけが砂埃を放出する。
                if (emitter.emission.burstCount == 0) continue;
                emitter.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = emitter.main;
                main.duration = DustEmissionSeconds;
                main.startLifetime = new ParticleSystem.MinMaxCurve(2.9f, DustMaxLifetime);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                // 最初のひと塊に続いて細く降らせ、揺れが収まった後にも余韻を残す。
                var emission = emitter.emission;
                emission.rateOverTime = 7f;
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 1.6f);
                main.gravityModifier = .45f;
                var shape = emitter.shape;
                // 水平な円から真下へ放出し、重力で画面上部から自然に垂れ落とす。
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 4f;
                var localDown = emitter.transform.InverseTransformDirection(Vector3.down);
                shape.rotation = Quaternion.FromToRotation(Vector3.forward, localDown).eulerAngles;
                shape.radius = 1.25f;
                shape.randomDirectionAmount = 0f;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(.66f, .57f, .50f, .76f), new Color(1f, .94f, .82f, .98f));
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startSize3D = true;
                main.startSizeX = new ParticleSystem.MinMaxCurve(.65f, 1.35f);
                main.startSizeY = new ParticleSystem.MinMaxCurve(.55f, 1.05f);
                var noise = emitter.noise;
                noise.enabled = true;
                noise.strength = .18f;
                noise.frequency = .65f;
                noise.scrollSpeed = .3f;
                emitter.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(tint);
                AddFallingGrains(emitter, tint);
                emitter.Play(false);
            }
            StartCoroutine(FollowDustSource(dust.transform));
            Destroy(dust, DustEmissionSeconds + DustMaxLifetime + .1f);
        }

        private static void AddFallingGrains(ParticleSystem smoke, MaterialPropertyBlock tint)
        {
            // 同じ頭上の範囲から小さい砂粒が先に落ち、その後ろに土煙が広がる。
            var grains = Instantiate(smoke, smoke.transform.parent, false);
            grains.name = "Falling sand grains";
            grains.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = grains.main;
            main.startSizeX = new ParticleSystem.MinMaxCurve(.035f, .095f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(.055f, .13f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 2.6f);
            main.gravityModifier = .8f;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(.57f, .45f, .34f), new Color(1f, .89f, .70f));
            var growth = grains.sizeOverLifetime;
            growth.enabled = false;
            var noise = grains.noise;
            noise.enabled = false;
            var emission = grains.emission;
            emission.rateOverTime = 15f;
            grains.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(tint);
            grains.Play(false);
        }

        private IEnumerator FollowDustSource(Transform source)
        {
            // 走行中も後続の粒子は頭上から入り、すでに落ちた粒子はその場に残る。
            float endTime = Time.time + DustEmissionSeconds;
            while (Time.time < endTime && source && view && view.enabled)
            {
                source.position = DustSourcePosition();
                yield return null;
            }
        }

        private Vector3 DustSourcePosition()
        {
            const float depth = 2.6f;
            float halfHeight = depth * Mathf.Tan(view.Lens.FieldOfView * .5f * Mathf.Deg2Rad);
            Vector3 topEdge = view.transform.position + view.transform.forward * depth + view.transform.up * halfHeight;
            Vector3 source = topEdge + Vector3.up * .85f;
            source.y = Mathf.Max(source.y, view.transform.position.y + 2.8f);
            return source;
        }
        public void Aim(Transform rider, Vector3 focus, float lookWeight, bool snap)
        {
            Vector3 inward = Vector3.ProjectOnPlane(focus - rider.position, Vector3.up).normalized;
            Vector3 position = rider.position + Vector3.up * 1.45f + rider.forward * .75f + inward * .85f;
            Vector3 towardBoss = Vector3.ProjectOnPlane(focus - position, Vector3.up).normalized;
            Vector3 tangent = Vector3.ProjectOnPlane(rider.forward, Vector3.up).normalized;
            Vector3 gaze = Vector3.Lerp(tangent + inward * .25f, towardBoss + tangent * .08f, lookWeight);
            gaze.y = Mathf.Lerp(-.24f, Mathf.Clamp((focus.y - position.y) /
                Mathf.Max(1f, Vector3.ProjectOnPlane(focus - position, Vector3.up).magnitude), -1.15f, 1.2f), lookWeight);
            float shake = Mathf.Clamp01((shakeUntil - Time.time) / ShakeSeconds);
            view.transform.position = position + shake * (rider.right * (.18f * Mathf.Sin(Time.time * 43f)) + Vector3.up * (.12f * Mathf.Sin(Time.time * 32f)));
            var rotation = Quaternion.LookRotation(gaze) * Quaternion.Euler(0f, 0f, shake * 3.5f * Mathf.Sin(Time.time * 22f));
            view.transform.rotation = snap ? rotation : Quaternion.Slerp(view.transform.rotation, rotation, 1f - Mathf.Exp(-5f * Time.deltaTime));
        }

        private void OnDisable()
        {
            if (!initialized) return;
            initialized = false;
            view.enabled = false;
            RenderSettings.fog = fog;
            RenderSettings.fogMode = mode;
            RenderSettings.fogColor = color;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
        }
    }
}
