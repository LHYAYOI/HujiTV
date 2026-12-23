using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using static UnityEngine.ParticleSystem;

public class MagicBulletController : MonoBehaviour
{
    [Serializable]
    private struct BezierControlPoint
    {
        public Vector2 m_curveHeight;
        public Vector2 m_curveWidth;
    }

    [SerializeField] MagicData m_magicData;

    [SerializeField] List<ParticleController> m_particles;

    [SerializeField] GameObject m_hitEffect;

    [SerializeField] GameObject m_kiranEffect;

    [SerializeField] float m_moveSpeed;

    [Header("加速設定")]
    [SerializeField, Min(0.0f)] float m_acceleration = 8.0f;
    [SerializeField, Min(0.0f)] float m_distanceAccelerationRate = 1.2f;
    [SerializeField, Min(0.0f)] float m_maxMoveSpeed = 60.0f;

    private struct ScaleTargetInfo
    {
        public Transform m_transform;
        public Vector3 m_initialLocalScale;
    }

    [Header("着弾前スケール拡大設定")]
    [SerializeField, Range(0.0f, 1.0f)] float m_scaleUpStartRate = 0.6f;
    [SerializeField, Range(0.0f, 1.0f)] float m_scaleUpEndRate = 0.95f;
    [SerializeField, Min(0.0f)] float m_targetUIScaleMultiplier = 1.0f;
    [SerializeField, Min(0.01f)] float m_minFinalScale = 1.0f;
    [SerializeField, Min(0.01f)] float m_maxFinalScale = 10.0f;
    [SerializeField, Min(1.0f)] float m_glowExtraScaleMultiplier = 2.0f;
    [SerializeField, Min(0.5f)] float m_maxParticleSize = 5.0f;

    [SerializeField] List<BezierControlPoint> m_bezierControlPoints;

    [Header("着弾SE")]
    [SerializeField] private string m_hitGhostSeId = "MagicDefeat_SE";
    [SerializeField] private string m_hitFurnitureSeId = "MagicHitFurniture_SE";
    [SerializeField] private string m_doorOpenSeId = "DoorOpen_SE";

    TargetHitUIManager m_hitUIManager;

    Vector3 m_controlPoint;

    Transform m_scaleTarget;
    Vector3 m_initialVisualScale = Vector3.one;
    readonly List<ScaleTargetInfo> m_glowScaleTargets = new List<ScaleTargetInfo>();

    private bool m_hasHitFlag = false;

    private const float PostArrivalHitWaitDuration = 0.25f;

    private void Awake()
    {
        InitializeVisualScaleTarget();
    }

    private void InitializeVisualScaleTarget()
    {
        if (m_scaleTarget != null)
        {
            return;
        }

        Transform visual = transform.Find("Visual");
        m_scaleTarget = visual != null ? visual : transform;
        m_initialVisualScale = m_scaleTarget.localScale;
        m_glowScaleTargets.Clear();

        List<Transform> trailRoots = CollectTrailRoots();

        // 親のスケール変更を子パーティクルへ反映させ、描画サイズ上限も引き上げる
        ParticleSystem[] particleSystems = m_scaleTarget.GetComponentsInChildren<ParticleSystem>(true);
        foreach (ParticleSystem ps in particleSystems)
        {
            if (ps == null)
            {
                continue;
            }

            ParticleSystem.MainModule main = ps.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            ParticleSystemRenderer psRenderer = ps.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                psRenderer.maxParticleSize = Mathf.Max(psRenderer.maxParticleSize, m_maxParticleSize);
            }

            if (IsMainGlowParticle(ps.transform, trailRoots))
            {
                m_glowScaleTargets.Add(new ScaleTargetInfo
                {
                    m_transform = ps.transform,
                    m_initialLocalScale = ps.transform.localScale
                });
            }
        }
    }

    private List<Transform> CollectTrailRoots()
    {
        List<Transform> trailRoots = new List<Transform>();
        if (m_particles == null)
        {
            return trailRoots;
        }

        foreach (ParticleController particle in m_particles)
        {
            if (particle != null && particle.GetParticleType() == ParticleController.PARTICLE_TYPE.TRAIL)
            {
                trailRoots.Add(particle.transform);
            }
        }

        return trailRoots;
    }

    private static bool IsMainGlowParticle(Transform target, List<Transform> trailRoots)
    {
        if (target == null)
        {
            return false;
        }

        for (int i = 0; i < trailRoots.Count; i++)
        {
            if (trailRoots[i] != null && target.IsChildOf(trailRoots[i]))
            {
                return false;
            }
        }

        string lowerName = target.name.ToLowerInvariant();
        return lowerName.Contains("glow") && !lowerName.Contains("mini");
    }

    private void ResetVisualScale()
    {
        if (m_scaleTarget != null)
        {
            m_scaleTarget.localScale = m_initialVisualScale;
        }

        for (int i = 0; i < m_glowScaleTargets.Count; i++)
        {
            if (m_glowScaleTargets[i].m_transform != null)
            {
                m_glowScaleTargets[i].m_transform.localScale = m_glowScaleTargets[i].m_initialLocalScale;
            }
        }
    }

    public GameObject GetKiranEffect() 
    {
        return m_kiranEffect;
    }

    public MagicData GetMagicData()
    {
        return m_magicData;
    }

    public void SetHitUIManager(TargetHitUIManager manager) 
    {
        m_hitUIManager = manager;
    }

    public void FireBullet(TargetableObject target)
    {
        if (target == null) 
        {
            return;
        }

        InitializeVisualScaleTarget();
        ResetVisualScale();

        Vector3 centerPoint = Vector3.Lerp(transform.position, target.transform.position, 0.5f);

        CalculateControlPoint(centerPoint, target);

        float initialDistance = (target.transform.position - transform.position).magnitude;

        StartCoroutine(HomingRoutine(target, initialDistance));
    }

    private void CalculateControlPoint(Vector3 centerPoint, TargetableObject target) 
    {
        if (m_bezierControlPoints == null || m_bezierControlPoints.Count == 0)
        {
            m_controlPoint = centerPoint;
            return;
        }

        Camera mainCamera = Camera.main;
        Vector3 rightAxis = mainCamera != null ? mainCamera.transform.right : Vector3.right;
        Vector3 upAxis = mainCamera != null ? mainCamera.transform.up : Vector3.up;

        float viewportX = mainCamera != null ? mainCamera.WorldToViewportPoint(target.transform.position).x : 0.5f;

        int controlIndex;
        if (viewportX < 0.33f)
        {
            controlIndex = 0; // 左ターゲット
        }
        else if (viewportX > 0.66f)
        {
            controlIndex = 2; // 右ターゲット
        }
        else
        {
            controlIndex = 1; // 中央ターゲット
        }

        controlIndex = Mathf.Clamp(controlIndex, 0, m_bezierControlPoints.Count - 1);
        BezierControlPoint controlPoint = m_bezierControlPoints[controlIndex];

        float curveHeight = UnityEngine.Random.Range(controlPoint.m_curveHeight.x, controlPoint.m_curveHeight.y);
        float curveWidth = UnityEngine.Random.Range(controlPoint.m_curveWidth.x, controlPoint.m_curveWidth.y);

        // 左の敵は画面右側(+rightAxis)、右の敵は画面左側(-rightAxis)へ寄せて内側からカーブさせる
        if (viewportX < 0.33f)
        {
            curveWidth = Mathf.Abs(curveWidth);
        }
        else if (viewportX > 0.66f)
        {
            curveWidth = -Mathf.Abs(curveWidth);
        }

        m_controlPoint = centerPoint + upAxis * curveHeight + rightAxis * curveWidth;
    }

    private IEnumerator HomingRoutine(TargetableObject target, float initialDistance)
    {
        Vector3 startPosition = transform.position;
        float totalDistance = Mathf.Max(0.01f, initialDistance);
        float targetHitRadius = EstimateTargetHitRadius(target);

        float currentSpeed = Mathf.Max(0.01f, m_moveSpeed);
        float traveledDistance = 0.0f;
        float rate = 0.0f;

        while (rate < 1.0f && !m_hasHitFlag)
        {
            if (target == null || !target.gameObject.activeSelf) 
            {
                TargetUnExistProcess();
                yield break;
            }

            float dt = Time.deltaTime;
            float currentDistance = Vector3.Distance(transform.position, target.transform.position);
            float referenceDistance = Mathf.Max(initialDistance, currentDistance);
            float acceleration = m_acceleration + referenceDistance * m_distanceAccelerationRate;

            currentSpeed += acceleration * dt;
            if (m_maxMoveSpeed > 0.0f)
            {
                currentSpeed = Mathf.Min(currentSpeed, m_maxMoveSpeed);
            }

            traveledDistance += currentSpeed * dt;
            rate = Mathf.Clamp01(traveledDistance / totalDistance);

            transform.position = CalculateBezier(startPosition, m_controlPoint, target.transform.position, rate);
            UpdateBulletScale(target, totalDistance, targetHitRadius, rate);

            yield return null;
        }

        // 高速到達時に FixedUpdate の当たり判定が完了するまでターゲット位置へ追従して待機する
        float waitElapsed = 0.0f;
        while (!m_hasHitFlag && waitElapsed < PostArrivalHitWaitDuration)
        {
            if (target == null || !target.gameObject.activeSelf)
            {
                TargetUnExistProcess();
                yield break;
            }

            waitElapsed += Time.deltaTime;
            transform.position = target.transform.position;
            UpdateBulletScale(target, totalDistance, targetHitRadius, 1.0f);

            yield return null;
        }

        if (!m_hasHitFlag)
        {
            TargetUnExistProcess();
        }
    }

    private void UpdateBulletScale(TargetableObject target, float totalDistance, float targetHitRadius, float rate)
    {
        if (m_scaleTarget == null || target == null)
        {
            return;
        }

        float targetUIScale = target.GetTargetUIScale();
        float minScale = Mathf.Min(m_minFinalScale, m_maxFinalScale);
        float maxScale = Mathf.Max(m_minFinalScale, m_maxFinalScale);
        float finalScaleMultiplier = Mathf.Clamp(targetUIScale * m_targetUIScaleMultiplier, minScale, maxScale);

        float effectiveHitRate = Mathf.Clamp((totalDistance - targetHitRadius) / totalDistance, 0.35f, 1.0f);
        float endRate = Mathf.Min(m_scaleUpEndRate, effectiveHitRate);
        float startRate = Mathf.Min(m_scaleUpStartRate * effectiveHitRate, endRate);

        float scaleProgress;
        if (endRate > startRate)
        {
            scaleProgress = Mathf.InverseLerp(startRate, endRate, rate);
        }
        else
        {
            scaleProgress = rate >= endRate ? 1.0f : 0.0f;
        }

        float eased = Easing.EaseInQuad(scaleProgress);
        float currentScaleMultiplier = Mathf.Lerp(1.0f, finalScaleMultiplier, eased);
        m_scaleTarget.localScale = m_initialVisualScale * currentScaleMultiplier;

        float currentGlowExtraMultiplier = Mathf.Lerp(1.0f, m_glowExtraScaleMultiplier, eased);
        for (int i = 0; i < m_glowScaleTargets.Count; i++)
        {
            Transform glowTransform = m_glowScaleTargets[i].m_transform;
            if (glowTransform != null)
            {
                glowTransform.localScale = m_glowScaleTargets[i].m_initialLocalScale * currentGlowExtraMultiplier;
            }
        }
    }

    private static float EstimateTargetHitRadius(TargetableObject target)
    {
        if (target == null)
        {
            return 0.0f;
        }

        Collider targetCollider = target.GetComponent<Collider>();
        if (targetCollider == null)
        {
            targetCollider = target.GetComponentInChildren<Collider>();
        }

        if (targetCollider == null)
        {
            return 0.0f;
        }

        Vector3 extents = targetCollider.bounds.extents;
        return Mathf.Max(extents.x, Mathf.Max(extents.y, extents.z));
    }

    private Vector3 CalculateBezier(Vector3 start, Vector3 controlPoint, Vector3 end, float rate) 
    {
        float u = 1.0f - rate;

        return u * u * start + 2f * u * rate * controlPoint + rate * rate * end;
    }

    private void TargetUnExistProcess() 
    {
        foreach (ParticleController particle in m_particles) 
        {
            if (particle == null) 
            {
                continue;
            }

            particle.MakeParticlesDestroyable(1);
            particle.transform.parent = null;
        }

        Destroy(gameObject);
    }

    public void HitProcess(HitData hitData) 
    {
        if (hitData == null || m_hasHitFlag) 
        {
            return;
        }

        m_hasHitFlag = true;

        PlayHitSe(hitData.GetHitObject);

        //ヒットUI
        if (m_hitUIManager) 
        {
            m_hitUIManager.ShowHitUI(hitData.GetHitObject, m_magicData.ImpactRuneTexture, m_magicData.ImpactRuneColor);
        }

        foreach (ParticleController particle in m_particles) 
        {
            if (particle.GetParticleType() == ParticleController.PARTICLE_TYPE.TRAIL) 
            {
                particle.gameObject.transform.parent = null;
            }
        }

        //ヒットエフェクト
        Instantiate(m_hitEffect, transform.position, quaternion.identity);

        Destroy(gameObject);
    }

    private void PlayHitSe(GameObject hitObject)
    {
        if (AudioManager.Instance == null)
        {
            return;
        }

        string seId = ResolveHitSeId(hitObject);
        if (!string.IsNullOrEmpty(seId))
        {
            AudioManager.Instance.PlaySE(seId, transform.position);
        }
    }

    private string ResolveHitSeId(GameObject hitObject)
    {
        if (hitObject != null && IsDoorTarget(hitObject))
        {
            bool openMagicFlag = m_magicData != null && m_magicData.MagicType == MAGIC_TYPE.OPEN;
            return openMagicFlag ? m_doorOpenSeId : m_hitFurnitureSeId;
        }

        if (hitObject != null && IsGhostTarget(hitObject))
        {
            return m_hitGhostSeId;
        }

        return m_hitFurnitureSeId;
    }

    private static bool IsDoorTarget(GameObject hitObject)
    {
        return hitObject.GetComponentInParent<YasudaHaruto.BedroomDoorSpellGate>() != null
            || hitObject.GetComponentInParent<YasudaHaruto.WallRoom.BranchDoorTarget>() != null
            || hitObject.GetComponentInParent<DoorAutoOpen>() != null
            || hitObject.GetComponentInParent<Room4DoorUnlockController>() != null;
    }

    private static bool IsGhostTarget(GameObject hitObject)
    {
        return hitObject.GetComponentInParent<MiniGhostEnemy>() != null
            || hitObject.GetComponentInParent<ConductorGhost>() != null
            || hitObject.GetComponentInParent<SwarmGhostManager>() != null
            || hitObject.GetComponentInParent<SwarmGhost>() != null
            || hitObject.GetComponentInParent<OyoguSwarmGhost>() != null
            || hitObject.GetComponentInParent<KeyGhostManager>() != null
            || hitObject.GetComponentInParent<PoltergeistController>() != null
            || hitObject.GetComponentInParent<SpiderController>() != null
            || hitObject.GetComponentInParent<SpiderHitColliderController>() != null
            || hitObject.GetComponentInParent<CrushingWallEnemy>() != null
            || hitObject.GetComponentInParent<YasudaHaruto.WallRoom.WallGhostEncounter>() != null
            || hitObject.GetComponentInParent<RunAwayPortraitController>() != null;
    }
}
