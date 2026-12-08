using System.Collections;
using UnityEngine;

public class QuizController : MonoBehaviour
{
    [SerializeField] QuizData m_quizData;
    [SerializeField] Material m_defaultMaterial;
    [SerializeField] PoltergeistController m_poltergeistController;
    [SerializeField] TargetableObject m_selectCollider;
    [SerializeField] Transform m_shootPoint;

    [Header("渦切り替え演出設定")]
    [SerializeField] Renderer m_targetRenderer;
    [SerializeField] int m_targetMaterialIndex = 0;
    [SerializeField] Material m_swirlTransitionMaterial;
    [SerializeField] float m_swirlDuration = 0.8f;
    [SerializeField] bool m_revertOnHit = false;

    bool m_isAttacked = false;
    bool m_isSwirling = false;
    Material m_runtimeSwirlMaterial;
    Material m_currentMaterial;
    Coroutine m_swirlCoroutine;

    //マテリアルのプロパティIDを事前に取得
    static readonly int ProgressId = Shader.PropertyToID("_Progress");
    static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    static readonly int MainTexId = Shader.PropertyToID("_MainTex");
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int MetallicId = Shader.PropertyToID("_Metallic");
    static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
    static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");
    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    static readonly int BaseMapAId = Shader.PropertyToID("_BaseMapA");
    static readonly int BaseColorAId = Shader.PropertyToID("_BaseColorA");
    static readonly int MetallicAId = Shader.PropertyToID("_MetallicA");
    static readonly int SmoothnessAId = Shader.PropertyToID("_SmoothnessA");
    static readonly int EmissionColorAId = Shader.PropertyToID("_EmissionColorA");

    static readonly int BaseMapBId = Shader.PropertyToID("_BaseMapB");
    static readonly int BaseColorBId = Shader.PropertyToID("_BaseColorB");
    static readonly int MetallicBId = Shader.PropertyToID("_MetallicB");
    static readonly int SmoothnessBId = Shader.PropertyToID("_SmoothnessB");
    static readonly int EmissionColorBId = Shader.PropertyToID("_EmissionColorB");

    static readonly int SwirlCenterOSId = Shader.PropertyToID("_SwirlCenterOS");
    static readonly int SwirlAxisUId = Shader.PropertyToID("_SwirlAxisU");
    static readonly int SwirlAxisVId = Shader.PropertyToID("_SwirlAxisV");
    static readonly int SwirlHalfSizeId = Shader.PropertyToID("_SwirlHalfSize");

    private void Awake()
    {
        ResolveTargetRenderer();
        CaptureDefaultMaterialIfNeeded();
        m_currentMaterial = m_defaultMaterial;
    }

    private void OnDestroy()
    {
        if (m_runtimeSwirlMaterial != null)
        {
            Destroy(m_runtimeSwirlMaterial);
            m_runtimeSwirlMaterial = null;
        }
    }

    public void SetQuizData(QuizData data)
    {
        m_quizData = data;
    }

    public bool IsAttacked()
    {
        return m_isAttacked;
    }

    public bool IsSwirling()
    {
        return m_isSwirling;
    }

    public void ResetAttackedState()
    {
        m_isAttacked = false;
    }

    public Vector3 GetShootPosition()
    {
        if (m_shootPoint != null)
        {
            return m_shootPoint.position;
        }

        return transform.position;
    }

    //クイズ用の絵マテリアルを即時適用する
    public void ApplyQuizMaterialImmediate()
    {
        StopSwirlCoroutine();

        Material quizMaterial = GetQuizMaterial();
        if (quizMaterial == null)
        {
            return;
        }

        ApplyMaterialToRenderer(quizMaterial);
        m_currentMaterial = quizMaterial;
    }

    //元の絵マテリアルを即時適用する
    public void ApplyDefaultMaterialImmediate()
    {
        StopSwirlCoroutine();
        CaptureDefaultMaterialIfNeeded();

        if (m_defaultMaterial == null)
        {
            return;
        }

        ApplyMaterialToRenderer(m_defaultMaterial);
        m_currentMaterial = m_defaultMaterial;
    }

    //現在の絵からクイズ用の絵へ渦を描きながら切り替える（コルーチン開始）
    public void StartSwirlToQuizMaterial(float duration = -1.0f)
    {
        Material quizMaterial = GetQuizMaterial();
        if (quizMaterial == null)
        {
            return;
        }

        Material fromMaterial = ResolveCurrentMaterial();
        StartSwirlTransition(fromMaterial, quizMaterial, duration);
    }

    //現在の絵から元の絵へ渦を描きながら切り替える（コルーチン開始）
    public void StartSwirlToDefaultMaterial(float duration = -1.0f)
    {
        CaptureDefaultMaterialIfNeeded();
        if (m_defaultMaterial == null)
        {
            return;
        }

        Material fromMaterial = ResolveCurrentMaterial();
        StartSwirlTransition(fromMaterial, m_defaultMaterial, duration);
    }

    //現在の絵から元の絵へ渦を描きながら切り替える（待機用コルーチン）
    public IEnumerator SwirlToDefaultMaterialRoutine(float duration = -1.0f)
    {
        CaptureDefaultMaterialIfNeeded();
        if (m_defaultMaterial == null)
        {
            yield break;
        }

        Material fromMaterial = ResolveCurrentMaterial();
        yield return SwirlTransitionRoutine(fromMaterial, m_defaultMaterial, duration);
    }

    //現在の絵からクイズ用の絵へ渦を描きながら切り替える（待機用コルーチン）
    public IEnumerator SwirlToQuizMaterialRoutine(float duration = -1.0f)
    {
        Material quizMaterial = GetQuizMaterial();
        if (quizMaterial == null)
        {
            yield break;
        }

        Material fromMaterial = ResolveCurrentMaterial();
        yield return SwirlTransitionRoutine(fromMaterial, quizMaterial, duration);
    }

    //任意のマテリアルAからマテリアルBへ渦を描きながら切り替える（コルーチン開始）
    public void StartSwirlTransition(Material materialA, Material materialB, float duration = -1.0f)
    {
        StopSwirlCoroutine();

        if (!isActiveAndEnabled)
        {
            if (materialB != null)
            {
                ApplyMaterialToRenderer(materialB);
                m_currentMaterial = materialB;
            }
            return;
        }

        m_swirlCoroutine = StartCoroutine(SwirlTransitionRoutine(materialA, materialB, duration));
    }

    //任意のマテリアルAからマテリアルBへ渦を描きながら切り替える（本体コルーチン）
    public IEnumerator SwirlTransitionRoutine(Material materialA, Material materialB, float duration = -1.0f)
    {
        ResolveTargetRenderer();

        if (m_targetRenderer == null || materialB == null)
        {
            m_isSwirling = false;
            yield break;
        }

        float resolvedDuration = duration > 0.0f ? duration : m_swirlDuration;

        if (materialA == null || materialA == materialB || resolvedDuration <= 0.001f)
        {
            ApplyMaterialToRenderer(materialB);
            m_currentMaterial = materialB;
            m_isSwirling = false;
            yield break;
        }

        Material swirlMat = EnsureRuntimeSwirlMaterial();
        if (swirlMat == null)
        {
            ApplyMaterialToRenderer(materialB);
            m_currentMaterial = materialB;
            m_isSwirling = false;
            yield break;
        }

        m_isSwirling = true;

        CopyMaterialPropertiesToSwirl(materialA, swirlMat, true);
        CopyMaterialPropertiesToSwirl(materialB, swirlMat, false);
        UpdateSwirlObjectBounds(swirlMat);
        swirlMat.SetFloat(ProgressId, 0.0f);

        ApplyMaterialToRenderer(swirlMat);

        float elapsed = 0.0f;
        while (elapsed < resolvedDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / resolvedDuration);
            float eased = Easing.EaseInOutCubic(t);
            swirlMat.SetFloat(ProgressId, eased);
            yield return null;
        }

        swirlMat.SetFloat(ProgressId, 1.0f);
        ApplyMaterialToRenderer(materialB);
        m_currentMaterial = materialB;
        m_isSwirling = false;
        m_swirlCoroutine = null;
    }

    public void HitProcess(HitData data)
    {
        if (m_isAttacked || m_quizData == null || data == null)
        {
            return;
        }

        if (data.GetMagicData != m_quizData.GetCorrectData())
        {
            return;
        }

        m_isAttacked = true;

        if (m_revertOnHit)
        {
            StartSwirlToDefaultMaterial();
        }

        if (m_selectCollider != null)
        {
            m_selectCollider.SetTargetable(false);
            m_selectCollider.gameObject.SetActive(false);
        }

        if (m_poltergeistController != null)
        {
            m_poltergeistController.CheckIfIsAllPictureFrameAttacked();
        }
    }

    private void StopSwirlCoroutine()
    {
        if (m_swirlCoroutine != null)
        {
            StopCoroutine(m_swirlCoroutine);
            m_swirlCoroutine = null;
        }

        m_isSwirling = false;
    }

    private Material GetQuizMaterial()
    {
        return m_quizData != null ? m_quizData.GetSprite() : null;
    }

    private Material ResolveCurrentMaterial()
    {
        if (m_currentMaterial != null)
        {
            return m_currentMaterial;
        }

        Material quizMaterial = GetQuizMaterial();
        if (quizMaterial != null)
        {
            return quizMaterial;
        }

        CaptureDefaultMaterialIfNeeded();
        return m_defaultMaterial;
    }

    private void ResolveTargetRenderer()
    {
        if (m_targetRenderer != null)
        {
            return;
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null)
            {
                continue;
            }

            if (r.gameObject.name.IndexOf("picture", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                m_targetRenderer = r;
                return;
            }
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] is MeshRenderer || renderers[i] is SkinnedMeshRenderer)
            {
                m_targetRenderer = renderers[i];
                return;
            }
        }
    }

    private void CaptureDefaultMaterialIfNeeded()
    {
        if (m_defaultMaterial != null)
        {
            return;
        }

        ResolveTargetRenderer();
        if (m_targetRenderer == null)
        {
            return;
        }

        Material[] mats = m_targetRenderer.sharedMaterials;
        if (mats != null && m_targetMaterialIndex >= 0 && m_targetMaterialIndex < mats.Length)
        {
            m_defaultMaterial = mats[m_targetMaterialIndex];
        }
    }

    private Material EnsureRuntimeSwirlMaterial()
    {
        if (m_runtimeSwirlMaterial != null)
        {
            return m_runtimeSwirlMaterial;
        }

        if (m_swirlTransitionMaterial != null)
        {
            m_runtimeSwirlMaterial = new Material(m_swirlTransitionMaterial);
            m_runtimeSwirlMaterial.name = m_swirlTransitionMaterial.name + "_Instance";
            return m_runtimeSwirlMaterial;
        }

        Shader swirlShader = Shader.Find("Custom/URP/SwirlMaterialTransition");
        if (swirlShader != null)
        {
            m_runtimeSwirlMaterial = new Material(swirlShader);
            m_runtimeSwirlMaterial.name = "SwirlMaterialTransition_Instance";
            return m_runtimeSwirlMaterial;
        }

        return null;
    }

    private void ApplyMaterialToRenderer(Material mat)
    {
        ResolveTargetRenderer();
        if (m_targetRenderer == null || mat == null)
        {
            return;
        }

        Material[] mats = m_targetRenderer.sharedMaterials;
        if (mats == null || mats.Length == 0)
        {
            return;
        }

        int slot = Mathf.Clamp(m_targetMaterialIndex, 0, mats.Length - 1);
        mats[slot] = mat;
        m_targetRenderer.sharedMaterials = mats;
    }

    //ターゲットRendererのローカルBoundsからオブジェクト中心・平面軸・半サイズを計算してシェーダーへ渡す
    private void UpdateSwirlObjectBounds(Material swirlMat)
    {
        if (m_targetRenderer == null || swirlMat == null)
        {
            return;
        }

        Bounds localBounds = new Bounds(Vector3.zero, Vector3.one);
        Transform referenceTransform = m_targetRenderer.transform;

        if (m_targetRenderer is SkinnedMeshRenderer smr)
        {
            if (smr.rootBone != null)
            {
                referenceTransform = smr.rootBone;
            }

            if (smr.localBounds.size.sqrMagnitude > 0.0001f)
            {
                localBounds = smr.localBounds;
            }
            else if (smr.sharedMesh != null)
            {
                localBounds = smr.sharedMesh.bounds;
            }
        }
        else
        {
            MeshFilter mf = m_targetRenderer.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                localBounds = mf.sharedMesh.bounds;
            }
        }

        Vector3 centerOS = localBounds.center;
        Vector3 extents = localBounds.extents;

        Vector3 axisU;
        Vector3 axisV;
        Vector2 halfSize;

        if (extents.z <= extents.x && extents.z <= extents.y)
        {
            axisU = Vector3.right;
            axisV = Vector3.up;
            halfSize = new Vector2(extents.x, extents.y);
        }
        else if (extents.y <= extents.x && extents.y <= extents.z)
        {
            axisU = Vector3.right;
            axisV = Vector3.forward;
            halfSize = new Vector2(extents.x, extents.z);
        }
        else
        {
            axisU = Vector3.forward;
            axisV = Vector3.up;
            halfSize = new Vector2(extents.z, extents.y);
        }

        halfSize.x = Mathf.Max(halfSize.x, 0.001f);
        halfSize.y = Mathf.Max(halfSize.y, 0.001f);

        swirlMat.SetVector(SwirlCenterOSId, new Vector4(centerOS.x, centerOS.y, centerOS.z, 0.0f));
        swirlMat.SetVector(SwirlAxisUId, new Vector4(axisU.x, axisU.y, axisU.z, 0.0f));
        swirlMat.SetVector(SwirlAxisVId, new Vector4(axisV.x, axisV.y, axisV.z, 0.0f));
        swirlMat.SetVector(SwirlHalfSizeId, new Vector4(halfSize.x, halfSize.y, 0.0f, 0.0f));
    }

    //元のURPマテリアルからテクスチャ・Tiling/Offset・色・質感・発光をA側またはB側へ転写する
    private void CopyMaterialPropertiesToSwirl(Material source, Material swirlMat, bool isSlotA)
    {
        int mapId = isSlotA ? BaseMapAId : BaseMapBId;
        int colorId = isSlotA ? BaseColorAId : BaseColorBId;
        int metallicId = isSlotA ? MetallicAId : MetallicBId;
        int smoothnessId = isSlotA ? SmoothnessAId : SmoothnessBId;
        int emissionId = isSlotA ? EmissionColorAId : EmissionColorBId;

        Texture tex = null;
        Vector2 scale = Vector2.one;
        Vector2 offset = Vector2.zero;

        if (source.HasProperty(BaseMapId))
        {
            tex = source.GetTexture(BaseMapId);
            scale = source.GetTextureScale(BaseMapId);
            offset = source.GetTextureOffset(BaseMapId);
        }
        else if (source.HasProperty(MainTexId))
        {
            tex = source.GetTexture(MainTexId);
            scale = source.GetTextureScale(MainTexId);
            offset = source.GetTextureOffset(MainTexId);
        }

        swirlMat.SetTexture(mapId, tex);
        swirlMat.SetTextureScale(mapId, scale);
        swirlMat.SetTextureOffset(mapId, offset);

        Color baseColor = Color.white;
        if (source.HasProperty(BaseColorId))
        {
            baseColor = source.GetColor(BaseColorId);
        }
        else if (source.HasProperty(ColorId))
        {
            baseColor = source.GetColor(ColorId);
        }
        swirlMat.SetColor(colorId, baseColor);

        float metallic = source.HasProperty(MetallicId) ? source.GetFloat(MetallicId) : 0.0f;
        swirlMat.SetFloat(metallicId, metallic);

        float smoothness = 0.2f;
        if (source.HasProperty(SmoothnessId))
        {
            smoothness = source.GetFloat(SmoothnessId);
        }
        else if (source.HasProperty(GlossinessId))
        {
            smoothness = source.GetFloat(GlossinessId);
        }
        swirlMat.SetFloat(smoothnessId, smoothness);

        Color emission = Color.black;
        if (source.HasProperty(EmissionColorId) && source.IsKeywordEnabled("_EMISSION"))
        {
            emission = source.GetColor(EmissionColorId);
        }
        swirlMat.SetColor(emissionId, emission);
    }
}
