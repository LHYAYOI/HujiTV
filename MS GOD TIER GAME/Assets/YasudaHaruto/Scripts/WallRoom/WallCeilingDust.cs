using System.Collections.Generic;
using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    /// <summary>天井全体から降る粉塵と、時々まとまって崩れる土。壁の移動時の煙とは独立。</summary>
    internal sealed class WallCeilingDust : MonoBehaviour
    {
        private ParticleSystem m_dust;
        private Transform m_wall;
        private float m_rate;
        private float m_pendingGrains;
        private float m_pendingHaze;
        private float m_untilClump;
        private readonly System.Random m_random = new System.Random();

        public static WallCeilingDust Create(Transform parent, Vector3 source, Transform wall, float rate)
        {
            var cloud = new GameObject("Wall Ceiling Dust");
            cloud.transform.SetParent(parent, false);
            cloud.transform.SetPositionAndRotation(source, wall.rotation);
            var effect = cloud.AddComponent<WallCeilingDust>();
            effect.m_wall = wall;
            effect.m_rate = rate;
            effect.m_untilClump = effect.Range(1.5f, 3f);
            effect.InitializeParticles();
            return effect;
        }

        private void InitializeParticles()
        {
            m_dust = gameObject.AddComponent<ParticleSystem>();
            m_dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var renderer = GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("WallCeilingDust");
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            // UVの後ろに粒径と粒ごとに固定の乱数を渡す。落下中に模様がちらつかないようにする。
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position,
                ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.SizeX,
                ParticleSystemVertexStream.StableRandomX
            });

            var main = m_dust.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.loop = true;
            main.playOnAwake = false;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var emission = m_dust.emission;
            emission.enabled = false;
            var shape = m_dust.shape;
            shape.enabled = false;

            var noise = m_dust.noise;
            noise.enabled = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            noise.strength = .14f;
            noise.frequency = .8f;
            noise.scrollSpeed = .25f;

            var fade = m_dust.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .08f),
                    new GradientAlphaKey(.85f, .64f), new GradientAlphaKey(0f, 1f)
                });
            fade.color = gradient;
            m_dust.Play();
        }

        private void Update()
        {
            // 壁が手前に来たら発生範囲も縮め、壁の裏側に埃を出さない。
            float depth = Mathf.Max(.5f, Vector3.Dot(transform.position - m_wall.position, transform.forward) - .5f);
            float amount = m_rate * Time.deltaTime;
            m_pendingGrains += amount * 36f;
            while (m_pendingGrains >= 1f)
            {
                m_pendingGrains -= 1f;
                Emit(CeilingPoint(depth), Range(.012f, .038f), Range(.14f, .33f), Range(1.05f, 1.8f));
            }

            m_pendingHaze += amount;
            while (m_pendingHaze >= 1f)
            {
                m_pendingHaze -= 1f;
                Emit(CeilingPoint(depth), Range(.38f, .8f), Range(.06f, .11f), Range(.85f, 1.35f));
            }

            m_untilClump -= Time.deltaTime;
            if (m_untilClump > 0f) return;

            // 同じ場所から重い芯が先に落ち、周りの細かい土が遅れてほぐれる。
            m_untilClump = Range(2.2f, 4.5f);
            Vector3 point = CeilingPoint(depth, Mathf.Min(5f, depth));
            Emit(point, Range(.14f, .21f), Range(.46f, .65f), 3.6f);
            for (int i = 0; i < 12; i++)
                Emit(point, Range(.03f, .085f), Range(.24f, .48f), Range(2.2f, 3.55f));
            Emit(point, Range(.38f, .55f), Range(.12f, .19f), 1.8f);
        }

        private Vector3 CeilingPoint(float depth, float minDepth = 0f)
        {
            // 半数は全幅、残りは左右の壁際に寄せる。奥行きは手前に少し多く配分する。
            float x = Range(-2.3f, 2.3f);
            if (m_random.Next(2) == 0)
                x = Mathf.Sign(x) * Range(1.85f, 2.3f);
            float z = Range(0f, 1f);
            return transform.position + transform.right * x - transform.forward * Mathf.Lerp(minDepth, depth, z * z);
        }

        private void Emit(Vector3 point, float size, float opacity, float speed)
        {
            var particle = new ParticleSystem.EmitParams
            {
                position = point,
                velocity = new Vector3(Range(-.18f, .18f), -speed, Range(-.18f, .18f)),
                startLifetime = Mathf.Min(4.2f, Range(3.9f, 4.8f) / speed),
                startSize = size,
                startColor = new Color(.74f, .60f, .44f, opacity)
            };
            m_dust.Emit(particle, 1);
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)m_random.NextDouble());

        public void Stop()
        {
            enabled = false;
            m_dust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
