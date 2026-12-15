using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 移動するストーリーテキストが廊下の壁から出入りする際、
/// 壁面上にパーティクル（波紋・煙）を連続放出・追従させる専用コンポーネント。
/// 横長のテキストが左右両方の壁に同時接触している場合も、
/// 出る壁（Exit）と入る壁（Entry）で独立にエフェクトを再生する。
/// </summary>
public class StoryTextWallPassEffect : MonoBehaviour
{
    private const float MIN_MOVE_SQR_DISTANCE = 0.000001f;
    private const float DEFAULT_PARTICLE_MIN_LIFETIME = 0.8f;
    private const float TRACK_SMOOTH_SHARPNESS = 18f;
    private const float WINDOW_FRONT_PROBE_DISTANCE = 0.40f;
    private const int MAX_SEGMENT_RAY_STEPS = 8;
    private const float SEGMENT_RAY_STEP_EPSILON = 0.02f;
    private const string DEFAULT_WALL_PROXY_NAME = "WallPassRaycastProxy";

    private struct TriangleIndexRange
    {
        public int StartTriangleIndex;
        public int EndTriangleIndexExclusive;
    }

    private class WallColliderEntry
    {
        public MeshCollider Collider;
        public List<TriangleIndexRange> ExcludedTriangleRanges = new List<TriangleIndexRange>();

        public bool IsExcludedTriangle(int triangleIndex)
        {
            for (int i = 0; i < ExcludedTriangleRanges.Count; i++)
            {
                TriangleIndexRange range = ExcludedTriangleRanges[i];
                if (triangleIndex >= range.StartTriangleIndex && triangleIndex < range.EndTriangleIndexExclusive)
                {
                    return true;
                }
            }

            return false;
        }
    }

    private class ActiveWallPassSession
    {
        public GameObject EffectObject;
        public ParticleSystem[] ParticleSystems;
        public float MaxParticleLifetime;
        public float LastContactTime;
    }

    [Header("壁判定用コライダー（未設定時は WallPassRaycastProxy を自動取得）")]
    [SerializeField] private List<MeshCollider> m_wallMeshColliders = new List<MeshCollider>();

    [Tooltip("パーティクル生成を除外するマテリアル名の部分一致キーワード（大文字小文字区別なし）")]
    [SerializeField] private string[] m_excludedMaterialKeywords = new[] { "window", "glass" };

    [Tooltip("ONにすると窓マテリアル上でもエフェクトを発生させます")]
    [SerializeField] private bool m_ignoreWindowExclusion = false;

    [Header("パーティクル設定")]
    [Tooltip("壁から出入りするときに再生するパーティクル Prefab（例：EFF_GhostSmoke_White）")]
    [SerializeField] private GameObject m_wallPassPrefab;

    [Tooltip("生成する壁すり抜けパーティクルのスケール倍率")]
    [SerializeField, Min(0.05f)] private float m_particleScale = 1.0f;

    [Tooltip("壁面から廊下内側（法線方向）へ少し浮かせるオフセット（m）")]
    [SerializeField, Min(0f)] private float m_wallSurfaceOffset = 0.12f;

    [Tooltip("メッシュ継ぎ目での一瞬の途切れを防ぐ終了猶予時間（秒）")]
    [SerializeField, Min(0f)] private float m_stopGraceSeconds = 0.08f;

    [Tooltip("壁を抜け切った後、同じ側で再発生するまでのクールダウン（秒）")]
    [SerializeField, Min(0f)] private float m_cooldownSeconds = 0.05f;

    [Tooltip("壁とみなす法線 Y 成分の絶対値上限（天井・床の誤反応を除外）")]
    [SerializeField, Range(0f, 1f)] private float m_maxWallNormalAbsY = 0.78f;

    [Tooltip("廊下中心 X 座標（立体ドア等の裏側法線を除外し常に廊下側のみに出すための基準）")]
    [SerializeField] private float m_corridorCenterX = -0.5f;

    [Tooltip("立体ドア等で廊下外側向きの裏面ヒットを除外するか")]
    [SerializeField] private bool m_enforceCorridorInwardNormal = true;

    [Tooltip("放出停止後、残存パーティクル消滅までの追加破棄猶予（秒）")]
    [SerializeField, Min(0f)] private float m_extraDestroyDelay = 0.5f;

    [Header("再生直後の即時波紋・煙出し")]
    [Tooltip("再生開始フレームで波紋（hamon）を即座に 1 粒放出するか")]
    [SerializeField] private bool m_emitHamonImmediately = true;

    [Tooltip("最初の波紋が見え始めるまでの遅れを詰める先行シミュレート時間（秒）")]
    [SerializeField, Min(0f)] private float m_hamonInitialPrewarmSeconds = 0.15f;

    [Tooltip("再生開始フレームで Smoke_in / Smoke_out を即座に放出する粒数")]
    [SerializeField, Min(0)] private int m_initialSmokeBurstCount = 3;

    private readonly List<WallColliderEntry> m_wallColliderEntries = new List<WallColliderEntry>();
    private bool m_hasBuiltEntries;

    private ActiveWallPassSession m_exitSession;
    private ActiveWallPassSession m_entrySession;
    private float m_lastExitEndTime = float.NegativeInfinity;
    private float m_lastEntryEndTime = float.NegativeInfinity;

    private void Awake()
    {
        BuildWallColliderEntries();
    }

    private void LateUpdate()
    {
        float now = Time.time;
        CheckSessionExpiration(ref m_exitSession, ref m_lastExitEndTime, now);
        CheckSessionExpiration(ref m_entrySession, ref m_lastEntryEndTime, now);
    }

    private void OnDisable()
    {
        StopAllEffects();
    }

    private void OnDestroy()
    {
        StopAllEffects();
    }

    /// <summary>
    /// テキストのワールド空間セグメントと壁の交差を判定し、
    /// 出る壁（Exit）と入る壁（Entry）それぞれに独立してエフェクトを再生・追従させる。
    /// </summary>
    public void CheckSegmentWallPass(
        Vector3 segmentStartWorld,
        Vector3 segmentEndWorld,
        Vector3 moveDirection,
        float verticalHalfSpan = 0f)
    {
        if (!isActiveAndEnabled || m_wallPassPrefab == null)
        {
            return;
        }

        if (!m_hasBuiltEntries)
        {
            BuildWallColliderEntries();
        }

        if (m_wallColliderEntries.Count == 0)
        {
            return;
        }

        Vector3 segmentDelta = segmentEndWorld - segmentStartWorld;
        if (segmentDelta.sqrMagnitude < MIN_MOVE_SQR_DISTANCE)
        {
            return;
        }

        Vector3 moveDir = moveDirection.sqrMagnitude >= MIN_MOVE_SQR_DISTANCE
            ? moveDirection.normalized
            : segmentDelta.normalized;

        TryFindSegmentWallContacts(
            segmentStartWorld,
            segmentEndWorld,
            moveDir,
            Mathf.Max(0f, verticalHalfSpan),
            out bool foundExitHit,
            out RaycastHit exitHit,
            out bool foundEntryHit,
            out RaycastHit entryHit);

        if (foundExitHit)
        {
            UpdateSession(ref m_exitSession, m_lastExitEndTime, exitHit);
        }

        if (foundEntryHit)
        {
            UpdateSession(ref m_entrySession, m_lastEntryEndTime, entryHit);
        }
    }

    /// <summary>
    /// 再生中の壁通過エフェクトの放出を停止し、残存パーティクル消滅後に破棄する。
    /// </summary>
    public void StopAllEffects()
    {
        float now = Time.time;
        if (m_exitSession != null)
        {
            StopSessionAndScheduleDestroy(m_exitSession);
            m_exitSession = null;
            m_lastExitEndTime = now;
        }

        if (m_entrySession != null)
        {
            StopSessionAndScheduleDestroy(m_entrySession);
            m_entrySession = null;
            m_lastEntryEndTime = now;
        }
    }

    private void CheckSessionExpiration(ref ActiveWallPassSession session, ref float lastEndTime, float now)
    {
        if (session == null)
        {
            return;
        }

        if (session.EffectObject == null || now - session.LastContactTime > m_stopGraceSeconds)
        {
            StopSessionAndScheduleDestroy(session);
            session = null;
            lastEndTime = now;
        }
    }

    private void UpdateSession(ref ActiveWallPassSession session, float lastEndTime, RaycastHit hit)
    {
        Vector3 corridorNormal = hit.normal.normalized;
        Vector3 targetPosition = hit.point + corridorNormal * m_wallSurfaceOffset;
        Quaternion targetRotation = Quaternion.FromToRotation(Vector3.up, corridorNormal);
        float now = Time.time;

        if (session != null)
        {
            if (session.EffectObject != null)
            {
                session.LastContactTime = now;
                float smoothT = 1f - Mathf.Exp(-TRACK_SMOOTH_SHARPNESS * Time.deltaTime);
                Transform fxTr = session.EffectObject.transform;
                fxTr.position = Vector3.Lerp(fxTr.position, targetPosition, smoothT);
                fxTr.rotation = Quaternion.Slerp(fxTr.rotation, targetRotation, smoothT);
                return;
            }

            session = null;
        }

        if (m_cooldownSeconds > 0f && now - lastEndTime < m_cooldownSeconds)
        {
            return;
        }

        session = StartContinuousWallPassSession(targetPosition, targetRotation, now);
    }

    private void TryFindSegmentWallContacts(
        Vector3 segmentStart,
        Vector3 segmentEnd,
        Vector3 moveDir,
        float verticalHalfSpan,
        out bool foundExitHit,
        out RaycastHit bestExitHit,
        out bool foundEntryHit,
        out RaycastHit bestEntryHit)
    {
        foundExitHit = false;
        bestExitHit = default;
        foundEntryHit = false;
        bestEntryHit = default;

        bool hitExcludedExitWindow = false;
        bool hitExcludedEntryWindow = false;
        float bestExitSqrDist = float.PositiveInfinity;
        float bestEntrySqrDist = float.PositiveInfinity;
        Vector3 segmentCenter = (segmentStart + segmentEnd) * 0.5f;

        // 1. 高さ中央のセグメントを最優先で判定（傾斜壁でも文字中央の高さに安定させる）
        TestSegmentAllHitsBothWays(
            segmentStart,
            segmentEnd,
            segmentCenter,
            moveDir,
            allowExitUpdate: true,
            allowEntryUpdate: true,
            ref foundExitHit,
            ref hitExcludedExitWindow,
            ref bestExitSqrDist,
            ref bestExitHit,
            ref foundEntryHit,
            ref hitExcludedEntryWindow,
            ref bestEntrySqrDist,
            ref bestEntryHit);

        // 2. 中央で未検出の側のみ上端・下端セグメントで補完（傾斜壁での取りこぼし防止）
        if (verticalHalfSpan > 0.01f && (!foundExitHit || !foundEntryHit))
        {
            bool needExit = !foundExitHit && !hitExcludedExitWindow;
            bool needEntry = !foundEntryHit && !hitExcludedEntryWindow;

            if (needExit || needEntry)
            {
                Vector3 upOffset = Vector3.up * verticalHalfSpan;
                TestSegmentAllHitsBothWays(
                    segmentStart + upOffset,
                    segmentEnd + upOffset,
                    segmentCenter,
                    moveDir,
                    allowExitUpdate: needExit,
                    allowEntryUpdate: needEntry,
                    ref foundExitHit,
                    ref hitExcludedExitWindow,
                    ref bestExitSqrDist,
                    ref bestExitHit,
                    ref foundEntryHit,
                    ref hitExcludedEntryWindow,
                    ref bestEntrySqrDist,
                    ref bestEntryHit);

                TestSegmentAllHitsBothWays(
                    segmentStart - upOffset,
                    segmentEnd - upOffset,
                    segmentCenter,
                    moveDir,
                    allowExitUpdate: needExit,
                    allowEntryUpdate: needEntry,
                    ref foundExitHit,
                    ref hitExcludedExitWindow,
                    ref bestExitSqrDist,
                    ref bestExitHit,
                    ref foundEntryHit,
                    ref hitExcludedEntryWindow,
                    ref bestEntrySqrDist,
                    ref bestEntryHit);
            }
        }

        if (hitExcludedExitWindow)
        {
            foundExitHit = false;
        }

        if (hitExcludedEntryWindow)
        {
            foundEntryHit = false;
        }
    }

    private void TestSegmentAllHitsBothWays(
        Vector3 pointA,
        Vector3 pointB,
        Vector3 referenceCenter,
        Vector3 moveDir,
        bool allowExitUpdate,
        bool allowEntryUpdate,
        ref bool foundExitHit,
        ref bool hitExcludedExitWindow,
        ref float bestExitSqrDist,
        ref RaycastHit bestExitHit,
        ref bool foundEntryHit,
        ref bool hitExcludedEntryWindow,
        ref float bestEntrySqrDist,
        ref RaycastHit bestEntryHit)
    {
        Vector3 delta = pointB - pointA;
        float dist = delta.magnitude;
        if (dist < 0.001f)
        {
            return;
        }

        Vector3 dir = delta / dist;

        for (int i = 0; i < m_wallColliderEntries.Count; i++)
        {
            WallColliderEntry entry = m_wallColliderEntries[i];
            if (entry.Collider == null || !entry.Collider.enabled)
            {
                continue;
            }

            EvaluateSegmentRayAllHits(
                entry, pointA, dir, dist, referenceCenter, moveDir,
                allowExitUpdate, allowEntryUpdate,
                ref foundExitHit, ref hitExcludedExitWindow, ref bestExitSqrDist, ref bestExitHit,
                ref foundEntryHit, ref hitExcludedEntryWindow, ref bestEntrySqrDist, ref bestEntryHit);

            EvaluateSegmentRayAllHits(
                entry, pointB, -dir, dist, referenceCenter, moveDir,
                allowExitUpdate, allowEntryUpdate,
                ref foundExitHit, ref hitExcludedExitWindow, ref bestExitSqrDist, ref bestExitHit,
                ref foundEntryHit, ref hitExcludedEntryWindow, ref bestEntrySqrDist, ref bestEntryHit);
        }
    }

    private void EvaluateSegmentRayAllHits(
        WallColliderEntry entry,
        Vector3 origin,
        Vector3 dir,
        float maxDist,
        Vector3 referenceCenter,
        Vector3 moveDir,
        bool allowExitUpdate,
        bool allowEntryUpdate,
        ref bool foundExitHit,
        ref bool hitExcludedExitWindow,
        ref float bestExitSqrDist,
        ref RaycastHit bestExitHit,
        ref bool foundEntryHit,
        ref bool hitExcludedEntryWindow,
        ref float bestEntrySqrDist,
        ref RaycastHit bestEntryHit)
    {
        float traveled = 0f;

        for (int step = 0; step < MAX_SEGMENT_RAY_STEPS && traveled < maxDist - 0.001f; step++)
        {
            float remaining = maxDist - traveled;
            Vector3 stepOrigin = origin + dir * traveled;
            if (!entry.Collider.Raycast(new Ray(stepOrigin, dir), out RaycastHit hit, remaining))
            {
                break;
            }

            traveled += hit.distance + SEGMENT_RAY_STEP_EPSILON;

            if (Mathf.Abs(hit.normal.y) > m_maxWallNormalAbsY)
            {
                continue;
            }

            if (m_enforceCorridorInwardNormal && Mathf.Abs(hit.normal.x) > 0.25f)
            {
                float toCorridorCenterX = m_corridorCenterX - hit.point.x;
                if (Mathf.Abs(toCorridorCenterX) > 1.0f && hit.normal.x * toCorridorCenterX < 0f)
                {
                    continue;
                }
            }

            bool isExitWall = Vector3.Dot(hit.normal, moveDir) >= 0f;
            if (isExitWall && !allowExitUpdate)
            {
                continue;
            }
            if (!isExitWall && !allowEntryUpdate)
            {
                continue;
            }

            if (!m_ignoreWindowExclusion &&
                (entry.IsExcludedTriangle(hit.triangleIndex) || IsWindowDirectlyInFrontOfHit(entry, hit)))
            {
                if (isExitWall)
                {
                    hitExcludedExitWindow = true;
                }
                else
                {
                    hitExcludedEntryWindow = true;
                }
                continue;
            }

            float sqrDist = (hit.point - referenceCenter).sqrMagnitude;
            if (isExitWall)
            {
                if (!foundExitHit || sqrDist < bestExitSqrDist)
                {
                    foundExitHit = true;
                    bestExitSqrDist = sqrDist;
                    bestExitHit = hit;
                }
            }
            else
            {
                if (!foundEntryHit || sqrDist < bestEntrySqrDist)
                {
                    foundEntryHit = true;
                    bestEntrySqrDist = sqrDist;
                    bestEntryHit = hit;
                }
            }
        }
    }

    private bool IsWindowDirectlyInFrontOfHit(WallColliderEntry entry, RaycastHit wallHit)
    {
        if (entry.ExcludedTriangleRanges.Count == 0)
        {
            return false;
        }

        Vector3 normal = wallHit.normal.normalized;
        Vector3 probeOrigin = wallHit.point + normal * WINDOW_FRONT_PROBE_DISTANCE;
        if (entry.Collider.Raycast(new Ray(probeOrigin, -normal), out RaycastHit frontHit, WINDOW_FRONT_PROBE_DISTANCE - 0.01f))
        {
            if (entry.IsExcludedTriangle(frontHit.triangleIndex))
            {
                return true;
            }
        }

        return false;
    }

    private ActiveWallPassSession StartContinuousWallPassSession(
        Vector3 worldPosition,
        Quaternion wallAlignedRotation,
        float startTime)
    {
        GameObject fxObject = Instantiate(m_wallPassPrefab, worldPosition, wallAlignedRotation);
        fxObject.transform.localScale = m_wallPassPrefab.transform.localScale * m_particleScale;

        ParticleSystem[] particleSystems = fxObject.GetComponentsInChildren<ParticleSystem>(true);
        float maxLifetime = DEFAULT_PARTICLE_MIN_LIFETIME;

        for (int i = 0; i < particleSystems.Length; i++)
        {
            ParticleSystem ps = particleSystems[i];
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            if (ps.gameObject != fxObject)
            {
                main.loop = true;
            }

            float lifetimeMax = main.startLifetime.constantMax;
            if (lifetimeMax > maxLifetime)
            {
                maxLifetime = lifetimeMax;
            }
        }

        for (int i = 0; i < particleSystems.Length; i++)
        {
            ParticleSystem ps = particleSystems[i];
            if (ps.gameObject == fxObject)
            {
                ps.Play(false);
                continue;
            }

            string psName = ps.gameObject.name;
            bool isHamon = psName.IndexOf("hamon", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isHamon && m_emitHamonImmediately)
            {
                ps.Emit(1);
                if (m_hamonInitialPrewarmSeconds > 0f)
                {
                    ps.Simulate(m_hamonInitialPrewarmSeconds, false, false);
                }
                ps.Play(false);
            }
            else
            {
                ps.Play(false);
                if (m_initialSmokeBurstCount > 0 && psName.IndexOf("smoke", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ps.Emit(m_initialSmokeBurstCount);
                }
            }
        }

        return new ActiveWallPassSession
        {
            EffectObject = fxObject,
            ParticleSystems = particleSystems,
            MaxParticleLifetime = maxLifetime,
            LastContactTime = startTime
        };
    }

    private void StopSessionAndScheduleDestroy(ActiveWallPassSession session)
    {
        if (session == null || session.EffectObject == null)
        {
            return;
        }

        if (session.ParticleSystems != null)
        {
            for (int i = 0; i < session.ParticleSystems.Length; i++)
            {
                ParticleSystem ps = session.ParticleSystems[i];
                if (ps != null)
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }

        Destroy(session.EffectObject, session.MaxParticleLifetime + m_extraDestroyDelay);
        session.EffectObject = null;
    }

    private void BuildWallColliderEntries()
    {
        m_wallColliderEntries.Clear();
        m_hasBuiltEntries = true;

        HashSet<MeshCollider> addedSet = new HashSet<MeshCollider>();

        if (m_wallMeshColliders != null)
        {
            for (int i = 0; i < m_wallMeshColliders.Count; i++)
            {
                MeshCollider col = m_wallMeshColliders[i];
                if (col != null && addedSet.Add(col))
                {
                    AddWallColliderEntry(col);
                }
            }
        }

        // 未設定時はシーン内の WallPassRaycastProxy を自動収集する
        if (m_wallColliderEntries.Count == 0)
        {
            MeshCollider[] allColliders = FindObjectsByType<MeshCollider>(FindObjectsSortMode.None);
            for (int i = 0; i < allColliders.Length; i++)
            {
                MeshCollider col = allColliders[i];
                if (col != null &&
                    col.gameObject.name.IndexOf(DEFAULT_WALL_PROXY_NAME, StringComparison.OrdinalIgnoreCase) >= 0 &&
                    addedSet.Add(col))
                {
                    AddWallColliderEntry(col);
                }
            }
        }
    }

    private void AddWallColliderEntry(MeshCollider col)
    {
        WallColliderEntry entry = new WallColliderEntry { Collider = col };
        Mesh sharedMesh = col.sharedMesh;
        Renderer targetRenderer = col.GetComponentInParent<Renderer>();

        if (sharedMesh != null && targetRenderer != null && m_excludedMaterialKeywords != null && m_excludedMaterialKeywords.Length > 0)
        {
            Material[] sharedMaterials = targetRenderer.sharedMaterials;
            int subMeshCount = sharedMesh.subMeshCount;

            for (int s = 0; s < subMeshCount; s++)
            {
                if (s >= sharedMaterials.Length || sharedMaterials[s] == null)
                {
                    continue;
                }

                if (!MatchesAnyExcludedKeyword(sharedMaterials[s].name))
                {
                    continue;
                }

                SubMeshDescriptor desc = sharedMesh.GetSubMesh(s);
                if (desc.indexCount <= 0)
                {
                    continue;
                }

                entry.ExcludedTriangleRanges.Add(new TriangleIndexRange
                {
                    StartTriangleIndex = desc.indexStart / 3,
                    EndTriangleIndexExclusive = (desc.indexStart + desc.indexCount) / 3
                });
            }
        }

        m_wallColliderEntries.Add(entry);
    }

    private bool MatchesAnyExcludedKeyword(string materialName)
    {
        if (string.IsNullOrEmpty(materialName) || m_excludedMaterialKeywords == null)
        {
            return false;
        }

        for (int i = 0; i < m_excludedMaterialKeywords.Length; i++)
        {
            string keyword = m_excludedMaterialKeywords[i];
            if (!string.IsNullOrEmpty(keyword) &&
                materialName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
        }

        return false;
    }
}
