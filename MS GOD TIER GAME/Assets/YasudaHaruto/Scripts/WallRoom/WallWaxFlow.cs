using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    /// <summary>顔・指先ごとに一本のロウを再利用。床は水平な壁の部屋の基準点で判定する。</summary>
    internal sealed class WallWaxFlow
    {
        [System.Serializable]
        internal sealed class Settings
        {
            [Tooltip("オフで従来の EFF_wall_L01 / L02 を使用")]
            public bool m_useMesh = true;
            public Color m_color = new Color32(194, 157, 128, 255);
            [Range(.04f, .25f)] public float m_radius = .136f;
            [Range(.6f, 5f)] public float m_growthSeconds = 2.3f;
            [Range(.5f, 5f)] public float m_floorSeconds = 1.7f;
            [Range(-.5f, .5f)] public float m_floorOffset = -.028f;
        }

        private readonly Material m_material;
        private readonly Drop[] m_drops;
        private readonly Settings m_settings;

        public WallWaxFlow(Transform parent, Transform[] tips, Material source, Settings settings)
        {
            m_settings = settings;
            // 本体と共通のアトラスをそのまま球に貼ると顔が映るため、ロウ部分の代表色を使う。
            m_material = new Material(source) { name = "Warm wall wax" };
            m_material.SetTexture("_BaseMap", null);
            m_material.SetFloat("_Smoothness", .72f);
            m_material.EnableKeyword("_EMISSION");
            m_drops = new Drop[tips.Length];
            for (int i = 0; i < tips.Length; i++)
                if (tips[i]) m_drops[i] = new Drop(tips[i], new WallWaxMesh(parent, m_material), i);
        }

        public void Tick(float floor, Vector3 forward)
        {
            m_material.SetColor("_BaseColor", m_settings.m_color);
            m_material.SetColor("_EmissionColor", m_settings.m_color.linear * .045f);
            foreach (var drop in m_drops)
                drop?.Tick(m_settings, floor + m_settings.m_floorOffset, forward);
        }

        public void Hide()
        {
            foreach (var drop in m_drops) drop?.Hide();
        }

        public void Release()
        {
            foreach (var drop in m_drops) drop?.Release();
            Object.Destroy(m_material);
        }

        private sealed class Drop
        {
            private enum Phase { Growing, Falling, Settling }
            private readonly Transform m_tip;
            private readonly WallWaxMesh m_surface;
            private readonly float m_seed;
            private Phase m_phase;
            private float m_time;
            private float m_radius;
            private float m_cycle;
            private Vector3 m_center;
            private Vector3 m_previous;
            private Vector3 m_drag;

            public Drop(Transform tip, WallWaxMesh surface, int index)
            {
                m_tip = tip;
                m_surface = surface;
                m_seed = index * 2.4f;
                m_time = index * .48f;
                m_previous = tip.position;
            }

            public void Tick(Settings settings, float floor, Vector3 forward)
            {
                if (!m_tip) { m_surface.Hide(); return; }
                float dt = Time.deltaTime;
                m_time += dt;
                Vector3 movement = Vector3.ProjectOnPlane(m_tip.position - m_previous, Vector3.up);
                m_previous = m_tip.position;
                m_drag = Vector3.ClampMagnitude(m_drag * Mathf.Exp(-7f * dt) - movement, .11f);

                switch (m_phase)
                {
                    case Phase.Growing:
                        Grow(settings, forward, floor);
                        break;
                    case Phase.Falling:
                        Fall(dt, floor);
                        break;
                    case Phase.Settling:
                        Settle(settings, floor);
                        break;
                }
            }

            private void Grow(Settings settings, Vector3 forward, float floor)
            {
                float variation = Mathf.Sin(m_seed + m_cycle * 1.71f);
                float t = Mathf.Clamp01(m_time / (settings.m_growthSeconds * (1f + .15f * variation)));
                float stretch = Mathf.InverseLerp(.56f, 1f, t);
                m_radius = settings.m_radius * (1f - .16f * variation) * Mathf.SmoothStep(.04f, 1f, t);
                Vector3 root = m_tip.position + forward * (.3f * m_radius);
                float sway = Mathf.Sin(m_time * 4f + m_seed) * .025f;
                Vector3 lag = (m_drag + Vector3.Cross(Vector3.up, forward) * sway) * t;
                m_center = root + lag - Vector3.up * (m_radius * (1f + 2.8f * stretch * stretch));
                m_center.y = Mathf.Max(floor + m_radius, m_center.y);
                m_surface.Draw(m_center, root, m_radius, m_radius, 1f, stretch, 0f);
                if (t >= 1f) Enter(Phase.Falling);
            }

            private void Fall(float dt, float floor)
            {
                // 離れた瞬間からワールド座標で落とす。壁が後退しても追従させない。
                m_center.y -= dt * (.5f + 9.81f * (m_time - dt * .5f));
                float thread = Mathf.SmoothStep(1f, 0f, m_time / .16f);
                float height = m_radius * (1f + .22f * (1f - thread));
                if (m_center.y <= floor + height)
                {
                    m_center.y = floor + height;
                    Enter(Phase.Settling);
                    thread = 0f;
                }
                m_surface.Draw(m_center, m_center + Vector3.up * (3.8f * m_radius),
                    m_radius, height, thread, 1f, 0f);
            }

            private void Settle(Settings settings, float floor)
            {
                float spread = Mathf.SmoothStep(0f, 1f, m_time / .2f);
                float remaining = Mathf.SmoothStep(1f, 0f,
                    Mathf.InverseLerp(.52f, 1f, m_time / settings.m_floorSeconds));
                float height = m_radius * Mathf.Lerp(1.22f, .14f, spread) * remaining;
                m_center.y = floor + height;
                m_surface.Draw(m_center, m_center, m_radius * (1f + 1.45f * spread) * remaining,
                    height, 0f, 0f, spread);
                if (remaining <= 0f)
                {
                    m_surface.Hide();
                    m_cycle++;
                    Enter(Phase.Growing);
                }
            }

            private void Enter(Phase phase)
            {
                m_phase = phase;
                m_time = 0f;
            }

            public void Hide() => m_surface.Hide();
            public void Release() => m_surface.Release();
        }
    }
}
