using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class RunAwayPortraitController : MonoBehaviour
{
    public enum BehaviorMode
    {
        None,
        Idle,
        RunAway,
        Teleport
    }

    [SerializeField] Animator m_animator;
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
    [SerializeField] UnityEvent m_onTeleportFinished;

    BehaviorMode m_behaviorMode = BehaviorMode.None;
    Coroutine m_teleportRoutine;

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

        if (!m_isInitialized)
        {
            return;
        }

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

        SetAnimatorTrigger("Idle");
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

    public void SetAnimatorTrigger(string triggerName)
    {
        if (m_animator == null || string.IsNullOrEmpty(triggerName))
        {
            return;
        }

        m_animator.SetTrigger(triggerName);
    }

    // 待機ステート開始：その場で上下する挙動を開始
    public void StartIdle()
    {
        InitializeIfNeeded();
        StopTeleportRoutine();
        RestoreScaleIfTeleported();
        SyncExternalTransformChanges();

        BeginMotionBlend();
        m_behaviorTimer = 0.0f;
        m_behaviorMode = BehaviorMode.Idle;

        SetAnimatorTrigger(m_idleAnimatorTrigger);
    }

    // 逃げるステート開始：左右上下に揺れる挙動を開始
    public void StartRunAway()
    {
        InitializeIfNeeded();
        StopTeleportRoutine();
        RestoreScaleIfTeleported();
        SyncExternalTransformChanges();

        BeginMotionBlend();
        m_behaviorTimer = 0.0f;
        m_behaviorMode = BehaviorMode.RunAway;

        SetAnimatorTrigger(m_runAwayAnimatorTrigger);
    }

    // テレポートステート開始：土煙エフェクトを出しながらスケールを小さくしてその場で消える
    public void StartTeleport()
    {
        InitializeIfNeeded();
        StopTeleportRoutine();
        SyncExternalTransformChanges();

        m_isBlending = false;
        m_behaviorMode = BehaviorMode.Teleport;
        m_hasTeleported = false;

        SetAnimatorTrigger(m_teleportAnimatorTrigger);
        SpawnTeleportDustEffect();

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
