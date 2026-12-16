using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hatake.ScreenFx
{
    /// <summary>
    /// 画面全体の縁取り演出(紫の星空ともや / ざらついた縁の暗がり / 白い霧)。
    /// 霧は決まった秒数(Loop Seconds)ごとにまったく同じ絵へ戻るので、つなぎ目なしでループする。
    /// シーンに 1 つ置くだけで動く。URP のレンダラー設定は変更しない(実行時にパスを差し込む)。
    /// 強さが 0 の間はパスを差し込まないので負荷は掛からない。
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class ScreenEdgeFx : MonoBehaviour
    {
        [Serializable]
        public sealed class NebulaSettings
        {
            [Range(0f, 1f)] public float weight = 0f;

            [Header("縁の形")]
            [Tooltip("何も掛からない中央の箱の半分の大きさ(0〜1)")]
            public Vector2 boxSize = new Vector2(0.3f, 0.55f);
            [Tooltip("もやが出始める距離(箱の縁 = 0、画面の端 = 1)")]
            [Range(0f, 1.5f)] public float start = 0.4f;
            [Tooltip("もやが最も濃くなる距離")]
            [Range(0f, 2f)] public float end = 1.2f;
            [Tooltip("縁の境目をノイズで崩す量")]
            [Range(0f, 1.5f)] public float noiseAmount = 0.6f;

            [Header("もや")]
            public Color deepColor = new Color(0.10f, 0.03f, 0.26f, 0.85f);
            public Color glowColor = new Color(0.47f, 0.25f, 0.80f, 0.95f);
            public float noiseScale = 0.9f;
            public Vector2 scroll = new Vector2(0.010f, 0.004f);

            [Header("上下の雲")]
            public Color bandColor = new Color(0.36f, 0.20f, 0.72f, 0.8f);
            [Tooltip("雲が出始める高さ(画面中央 = 0、上下の端 = 1)")]
            [Range(0f, 1f)] public float bandStart = 0.7f;
            [Range(0.01f, 0.5f)] public float bandFeather = 0.1f;
            [Range(0f, 1f)] public float bandThreshold = 0.45f;
            [Range(1f, 40f)] public float bandSharpness = 12f;
            public Vector2 bandScale = new Vector2(0.8f, 3.5f);
            public float bandScroll = 0.012f;

            [Header("星")]
            [ColorUsage(false, true)] public Color starColor = new Color(0.85f, 0.80f, 1.0f, 1f);
            [Range(0f, 4f)] public float starIntensity = 1.6f;
            [Tooltip("星が出始める距離(0 にすると中央の箱の外すべて)")]
            [Range(0f, 1.5f)] public float starStart = 0.1f;
            [Range(0.01f, 1f)] public float starFeather = 0.3f;
            public float starScale = 1.6f;
            public Vector2 starScroll = new Vector2(0.004f, 0.010f);
        }

        [Serializable]
        public sealed class GrungeSettings
        {
            [Range(0f, 1f)] public float weight = 0f;

            [Header("縁の形")]
            public Vector2 boxSize = new Vector2(0.1f, 0.05f);
            [Range(0f, 1.5f)] public float start = 0.64f;
            [Range(0f, 2f)] public float end = 1.45f;
            [Range(0f, 1.5f)] public float noiseAmount = 0.3f;

            [Header("色")]
            public Color color = new Color(0f, 0f, 0f, 1f);

            [Header("ざらつき")]
            public float blotchScale = 0.7f;
            public float grainScale = 1.9f;
            [Range(0f, 2f)] public float grain = 0.7f;

            [Header("動き")]
            [Tooltip("1 秒あたりのコマ数。コマ送りのようにノイズを入れ替える(0 で止める)")]
            [Range(0f, 30f)] public float stepsPerSecond = 10f;
            [Tooltip("コマごとにノイズをずらす量(0 = 動かさない、1 = 毎回まったく別の模様)")]
            [Range(0f, 1f)] public float jitter = 0.06f;
        }

        [Serializable]
        public sealed class MistSettings
        {
            [Range(0f, 1f)] public float weight = 0f;

            [Header("縁の形")]
            [Tooltip("霧の内側の縁(画面中央 = 0、端 = 1)。左・右・下・上の順。小さいほど霧が厚い")]
            [Range(0f, 0.95f)] public float left = 0.34f;
            [Range(0f, 0.95f)] public float right = 0.34f;
            [Range(0f, 0.95f)] public float bottom = 0.08f;
            [Range(0f, 0.95f)] public float top = 0.45f;
            [Tooltip("霧が出始める距離(内側の縁 = 0、画面の端 = 1)。Noise Amount の半分 + Breathe より大きくすると、中央は必ず霧なしになり、その分の計算も省ける")]
            [Range(0f, 1.5f)] public float start = 0.45f;
            [Tooltip("霧が最も濃くなる距離")]
            [Range(0f, 2f)] public float end = 0.85f;
            [Tooltip("縁の境目をノイズで崩す量")]
            [Range(0f, 1.5f)] public float noiseAmount = 0.65f;

            [Header("色")]
            [Tooltip("厚いところの色。アルファが濃さ")]
            public Color color = new Color(0.88f, 0.89f, 0.92f, 0.97f);
            [Tooltip("薄いところの色")]
            public Color shadowColor = new Color(0.42f, 0.43f, 0.46f, 1f);

            [Header("雲")]
            [Tooltip("大きな雲の倍率(小さいほど大きな雲)")]
            public float scale = 0.5f;
            [Tooltip("細かい雲の倍率")]
            public float detailScale = 1.05f;
            [Tooltip("渦巻かせるゆがみの倍率と量")]
            public float warpScale = 0.35f;
            [Range(0f, 1f)] public float warp = 0.3f;

            [Header("ループ")]
            [Tooltip("この秒数ごとに同じ絵へ戻る(つなぎ目なし)。長いほどゆっくり動く")]
            [Min(1f)] public float loopSeconds = 16f;
            [Tooltip("1 ループで大きな雲が流れる量(ノイズの枚数。整数なのでループの終わりが始めとつながる)")]
            public Vector2Int scaleTiles = new Vector2Int(1, 0);
            [Tooltip("1 ループで細かい雲が流れる量")]
            public Vector2Int detailTiles = new Vector2Int(-1, 1);
            [Tooltip("1 ループでゆがみが流れる量")]
            public Vector2Int warpTiles = new Vector2Int(0, 1);
            [Tooltip("霧が寄せては引く幅(1 ループで 1 往復)")]
            [Range(0f, 0.3f)] public float breathe = 0.06f;
        }

        [SerializeField] private Shader m_shader;
        [Tooltip("空なら実行時に作る。差し替える場合は R:もや G:ざらつき B:星 のリピート可能なテクスチャ")]
        [SerializeField] private Texture2D m_noiseTexture;
        [Tooltip("空なら、画面へ直接描くベースカメラすべてに掛ける。カメラスタックを使う場合は最後のオーバーレイカメラを指定する")]
        [SerializeField] private Camera m_targetCamera;
        [Tooltip("掛ける位置。既定の AfterRendering は最後の画面へ直接描く(追加のコピーが起きない)。AfterRenderingPostProcessing にすると Render Scale の解像度で描くが、URP が画面のコピーを 1 回足すことがある")]
        [SerializeField] private RenderPassEvent m_passEvent = RenderPassEvent.AfterRendering;
        [Tooltip("モバイルではテクスチャ読みを減らす(星空 5 → 3 回、霧 3 → 2 回)")]
        [SerializeField] private bool m_liteOnMobile = true;
        [Tooltip("Time.timeScale を無視して動かす")]
        [SerializeField] private bool m_useUnscaledTime = false;
        [Tooltip("シーンビューにも表示する")]
        [SerializeField] private bool m_showInSceneView = false;

        [SerializeField] private NebulaSettings m_nebula = new NebulaSettings();
        [SerializeField] private GrungeSettings m_grunge = new GrungeSettings();
        [SerializeField] private MistSettings m_mist = new MistSettings();

        private const int k_noiseSize = 256;
        private const string k_liteKeyword = "_EDGEFX_LITE";

        private static readonly int s_noiseTexId = Shader.PropertyToID("_NoiseTex");
        private static readonly int s_aspectId = Shader.PropertyToID("_EdgeFxAspect");
        private static readonly int s_nebBoxId = Shader.PropertyToID("_NebBox");
        private static readonly int s_nebMaskId = Shader.PropertyToID("_NebMask");
        private static readonly int s_nebSt0Id = Shader.PropertyToID("_NebSt0");
        private static readonly int s_nebSt1Id = Shader.PropertyToID("_NebSt1");
        private static readonly int s_nebSt2Id = Shader.PropertyToID("_NebSt2");
        private static readonly int s_nebSt3Id = Shader.PropertyToID("_NebSt3");
        private static readonly int s_nebSt4Id = Shader.PropertyToID("_NebSt4");
        private static readonly int s_nebColorAId = Shader.PropertyToID("_NebColorA");
        private static readonly int s_nebColorBId = Shader.PropertyToID("_NebColorB");
        private static readonly int s_nebBandColorId = Shader.PropertyToID("_NebBandColor");
        private static readonly int s_nebStarColorId = Shader.PropertyToID("_NebStarColor");
        private static readonly int s_nebBandId = Shader.PropertyToID("_NebBand");
        private static readonly int s_nebStarId = Shader.PropertyToID("_NebStar");
        private static readonly int s_gruBoxId = Shader.PropertyToID("_GruBox");
        private static readonly int s_gruMaskId = Shader.PropertyToID("_GruMask");
        private static readonly int s_gruSt0Id = Shader.PropertyToID("_GruSt0");
        private static readonly int s_gruSt1Id = Shader.PropertyToID("_GruSt1");
        private static readonly int s_gruColorId = Shader.PropertyToID("_GruColor");
        private static readonly int s_gruParamsId = Shader.PropertyToID("_GruParams");
        private static readonly int s_mistSidesId = Shader.PropertyToID("_MistSides");
        private static readonly int s_mistSidesInvId = Shader.PropertyToID("_MistSidesInv");
        private static readonly int s_mistMaskId = Shader.PropertyToID("_MistMask");
        private static readonly int s_mistSt0Id = Shader.PropertyToID("_MistSt0");
        private static readonly int s_mistSt1Id = Shader.PropertyToID("_MistSt1");
        private static readonly int s_mistSt2Id = Shader.PropertyToID("_MistSt2");
        private static readonly int s_mistColorId = Shader.PropertyToID("_MistColor");
        private static readonly int s_mistShadowId = Shader.PropertyToID("_MistShadow");

        private ScreenEdgeFxPass m_pass;
        private Material m_material;
        private Texture2D m_generatedNoise;
        private Mesh m_mesh;
        private readonly Vector3[] m_vertices = new Vector3[16];
        private Vector2 m_meshHole = new Vector2(-1f, -1f);

        private float m_nebulaFadeTarget;
        private float m_nebulaFadeSpeed;
        private float m_grungeFadeTarget;
        private float m_grungeFadeSpeed;
        private float m_mistFadeTarget;
        private float m_mistFadeSpeed;

        public NebulaSettings Nebula => m_nebula;
        public GrungeSettings Grunge => m_grunge;
        public MistSettings Mist => m_mist;

        /// <summary>白い霧の強さ(0〜1)。</summary>
        public float MistWeight
        {
            get => m_mist.weight;
            set
            {
                m_mist.weight = Mathf.Clamp01(value);
                m_mistFadeSpeed = 0f;
            }
        }

        /// <summary>白い霧を seconds 秒かけて target の強さにする。</summary>
        public void FadeMist(float target, float seconds)
        {
            m_mistFadeTarget = Mathf.Clamp01(target);
            if (seconds <= 0f)
            {
                MistWeight = m_mistFadeTarget;
                return;
            }

            m_mistFadeSpeed = Mathf.Abs(m_mistFadeTarget - m_mist.weight) / seconds;
        }

        /// <summary>星空ともやの強さ(0〜1)。</summary>
        public float NebulaWeight
        {
            get => m_nebula.weight;
            set
            {
                m_nebula.weight = Mathf.Clamp01(value);
                m_nebulaFadeSpeed = 0f;
            }
        }

        /// <summary>ざらついた縁の強さ(0〜1)。</summary>
        public float GrungeWeight
        {
            get => m_grunge.weight;
            set
            {
                m_grunge.weight = Mathf.Clamp01(value);
                m_grungeFadeSpeed = 0f;
            }
        }

        /// <summary>星空ともやを seconds 秒かけて target の強さにする。</summary>
        public void FadeNebula(float target, float seconds)
        {
            m_nebulaFadeTarget = Mathf.Clamp01(target);
            if (seconds <= 0f)
            {
                NebulaWeight = m_nebulaFadeTarget;
                return;
            }

            m_nebulaFadeSpeed = Mathf.Abs(m_nebulaFadeTarget - m_nebula.weight) / seconds;
        }

        /// <summary>ざらついた縁を seconds 秒かけて target の強さにする。</summary>
        public void FadeGrunge(float target, float seconds)
        {
            m_grungeFadeTarget = Mathf.Clamp01(target);
            if (seconds <= 0f)
            {
                GrungeWeight = m_grungeFadeTarget;
                return;
            }

            m_grungeFadeSpeed = Mathf.Abs(m_grungeFadeTarget - m_grunge.weight) / seconds;
        }

        private void Reset()
        {
            FindShader();
        }

        private void OnValidate()
        {
            FindShader();
        }

        private void FindShader()
        {
            // ビルドに含めるため、シェーダーは参照として持つ(Shader.Find はエディターでの初期設定だけ)
            if (m_shader == null)
            {
                m_shader = Shader.Find("Hatake/ScreenEdgeFx");
            }
        }

        private void OnEnable()
        {
            m_pass = new ScreenEdgeFxPass();
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            DestroyObject(m_material);
            DestroyObject(m_generatedNoise);
            DestroyObject(m_mesh);
            m_material = null;
            m_generatedNoise = null;
            m_mesh = null;
            m_meshHole = new Vector2(-1f, -1f);
            m_pass = null;
        }

        private static void DestroyObject(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        private void Update()
        {
            // フェードの進行
            if (!Application.isPlaying)
            {
                return;
            }

            float dt = m_useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (m_nebulaFadeSpeed > 0f)
            {
                m_nebula.weight = Mathf.MoveTowards(m_nebula.weight, m_nebulaFadeTarget, m_nebulaFadeSpeed * dt);
                if (Mathf.Approximately(m_nebula.weight, m_nebulaFadeTarget))
                {
                    m_nebulaFadeSpeed = 0f;
                }
            }

            if (m_grungeFadeSpeed > 0f)
            {
                m_grunge.weight = Mathf.MoveTowards(m_grunge.weight, m_grungeFadeTarget, m_grungeFadeSpeed * dt);
                if (Mathf.Approximately(m_grunge.weight, m_grungeFadeTarget))
                {
                    m_grungeFadeSpeed = 0f;
                }
            }

            if (m_mistFadeSpeed > 0f)
            {
                m_mist.weight = Mathf.MoveTowards(m_mist.weight, m_mistFadeTarget, m_mistFadeSpeed * dt);
                if (Mathf.Approximately(m_mist.weight, m_mistFadeTarget))
                {
                    m_mistFadeSpeed = 0f;
                }
            }
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam)
        {
            bool drawNebula = m_nebula.weight > 0.001f;
            bool drawGrunge = m_grunge.weight > 0.001f;
            bool drawMist = m_mist.weight > 0.001f;

            // 強さが 0 なら何も差し込まない
            if ((!drawNebula && !drawGrunge && !drawMist) || !IsTargetCamera(cam))
            {
                return;
            }

            if (!EnsureResources())
            {
                return;
            }

            UpdateMaterial(cam, drawNebula, drawGrunge, drawMist);
            UpdateMesh(drawNebula, drawGrunge, drawMist);

            m_pass.renderPassEvent = m_passEvent;
            m_pass.Setup(m_mesh, m_material, drawNebula, drawGrunge, drawMist);
            cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(m_pass);
        }

        private bool IsTargetCamera(Camera cam)
        {
            // 指定があればそのカメラだけ
            if (m_targetCamera != null)
            {
                return cam == m_targetCamera;
            }

            if (cam.cameraType == CameraType.SceneView)
            {
                return m_showInSceneView;
            }

            if (cam.cameraType != CameraType.Game)
            {
                return false;
            }

            // テクスチャへ撮影するカメラ(本のページ撮影など)には掛けない
            if (cam.targetTexture != null)
            {
                return false;
            }

            // オーバーレイカメラは、指定されたときだけ
            if (!cam.TryGetComponent(out UniversalAdditionalCameraData data))
            {
                return true;
            }

            return data.renderType == CameraRenderType.Base;
        }

        private bool EnsureResources()
        {
            if (m_shader == null)
            {
                return false;
            }

            if (m_material == null || m_material.shader != m_shader)
            {
                DestroyObject(m_material);
                m_material = new Material(m_shader)
                {
                    name = "ScreenEdgeFx (Runtime)",
                    hideFlags = HideFlags.HideAndDontSave
                };
            }

            if (m_noiseTexture == null && m_generatedNoise == null)
            {
                m_generatedNoise = ScreenEdgeFxNoise.Create(k_noiseSize);
            }

            if (m_mesh == null)
            {
                m_mesh = CreateMesh();
                m_meshHole = new Vector2(-1f, -1f);
            }

            return true;
        }

        private void UpdateMaterial(Camera cam, bool drawNebula, bool drawGrunge, bool drawMist)
        {
            float time = Application.isPlaying ? (m_useUnscaledTime ? Time.unscaledTime : Time.time) : 0f;
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;

            m_material.SetTexture(s_noiseTexId, m_noiseTexture != null ? m_noiseTexture : m_generatedNoise);
            // y は上下の向き(パスを記録するときに決まる。既定は 1)
            m_material.SetVector(s_aspectId, new Vector4(cam.aspect, 1f, 0f, 0f));

            bool lite = m_liteOnMobile && Application.isMobilePlatform;
            if (lite != m_material.IsKeywordEnabled(k_liteKeyword))
            {
                if (lite)
                {
                    m_material.EnableKeyword(k_liteKeyword);
                }
                else
                {
                    m_material.DisableKeyword(k_liteKeyword);
                }
            }

            if (drawNebula)
            {
                NebulaSettings s = m_nebula;
                m_material.SetVector(s_nebBoxId, BoxVector(s.boxSize));
                m_material.SetVector(s_nebMaskId, new Vector4(s.start, InvRange(s.start, s.end), Mathf.Max(s.noiseAmount, 0f), s.weight));
                m_material.SetVector(s_nebSt0Id, ScaleOffset(s.noiseScale, s.noiseScale, s.scroll.x * time, s.scroll.y * time));
                m_material.SetVector(s_nebSt1Id, ScaleOffset(s.noiseScale * 1.7f, s.noiseScale * 1.7f, 0.37f - s.scroll.x * 1.3f * time, 0.11f + s.scroll.y * 1.6f * time));
                m_material.SetVector(s_nebSt2Id, ScaleOffset(s.bandScale.x, s.bandScale.y, s.bandScroll * time, 0.23f));
                m_material.SetVector(s_nebSt3Id, ScaleOffset(s.starScale, s.starScale, s.starScroll.x * time, s.starScroll.y * time));
                m_material.SetVector(s_nebSt4Id, ScaleOffset(s.starScale * 0.62f, s.starScale * 0.62f, 0.53f - s.starScroll.x * 0.6f * time, 0.29f + s.starScroll.y * 0.5f * time));
                m_material.SetColor(s_nebColorAId, ToShaderColor(s.deepColor, linear));
                m_material.SetColor(s_nebColorBId, ToShaderColor(s.glowColor, linear));
                m_material.SetColor(s_nebBandColorId, ToShaderColor(s.bandColor, linear));
                m_material.SetColor(s_nebStarColorId, ToShaderColor(s.starColor, linear) * s.starIntensity);
                m_material.SetVector(s_nebBandId, new Vector4(s.bandStart, 1f / Mathf.Max(s.bandFeather, 0.001f), s.bandThreshold, s.bandSharpness));
                m_material.SetVector(s_nebStarId, new Vector4(s.starStart, 1f / Mathf.Max(s.starFeather, 0.001f), 0.35f, 1.3f));
            }

            if (drawGrunge)
            {
                GrungeSettings s = m_grunge;

                // コマ送り: コマごとに決まった乱数でノイズをずらす
                Vector2 jump = Vector2.zero;
                if (s.stepsPerSecond > 0f && s.jitter > 0f)
                {
                    int step = Mathf.FloorToInt(time * s.stepsPerSecond);
                    jump = new Vector2(ScreenEdgeFxNoise.Hash01(step, 17, 3), ScreenEdgeFxNoise.Hash01(step, 31, 7)) * s.jitter;
                }

                m_material.SetVector(s_gruBoxId, BoxVector(s.boxSize));
                m_material.SetVector(s_gruMaskId, new Vector4(s.start, InvRange(s.start, s.end), Mathf.Max(s.noiseAmount, 0f), s.weight));
                m_material.SetVector(s_gruSt0Id, ScaleOffset(s.blotchScale, s.blotchScale, jump.x, jump.y));
                m_material.SetVector(s_gruSt1Id, ScaleOffset(s.grainScale, s.grainScale, 0.41f + jump.y * 3f, 0.67f + jump.x * 3f));
                m_material.SetColor(s_gruColorId, ToShaderColor(s.color, linear));
                m_material.SetVector(s_gruParamsId, new Vector4(s.grain, 0f, 0f, 0f));
            }

            if (drawMist)
            {
                MistSettings s = m_mist;

                // ループの中の位置(0〜1)。ずらしはノイズの整数枚ぶんなので、1 のときの絵は 0 のときと同じ。
                // 長く遊んでも精度が落ちないよう、時間は double で折り返す
                double loop = Mathf.Max(s.loopSeconds, 1f);
                double clock = Application.isPlaying ? (m_useUnscaledTime ? Time.unscaledTimeAsDouble : Time.timeAsDouble) : 0.0;
                float phase = (float)((clock % loop) / loop);
                float breathe = s.breathe * Mathf.Sin(phase * Mathf.PI * 2f);
                float start = s.start + breathe;

                Vector4 sides = MistSides(s);
                m_material.SetVector(s_mistSidesId, sides);
                m_material.SetVector(s_mistSidesInvId, new Vector4(1f / (1f - sides.x), 1f / (1f - sides.y), 1f / (1f - sides.z), 1f / (1f - sides.w)));
                m_material.SetVector(s_mistMaskId, new Vector4(start, InvRange(s.start, s.end), Mathf.Max(s.noiseAmount, 0f), s.weight));
                m_material.SetVector(s_mistSt0Id, ScaleOffset(s.scale, s.scale, s.scaleTiles.x * phase, s.scaleTiles.y * phase));
                m_material.SetVector(s_mistSt1Id, ScaleOffset(s.detailScale, s.detailScale, 0.31f + s.detailTiles.x * phase, 0.57f + s.detailTiles.y * phase));
                m_material.SetVector(s_mistSt2Id, ScaleOffset(s.warpScale, s.warpScale, 0.73f + s.warpTiles.x * phase, 0.19f + s.warpTiles.y * phase));
                m_material.SetColor(s_mistColorId, ToShaderColor(s.color, linear));
                Color shadow = ToShaderColor(s.shadowColor, linear);
                shadow.a = s.warp;
                m_material.SetColor(s_mistShadowId, shadow);
            }
        }

        private static Vector4 MistSides(MistSettings s)
        {
            return new Vector4(Mathf.Clamp(s.left, 0f, 0.95f), Mathf.Clamp(s.right, 0f, 0.95f), Mathf.Clamp(s.bottom, 0f, 0.95f), Mathf.Clamp(s.top, 0f, 0.95f));
        }

        private static Vector4 BoxVector(Vector2 box)
        {
            float bx = Mathf.Clamp(box.x, 0f, 0.98f);
            float by = Mathf.Clamp(box.y, 0f, 0.98f);
            return new Vector4(bx, by, 1f / (1f - bx), 1f / (1f - by));
        }

        private static float InvRange(float start, float end)
        {
            return 1f / Mathf.Max(end - start, 0.001f);
        }

        private static Vector4 ScaleOffset(float scaleX, float scaleY, float offsetX, float offsetY)
        {
            // ずらしは 0〜1 に折り返して、長時間動かしても精度が落ちないようにする
            return new Vector4(scaleX, scaleY, Mathf.Repeat(offsetX, 1f), Mathf.Repeat(offsetY, 1f));
        }

        private static Color ToShaderColor(Color c, bool linear)
        {
            return linear ? c.linear : c;
        }

        // ------------------------------------------------------------------
        // メッシュ: 4x4 頂点の格子から中央の 1 マスを抜いた枠。
        // 中央の「確実に何も描かない範囲」を穴にして、その画素の計算を省く。
        // ------------------------------------------------------------------

        private static Mesh CreateMesh()
        {
            Mesh mesh = new Mesh
            {
                name = "ScreenEdgeFx Frame",
                hideFlags = HideFlags.HideAndDontSave
            };
            mesh.MarkDynamic();
            mesh.vertices = new Vector3[16];

            int[] indices = new int[8 * 6];
            int n = 0;
            for (int y = 0; y < 3; y++)
            {
                for (int x = 0; x < 3; x++)
                {
                    // 中央のマスは描かない
                    if (x == 1 && y == 1)
                    {
                        continue;
                    }

                    int i0 = y * 4 + x;
                    indices[n++] = i0;
                    indices[n++] = i0 + 4;
                    indices[n++] = i0 + 1;
                    indices[n++] = i0 + 1;
                    indices[n++] = i0 + 4;
                    indices[n++] = i0 + 5;
                }
            }

            mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(4f, 4f, 4f));
            return mesh;
        }

        private void UpdateMesh(bool drawNebula, bool drawGrunge, bool drawMist)
        {
            Vector2 hole = new Vector2(1f, 1f);
            if (drawNebula)
            {
                NebulaSettings s = m_nebula;
                float e0 = Mathf.Min(s.start - 0.5f * Mathf.Max(s.noiseAmount, 0f), s.starStart);
                Vector2 h = HoleHalf(s.boxSize, e0);
                h.y = Mathf.Min(h.y, s.bandStart);
                hole = Vector2.Min(hole, h);
            }

            if (drawGrunge)
            {
                GrungeSettings s = m_grunge;
                hole = Vector2.Min(hole, HoleHalf(s.boxSize, s.start - 0.5f * Mathf.Max(s.noiseAmount, 0f)));
            }

            if (drawMist)
            {
                // 左右・上下で縁が違うので、狭いほうで見積もる(穴が小さくなるだけで、霧は欠けない)
                MistSettings s = m_mist;
                Vector4 sides = MistSides(s);
                Vector2 box = new Vector2(Mathf.Min(sides.x, sides.y), Mathf.Min(sides.z, sides.w));
                float e0 = s.start - Mathf.Abs(s.breathe) - 0.5f * Mathf.Max(s.noiseAmount, 0f);
                hole = Vector2.Min(hole, HoleHalf(box, e0));
            }

            // 少し内側に取って、境目の欠けを防ぐ
            hole *= 0.97f;
            if (hole.x < 0.02f || hole.y < 0.02f)
            {
                hole = Vector2.zero;
            }

            if (hole == m_meshHole)
            {
                return;
            }

            m_meshHole = hole;
            float[] xs = { -1f, -hole.x, hole.x, 1f };
            float[] ys = { -1f, -hole.y, hole.y, 1f };
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    m_vertices[y * 4 + x] = new Vector3(xs[x], ys[y], 0f);
                }
            }

            m_mesh.vertices = m_vertices;
        }

        // 「縁からの距離が e0 以下」の範囲に内接する長方形の半分の大きさ。
        // e0 <= 0 のときは中央の箱の中でも描く可能性があるので、穴は開けない。
        private static Vector2 HoleHalf(Vector2 box, float e0)
        {
            if (e0 <= 0f)
            {
                return Vector2.zero;
            }

            float bx = Mathf.Clamp(box.x, 0f, 0.98f);
            float by = Mathf.Clamp(box.y, 0f, 0.98f);
            float r = Mathf.Min(e0, 1f) * 0.7071f;
            return new Vector2(bx + (1f - bx) * r, by + (1f - by) * r);
        }
    }
}
