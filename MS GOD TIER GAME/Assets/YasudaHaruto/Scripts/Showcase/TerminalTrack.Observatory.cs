using UnityEngine;
using UnityEngine.Rendering;
using LightShaftLab;

namespace YasudaHaruto
{
    public sealed partial class TerminalTrack
    {
        // terminal.fbx の壁の切断面。柵の先端はここからさらに約5cm出ている。
        private const float SeamZ = -14.3025f;
        private bool m_observatory;
        private Material m_starMaterial, m_beamMaterial, m_gateMaterial;
        private Material m_channelMaterial;
        private static readonly int s_starVisibility = Shader.PropertyToID("_StarVisibility");
        internal bool IsObservatory => m_observatory;
        // 車体が奥の壁に届く前に暗転を完了する。
        internal float FadeDistance => m_observatory ? 27.5f : FadeStart;

        private Vector3 LocalExit(float distance)
        {
            var point = m_approach[m_approach.Length - 1] + Vector3.back * distance;
            if (m_observatory)
                point.y = Mathf.SmoothStep(PlatformHeight, 1.35f, (distance - 18f) / 8f);
            return point;
        }

        internal Vector3 DeparturePoint(float distance) => transform.TransformPoint(LocalExit(distance));

        // 駅中央を基準に照射範囲を重ね、両端は登り勾配に合わせて灯りも上げる。
        private void ArrangePlatformLights()
        {
            if (m_platformLights.Length == 0) return;
            const int halfCount = 4;
            for (int i = 0; i <= halfCount * 2; i++)
            {
                var lamp = i < m_platformLights.Length ? m_platformLights[i]
                    : Instantiate(m_platformLights[0], transform, false);
                float offset = (i - halfCount) * 5.8f;
                float rise = Mathf.SmoothStep(0f, 1.54f, (Mathf.Abs(offset) - 10f) / 8f);
                lamp.transform.localPosition = new Vector3(0, 5.75f + rise, SeamZ + offset);
                lamp.range = 14f;
                lamp.intensity = 26f;
                // ゲート直上の本棚への照り返しを抑え、線路側を広く照らす。
                if (Mathf.Abs(i - halfCount) == 3)
                {
                    lamp.type = LightType.Spot;
                    lamp.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                    lamp.spotAngle = 145f;
                    lamp.innerSpotAngle = 94f;
                }
                if (i != 0 && i != halfCount * 2) continue;
                // 円筒内は下から天井へ。ワゴンの本に白い反射を作らない。
                var fill = Instantiate(lamp, transform, false);
                fill.name = "ゲート間接照明";
                fill.type = LightType.Spot;
                fill.transform.localPosition = new Vector3(0, .15f, SeamZ + offset);
                fill.transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
                fill.range = 9f;
                fill.spotAngle = 152f;
                fill.innerSpotAngle = 110f;
                fill.intensity = 5f;
            }
        }

        private Volume m_stationVolume;
        private RideNeutralSun m_stationSun;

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

        private void BuildObservatory()
        {
            var model = transform.Find("terminal");
            if (!model)
            {
                Debug.LogError("TerminalPlatform の terminal が見つかりません", this);
                return;
            }
            CreateStationLighting();
            // 軌道とライトは複製せず、FBX 階層だけ同じメッシュを共有する。
            var reflected = new GameObject("反転ホーム").transform;
            reflected.SetParent(transform, false);
            reflected.localPosition = Vector3.forward * (2 * SeamZ);
            reflected.localScale = new Vector3(1, 1, -1);
            Instantiate(model, reflected, false);

            m_starMaterial = new Material(Resources.Load<Shader>("TerminalStars"));
            m_beamMaterial = new Material(Resources.Load<Shader>("TerminalShaft"));
            Box("星空", new Vector3(0, 1, SeamZ), new Vector3(64, 58, 90), m_starMaterial);
            // 円筒の先を塞ぎ、出発方向の中央に空が映り込まないようにする。
            var curtain = Box("出発線の暗幕", new Vector3(0, 2, -40.8f), new Vector3(6, 6, .12f), m_starMaterial);
            var properties = new MaterialPropertyBlock();
            properties.SetFloat(s_starVisibility, 0);
            curtain.GetComponent<Renderer>().SetPropertyBlock(properties);
            // 溝は FBX の床 y=-2.84 より上で光に隠す。天井の穴には光源を置かない。
            // 駅ローカル座標のため、帰着時の向きや位置が変わっても本棚からずれない。
            const float gateZ = 4.76f;
            var channel = Resources.Load<Shader>("TerminalChannelLight") ?? Shader.Find("YasudaHaruto/TerminalChannelLight");
            if (channel && channel.isSupported)
            {
                m_channelMaterial = new Material(channel);
                Box("中央溝の底光と書架灯", new Vector3(0, -1.52f, SeamZ),
                    new Vector3(4.72f, 2.36f, 2f * (gateZ - SeamZ)), m_channelMaterial);
            }
            else Debug.LogWarning("TerminalChannelLight unavailable. Skipping the channel light.", this);

            foreach (bool mirrored in new[] { false, true })
            {
                // FBX の吊り本棚の底面に合わせる。中央は乗車視点より上で消す。
                ShelfShaft(new Vector3(.01f, 4.4f, .06f), mirrored, 2.2f, .9f, 2.75f);
                ShelfShaft(new Vector3(4.34f, 2.7f, -4.95f), mirrored, .49f, 2.1f, 2.85f);
                ShelfShaft(new Vector3(-4.71f, 2.18f, -8f), mirrored, .7f, 1.93f, 2.35f);
            }
            if (m_returnTrack != null)
            {
                m_starMaterial.SetFloat(s_starVisibility, 0f);
                AddGateLining();
            }
        }

        // 紫のトンネルと石の筒の境目だけに環境光を足す。ワゴンやレールには当てない。
        private void AddGateLining()
        {
            var lining = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lining.name = "帰着口の内壁光";
            var collider = lining.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            var t = lining.transform;
            t.SetParent(transform, false);
            t.localPosition = m_approach[0] + new Vector3(0, .41f, -3.65f);
            t.localRotation = Quaternion.Euler(90, 0, 0);
            t.localScale = new Vector3(4.22f, 3.69f, 4.22f);
            m_gateMaterial = new Material(Resources.Load<Shader>("TerminalGateLining"));
            var renderer = lining.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = m_gateMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // 円筒内では星空を隠し、飾り枠の内側を抜けてからホームまでの間に戻す。
        internal void UpdateArrivalLight(Vector3 cartPosition, float distanceTravelled)
        {
            if (!m_beamMaterial || m_returnTrack == null) return;
            // 出口が準備された時点ではまだ壁戦中。帰還線に乗った時だけ切り替える。
            m_stationSun.enabled = true;
            m_stationVolume.weight = Mathf.SmoothStep(0f, 1f, distanceTravelled / 6f);
            float z = transform.InverseTransformPoint(cartPosition).z;
            float t = Mathf.InverseLerp(m_approach[2].z - .5f, m_approach[5].z, z);
            m_starMaterial.SetFloat(s_starVisibility, Mathf.SmoothStep(0, 1, t));
        }

        private void ShelfShaft(Vector3 bottom, bool mirrored, float width, float depth, float length)
        {
            if (mirrored) bottom.z = 2 * SeamZ - bottom.z;
            // 上端を板に少し埋めて、視点が変わっても光との隙間を作らない。
            Box("吊り本棚の光", bottom + Vector3.down * (length * .5f - .06f),
                new Vector3(width * 1.65f, length, depth * 1.65f), m_beamMaterial);
        }

        private Transform Box(string label, Vector3 center, Vector3 scale, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = label;
            var collider = box.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            box.transform.SetParent(transform, false);
            box.transform.localPosition = center;
            box.transform.localScale = scale;
            var renderer = box.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return box.transform;
        }
    }
}
