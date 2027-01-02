using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>乗車位置から吹き抜けをのぞくカメラ。霧の設定は区間の終了時に元に戻す。</summary>
    internal sealed class SpiralStealthView : MonoBehaviour
    {
        private CinemachineCamera view;
        private CinemachineCamera managedCamera;
        private Vector3 managedCameraBaseLocalPos;
        private bool hasManagedCameraBaseLocalPos;
        private float currentManagedForwardLean;
        private float currentManagedInwardLean;
        private GameObject managedLookTarget;
        private string managedCameraName;
        private bool usingManagedCamera;
        private bool fog;
        private FogMode mode;
        private Color color;
        private float fogStart, fogEnd, shakeUntil;
        private bool initialized;
        private bool fogApplied;
        private bool battleFogOnly;
        private float gazeSlope;
        private float introLean, lowerLean;
        private float introClock, introTracking;
        private bool portraitEnteredView;
        private MeshFilter shaftFog;
        private Material fogMaterial;
        private ParticleSystem bottomFogParticles;
        private static readonly Color DefaultFogGlowColor = new Color(.93f, .65f, .32f, 1f);

        public void Begin(Shader shaftFogShader, string portraitCameraName = null)
        {
            battleFogOnly = false;
            managedCameraName = portraitCameraName;
            if (!TryBindManagedCamera(portraitCameraName))
            {
                EnsureRiderCamera();
            }
            EnsureShaftFog(shaftFogShader);
            SetBattleFogParticlesActive(false, true);
            SetShaftFogGlowStyle(DefaultFogGlowColor, 1f);
            initialized = true;
            ApplyStairFog(true);
        }

        /// <summary>黒フォグ内の光の色と広がり倍率を設定する。</summary>
        public void SetShaftFogGlowStyle(Color glowColor, float radiusScale)
        {
            if (!fogMaterial) return;
            fogMaterial.SetColor("_GlowColor", glowColor);
            fogMaterial.SetFloat("_GlowRadiusScale", Mathf.Max(0.1f, radiusScale));
        }

        /// <summary>肖像画戦のカメラだけ止め、上下の黒いフォグと下側のパーティクルをボス戦でも維持・再生する。</summary>
        public void BeginBattleFog(Shader shaftFogShader, ParticleSystem fogParticlePrefab = null, float bottomOffsetY = -3.5f)
        {
            battleFogOnly = true;
            ResetManagedCameraLocalPosition();
            EnsureShaftFog(shaftFogShader);
            EnsureBattleFogParticles(fogParticlePrefab, bottomOffsetY);
            initialized = true;
            if (!enabled) enabled = true;
            ApplyStairFog(false);
            SetBattleFogParticlesActive(true, false);
            SetShaftFogGlowStyle(DefaultFogGlowColor, 1f);
            if (fogMaterial) fogMaterial.SetFloat("_Glow", 0f);
        }

        public void UpdateBattleFog(Vector3 shaftCenter, float eyeWorldY, float bottomOffsetY = -3.5f)
        {
            if (!shaftFog) return;
            if (fogMaterial) fogMaterial.SetFloat("_Glow", 0f);
            shaftFog.transform.position = new Vector3(shaftCenter.x, eyeWorldY, shaftCenter.z);
            if (bottomFogParticles) bottomFogParticles.transform.localPosition = new Vector3(0f, bottomOffsetY, 0f);
        }

        /// <summary>ボス撃破後などに新規発生だけ止めて自然に消えさせる。</summary>
        public void StopBattleFogParticles()
        {
            if (bottomFogParticles) bottomFogParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        public void EndBattleFog()
        {
            if (enabled) enabled = false;
            else RestoreStairFog();
        }

        private bool TryBindManagedCamera(string cameraName)
        {
            usingManagedCamera = false;
            managedCamera = null;
            if (string.IsNullOrEmpty(cameraName) || CameraManager.Instance == null)
            {
                return false;
            }

            CinemachineCamera cam = CameraManager.Instance.GetCameraByName(cameraName).GetCamera();
            if (cam == null)
            {
                return false;
            }

            managedCamera = cam;
            usingManagedCamera = true;
            if (!hasManagedCameraBaseLocalPos)
            {
                managedCameraBaseLocalPos = managedCamera.transform.localPosition;
                hasManagedCameraBaseLocalPos = true;
            }
            currentManagedForwardLean = 0f;
            currentManagedInwardLean = 0f;
            if (managedLookTarget == null)
            {
                managedLookTarget = new GameObject("Portrait Camera Look Target");
            }
            return true;
        }

        private void ResetManagedCameraLocalPosition()
        {
            if (managedCamera != null && hasManagedCameraBaseLocalPos)
            {
                managedCamera.transform.localPosition = managedCameraBaseLocalPos;
            }
            currentManagedForwardLean = 0f;
            currentManagedInwardLean = 0f;
        }

        private void ActivateManagedCamera()
        {
            if (!usingManagedCamera || CameraManager.Instance == null || string.IsNullOrEmpty(managedCameraName))
            {
                return;
            }

            CameraManager.Instance.SwitchCamera(managedCameraName);
            if (managedLookTarget != null)
            {
                CameraManager.Instance.RegisterLookTarget(managedLookTarget);
                CameraManager.Instance.SetLookTarget(0f);
            }
        }

        private void EnsureRiderCamera()
        {
            if (view) return;
            view = new GameObject("Staircase rider camera").AddComponent<CinemachineCamera>();
            view.transform.SetParent(transform, true);
            view.Priority = 1000;
            var lens = view.Lens;
            lens.FieldOfView = 65f;
            view.Lens = lens;
        }

        private void EnsureShaftFog(Shader shaftFogShader)
        {
            if (!shaftFog && shaftFogShader) CreateShaftFog(shaftFogShader);
        }

        private void OnEnable()
        {
            if (initialized) ApplyStairFog(!battleFogOnly && (usingManagedCamera || view != null));
        }

        private void ApplyStairFog(bool enableRiderCamera)
        {
            if (usingManagedCamera)
            {
                if (view) view.enabled = false;
                if (enableRiderCamera) ActivateManagedCamera();
            }
            else if (view)
            {
                view.enabled = enableRiderCamera;
            }
            if (shaftFog) shaftFog.gameObject.SetActive(true);
            if (!fogApplied)
            {
                fog = RenderSettings.fog;
                mode = RenderSettings.fogMode;
                color = RenderSettings.fogColor;
                fogStart = RenderSettings.fogStartDistance;
                fogEnd = RenderSettings.fogEndDistance;
                fogApplied = true;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.008f, .008f, .012f);
            RenderSettings.fogStartDistance = 5f;
            RenderSettings.fogEndDistance = 21f;
        }

        private void RestoreStairFog()
        {
            if (view) view.enabled = false;
            ResetManagedCameraLocalPosition();
            SetBattleFogParticlesActive(false, true);
            if (shaftFog) shaftFog.gameObject.SetActive(false);
            if (fogApplied)
            {
                RenderSettings.fog = fog;
                RenderSettings.fogMode = mode;
                RenderSettings.fogColor = color;
                RenderSettings.fogStartDistance = fogStart;
                RenderSettings.fogEndDistance = fogEnd;
                fogApplied = false;
            }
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

        private void EnsureBattleFogParticles(ParticleSystem prefab, float bottomOffsetY)
        {
            if (!shaftFog || !prefab) return;

            if (!bottomFogParticles)
            {
                bottomFogParticles = Instantiate(prefab, shaftFog.transform, false);
                bottomFogParticles.name = prefab.name + "_Bottom";
                bottomFogParticles.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                bottomFogParticles.transform.localScale = prefab.transform.localScale;
            }
            bottomFogParticles.transform.localPosition = new Vector3(0f, bottomOffsetY, 0f);
        }

        private void SetBattleFogParticlesActive(bool active, bool clear)
        {
            ToggleBattleFogParticle(bottomFogParticles, active, clear);
        }

        private static void ToggleBattleFogParticle(ParticleSystem ps, bool active, bool clear)
        {
            if (!ps) return;
            if (active)
            {
                if (!ps.gameObject.activeSelf) ps.gameObject.SetActive(true);
                ps.Clear(true);
                ps.Play(true);
            }
            else
            {
                ps.Stop(true, clear ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting);
                if (clear && ps.gameObject.activeSelf) ps.gameObject.SetActive(false);
            }
        }

        private const float ShakeSeconds = 1.15f;
        private const float DustEmissionSeconds = 2.5f;
        private const float DustMaxLifetime = 3.4f;

        public void Shake(GameObject dustPrefab)
        {
            shakeUntil = Time.time + ShakeSeconds;
            if (usingManagedCamera && CameraManager.Instance != null)
            {
                CameraManager.Instance.ShakeCamera(ShakeSeconds, 1.2f);
            }
            if (!dustPrefab) return;
            var dust = Instantiate(dustPrefab, DustSourcePosition(), Quaternion.identity);
            var silt = Resources.Load<Material>("RideSilt");
            foreach (var emitter in dust.GetComponentsInChildren<ParticleSystem>())
            {
                // この素材は子の Smoke だけが砂埃を放出する。
                if (emitter.emission.burstCount == 0) continue;
                emitter.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = emitter.main;
                main.duration = DustEmissionSeconds;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startSize3D = true;
                var shape = emitter.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 16f;
                var localDown = emitter.transform.InverseTransformDirection(Vector3.down);
                shape.rotation = Quaternion.FromToRotation(Vector3.forward, localDown).eulerAngles;
                shape.radius = 1.25f;
                shape.randomDirectionAmount = 0f;
                emitter.GetComponent<ParticleSystemRenderer>().sharedMaterial = silt;
                var velocity = emitter.velocityOverLifetime;
                velocity.enabled = false;
                AddFallingGrains(emitter);
                ConfigureCloud(emitter);
                emitter.Play(false);
            }
            StartCoroutine(FollowDustSource(dust.transform));
            Destroy(dust, DustEmissionSeconds + DustMaxLifetime + .1f);
        }

        private static void ConfigureCloud(ParticleSystem smoke)
        {
            // 砂粒の後から空気を巻き込み、落下が緩むにつれて薄く横に広がる。
            var main = smoke.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, DustMaxLifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.1f, 3.1f);
            main.gravityModifier = 0f;
            main.startSizeX = new ParticleSystem.MinMaxCurve(1.8f, 3.1f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(1.3f, 2.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(.61f, .54f, .49f, .22f), new Color(.84f, .76f, .67f, .35f));
            var velocity = smoke.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = velocity.y = velocity.z = 0f;
            velocity.speedModifier = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(.45f, .38f), new Keyframe(1f, .09f)));
            var growth = smoke.sizeOverLifetime;
            growth.enabled = true;
            growth.separateAxes = false;
            growth.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, .16f), new Keyframe(.5f, .87f), new Keyframe(1f, 1.35f)));
            var fade = smoke.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .29f),
                    new GradientAlphaKey(.62f, .55f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var noise = smoke.noise;
            noise.enabled = true;
            noise.strength = .36f;
            noise.frequency = .85f;
            noise.scrollSpeed = .4f;
            var spin = smoke.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-.55f, .55f);
            var emission = smoke.emission;
            emission.rateOverTime = 7f;
            emission.SetBursts(new[] {
                new ParticleSystem.Burst(.08f, (short)12),
                new ParticleSystem.Burst(.46f, (short)6)
            });
        }

        private static void AddFallingGrains(ParticleSystem smoke)
        {
            // 同じ頭上の範囲から小さい砂粒が先に落ち、その後ろに土煙が広がる。
            var grains = Instantiate(smoke, smoke.transform.parent, false);
            grains.name = "Falling sand grains";
            grains.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = grains.main;
            main.startSizeX = new ParticleSystem.MinMaxCurve(.023f, .084f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(.035f, .12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 2.6f);
            main.gravityModifier = .8f;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(.57f, .45f, .34f), new Color(1f, .89f, .70f));
            var growth = grains.sizeOverLifetime;
            growth.enabled = false;
            var noise = grains.noise;
            noise.enabled = false;
            var emission = grains.emission;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.85f, 1.55f);
            emission.rateOverTime = 9f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)8) });
            grains.Play(false);
        }

        private IEnumerator FollowDustSource(Transform source)
        {
            // 走行中も後続の粒子は頭上から入り、すでに落ちた粒子はその場に残る。
            float endTime = Time.time + DustEmissionSeconds;
            while (Time.time < endTime && source && isActiveAndEnabled && (usingManagedCamera || (view && view.enabled)))
            {
                source.position = DustSourcePosition();
                yield return null;
            }
        }

        private Vector3 DustSourcePosition()
        {
            const float depth = 2.6f;
            Transform camTransform = usingManagedCamera
                ? (Camera.main != null ? Camera.main.transform : (managedCamera != null ? managedCamera.transform : transform))
                : view.transform;
            float fov = usingManagedCamera
                ? (managedCamera != null ? managedCamera.Lens.FieldOfView : 65f)
                : view.Lens.FieldOfView;
            float halfHeight = depth * Mathf.Tan(fov * .5f * Mathf.Deg2Rad);
            Vector3 topEdge = camTransform.position + camTransform.forward * depth + camTransform.up * halfHeight;
            Vector3 source = topEdge + Vector3.up * .85f;
            source.y = Mathf.Max(source.y, camTransform.position.y + 2.8f);
            return source;
        }
        public void Aim(
            Transform rider,
            Vector3 focus,
            Vector3 portraitPosition,
            float lookWeight,
            float portraitLight,
            bool introduction,
            bool approachingEdge,
            bool snap,
            float eyeHeight = 1.45f,
            float baseForwardLean = 0.75f,
            float baseInwardLean = 0.85f,
            float introExtraInwardLean = 0.7f,
            float lookDownExtraInwardLean = 1.35f,
            float leanSpeed = 2.0f,
            Vector3? shaftCenterOverride = null)
        {
            fogMaterial.SetVector("_PortraitPosition", portraitPosition);
            fogMaterial.SetFloat("_Glow", portraitLight);
            Vector3 fogCenter = shaftCenterOverride ?? focus;
            shaftFog.transform.position = new Vector3(fogCenter.x, rider.position.y + eyeHeight, fogCenter.z);

            Vector3 inward = Vector3.ProjectOnPlane(fogCenter - rider.position, Vector3.up).normalized;

            if (usingManagedCamera)
            {
                if (managedLookTarget != null)
                {
                    if (snap)
                    {
                        managedLookTarget.transform.position = focus;
                    }
                    else
                    {
                        float blend = 1f - Mathf.Exp(-8f * Time.deltaTime);
                        managedLookTarget.transform.position = Vector3.Lerp(managedLookTarget.transform.position, focus, blend);
                    }
                }

                if (managedCamera != null && hasManagedCameraBaseLocalPos)
                {
                    float managedDepth = rider.position.y + eyeHeight - focus.y;
                    float downRatio = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, 7f, managedDepth));
                    float targetForward = baseForwardLean;
                    float targetInward = baseInwardLean + Mathf.Max(introduction ? introExtraInwardLean : 0f, lookDownExtraInwardLean * downRatio);

                    if (snap)
                    {
                        currentManagedForwardLean = targetForward;
                        currentManagedInwardLean = targetInward;
                    }
                    else
                    {
                        float step = Mathf.Max(0.1f, leanSpeed) * Time.deltaTime;
                        currentManagedForwardLean = Mathf.MoveTowards(currentManagedForwardLean, targetForward, step);
                        currentManagedInwardLean = Mathf.MoveTowards(currentManagedInwardLean, targetInward, step);
                    }

                    Transform parent = managedCamera.transform.parent;
                    Vector3 baseWorld = parent != null
                        ? parent.TransformPoint(managedCameraBaseLocalPos)
                        : managedCameraBaseLocalPos;
                    Vector3 targetWorld = baseWorld
                        + rider.forward * currentManagedForwardLean
                        + inward * currentManagedInwardLean;
                    managedCamera.transform.position = targetWorld;
                }
                return;
            }
            if (introduction && !approachingEdge && !snap) introClock += Time.deltaTime;
            float glance = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.2f, 2.1f, introClock));
            float lean = introduction ? glance * Mathf.Lerp(.55f, 1f, introTracking) : 0f;
            introLean = snap ? lean : Mathf.MoveTowards(introLean, lean, Time.deltaTime);
            // 深く見下ろすときだけ視点を吹き抜け側へ寄せ、手前の段越しに額縁を追う。
            float depth = rider.position.y + eyeHeight - focus.y;
            float targetLowerLean = introduction ? 0f : 1.35f * lookWeight *
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, 7f, depth));
            lowerLean = snap ? targetLowerLean : Mathf.MoveTowards(lowerLean, targetLowerLean, 1.5f * Time.deltaTime);
            Vector3 position = rider.position + Vector3.up * eyeHeight + rider.forward * .75f + inward * (.85f + Mathf.Max(.7f * introLean, lowerLean));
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
            RestoreStairFog();
        }

        private void OnDestroy()
        {
            if (managedLookTarget) Destroy(managedLookTarget);
            if (shaftFog && shaftFog.sharedMesh) Destroy(shaftFog.sharedMesh);
            if (fogMaterial) Destroy(fogMaterial);
        }
    }
}
