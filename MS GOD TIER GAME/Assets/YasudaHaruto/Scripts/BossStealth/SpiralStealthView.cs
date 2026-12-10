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
        private float gazeSlope;
        private float introLean, lowerLean;
        private float introClock, introTracking;
        private bool portraitEnteredView;
        private MeshFilter shaftFog;
        private Material fogMaterial;

        public void Begin(Shader shaftFogShader)
        {
            view = new GameObject("Staircase rider camera").AddComponent<CinemachineCamera>();
            view.transform.SetParent(transform, true);
            view.Priority = 1000;
            var lens = view.Lens;
            lens.FieldOfView = 65f;
            view.Lens = lens;
            CreateShaftFog(shaftFogShader);
            initialized = true;
            ApplyStairFog();
        }

        private void OnEnable()
        {
            if (initialized) ApplyStairFog();
        }

        private void ApplyStairFog()
        {
            view.enabled = true;
            shaftFog.gameObject.SetActive(true);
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
        }

        private void CreateShaftFog(Shader shader)
        {
            // 吹き抜けを横切る霧を一つのメッシュにまとめ、深いほど多くの層越しに見る。
            const int layers = 40;
            const float radius = 12f;
            var vertices = new Vector3[layers * 4];
            var colors = new Color32[vertices.Length];
            var indices = new int[layers * 6];
            for (int i = 0; i < layers; i++)
            {
                float depth = (float)i / (layers - 1);
                float y = -Mathf.Lerp(2.5f, 9f, depth);
                int v = i * 4;
                vertices[v] = new Vector3(-radius, y, -radius);
                vertices[v + 1] = new Vector3(radius, y, -radius);
                vertices[v + 2] = new Vector3(radius, y, radius);
                vertices[v + 3] = new Vector3(-radius, y, radius);
                var tint = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * depth * .32f));
                for (int j = 0; j < 4; j++) colors[v + j] = tint;
                int k = i * 6;
                indices[k] = indices[k + 3] = v;
                indices[k + 1] = v + 1;
                indices[k + 2] = indices[k + 4] = v + 2;
                indices[k + 5] = v + 3;
            }
            shaftFog = new GameObject("Fog below staircase").AddComponent<MeshFilter>();
            shaftFog.transform.SetParent(transform, true);
            shaftFog.sharedMesh = new Mesh { name = "Shaft fog", vertices = vertices, colors32 = colors, triangles = indices };
            var renderer = shaftFog.gameObject.AddComponent<MeshRenderer>();
            fogMaterial = new Material(shader);
            renderer.sharedMaterial = fogMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var upper = Instantiate(shaftFog, shaftFog.transform, false);
            upper.name = "Fog above staircase";
            upper.transform.localPosition = Vector3.up * 2f;
            upper.transform.localRotation = Quaternion.identity;
            upper.transform.localScale = new Vector3(1f, -1f, 1f);
        }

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
        public void Aim(Transform rider, Vector3 focus, Vector3 portraitPosition, float lookWeight, float portraitLight, bool introduction, bool approachingEdge, bool snap)
        {
            Vector3 inward = Vector3.ProjectOnPlane(focus - rider.position, Vector3.up).normalized;
            fogMaterial.SetVector("_PortraitPosition", portraitPosition);
            fogMaterial.SetFloat("_Glow", portraitLight);
            shaftFog.transform.position = new Vector3(focus.x, rider.position.y + 1.45f, focus.z);
            if (introduction && !approachingEdge && !snap) introClock += Time.deltaTime;
            float glance = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.2f, 2.1f, introClock));
            float lean = introduction ? glance * Mathf.Lerp(.55f, 1f, introTracking) : 0f;
            introLean = snap ? lean : Mathf.MoveTowards(introLean, lean, Time.deltaTime);
            // 深く見下ろすときだけ視点を吹き抜け側へ寄せ、手前の段越しに額縁を追う。
            float depth = rider.position.y + 1.45f - focus.y;
            float targetLowerLean = introduction ? 0f : 1.35f * lookWeight *
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, 7f, depth));
            lowerLean = snap ? targetLowerLean : Mathf.MoveTowards(lowerLean, targetLowerLean, 1.5f * Time.deltaTime);
            Vector3 position = rider.position + Vector3.up * 1.45f + rider.forward * .75f + inward * (.85f + Mathf.Max(.7f * introLean, lowerLean));
            float shake = Mathf.Clamp01((shakeUntil - Time.time) / ShakeSeconds);
            view.transform.position = position + shake * (rider.right * (.18f * Mathf.Sin(Time.time * 43f)) + Vector3.up * (.12f * Mathf.Sin(Time.time * 32f)));
            Vector3 toCenter = Vector3.ProjectOnPlane(focus - view.transform.position, Vector3.up);
            float bossSlope = Mathf.Clamp((focus.y - view.transform.position.y) /
                Mathf.Max(1f, toCenter.magnitude), introduction ? -1.15f - 1.65f * introLean : -6f, 6f);
            float targetSlope = Mathf.Lerp(-.24f, bossSlope, lookWeight);
            if (introduction)
            {
                // 先に吹き抜けを少し見下ろし、霧から画面下に現れた額縁を遅れて追う。
                Vector3 delta = portraitPosition - view.transform.position;
                float elevation = Mathf.Atan2(delta.y, Vector3.ProjectOnPlane(delta, Vector3.up).magnitude);
                float lowerEdge = Mathf.Atan(gazeSlope) - view.Lens.FieldOfView * .5f * Mathf.Deg2Rad;
                if (glance > 0f && elevation >= lowerEdge && delta.y > -7f) portraitEnteredView = true;
                if (portraitEnteredView) introTracking = Mathf.MoveTowards(introTracking, 1f, Time.deltaTime / 3f);
                targetSlope = Mathf.Lerp(-1.2f * glance, bossSlope, Mathf.SmoothStep(0f, 1f, introTracking));
            }
            gazeSlope = snap ? targetSlope : Mathf.Lerp(gazeSlope, targetSlope, 1f - Mathf.Exp(-5f * Time.deltaTime));
            view.transform.rotation = Quaternion.LookRotation(toCenter.normalized + Vector3.up * gazeSlope)
                * Quaternion.Euler(0f, 0f, shake * 3.5f * Mathf.Sin(Time.time * 22f));
        }

        private void OnDisable()
        {
            if (!initialized) return;
            view.enabled = false;
            shaftFog.gameObject.SetActive(false);
            RenderSettings.fog = fog;
            RenderSettings.fogMode = mode;
            RenderSettings.fogColor = color;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
        }

        private void OnDestroy()
        {
            if (shaftFog && shaftFog.sharedMesh) Destroy(shaftFog.sharedMesh);
            if (fogMaterial) Destroy(fogMaterial);
        }
    }
}
