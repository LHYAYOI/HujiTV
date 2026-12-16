using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class RunAwayPortraitController : MonoBehaviour
{
    public enum BehaviorMode
    {
        None,
        Idle,
        RunAway,
        Teleport,
        Talk,
        SpawnGhost
    }

    private struct FrameGlowMaterialEntry
    {
        public Material m_material;
        public bool m_hasEmissionProperty;
        public bool m_hadEmissionKeyword;
        public Color m_originalEmissionColor;
        public int m_baseColorPropertyId;
        public Color m_originalBaseColor;
    }

    [SerializeField] StateMachine m_stateMachine;

    [Header("初期ステート設定")]
    [SerializeField] bool m_enterInitialStateOnStart = true;
    [SerializeField] string m_initialStateName = "Idle";
    [SerializeField] float m_behaviorBlendDuration = 0.2f;

    [Header("待機（上下移動）設定")]
    [SerializeField] float m_idleAmplitudeY = 0.2f;
    [SerializeField] float m_idleFrequency = 0.8f;
    [SerializeField] string m_idleAnimatorTrigger = "";

    [Header("逃げる（左右上下揺れ）設定")]
    [SerializeField] float m_runAwayAmplitudeX = 0.45f;
    [SerializeField] float m_runAwayAmplitudeY = 0.22f;
    [SerializeField] float m_runAwayFrequencyX = 1.8f;
    [SerializeField] float m_runAwayFrequencyY = 3.6f;
    [SerializeField] float m_runAwayTiltAngleZ = 8.0f;
    [SerializeField] string m_runAwayAnimatorTrigger = "";

    [Header("テレポート（消滅）設定")]
    [SerializeField] GameObject m_teleportDustEffectPrefab;
    [SerializeField] Transform m_teleportEffectPoint;
    [SerializeField] Vector3 m_teleportEffectOffset = Vector3.zero;
    [SerializeField] float m_teleportEffectScale = 1.0f;
    [SerializeField] float m_teleportEffectLifetime = 2.5f;
    [SerializeField] float m_teleportDuration = 0.45f;
    [SerializeField] bool m_useScaleAnticipation = true;
    [SerializeField] bool m_deactivateOnTeleportEnd = true;
    [SerializeField] string m_teleportAnimatorTrigger = "";
    [SerializeField] string m_teleportSeId = "PictureLost_SE";
    [SerializeField] UnityEvent m_onTeleportFinished;

    [Header("話してる（うなずき）設定")]
    [SerializeField] float m_talkNodInterval = 1.0f;
    [SerializeField] float m_talkNodDuration = 0.35f;
    [SerializeField] float m_talkNodAngleX = -18.0f;
    [SerializeField] float m_talkNodDropY = 0.08f;
    [SerializeField] float m_talkIdleAmplitudeY = 0.05f;
    [SerializeField] float m_talkIdleFrequency = 0.8f;

    [Header("お化け生成（紫発光・Z揺れ）設定")]
    [SerializeField] Transform m_frameTarget;
    [SerializeField] string m_frameObjectName = "Frame";
    [SerializeField] float m_spawnGhostShakeAngleZ = 14.0f;
    [SerializeField] float m_spawnGhostShakeFrequency = 4.0f;
    [SerializeField, ColorUsage(false, true)] Color m_spawnGhostGlowColor = new Color(0.65f, 0.15f, 1.0f, 1.0f);
    [SerializeField] float m_spawnGhostGlowIntensity = 2.5f;
    [SerializeField] float m_spawnGhostGlowPulseAmount = 0.35f;
    [SerializeField] float m_spawnGhostGlowPulseFrequency = 3.0f;
    [SerializeField] float m_spawnGhostGlowFadeDuration = 0.25f;

    BehaviorMode m_behaviorMode = BehaviorMode.None;
    Coroutine m_teleportRoutine;

    List<FrameGlowMaterialEntry> m_frameGlowEntries = new List<FrameGlowMaterialEntry>();
    bool m_isFrameGlowPrepared = false;
    bool m_isFrameGlowTargetActive = false;
    float m_frameGlowWeight = 0.0f;
    float m_frameGlowPulseTimer = 0.0f;

    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    Vector3 m_baseLocalPosition;
    Quaternion m_baseLocalRotation;
    Vector3 m_baseLocalScale;
    Vector3 m_localVisualCenter;

    Vector3 m_lastWrittenLocalPosition;
    Quaternion m_lastWrittenLocalRotation;

    Vector3 m_currentPositionOffset = Vector3.zero;
    Quaternion m_currentRotationOffset = Quaternion.identity;

    Vector3 m_blendStartPositionOffset = Vector3.zero;
    Quaternion m_blendStartRotationOffset = Quaternion.identity;
    float m_blendTimer = 0.0f;
    bool m_isBlending = false;

    float m_behaviorTimer = 0.0f;
    bool m_isInitialized = false;
    bool m_hasTeleported = false;

    static Texture2D s_fallbackDustTexture;
    static Material s_fallbackDustMaterial;

    private void Awake()
    {
        InitializeIfNeeded();
    }

    private void Start()
    {
        InitializeIfNeeded();

        if (m_enterInitialStateOnStart && !string.IsNullOrEmpty(m_initialStateName))
        {
            ChangeState(m_initialStateName);
        }
    }

    private void OnDisable()
    {
        if (m_teleportRoutine != null)
        {
            StopCoroutine(m_teleportRoutine);
            m_teleportRoutine = null;
        }
    }

    // 動的生成したFrame発光用マテリアルを破棄してメモリリークを防ぐ
    private void OnDestroy()
    {
        for (int i = 0; i < m_frameGlowEntries.Count; i++)
        {
            if (m_frameGlowEntries[i].m_material != null)
            {
                Destroy(m_frameGlowEntries[i].m_material);
            }
        }
        m_frameGlowEntries.Clear();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.P)) 
        {
            ChangeState("Idle");
        }

        if (Input.GetKeyDown(KeyCode.O))
        {
            ChangeState("RunAway");
        }

        if (Input.GetKeyDown(KeyCode.I))
        {
            ChangeState("Teleport");
        }

        if (Input.GetKeyDown(KeyCode.U))
        {
            ChangeState("Talk");
        }

        if (Input.GetKeyDown(KeyCode.Y))
        {
            ChangeState("SpawnGhost");
        }

        if (!m_isInitialized)
        {
            return;
        }

        UpdateFramePurpleGlow();

        if (m_behaviorMode == BehaviorMode.None || m_behaviorMode == BehaviorMode.Teleport)
        {
            return;
        }

        SyncExternalTransformChanges();

        m_behaviorTimer += Time.deltaTime;

        Vector3 targetOffset = Vector3.zero;
        Quaternion targetRotationOffset = Quaternion.identity;

        switch (m_behaviorMode)
        {
            case BehaviorMode.Idle:
                CalculateIdleMotion(out targetOffset, out targetRotationOffset);
                break;

            case BehaviorMode.RunAway:
                CalculateRunAwayMotion(out targetOffset, out targetRotationOffset);
                break;

            case BehaviorMode.Talk:
                CalculateTalkMotion(out targetOffset, out targetRotationOffset);
                break;

            case BehaviorMode.SpawnGhost:
                CalculateSpawnGhostMotion(out targetOffset, out targetRotationOffset);
                break;
        }

        if (m_isBlending)
        {
            m_blendTimer += Time.deltaTime;
            float duration = Mathf.Max(0.001f, m_behaviorBlendDuration);
            float rate = Easing.Smooth01(Mathf.Clamp01(m_blendTimer / duration));

            m_currentPositionOffset = Vector3.Lerp(m_blendStartPositionOffset, targetOffset, rate);
            m_currentRotationOffset = Quaternion.Slerp(m_blendStartRotationOffset, targetRotationOffset, rate);

            if (m_blendTimer >= duration)
            {
                m_isBlending = false;
            }
        }
        else
        {
            m_currentPositionOffset = targetOffset;
            m_currentRotationOffset = targetRotationOffset;
        }

        ApplyTransform(m_currentPositionOffset, m_currentRotationOffset, m_baseLocalScale);
    }

    private void InitializeIfNeeded()
    {
        if (m_isInitialized)
        {
            return;
        }

        if (m_stateMachine == null)
        {
            m_stateMachine = GetComponent<StateMachine>();
        }

        m_baseLocalPosition = transform.localPosition;
        m_baseLocalRotation = transform.localRotation;
        m_baseLocalScale = transform.localScale;
        m_lastWrittenLocalPosition = transform.localPosition;
        m_lastWrittenLocalRotation = transform.localRotation;
        m_localVisualCenter = CalculateLocalVisualCenter();
        m_isInitialized = true;
    }

    public void ChangeState(string stateName)
    {
        InitializeIfNeeded();

        if (m_stateMachine == null)
        {
            return;
        }

        m_stateMachine.ChangeState(stateName);
    }

    // 待機ステート開始：その場で上下する挙動を開始
    public void StartIdle()
    {
        InitializeIfNeeded();
        StopTeleportRoutine();
        RestoreScaleIfTeleported();
        SyncExternalTransformChanges();
        SetFrameGlowActive(false);

        BeginMotionBlend();
        m_behaviorTimer = 0.0f;
        m_behaviorMode = BehaviorMode.Idle;
    }

    // 逃げるステート開始：左右上下に揺れる挙動を開始
    public void StartRunAway()
    {
        InitializeIfNeeded();
        StopTeleportRoutine();
        RestoreScaleIfTeleported();
        SyncExternalTransformChanges();
        SetFrameGlowActive(false);

        BeginMotionBlend();
        m_behaviorTimer = 0.0f;
        m_behaviorMode = BehaviorMode.RunAway;
    }

    // 話してるステート開始：1秒ごとに首を縦に振るうなずき挙動を開始
    public void StartTalk()
    {
        InitializeIfNeeded();
        StopTeleportRoutine();
        RestoreScaleIfTeleported();
        SyncExternalTransformChanges();
        SetFrameGlowActive(false);

        BeginMotionBlend();
        m_behaviorTimer = 0.0f;
        m_behaviorMode = BehaviorMode.Talk;
    }

    // お化け生成ステート開始：子オブジェクトFrameを紫発光させながらZ軸を左右に揺らす
    public void StartSpawnGhost()
    {
        InitializeIfNeeded();
        StopTeleportRoutine();
        RestoreScaleIfTeleported();
        SyncExternalTransformChanges();
        PrepareFrameGlowMaterialsIfNeeded();
        SetFrameGlowActive(true);

        BeginMotionBlend();
        m_behaviorTimer = 0.0f;
        m_frameGlowPulseTimer = 0.0f;
        m_behaviorMode = BehaviorMode.SpawnGhost;
    }

    // お化け生成ステート終了時などにFrameの紫発光をオフにする
    public void StopFrameGlow()
    {
        SetFrameGlowActive(false);
    }

    // テレポートステート開始：土煙エフェクトを出しながらスケールを小さくしてその場で消える
    public void StartTeleport()
    {
        InitializeIfNeeded();
        StopTeleportRoutine();
        SyncExternalTransformChanges();
        SetFrameGlowActive(false);

        m_isBlending = false;
        m_behaviorMode = BehaviorMode.Teleport;
        m_hasTeleported = false;

        SpawnTeleportDustEffect();
        if (!string.IsNullOrEmpty(m_teleportSeId) && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySE(m_teleportSeId, transform.position);
        }

        if (gameObject.activeInHierarchy)
        {
            m_teleportRoutine = StartCoroutine(TeleportShrinkRoutine());
        }
        else
        {
            CompleteTeleport();
        }
    }

    // 現在の挙動を停止し、位置・回転を基準へ戻す
    public void StopCurrentBehavior()
    {
        InitializeIfNeeded();
        StopTeleportRoutine();
        SyncExternalTransformChanges();
        ResetFrameGlowImmediate();

        m_behaviorMode = BehaviorMode.None;
        m_isBlending = false;
        m_currentPositionOffset = Vector3.zero;
        m_currentRotationOffset = Quaternion.identity;

        ApplyTransform(Vector3.zero, Quaternion.identity, m_hasTeleported ? Vector3.zero : m_baseLocalScale);
    }

    // 消滅後の再利用やテスト用にスケール・姿勢・アクティブ状態を初期化
    public void ResetPortrait()
    {
        InitializeIfNeeded();
        StopTeleportRoutine();
        ResetFrameGlowImmediate();

        m_hasTeleported = false;
        m_behaviorMode = BehaviorMode.None;
        m_isBlending = false;
        m_behaviorTimer = 0.0f;
        m_currentPositionOffset = Vector3.zero;
        m_currentRotationOffset = Quaternion.identity;

        ApplyTransform(Vector3.zero, Quaternion.identity, m_baseLocalScale);

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }
    }

    public BehaviorMode GetCurrentBehaviorMode()
    {
        return m_behaviorMode;
    }

    public bool IsTeleporting()
    {
        return m_behaviorMode == BehaviorMode.Teleport && m_teleportRoutine != null;
    }

    private void BeginMotionBlend()
    {
        if (m_behaviorBlendDuration > 0.0f)
        {
            m_blendStartPositionOffset = m_currentPositionOffset;
            m_blendStartRotationOffset = m_currentRotationOffset;
            m_blendTimer = 0.0f;
            m_isBlending = true;
        }
        else
        {
            m_isBlending = false;
        }
    }

    private void RestoreScaleIfTeleported()
    {
        if (!m_hasTeleported)
        {
            return;
        }

        m_hasTeleported = false;
        ApplyTransform(m_currentPositionOffset, m_currentRotationOffset, m_baseLocalScale);
    }

    private void StopTeleportRoutine()
    {
        if (m_teleportRoutine == null)
        {
            return;
        }

        StopCoroutine(m_teleportRoutine);
        m_teleportRoutine = null;
    }

    // 待機：その場で滑らかに上下する
    private void CalculateIdleMotion(out Vector3 offset, out Quaternion rotationOffset)
    {
        float phase = m_behaviorTimer * m_idleFrequency * Mathf.PI * 2.0f;
        float bobY = Mathf.Sin(phase) * m_idleAmplitudeY;

        Vector3 localUp = GetLocalUpDirection();
        offset = localUp * bobY;
        rotationOffset = Quaternion.identity;
    }

    // 逃げる：左右上下に活発に揺れる（必要に応じてZ傾きも連動）
    private void CalculateRunAwayMotion(out Vector3 offset, out Quaternion rotationOffset)
    {
        float phaseX = m_behaviorTimer * m_runAwayFrequencyX * Mathf.PI * 2.0f;
        float phaseY = m_behaviorTimer * m_runAwayFrequencyY * Mathf.PI * 2.0f;

        float swayX = Mathf.Sin(phaseX) * m_runAwayAmplitudeX;
        float swayY = Mathf.Sin(phaseY) * m_runAwayAmplitudeY;

        Vector3 localRight = GetLocalRightDirection();
        Vector3 localUp = GetLocalUpDirection();

        offset = (localRight * swayX) + (localUp * swayY);

        if (Mathf.Abs(m_runAwayTiltAngleZ) > 0.001f)
        {
            float tiltZ = -Mathf.Sin(phaseX) * m_runAwayTiltAngleZ;
            rotationOffset = Quaternion.Euler(0.0f, 0.0f, tiltZ);
        }
        else
        {
            rotationOffset = Quaternion.identity;
        }
    }

    // 話してる：1秒ごとに首を縦に振ってうなずく挙動を計算する
    private void CalculateTalkMotion(out Vector3 offset, out Quaternion rotationOffset)
    {
        float interval = Mathf.Max(0.1f, m_talkNodInterval);
        float nodDuration = Mathf.Clamp(m_talkNodDuration, 0.05f, interval);
        float cycleTime = Mathf.Repeat(m_behaviorTimer, interval);

        // 1周期の先頭nodDuration秒だけ「素早く下げて滑らかに戻す」うなずき波形を作る
        float nodAmount = 0.0f;
        if (cycleTime < nodDuration)
        {
            float t = cycleTime / nodDuration;
            const float downRatio = 0.4f;
            if (t < downRatio)
            {
                nodAmount = Easing.EaseOutQuad(t / downRatio);
            }
            else
            {
                float upT = (t - downRatio) / (1.0f - downRatio);
                nodAmount = 1.0f - Easing.EaseInOutSine(upT);
            }
        }

        // うなずきに合わせた沈み込み＋合間の軽い上下浮遊を合成する
        float idlePhase = m_behaviorTimer * m_talkIdleFrequency * Mathf.PI * 2.0f;
        float bobY = Mathf.Sin(idlePhase) * m_talkIdleAmplitudeY - (nodAmount * m_talkNodDropY);

        Vector3 localUp = GetLocalUpDirection();
        offset = localUp * bobY;
        rotationOffset = Quaternion.Euler(m_talkNodAngleX * nodAmount, 0.0f, 0.0f);
    }

    // お化け生成：Z軸を中心に左右へ揺らす挙動を計算する
    private void CalculateSpawnGhostMotion(out Vector3 offset, out Quaternion rotationOffset)
    {
        float phase = m_behaviorTimer * m_spawnGhostShakeFrequency * Mathf.PI * 2.0f;
        float swayZ = Mathf.Sin(phase) * m_spawnGhostShakeAngleZ;

        offset = Vector3.zero;
        rotationOffset = Quaternion.Euler(0.0f, 0.0f, swayZ);
    }

    // Frameの紫発光の目標ON/OFFフラグを設定する
    private void SetFrameGlowActive(bool isActive)
    {
        m_isFrameGlowTargetActive = isActive;
    }

    // Frameの紫発光をフェードなしで即時リセットする
    private void ResetFrameGlowImmediate()
    {
        m_isFrameGlowTargetActive = false;
        m_frameGlowWeight = 0.0f;
        ApplyFrameGlowWeight(0.0f);
    }

    // お化け生成ステート中のFrame紫発光ウェイトを毎フレーム滑らかにフェード更新する
    private void UpdateFramePurpleGlow()
    {
        if (!m_isFrameGlowTargetActive && m_frameGlowWeight <= 0.0001f)
        {
            return;
        }

        PrepareFrameGlowMaterialsIfNeeded();

        float targetWeight = m_isFrameGlowTargetActive ? 1.0f : 0.0f;
        if (m_spawnGhostGlowFadeDuration <= 0.001f)
        {
            m_frameGlowWeight = targetWeight;
        }
        else
        {
            float step = Time.deltaTime / m_spawnGhostGlowFadeDuration;
            m_frameGlowWeight = Mathf.MoveTowards(m_frameGlowWeight, targetWeight, step);
        }

        m_frameGlowPulseTimer += Time.deltaTime;
        ApplyFrameGlowWeight(m_frameGlowWeight);
    }

    // 現在の発光ウェイトと脈動をFrameの各マテリアル（_EmissionColor）へ適用し、0になったら元へ戻す
    private void ApplyFrameGlowWeight(float weight)
    {
        if (m_frameGlowEntries.Count == 0)
        {
            return;
        }

        float smoothWeight = Easing.Smooth01(Mathf.Clamp01(weight));
        float pulseWave = Mathf.Sin(m_frameGlowPulseTimer * m_spawnGhostGlowPulseFrequency * Mathf.PI * 2.0f) * 0.5f + 0.5f;
        float pulseMultiplier = 1.0f + (pulseWave - 0.5f) * 2.0f * m_spawnGhostGlowPulseAmount;
        float effectiveIntensity = Mathf.Max(0.0f, m_spawnGhostGlowIntensity * pulseMultiplier);
        Color targetEmission = m_spawnGhostGlowColor * effectiveIntensity;

        for (int i = 0; i < m_frameGlowEntries.Count; i++)
        {
            FrameGlowMaterialEntry entry = m_frameGlowEntries[i];
            if (entry.m_material == null)
            {
                continue;
            }

            if (entry.m_hasEmissionProperty)
            {
                if (smoothWeight > 0.001f)
                {
                    entry.m_material.EnableKeyword("_EMISSION");
                    Color blendedEmission = Color.Lerp(entry.m_originalEmissionColor, targetEmission, smoothWeight);
                    entry.m_material.SetColor(EmissionColorId, blendedEmission);
                }
                else
                {
                    entry.m_material.SetColor(EmissionColorId, entry.m_originalEmissionColor);
                    if (!entry.m_hadEmissionKeyword)
                    {
                        entry.m_material.DisableKeyword("_EMISSION");
                    }
                }
            }
            else if (entry.m_baseColorPropertyId != 0)
            {
                Color blendedColor = Color.Lerp(entry.m_originalBaseColor, m_spawnGhostGlowColor, smoothWeight * 0.75f);
                entry.m_material.SetColor(entry.m_baseColorPropertyId, blendedColor);
            }
        }
    }

    // 子オブジェクト「Frame」を探して紫発光用のマテリアルインスタンスを準備する
    private void PrepareFrameGlowMaterialsIfNeeded()
    {
        if (m_isFrameGlowPrepared)
        {
            return;
        }

        m_isFrameGlowPrepared = true;
        m_frameGlowEntries.Clear();

        Transform frameRoot = ResolveFrameTarget(out bool isExactMatch);
        if (frameRoot == null)
        {
            return;
        }

        Renderer[] renderers = frameRoot.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null)
            {
                continue;
            }

            if (!isExactMatch && r.gameObject.name.IndexOf("picture", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                continue;
            }

            Material[] sharedMats = r.sharedMaterials;
            if (sharedMats == null || sharedMats.Length == 0)
            {
                continue;
            }

            Material[] instancedMats = new Material[sharedMats.Length];
            for (int m = 0; m < sharedMats.Length; m++)
            {
                if (sharedMats[m] == null)
                {
                    continue;
                }

                Material clone = new Material(sharedMats[m]);
                clone.name = sharedMats[m].name + "_FrameGlowInstance";
                instancedMats[m] = clone;

                FrameGlowMaterialEntry entry = new FrameGlowMaterialEntry();
                entry.m_material = clone;
                entry.m_hasEmissionProperty = clone.HasProperty(EmissionColorId);
                entry.m_hadEmissionKeyword = clone.IsKeywordEnabled("_EMISSION");
                entry.m_originalEmissionColor = entry.m_hasEmissionProperty ? clone.GetColor(EmissionColorId) : Color.black;

                if (clone.HasProperty(BaseColorId))
                {
                    entry.m_baseColorPropertyId = BaseColorId;
                    entry.m_originalBaseColor = clone.GetColor(BaseColorId);
                }
                else if (clone.HasProperty(ColorId))
                {
                    entry.m_baseColorPropertyId = ColorId;
                    entry.m_originalBaseColor = clone.GetColor(ColorId);
                }
                else
                {
                    entry.m_baseColorPropertyId = 0;
                    entry.m_originalBaseColor = Color.white;
                }

                m_frameGlowEntries.Add(entry);
            }

            r.sharedMaterials = instancedMats;
        }
    }

    // 子階層から「Frame」オブジェクトを優先的に検索（見つからない場合は名前にframeを含む子へフォールバック）
    private Transform ResolveFrameTarget(out bool isExactMatch)
    {
        if (m_frameTarget != null)
        {
            isExactMatch = true;
            return m_frameTarget;
        }

        string targetName = string.IsNullOrEmpty(m_frameObjectName) ? "Frame" : m_frameObjectName;
        Transform[] children = GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < children.Length; i++)
        {
            Transform child = children[i];
            if (child == null || child == transform)
            {
                continue;
            }

            if (string.Equals(child.name, targetName, System.StringComparison.OrdinalIgnoreCase))
            {
                m_frameTarget = child;
                isExactMatch = true;
                return m_frameTarget;
            }
        }

        for (int i = 0; i < children.Length; i++)
        {
            Transform child = children[i];
            if (child == null || child == transform)
            {
                continue;
            }

            if (child.name.IndexOf("frame", System.StringComparison.OrdinalIgnoreCase) >= 0 && child.GetComponentInChildren<Renderer>(true) != null)
            {
                m_frameTarget = child;
                isExactMatch = false;
                return m_frameTarget;
            }
        }

        isExactMatch = false;
        return null;
    }

    // テレポート：その場で見た目の中心に向かってスケールを0まで小さくして消える
    private IEnumerator TeleportShrinkRoutine()
    {
        Vector3 startScale = transform.localScale;
        Vector3 startOffset = m_currentPositionOffset;
        Quaternion startRotationOffset = m_currentRotationOffset;

        float duration = Mathf.Max(0.01f, m_teleportDuration);
        float elapsed = 0.0f;

        while (elapsed < duration)
        {
            SyncExternalTransformChanges();

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float scaleRate;
            if (m_useScaleAnticipation)
            {
                scaleRate = Mathf.Max(0.0f, 1.0f - Easing.EaseInBack(t));
            }
            else
            {
                scaleRate = Mathf.Max(0.0f, 1.0f - Easing.EaseInCubic(t));
            }

            Vector3 currentScale = startScale * scaleRate;
            ApplyTransform(startOffset, startRotationOffset, currentScale);

            yield return null;
        }

        m_teleportRoutine = null;
        CompleteTeleport();
    }

    private void CompleteTeleport()
    {
        m_hasTeleported = true;
        ApplyTransform(m_currentPositionOffset, m_currentRotationOffset, Vector3.zero);

        m_onTeleportFinished?.Invoke();

        if (m_deactivateOnTeleportEnd)
        {
            gameObject.SetActive(false);
        }
    }

    // 土煙エフェクトを生成・再生（プレハブ未設定時は内蔵の土煙パーティクルを自動生成）
    private void SpawnTeleportDustEffect()
    {
        Vector3 spawnPosition = GetTeleportEffectSpawnPosition();
        float effectScale = Mathf.Max(0.01f, m_teleportEffectScale);
        float lifetime = Mathf.Max(0.2f, m_teleportEffectLifetime);

        if (m_teleportDustEffectPrefab != null)
        {
            GameObject effectInstance = Instantiate(m_teleportDustEffectPrefab, spawnPosition, Quaternion.identity);
            effectInstance.transform.localScale *= effectScale;

            ParticleSystem[] particleSystems = effectInstance.GetComponentsInChildren<ParticleSystem>(true);
            foreach (ParticleSystem ps in particleSystems)
            {
                if (ps == null)
                {
                    continue;
                }

                ParticleSystem.MainModule main = ps.main;
                main.loop = false;
                ps.Play(true);
            }

            Destroy(effectInstance, lifetime);
            return;
        }

        SpawnFallbackDustEffect(spawnPosition, effectScale, lifetime);
    }

    // プレハブ未指定時に使用する土煙パーティクルを動的生成
    private void SpawnFallbackDustEffect(Vector3 position, float scale, float lifetime)
    {
        GameObject effectObj = new GameObject("RunAwayPortrait_TeleportDust");
        effectObj.transform.position = position;
        effectObj.transform.localScale = Vector3.one * scale;

        ParticleSystem ps = effectObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.6f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0.0f, Mathf.PI * 2.0f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.86f, 0.82f, 0.75f, 0.9f),
            new Color(0.68f, 0.63f, 0.56f, 0.85f)
        );
        main.gravityModifier = -0.18f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 64;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0.0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0.0f, 22, 30)
        });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.45f;

        ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.y = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);

        ParticleSystem.LimitVelocityOverLifetimeModule limitVelocity = ps.limitVelocityOverLifetime;
        limitVelocity.enabled = true;
        limitVelocity.dampen = 0.14f;
        limitVelocity.limit = 0.8f;

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0.0f, 0.45f),
            new Keyframe(0.35f, 1.15f),
            new Keyframe(1.0f, 1.5f)
        );
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1.0f, sizeCurve);

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient fadeGradient = new Gradient();
        fadeGradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.92f, 0.89f, 0.84f), 0.0f),
                new GradientColorKey(new Color(0.72f, 0.67f, 0.60f), 1.0f)
            },
            new[]
            {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(0.85f, 0.12f),
                new GradientAlphaKey(0.55f, 0.55f),
                new GradientAlphaKey(0.0f, 1.0f)
            }
        );
        colorOverLifetime.color = fadeGradient;

        ParticleSystem.RotationOverLifetimeModule rotationOverLifetime = ps.rotationOverLifetime;
        rotationOverLifetime.enabled = true;
        rotationOverLifetime.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);

        ParticleSystemRenderer renderer = effectObj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = GetOrCreateFallbackDustMaterial();

        ps.Play();
        Destroy(effectObj, Mathf.Max(1.6f, lifetime));
    }

    private static Material GetOrCreateFallbackDustMaterial()
    {
        if (s_fallbackDustMaterial != null)
        {
            return s_fallbackDustMaterial;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Particles/Standard Unlit");
        }
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        s_fallbackDustMaterial = new Material(shader);
        s_fallbackDustMaterial.name = "RunAwayPortrait_FallbackDustMat";

        Texture2D dustTexture = GetOrCreateFallbackDustTexture();
        if (s_fallbackDustMaterial.HasProperty("_BaseMap"))
        {
            s_fallbackDustMaterial.SetTexture("_BaseMap", dustTexture);
        }
        if (s_fallbackDustMaterial.HasProperty("_MainTex"))
        {
            s_fallbackDustMaterial.SetTexture("_MainTex", dustTexture);
        }
        if (s_fallbackDustMaterial.HasProperty("_Surface"))
        {
            s_fallbackDustMaterial.SetFloat("_Surface", 1.0f);
        }
        if (s_fallbackDustMaterial.HasProperty("_Blend"))
        {
            s_fallbackDustMaterial.SetFloat("_Blend", 0.0f);
        }
        if (s_fallbackDustMaterial.HasProperty("_SrcBlend"))
        {
            s_fallbackDustMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        }
        if (s_fallbackDustMaterial.HasProperty("_DstBlend"))
        {
            s_fallbackDustMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        }
        if (s_fallbackDustMaterial.HasProperty("_ZWrite"))
        {
            s_fallbackDustMaterial.SetFloat("_ZWrite", 0.0f);
        }

        s_fallbackDustMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        s_fallbackDustMaterial.SetOverrideTag("RenderType", "Transparent");
        s_fallbackDustMaterial.renderQueue = 3000;

        return s_fallbackDustMaterial;
    }

    private static Texture2D GetOrCreateFallbackDustTexture()
    {
        if (s_fallbackDustTexture != null)
        {
            return s_fallbackDustTexture;
        }

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.Clamp01(1.0f - dist);
                alpha = alpha * alpha * (3.0f - 2.0f * alpha);
                tex.SetPixel(x, y, new Color(1.0f, 1.0f, 1.0f, alpha));
            }
        }

        tex.Apply();
        s_fallbackDustTexture = tex;
        return s_fallbackDustTexture;
    }

    private Vector3 GetTeleportEffectSpawnPosition()
    {
        if (m_teleportEffectPoint != null)
        {
            return m_teleportEffectPoint.position + m_teleportEffectOffset;
        }

        return transform.TransformPoint(m_localVisualCenter) + m_teleportEffectOffset;
    }

    // 外部スクリプト（スプライン移動など）による移動・回転を基準値へ反映する
    private void SyncExternalTransformChanges()
    {
        Vector3 positionDelta = transform.localPosition - m_lastWrittenLocalPosition;
        if (positionDelta.sqrMagnitude > 0.000001f)
        {
            m_baseLocalPosition += positionDelta;
        }

        if (Quaternion.Angle(transform.localRotation, m_lastWrittenLocalRotation) > 0.001f)
        {
            m_baseLocalRotation = transform.localRotation * Quaternion.Inverse(m_currentRotationOffset);
        }
    }

    // 額縁の見た目中心を基準にオフセット・回転・スケールを適用
    private void ApplyTransform(Vector3 offset, Quaternion rotationOffset, Vector3 targetScale)
    {
        Quaternion finalRotation = m_baseLocalRotation * rotationOffset;
        Vector3 scaledBasePivot = Vector3.Scale(m_localVisualCenter, m_baseLocalScale);
        Vector3 scaledCurrentPivot = Vector3.Scale(m_localVisualCenter, targetScale);
        Vector3 pivotCompensation = (m_baseLocalRotation * scaledBasePivot) - (finalRotation * scaledCurrentPivot);

        transform.localScale = targetScale;
        transform.localPosition = m_baseLocalPosition + offset + pivotCompensation;
        transform.localRotation = finalRotation;

        m_lastWrittenLocalPosition = transform.localPosition;
        m_lastWrittenLocalRotation = transform.localRotation;
    }

    private Vector3 GetLocalUpDirection()
    {
        if (transform.parent != null)
        {
            return transform.parent.InverseTransformDirection(Vector3.up).normalized;
        }

        return Vector3.up;
    }

    private Vector3 GetLocalRightDirection()
    {
        Vector3 localRight = m_baseLocalRotation * Vector3.right;
        if (localRight.sqrMagnitude > 0.0001f)
        {
            return localRight.normalized;
        }

        return Vector3.right;
    }

    // 子オブジェクトのRendererから額縁のローカル中心座標を算出
    private Vector3 CalculateLocalVisualCenter()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        bool hasBounds = false;
        Bounds combinedBounds = default;

        foreach (Renderer r in renderers)
        {
            if (r == null)
            {
                continue;
            }

            if (!hasBounds)
            {
                combinedBounds = r.bounds;
                hasBounds = true;
            }
            else
            {
                combinedBounds.Encapsulate(r.bounds);
            }
        }

        if (!hasBounds)
        {
            return Vector3.zero;
        }

        return transform.InverseTransformPoint(combinedBounds.center);
    }
}
