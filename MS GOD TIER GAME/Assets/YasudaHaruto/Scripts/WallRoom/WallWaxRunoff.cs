using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    // 壁お化けの移動や揺れから独立して、既存のロウや壁の継ぎ目に沿わせる。
    public sealed class WallWaxRunoff : MonoBehaviour
    {
        [SerializeField] private Transform[] m_sections;
        [Tooltip("流れるロウだけに使う材質。未指定の部屋は壁と同じ材質を維持する。")]
        [SerializeField] private Material m_runoffMaterial;
        [SerializeField, Range(.04f, .16f)] private float m_radius = .116f;
        [SerializeField, Range(2f, 12f)] private float m_seconds = 5.2f;

        [Tooltip("1で基準の流速。粘度の高いロウは0.5前後でゆっくり引き延ばす。")]
        [SerializeField, Range(.1f, 1.5f)] private float m_flowRate = .46f;

        // Straight の天井と燭台のくぼみの下端。左右で異なる壁の凹凸に沿って流す。
        internal readonly struct Source
        {
            public readonly float Z;
            private readonly short[] m_profile;
            public bool IsSill => m_profile.Length == 0;
            public float Top => IsSill ? .37f : 2.66f;

            public Source(float z, params short[] profile)
            {
                Z = z;
                m_profile = profile;
            }

            public float Surface(float y, bool right)
            {
                // 横桟・腰板の段差。中央の縦枠は平ら。
                float depth = 0f;
                if (IsSill && y > .2f)
                {
                    // くぼみの奥から手前の縁へ回り込む。
                    depth = -.065f * Mathf.InverseLerp(.2f, .31f, y)
                        - .112f * Mathf.InverseLerp(.31f, .38f, y);
                }
                else if (!IsSill && Mathf.Abs(Z) > .2f && y > 2.4f - m_profile.Length * .2f)
                {
                    // y=2.4m から20cmごとに計測した壁からの張り出し量 (mm)。
                    float sample = Mathf.Clamp((2.4f - y) * 5f, 0, m_profile.Length - 1);
                    int i = (int)sample;
                    depth = .001f * Mathf.Lerp(m_profile[i], m_profile[Mathf.Min(i + 1, m_profile.Length - 1)], sample - i);
                    depth *= Mathf.InverseLerp(0f, .13f, y - (2.4f - m_profile.Length * .2f));
                }
                else if (Mathf.Abs(Z) > .2f && Mathf.Abs(Mathf.Abs(Z) - 1.3f) > .1f)
                {
                    depth = -.071f * (Mathf.InverseLerp(-.27f, -.39f, y)
                        - Mathf.InverseLerp(-1.02f, -1.10f, y) + Mathf.InverseLerp(-1.54f, -1.67f, y)
                        - Mathf.InverseLerp(-2.34f, -2.46f, y));
                }
                return right ? 2.661f - depth : -2.539f + depth;
            }
        }

        private static readonly Source[] Left =
        {
            new(-2.145f, 34,43,47,55,61,54,35,2,-73,-73,-73),
            new(-1.628f, 26,22,23,49,59,59,63,77,71,62,-73),
            new(-.12f, 0),
            new(1.655f, 32,34,35,40,68,60,55,52,23,-73,-73)
        };

        private static readonly Source[] Right =
        {
            new(-1.302f, 50,51,52,58,61,65,68,68,60,-72,-72),
            new(-.47f, 43,37,32,28,22,21,20,13,-8,-72,-72),
            new(.04f, 0),
            new(-1.98f, 52,55,58,61,65,69,71,75,78,83,88,94,100,100,88,66,-11,-72)
        };

        private sealed class Stream
        {
            public Source Origin;
            public bool Right;
            public float Seed, Radius, Phase, Speed, Pause;
            public WallWaxMesh Mesh;
        }

        private Stream[][] m_streams;
        private readonly System.Random m_random = new System.Random(7831);

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)m_random.NextDouble());

        private void Populate(System.Collections.Generic.List<Stream> streams, Source[] sites, bool right)
        {
            int count = m_random.Next(1, 3);
            int first = m_random.Next(sites.Length);
            for (int i = 0; i < count; i++)
            {
                int index = i == 0 ? first : (first + m_random.Next(1, sites.Length)) % sites.Length;
                Add(sites[index]);
            }
            if (m_random.NextDouble() < .65)
                Add(new Source((right ? .657f : .83f) + Range(-.075f, .075f)));

            void Add(Source source)
            {
                streams.Add(new Stream
                {
                    Origin = source, Right = right, Seed = Range(0, 30),
                    Radius = Range(.60f, 1.06f),
                    Phase = Range(0, 1), Speed = Range(.81f, 1.12f)
                });
            }
        }

        private void Start()
        {
            if (m_sections == null) return;
            m_streams = new Stream[m_sections.Length][];
            var streams = new System.Collections.Generic.List<Stream>(8);
            for (int i = 0; i < m_sections.Length; i++)
            {
                streams.Clear();
                Populate(streams, Left, false);
                Populate(streams, Right, true);
                m_streams[i] = streams.ToArray();
            }
        }

        private void LateUpdate()
        {
            if (m_streams == null) return;
            var camera = Camera.main;
            if (!camera) return;
            for (int i = 0; i < m_sections.Length; i++)
            {
                var section = m_sections[i];
                if (!section || !section.gameObject.activeInHierarchy) continue;
                Vector3 delta = section.position - camera.transform.position;
                if (delta.sqrMagnitude > 32f * 32f || Vector3.Dot(delta, camera.transform.forward) < -5f) continue;
                // 遠い壁は更新を分散し、初回と接近時だけ全フレーム変形する。
                int interval = delta.sqrMagnitude > 196f ? 5 : delta.sqrMagnitude > 64f ? 2 : 1;
                var streams = m_streams[i];
                bool draw = streams[0].Mesh == null || (Time.frameCount + i) % interval == 0;
                foreach (var stream in streams)
                {
                    if (stream.Pause > 0) stream.Pause -= Time.deltaTime;
                    else stream.Phase += Time.deltaTime * stream.Speed * m_flowRate / Mathf.Max(.1f, m_seconds);
                    if (stream.Phase >= 1)
                    {
                        stream.Phase = 0;
                        stream.Pause = Range(.25f, 3.1f);
                        stream.Speed = Range(.81f, 1.12f);
                    }
                    if (!draw) continue;
                    if (stream.Mesh == null)
                    {
                        // 壁と同じ UV で、動く部分だけに弱い暖色と光沢を加える。
                        if (!section.TryGetComponent<MeshRenderer>(out var wall) || !wall.sharedMaterial) continue;
                        stream.Mesh = new WallWaxMesh(section, m_runoffMaterial ? m_runoffMaterial : wall.sharedMaterial, stream.Origin.IsSill ? 66 : 102);
                        stream.Mesh.SetRunoffUV(stream.Seed);
                    }
                    stream.Mesh.DrawRunoff(stream.Origin, stream.Right, m_radius * stream.Radius,
                        stream.Phase, stream.Seed);
                }
            }
        }

        private void OnDisable()
        {
            if (m_streams == null) return;
            foreach (var group in m_streams)
                foreach (var stream in group) stream.Mesh?.Hide();
        }

        private void OnDestroy()
        {
            if (m_streams != null)
                foreach (var group in m_streams)
                    foreach (var stream in group) stream.Mesh?.Release();
        }
    }
}
