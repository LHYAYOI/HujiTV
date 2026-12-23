using UnityEngine;
using UnityEngine.Rendering;
using LightShaftLab;
using UnityEngine.Splines;
using Unity.Mathematics;

namespace YasudaHaruto
{
    public sealed partial class TerminalTrack
    {
        // 静的な配置は ObservatoryPlatform.prefab で調整する。
        [SerializeField] private GameObject m_departureRail;
        [SerializeField] private GameObject m_arrivalGate;
        [SerializeField] private Renderer m_stationSky;

        private static readonly int s_starVisibility = Shader.PropertyToID("_StarVisibility");
        private MaterialPropertyBlock m_skyProperties;
        private Volume m_stationVolume;
        private RideNeutralSun m_stationSun;

        internal bool IsObservatory => m_departureRail != null;
        internal float FadeDistance => IsObservatory ? 27.5f : FadeStart;

        private Vector3 LocalExit(float distance)
        {
            var point = m_approach[m_approach.Length - 1] + Vector3.back * distance;
            if (IsObservatory)
                point.y = Mathf.SmoothStep(PlatformHeight, 1.35f, (distance - 18f) / 8f);
            return point;
        }

        internal Vector3 DeparturePoint(float distance) => transform.TransformPoint(LocalExit(distance));

        private void PrepareObservatory()
        {
            bool returning = m_returnTrack != null;
            m_departureRail.SetActive(!returning);
            m_arrivalGate.SetActive(returning);
            if (!m_stationVolume) CreateStationLighting();
            m_stationSun.enabled = !returning;
            m_stationVolume.weight = returning ? 0f : 1f;
            SetStarVisibility(returning ? 0f : 1f);

            // 帰還線の長さと向きだけは壁の出口で決まる。固定レールとは同時に描画しない。
            if (!returning || m_trackMesh) return;
            foreach (var point in m_approach)
                m_returnTrack.Add(new BezierKnot((float3)point),
                    TangentMode.AutoSmooth);
            for (int i = 1; i <= 36; i++)
                m_returnTrack.Add(new BezierKnot((float3)LocalExit(i)),
                    TangentMode.AutoSmooth);
            BuildModelTrack(m_returnTrack);
        }

        private void SetStarVisibility(float visibility)
        {
            m_skyProperties ??= new MaterialPropertyBlock();
            m_skyProperties.SetFloat(s_starVisibility, visibility);
            m_stationSky.SetPropertyBlock(m_skyProperties);
        }

        // 共有の廊下照明や本棚の専用シェーダーを変えず、空気全体の散乱だけを除く。
        private void CreateStationLighting()
        {
            var lighting = new GameObject("ターミナル専用照明");
            lighting.transform.SetParent(transform, false);
            m_stationSun = lighting.AddComponent<RideNeutralSun>();
            m_stationSun.enabled = m_returnTrack == null;
            m_stationVolume = lighting.AddComponent<Volume>();
            m_stationVolume.isGlobal = true;
            m_stationVolume.priority = 1000f;
            m_stationVolume.weight = m_returnTrack == null ? 1f : 0f;
            m_stationVolume.profile.name = "Terminal Lighting";
            m_stationVolume.profile.Add<LightShaftVolume>().m_density.Override(0f);
        }

        // 円筒内では星空を隠し、飾り枠の内側を抜けてからホームまでの間に戻す。
        internal void UpdateArrivalLight(Vector3 cartPosition, float distanceTravelled)
        {
            if (!m_stationVolume || m_returnTrack == null) return;
            // 出口が準備された時点ではまだ壁戦中。帰還線に乗った時だけ切り替える。
            m_stationSun.enabled = true;
            m_stationVolume.weight = Mathf.SmoothStep(0f, 1f, distanceTravelled / 6f);
            float z = transform.InverseTransformPoint(cartPosition).z;
            float t = Mathf.InverseLerp(m_approach[2].z - .5f, m_approach[5].z, z);
            SetStarVisibility(Mathf.SmoothStep(0, 1, t));
        }

    }
}
