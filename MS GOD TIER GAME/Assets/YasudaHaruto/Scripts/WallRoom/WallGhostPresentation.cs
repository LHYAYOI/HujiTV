using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    /// <summary>☆を0、ワゴンの目の前を6として、壁と照準を同じ座標系で動かす。</summary>
    public sealed class WallGhostPresentation : MonoBehaviour
    {
        [SerializeField] private Transform m_star;
        [SerializeField, Min(0f)] private float m_cornerLightIntensity = 135f;
        [SerializeField] private Transform m_attackPoint;
        [SerializeField] private Transform m_wall;
        [SerializeField] private Animator m_animator;
        [SerializeField] private Transform m_bodyPivot;
        [SerializeField] private TargetableObject m_target;
        [SerializeField, Min(0f)] private float m_reticleDrop;
        private TargetLockOnUIManager m_reticleCanvas;
        private readonly System.Collections.Generic.List<LockOnTargetController> m_reticles = new();
        [SerializeField] private GameObject m_stepDust;
        [Tooltip("顔と指からロウが垂れるボーン。左右で異なる形を交互に使う。")]
        [SerializeField] private Transform[] m_waxTips;
        [SerializeField] private WallWaxFlow.Settings m_wax = new();
        private WallWaxFlow m_flow;
        private bool m_meshSelected;
        private Transform[] m_waxEffects;
        [SerializeField, Min(0f)] private float m_ceilingDustPerSecond = 3f;
        private WallCeilingDust m_ceilingDust;
        [SerializeField] private CameraShake m_shake;
        [SerializeField, Min(0f)] private float m_pushShake = .45f;
        [SerializeField, Min(0f)] private float m_playerHitShake = 1.8f;
        [SerializeField, Min(0f)] private float m_retreatShake = .65f;
        // 元のCrushingWallEnemyで使用している距離減衰カーブ。横軸は5～30 mの距離率。
        private readonly AnimationCurve m_retreatFalloff = new AnimationCurve(
            new Keyframe(0f, 1f, 0f, -1.8f),
            new Keyframe(.5f, .28f, -.9f, -.9f),
            new Keyframe(1f, 0f, -.3f, 0f));
        [Tooltip("壁が1段後退するのにかかる秒数。火の押し戻しと攻撃後の退避で共通。")]
        [SerializeField, Min(.1f)] private float m_stepSeconds = 1.1f;
        [SerializeField, Min(.1f)] private float m_advanceSeconds = .8f / 3f;
        [SerializeField, Min(.1f)] private float m_advanceMotionSeconds = 1.65f;
        [SerializeField, Range(.1f, 1f)] private float m_advanceAnimationSpeed = .55f;
        private static readonly int AttackState = Animator.StringToHash("Base Layer.attack");
        private static readonly int DamageState = Animator.StringToHash("Base Layer.damage");
        // 30 fpsの被弾クリップで、予備動作を終えて顔が横を向き始めるコマ。
        private const float FaceTurnStartSeconds = 5f / 30f;

        public GameObject LookPoint => m_target.gameObject;
        public bool IsMoving => m_elapsed < m_duration;
        public float Position { get; private set; }

        // 実際の移動段数を使うので、ノックバック後は同じ距離の強さに戻る。
        internal float ApproachShakeScale
        {
            get
            {
                if (!RideSceneFlow.UsesObservatory(gameObject.scene)) return 1f;
                float t = Mathf.InverseLerp(2f, WallGhostEncounter.AttackStep, Position);
                return Mathf.Lerp(.35f, 2.5f, t * Mathf.Sqrt(t));
            }
        }

        private float m_from, m_to, m_elapsed, m_duration, m_travelDuration;
        private float m_recoilTime;
        private float m_nextRetreatDustStep;
        private Transform m_retreatDust;
        private float m_nextRetreatShakeTime;

        public void Place(float step)
        {
            StopRetreatDust();
            m_elapsed = m_duration = 0f;
            SetPosition(step);
            SetTarget(false);
            if (m_waxTips is { Length: > 0 }) SetupWax();
        }

        private void SetupWax()
        {
            m_meshSelected = m_wax.m_useMesh;
            if (m_meshSelected && m_flow == null)
            {
                var material = Resources.Load<Material>("WallWax/wall");
                if (material) m_flow = new WallWaxFlow(transform, m_waxTips, material, m_wax);
            }
            bool useMesh = m_meshSelected && m_flow != null;
            if (!useMesh)
            {
                m_flow?.Hide();
                if (m_waxEffects == null) CreateWax();
            }
            if (m_waxEffects != null)
                foreach (var effect in m_waxEffects)
                    if (effect) effect.gameObject.SetActive(!useMesh);
        }

        private Material m_cornerGlow;
        private void OnDestroy()
        {
            m_flow?.Release();
            if (m_cornerGlow) Destroy(m_cornerGlow);
        }

        private void CreateWax()
        {
            var longDrop = Resources.Load<GameObject>("WallWax/EFF_wall_L01");
            var shortDrop = Resources.Load<GameObject>("WallWax/EFF_wall_L02");
            m_waxEffects = new Transform[m_waxTips.Length];
            for (int i = 0; i < m_waxTips.Length; i++)
            {
                if (!m_waxTips[i]) continue;
                var effect = Instantiate(i % 2 == 0 ? longDrop : shortDrop, m_wall);
                effect.transform.localRotation = Quaternion.Euler(0, 90, 0);
                m_waxEffects[i] = effect.transform;
                foreach (var system in effect.GetComponentsInChildren<ParticleSystem>())
                {
                    system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main = system.main;
                    main.simulationSpace = ParticleSystemSimulationSpace.Local;
                    // 元素材の回転カーブを保ち、左右同時に垂れ始めないようずらす。
                    if (main.loop) main.duration = 3.6f;
                    system.Simulate(i * .9f, false);
                    system.Play(false);
                }
            }
        }

        public void MoveTo(float step)
        {
            // 連続着弾などで後退先が更新されても、同じ場所に煙を重ねない。
            bool continuingRetreat = IsMoving && m_to < m_from;
            if (step >= Position) StopRetreatDust();
            if (step < Position && !continuingRetreat)
            {
                if (RideSceneFlow.UsesObservatory(gameObject.scene) && m_stepDust)
                {
                    m_retreatDust = new GameObject("後退中の土煙").transform;
                    m_retreatDust.SetParent(m_wall, false);
                    ShowStepDust();
                }
                m_nextRetreatDustStep = Position;
                m_nextRetreatShakeTime = Time.time;
            }
            m_from = Position;
            m_to = step;
            m_elapsed = 0f;
            bool advancing = m_to > m_from;
            // 移動後も踏み込みモーションは最後まで再生する。
            m_travelDuration = advancing ? m_advanceSeconds : Mathf.Max(.1f, Mathf.Abs(m_to - m_from) * m_stepSeconds);
            m_duration = advancing ? Mathf.Max(m_travelDuration, m_advanceMotionSeconds) : m_travelDuration;
            m_animator.SetFloat("fSpeed", advancing ? m_advanceAnimationSpeed : 1f);
            m_animator.SetBool("bMove", true);
        }

        private void Update()
        {
            if (m_recoilTime > 0f)
            {
                m_recoilTime = Mathf.Max(0f, m_recoilTime - Time.deltaTime);
                float recoil = Mathf.Sin(Mathf.PI * m_recoilTime / .35f);
                m_bodyPivot.localRotation = Quaternion.Euler(-12f * recoil, 0f, 0f);
                m_bodyPivot.localPosition = Vector3.up * (.18f * recoil);
            }
            if (!IsMoving) return;
            float previousElapsed = m_elapsed;
            m_elapsed = Mathf.Min(m_elapsed + Time.deltaTime, m_duration);
            SetPosition(Mathf.SmoothStep(m_from, m_to, m_elapsed / m_travelDuration));
            // 壁が前進先に到達したフレームで、土煙と衝撃を一度だけ出す。
            if (m_to > m_from && previousElapsed < m_travelDuration && m_elapsed >= m_travelDuration)
            {
                ShowStepDust();
                ShakeImpact(.45f * ApproachShakeScale, .24f);
            }
            if (m_to < m_from && IsMoving && Time.time >= m_nextRetreatShakeTime)
            {
                ShakeDuringRetreat();
                m_nextRetreatShakeTime = Time.time + .16f;
            }
            if (m_to < m_from && !m_retreatDust && Position <= m_nextRetreatDustStep)
            {
                ShowStepDust();
                m_nextRetreatDustStep = Position - 1f;
            }
            if (IsMoving) return;

            StopRetreatDust();
            m_animator.SetBool("bMove", false);
        }

        private void ShakeImpact(float intensity, float duration)
        {
            // カメラを差し替えても現在の乗車視点へ送る。単体シーンの直接指定も残す。
            var manager = CameraManager.Instance;
            var camera = manager ? manager.GetCurrentCamera().GetCamera() : null;
            if (camera && camera.TryGetComponent(out CameraShake activeShake))
                activeShake.ShakeCamera(intensity, duration);
            else if (m_shake)
                m_shake.ShakeCamera(intensity, duration);
        }

        private void ShakeDuringRetreat()
        {
            var camera = Camera.main;
            if (!camera || m_retreatShake <= 0f) return;
            float distance = Vector3.Distance(m_wall.position, camera.transform.position);
            float rate = m_retreatFalloff.Evaluate(Mathf.InverseLerp(5f, 30f, distance));
            // 短い揺れを重ねる。再発進でカメラが切り替わっても現在の乗車視点に届く。
            ShakeImpact(m_retreatShake * Mathf.Lerp(.05f, 1f, rate), .4f);
        }

        public void StartCeilingDust()
        {
            if (m_ceilingDust || m_ceilingDustPerSecond <= 0f) return;

            // 壁が遠ざかっても、天井の発生位置はワゴンの前に固定する。
            Vector3 source = m_attackPoint.position + m_wall.forward * 1.5f + m_wall.up * 4.8f;
            m_ceilingDust = WallCeilingDust.Create(transform, source, m_wall, m_ceilingDustPerSecond);
        }

        public void StopCeilingDust()
        {
            if (!m_ceilingDust) return;
            m_ceilingDust.Stop();
            m_ceilingDust = null;
        }

        private void OnDisable()
        {
            StopRetreatDust();
            StopCeilingDust();
        }

        private void StopRetreatDust()
        {
            if (!m_retreatDust) return;
            foreach (var system in m_retreatDust.GetComponentsInChildren<ParticleSystem>())
                system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            Destroy(m_retreatDust.gameObject, 2f);
            m_retreatDust = null;
        }

        public void RevealCorner()
        {
            var lighting = GetComponentInChildren<WallRoomLighting>(true);
            if (lighting && !lighting.Corner) return;
            float peak = lighting ? lighting.Corner.intensity : m_cornerLightIntensity;
            if (peak > 0f) StartCoroutine(ShineFromCorner(lighting, peak));
        }

        // 事前配置のないシーンでのみ、従来の位置に照明一式を組み立てる。
        private Light CreateCornerLight(Vector3 corner, Vector3 right)
        {
            var lamp = new GameObject("曲がり角からの光").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            // 右通路から交差部の床まで光の中心を届かせる。
            lamp.transform.position = corner + right * 3.8f + Vector3.up * 2.8f;
            lamp.transform.LookAt(corner + m_wall.forward * .85f + right * .4f);
            lamp.type = LightType.Spot;
            lamp.color = new Color(1f, .90f, .72f);
            lamp.intensity = 0f;
            lamp.range = 6.8f;
            lamp.spotAngle = 57f;
            lamp.innerSpotAngle = 35f;
            var shaft = lamp.gameObject.AddComponent<LightShaftLab.LightShaftEmitter>();
            shaft.m_blockByWallsFlag = true;
            shaft.m_edgeSoftness = .9f;

            // 遠景の霧でも右の開口が読めるよう、壁の手前に奥行き判定付きの光を一枚だけ置く。
            var shader = Resources.Load<Shader>("WallCornerLight");
            if (shader)
            {
                m_cornerGlow = new Material(shader);
                var spill = GameObject.CreatePrimitive(PrimitiveType.Quad);
                spill.name = "右通路の光";
                var collider = spill.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                spill.transform.SetPositionAndRotation(corner + right * .85f + Vector3.up * 2.45f,
                    Quaternion.LookRotation(-m_wall.forward));
                spill.transform.localScale = new Vector3(6f, 5f, 1f);
                spill.GetComponent<Renderer>().sharedMaterial = m_cornerGlow;
                spill.transform.SetParent(lamp.transform, true);
            }
            return lamp;
        }

        private System.Collections.IEnumerator ShineFromCorner(WallRoomLighting lighting, float peak)
        {
            // フェードの判定は従来の曲がり角を基準にし、ライトの位置調整と切り離す。
            Vector3 corner = m_star.position + m_wall.forward * 2.8f;
            Vector3 right = -m_wall.right;
            var lamp = lighting ? lighting.Corner : CreateCornerLight(corner, right);
            var shaft = lamp.GetComponent<LightShaftLab.LightShaftEmitter>();
            var spill = lamp.GetComponentInChildren<MeshRenderer>(true);
            var glow = new MaterialPropertyBlock();
            var camera = Camera.main;
            bool timed = RideSceneFlow.UsesObservatory(gameObject.scene);
            float elapsed = 0f;
            float weight = 0f;
            lamp.intensity = 0f;
            lamp.gameObject.SetActive(true);
            while (camera)
            {
                bool leaving = Vector3.Dot(camera.transform.position - corner, right) >= 1.5f;
                if (timed && elapsed >= 2.3f) leaving = true;
                float duration = timed ? (leaving ? 1.6f : 1.7f) : (leaving ? .65f : .58f);
                weight = Mathf.MoveTowards(weight, leaving ? 0f : 1f, Time.deltaTime / duration);
                float brightness = Mathf.SmoothStep(0f, 1f, weight);
                float distance = Vector3.Dot(camera.transform.position - corner, m_wall.forward);
                // 床の照明、霧の散乱、遠景用の光を同じカーブで出し入れする。
                if (shaft) shaft.m_scattering = brightness * Mathf.SmoothStep(.008f, .2f, Mathf.InverseLerp(2f, 10f, distance));
                lamp.intensity = peak * brightness;
                if (spill)
                {
                    glow.SetFloat("_Strength", brightness * Mathf.SmoothStep(0f, 1.8f,
                        Mathf.InverseLerp(4f, 20f, distance)));
                    spill.SetPropertyBlock(glow);
                }
                if (leaving && weight <= 0f) break;
                elapsed += Time.deltaTime;
                yield return null;
            }
            if (lighting)
            {
                lamp.gameObject.SetActive(false);
                lamp.intensity = peak;
            }
            else
            {
                Destroy(lamp.gameObject);
                if (m_cornerGlow) Destroy(m_cornerGlow);
            }
        }

        private void ShowStepDust()
        {
            if (!m_stepDust) return;
            var floor = Instantiate(m_stepDust, m_wall.position + m_wall.forward, m_wall.rotation);
            foreach (var particles in floor.GetComponentsInChildren<ParticleSystem>())
            {
                particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                PlayDust(particles, 70, 1f);
            }
            if (m_retreatDust) floor.transform.SetParent(m_retreatDust, true);
            else Destroy(floor, 4f);
            // 下辺は従来の床煙と両端の小煙を維持し、残り3辺は細い帯に少量ずつ出す。
            ShowDustStrip(0f, 4.85f, 180f, 4.65f, 8);
            for (int side = -1; side <= 1; side += 2)
            {
                ShowDustStrip(side * 2.32f, .3f, 0f, .45f, 12);
                ShowDustStrip(side * 2.32f, 2.55f, side * 90f, 4.55f, 8);
            }
        }

        private void ShowDustStrip(float x, float y, float angle, float width, short count)
        {
            Vector3 position = m_wall.TransformPoint(new Vector3(x, y, 1f));
            Quaternion rotation = m_wall.rotation * Quaternion.Euler(0f, 0f, angle);
            var cloud = Instantiate(m_stepDust, position, rotation);
            foreach (var particles in cloud.GetComponentsInChildren<ParticleSystem>())
            {
                particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var shape = particles.shape;
                shape.scale = new Vector3(width, .22f, .35f);
                PlayDust(particles, count, .55f);
            }
            if (m_retreatDust) cloud.transform.SetParent(m_retreatDust, true);
            else Destroy(cloud, 4f);
        }

        private static void AddDrift(ParticleSystem particles)
        {
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("RideSilt");
            var noise = particles.noise;
            noise.enabled = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            noise.strength = .24f;
            noise.frequency = 1.35f;
            noise.scrollSpeed = .38f;
        }

        private void PlayDust(ParticleSystem particles, short count, float scale)
        {
            // 衝撃の細粒と、少し遅れて広がる煙を同じ発生器から出す。
            var main = particles.main;
            main.startSize = new ParticleSystem.MinMaxCurve(.18f * scale, 1.25f * scale);
            main.startLifetime = new ParticleSystem.MinMaxCurve(.65f, 1.65f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            AddDrift(particles);
            var emission = particles.emission;
            if (m_retreatDust)
            {
                // 発生源だけ壁に追従し、舞い上がった煙はその場に残す。
                main.loop = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = count * 5;
                emission.SetBursts(System.Array.Empty<ParticleSystem.Burst>());
                emission.rateOverTime = count * .8f;
                emission.rateOverDistance = count * .24f;
                particles.Play(false);
                return;
            }
            emission.SetBursts(new[] {
                new ParticleSystem.Burst(0f, count),
                new ParticleSystem.Burst(.12f, (short)(count / 2))
            });
            particles.Play(false);
            var grit = new ParticleSystem.EmitParams
            {
                startSize = .12f * scale,
                startLifetime = .55f,
                startColor = new Color(.86f, .73f, .56f, .9f),
                applyShapeToPosition = true
            };
            particles.Emit(grit, count / 2);
        }

        private void SetPosition(float step)
        {
            Position = step;
            m_wall.position = Vector3.Lerp(m_star.position, m_attackPoint.position,
                step / WallGhostEncounter.AttackStep);
        }

        public void SetTarget(bool active)
        {
            m_target.SetTargetable(active);
            if (active && m_reticleDrop > 0f && !m_reticleCanvas)
                m_reticleCanvas = FindFirstObjectByType<TargetLockOnUIManager>();
        }

        private void LateUpdate()
        {
            // Play 中の比較用。選択が変わったときだけ切り替え、生成済みの表面を再利用する。
            if (m_waxTips is { Length: > 0 } && m_meshSelected != m_wax.m_useMesh) SetupWax();
            if (m_meshSelected) m_flow?.Tick(m_star.position.y, m_wall.forward);
            // アニメーション後の位置だけを追う。手首が回ってもロウは下へ垂らす。
            if (m_waxEffects != null)
                for (int i = 0; i < m_waxEffects.Length; i++)
                    if (m_waxEffects[i]) m_waxEffects[i].position = m_waxTips[i].position;

            // 共通UIの追従後に表示だけを下げる。注視点と魔法の着弾点は動かさない。
            if (!m_reticleCanvas || m_reticleDrop <= 0f || !m_target) return;
            m_reticleCanvas.GetComponentsInChildren(false, m_reticles);
            foreach (var reticle in m_reticles)
                if (reticle.GetTarget() == m_target)
                    reticle.transform.position = m_target.transform.position + Vector3.down * m_reticleDrop;
        }
        public void Attack() => m_animator.SetTrigger("tAttack");

        // トリガーから実際のステート開始までは遷移待ちがあり得る。攻撃自身の再生位置で判定する。
        public bool HasReachedImpact(float clipSeconds)
        {
            var state = m_animator.GetCurrentAnimatorStateInfo(0);
            return state.fullPathHash == AttackState &&
                state.normalizedTime * state.length >= Mathf.Min(clipSeconds, state.length);
        }

        public bool IsAttackPlaying => m_animator.GetCurrentAnimatorStateInfo(0).fullPathHash == AttackState;
        public void Flinch()
        {
            m_animator.PlayInFixedTime(DamageState, 0, FaceTurnStartSeconds);
            m_animator.Update(0f);
            m_recoilTime = .35f;
            ShakeImpact(m_pushShake, .18f);
        }

        public void ShakeOnPlayerHit()
        {
            ShakeImpact(m_playerHitShake, .4f);
        }

    }
}
