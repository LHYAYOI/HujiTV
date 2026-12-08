using UnityEngine;

namespace YasudaHaruto.RollerCoaster
{
    /// <summary>制動中だけ左右の火花を発生させ、停止・再走行と粒子状態を同期する。</summary>
    [DefaultExecutionOrder(1050)]
    public sealed class RollerCoasterBrakeSparks : MonoBehaviour
    {
        [SerializeField] private Material m_material;
        [Tooltip("前輪とレールの接地点付近。見せるために発生位置を車体上へ移動しない。Xは左右へ反転する。")]
        [SerializeField] private Vector3 m_storyboardEmissionOffset = new Vector3(.88f, .04f, .65f);
        private RollerCoasterTrialRide m_ride;
        private RollerCoasterSpeedProfile m_profile;
        private RollerCoasterStoryboard m_storyboard;
        private readonly ParticleSystem[] m_sides = new ParticleSystem[2];
        private float m_emissionRemainder;
        private float m_previousBrakeTime;

        public int LeftParticleCount => m_sides[0] != null ? m_sides[0].particleCount : 0;

        public int RightParticleCount => m_sides[1] != null ? m_sides[1].particleCount : 0;

        public float LastRelativeForwardSpeed
        {
            get; private set;
        }


        private void Start()
        {
            m_ride = GetComponent<RollerCoasterTrialRide>();
            m_profile = GetComponent<RollerCoasterSpeedProfile>();
            m_storyboard = GetComponent<RollerCoasterStoryboard>();
            for (int side = 0; side < 2; side++)
            {
                var go = new GameObject(side == 0 ? "Left Brake Sparks" : "Right Brake Sparks");
                go.transform.SetParent(m_ride.Cart.transform, false);
                go.transform.localPosition = m_storyboard != null ?
                    new Vector3((side == 0 ? -1 : 1) * m_storyboardEmissionOffset.x, m_storyboardEmissionOffset.y, m_storyboardEmissionOffset.z) : new Vector3(side == 0 ? -.88f : .88f, .2f, .7f);
                var system = go.AddComponent<ParticleSystem>();
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = system.main;
                main.loop = true;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = m_storyboard != null ? new ParticleSystem.MinMaxCurve(.2f, .3f) : new ParticleSystem.MinMaxCurve(.18f, .32f);
                main.startSize = m_storyboard != null ? new ParticleSystem.MinMaxCurve(.018f, .035f) : new ParticleSystem.MinMaxCurve(.025f, .055f);
                main.startSpeed = 0f;
                main.gravityModifier = 1f;
                main.maxParticles = 180;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                var emission = system.emission;
                emission.enabled = false;
                var shape = system.shape;
                shape.enabled = false;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(new Color(1f, .95f, .55f), 0), new GradientColorKey(new Color(1f, .32f, .025f), 1) },
                    new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
                var color = system.colorOverLifetime;
                color.enabled = true;
                color.color = gradient;
                var renderer = system.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = m_material;
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 1.2f;
                renderer.velocityScale = .006f;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                system.Play();
                m_sides[side] = system;
            }
        }


        private void LateUpdate()
        {
            if (m_ride == null || m_sides[0] == null)
                return;
            bool braking = m_storyboard != null ? m_storyboard.BrakeFailing : m_profile.DropBrakeStarted && m_profile.DropStage == RollerCoasterSpeedProfile.DROP_STAGE.APPROACH;
            float brakeTime = m_storyboard != null ? m_storyboard.BrakePhase : m_profile.DropBrakeElapsed;
            if (brakeTime < m_previousBrakeTime || !braking)
            {
                foreach (var side in m_sides)
                    side.Clear();
                m_emissionRemainder = 0f;
            }
            m_previousBrakeTime = brakeTime;
            if (m_ride.Paused)
            {
                foreach (var side in m_sides)
                    if (!side.isPaused)
                        side.Pause();
                return;
            }
            foreach (var side in m_sides)
                if (side.isPaused)
                    side.Play();
            if (!braking || m_ride.Cart.Speed < .15f)
                return;
            m_emissionRemainder += Time.deltaTime * Mathf.Lerp(70f, 180f, Mathf.Clamp01(m_ride.Cart.Speed / 16f));
            int count = Mathf.FloorToInt(m_emissionRemainder);
            m_emissionRemainder -= count;
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < count; i++)
                {
                    var source = m_sides[side].transform;
                    var velocity = new Vector3((side == 0 ? -1 : 1) * Random.Range(.3f, .9f), Random.Range(2.8f, 4.5f), -Random.Range(3f, 5f));
                    Vector3 worldVelocity = source.TransformDirection(velocity) + m_ride.Cart.transform.forward * m_ride.Cart.Speed * .6f;
                    if (m_storyboard != null)
                        worldVelocity = source.TransformDirection(new Vector3((side == 0 ? -1 : 1) * Random.Range(.1f, .4f), Random.Range(8f, 11f), -Random.Range(.1f, .5f))) +
                            m_ride.Cart.transform.forward * m_ride.Cart.Speed;
                    LastRelativeForwardSpeed = Vector3.Dot(worldVelocity - m_ride.Cart.transform.forward * m_ride.Cart.Speed, m_ride.Cart.transform.forward);
                    var particle = new ParticleSystem.EmitParams { position = source.position, velocity = worldVelocity };
                    m_sides[side].Emit(particle, 1);
                }
        }


        // 発生済みの火花はワールド座標にあるため、車体と一緒に移して残り寿命を引き継ぐ。
        internal void TransferParticles(Matrix4x4 transfer)
        {
            foreach (var system in m_sides)
            {
                if (system == null || system.particleCount == 0)
                    continue;
                var particles = new ParticleSystem.Particle[system.particleCount];
                int count = system.GetParticles(particles);
                for (int i = 0; i < count; i++)
                {
                    particles[i].position = transfer.MultiplyPoint3x4(particles[i].position);
                    particles[i].velocity = transfer.MultiplyVector(particles[i].velocity);
                }
                system.SetParticles(particles, count);
            }
        }

        private void OnDestroy()
        {
            foreach (var side in m_sides)
                if (side != null)
                    Destroy(side.gameObject);
        }

        private void OnDisable()
        {
            foreach (var side in m_sides)
                if (side != null)
                    side.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

#if UNITY_EDITOR
        public void Configure(Material material)
        {
            m_material = material;
        }
#endif
    }
}
