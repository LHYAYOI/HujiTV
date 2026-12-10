//-----------------------------------------------
// OyoguSwarmWallPassEffect.cs
// 制作日：2026/12/10
// 概要：廊下を泳ぐオバケの頭〜尻尾および左右幅の体積区間と廊下壁・ドアメッシュ（Hallway_all）の
//       交差を毎フレーム判定し、
//       ・廊下→外：頭が壁に接触し始めてから尻尾まで完全に抜けて見えなくなるまで
//       ・外→廊下：頭が廊下に入り始めてから尻尾まで完全に廊下へ入るまで
//       窓（Window）を除外しつつ、オバケの色に対応した EFF_GhostSmoke_* パーティクルを
//       壁の傾きに沿って廊下側へ連続放出するコンポーネント
//-----------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class OyoguSwarmWallPassEffect : MonoBehaviour
{
    private const float MIN_MOVE_SQR_DISTANCE = 0.000001f;
    private const float MIN_ACTIVE_SCALE_SQR = 0.01f;
    private const float DEFAULT_PARTICLE_MIN_LIFETIME = 0.8f;
    private const float TRACK_SMOOTH_SHARPNESS = 18f;
    private const float WINDOW_FRONT_PROBE_DISTANCE = 0.40f;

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
        public GameObject GhostObject;
        public GameObject EffectObject;
        public ParticleSystem[] ParticleSystems;
        public float MaxParticleLifetime;
        public float LastContactTime;
    }

    [Header("壁判定用コライダー（物理非干渉・Ignore Raycast プロキシ）")]
    [Tooltip("廊下壁メインメッシュの MeshCollider（単一指定用・m_wallMeshColliders と併用可）")]
    [SerializeField] private MeshCollider m_wallMeshCollider;

    [Tooltip("廊下壁・ドア等の判定用 MeshCollider 一覧（excludeLayers = ~0 推奨）")]
    [SerializeField] private List<MeshCollider> m_wallMeshColliders = new List<MeshCollider>();

    [Tooltip("サブメッシュのマテリアル名参照用 Renderer（未設定時は各 MeshCollider の親から自動取得）")]
    [SerializeField] private Renderer m_wallMeshRenderer;

    [Tooltip("パーティクル生成を除外するマテリアル名の部分一致キーワード（大文字小文字区別なし）")]
    [SerializeField] private string[] m_excludedMaterialKeywords = new[] { "window", "glass" };

    [Header("色別すり抜けパーティクル（EFF_GhostSmoke_*）")]
    [Tooltip("色判定できない場合のフォールバック用パーティクル")]
    [SerializeField] private GameObject m_defaultWallPassPrefab;

    [Tooltip("青オバケ（A）用")]
    [SerializeField] private GameObject m_blueWallPassPrefab;

    [Tooltip("オレンジオバケ（B）用")]
    [SerializeField] private GameObject m_orangeWallPassPrefab;

    [Tooltip("紫オバケ（C）用")]
    [SerializeField] private GameObject m_purpleWallPassPrefab;

    [Tooltip("赤オバケ（D）用")]
    [SerializeField] private GameObject m_redWallPassPrefab;

    [Tooltip("濃青オバケ（E）用")]
    [SerializeField] private GameObject m_darkBlueWallPassPrefab;

    [Header("オバケ体長・接触継続判定")]
    [Tooltip("オバケのピボットからの体中心高さオフセット（m。OyoguSwarmGhost 実測値 0.56m）")]
    [SerializeField] private float m_bodyVerticalOffset = 0.55f;

    [Tooltip("上下補助レイの高さオフセット（m。傾斜壁の上側／下側接触を拾うため）")]
    [SerializeField, Min(0f)] private float m_bodyVerticalHalfSpan = 0.35f;

    [Tooltip("左右補助レイの半幅（m。斜め進入時の側面接触を拾うため）")]
    [SerializeField, Min(0f)] private float m_bodyHalfWidth = 0.42f;

    [Tooltip("オバケ中心から頭（進行方向前側）までの接触判定距離（m。実測値 0.66m）")]
    [SerializeField, Min(0.05f)] private float m_headLeadDistance = 0.68f;

    [Tooltip("オバケ中心から尻尾（進行方向後側）までの抜け判定距離（m。実測値 0.89m）")]
    [SerializeField, Min(0.05f)] private float m_tailTrailDistance = 0.90f;

    [Tooltip("メッシュ継ぎ目での一瞬の途切れを防ぐ終了猶予時間（秒）")]
    [SerializeField, Min(0f)] private float m_stopGraceSeconds = 0.08f;

    [Header("パーティクル表示・生成制御")]
    [Tooltip("生成する壁すり抜けパーティクルのスケール倍率")]
    [SerializeField, Min(0.05f)] private float m_particleScale = 1.0f;

    [Tooltip("壁面から廊下内側（法線方向）へ少し浮かせるオフセット（m。装飾へのめり込み・Zファイト防止）")]
    [SerializeField, Min(0f)] private float m_wallSurfaceOffset = 0.12f;

    [Tooltip("同一個体が壁を抜け切った後、次のすり抜けを許可するまでのクールダウン（秒）")]
    [SerializeField, Min(0f)] private float m_perGhostCooldown = 0.05f;

    [Tooltip("壁とみなす法線 Y 成分の絶対値上限（天井・床の誤反応を除外。廊下傾斜壁は約 0.56 以下）")]
    [SerializeField, Range(0f, 1f)] private float m_maxWallNormalAbsY = 0.78f;

    [Tooltip("廊下中心 X 座標（立体ドア等の裏側法線を除外し常に廊下側のみに出すための基準）")]
    [SerializeField] private float m_corridorCenterX = -0.5f;

    [Tooltip("立体ドア等で廊下外側向きの裏面ヒットを除外するか")]
    [SerializeField] private bool m_enforceCorridorInwardNormalFlag = true;

    [Tooltip("カメラの視界内・距離内にある壁すり抜けのみパーティクルを生成するか")]
    [SerializeField] private bool m_onlyWhenInCameraViewFlag = true;

    [Tooltip("パーティクルを生成するカメラからの最大距離（m。0 で距離無制限）")]
    [SerializeField, Min(0f)] private float m_maxEffectDistanceFromCamera = 45.0f;

    [Tooltip("放出停止後、残存パーティクル消滅までの追加破棄猶予（秒）")]
    [SerializeField, Min(0f)] private float m_extraDestroyDelay = 0.5f;

    [Header("再生直後の即時波紋・煙出し")]
    [Tooltip("再生開始フレームで波紋（hamon）を即座に 1 粒放出するか")]
    [SerializeField] private bool m_emitHamonImmediatelyFlag = true;

    [Tooltip("最初の波紋が見え始めるまでの遅れを詰める先行シミュレート時間（秒。0 で先行なし）")]
    [SerializeField, Min(0f)] private float m_hamonInitialPrewarmSeconds = 0.15f;

    [Tooltip("再生開始フレームで Smoke_in / Smoke_out を即座に放出する粒数（0 で即時バーストなし）")]
    [SerializeField, Min(0)] private int m_initialSmokeBurstCount = 3;

    private readonly Dictionary<int, float> m_lastEndTimeByGhostId = new Dictionary<int, float>();
    private readonly Dictionary<int, GameObject> m_cachedPrefabByGhostId = new Dictionary<int, GameObject>();
    private readonly Dictionary<int, ActiveWallPassSession> m_activeSessionsByGhostId = new Dictionary<int, ActiveWallPassSession>();
    private readonly List<int> m_tempCompletedGhostIds = new List<int>();
    private readonly List<WallColliderEntry> m_wallColliderEntries = new List<WallColliderEntry>();

    private int m_cachedFrustumFrame = -1;
    private Camera m_cachedCamera;
    private Plane[] m_cachedFrustumPlanes;
    private bool m_hasBuiltEntriesFlag = false;

    private void Awake()
    {
        BuildWallColliderEntries();
    }

    private void LateUpdate()
    {
        if (m_activeSessionsByGhostId.Count == 0)
        {
            return;
        }

        float now = Time.time;
        m_tempCompletedGhostIds.Clear();

        foreach (KeyValuePair<int, ActiveWallPassSession> pair in m_activeSessionsByGhostId)
        {
            ActiveWallPassSession session = pair.Value;
            bool ghostInvalidFlag = session.GhostObject == null
                || !session.GhostObject.activeInHierarchy
                || session.GhostObject.transform.lossyScale.sqrMagnitude < MIN_ACTIVE_SCALE_SQR;
            bool contactEndedFlag = now - session.LastContactTime > m_stopGraceSeconds;

            if (ghostInvalidFlag || contactEndedFlag || session.EffectObject == null)
            {
                StopSessionAndScheduleDestroy(session);
                m_lastEndTimeByGhostId[pair.Key] = now;
                m_tempCompletedGhostIds.Add(pair.Key);
            }
        }

        for (int i = 0; i < m_tempCompletedGhostIds.Count; i++)
        {
            m_activeSessionsByGhostId.Remove(m_tempCompletedGhostIds[i]);
        }

        m_tempCompletedGhostIds.Clear();
    }

    private void OnDisable()
    {
        StopAllActiveSessionsImmediately();
    }

    private void OnDestroy()
    {
        StopAllActiveSessionsImmediately();
    }

    // 泳ぐオバケの体積区間が壁と交差している間、廊下側へパーティクルを連続放出・追従させる
    public void CheckWallPassAndSpawn(GameObject ghostObject, Vector3 previousPosition, Vector3 currentPosition)
    {
        if (ghostObject == null || !ghostObject.activeInHierarchy)
        {
            return;
        }

        if (!m_hasBuiltEntriesFlag)
        {
            BuildWallColliderEntries();
        }

        if (m_wallColliderEntries.Count == 0)
        {
            return;
        }

        Transform ghostTransform = ghostObject.transform;
        Vector3 lossyScale = ghostTransform.lossyScale;
        if (lossyScale.sqrMagnitude < MIN_ACTIVE_SCALE_SQR)
        {
            return;
        }

        Vector3 moveDelta = currentPosition - previousPosition;
        Vector3 moveDir = moveDelta.sqrMagnitude >= MIN_MOVE_SQR_DISTANCE
            ? moveDelta.normalized
            : ghostTransform.forward;

        float scaleFactor = Mathf.Max(0.1f, (Mathf.Abs(lossyScale.x) + Mathf.Abs(lossyScale.y) + Mathf.Abs(lossyScale.z)) / 3f);

        if (!TryFindWallContact(currentPosition, moveDir, scaleFactor, out RaycastHit bestHit))
        {
            return;
        }

        Vector3 corridorNormal = bestHit.normal.normalized;
        Vector3 targetPosition = bestHit.point + corridorNormal * m_wallSurfaceOffset;
        Quaternion targetRotation = Quaternion.FromToRotation(Vector3.up, corridorNormal);

        int ghostId = ghostObject.GetInstanceID();
        float now = Time.time;

        // すでに壁通過中なら放出を継続しつつ壁面交点へ滑らかに追従
        if (m_activeSessionsByGhostId.TryGetValue(ghostId, out ActiveWallPassSession existingSession))
        {
            if (existingSession.EffectObject != null)
            {
                existingSession.LastContactTime = now;
                float smoothT = 1f - Mathf.Exp(-TRACK_SMOOTH_SHARPNESS * Time.deltaTime);
                Transform fxTr = existingSession.EffectObject.transform;
                fxTr.position = Vector3.Lerp(fxTr.position, targetPosition, smoothT);
                fxTr.rotation = Quaternion.Slerp(fxTr.rotation, targetRotation, smoothT);
                return;
            }

            m_activeSessionsByGhostId.Remove(ghostId);
        }

        // 新規の壁接触開始時のみクールダウン・視界判定を行って連続放出セッションを開始
        if (m_perGhostCooldown > 0f &&
            m_lastEndTimeByGhostId.TryGetValue(ghostId, out float lastEndTime) &&
            now - lastEndTime < m_perGhostCooldown)
        {
            return;
        }

        if (!IsVisibleForEffect(targetPosition))
        {
            return;
        }

        GameObject particlePrefab = ResolveCachedPrefabForGhost(ghostObject, ghostId);
        if (particlePrefab == null)
        {
            return;
        }

        ActiveWallPassSession newSession = StartContinuousWallPassSession(
            ghostObject,
            particlePrefab,
            targetPosition,
            targetRotation,
            now);

        if (newSession != null)
        {
            m_activeSessionsByGhostId[ghostId] = newSession;
        }
    }

    private bool TryFindWallContact(Vector3 currentPosition, Vector3 moveDir, float scaleFactor, out RaycastHit bestHit)
    {
        bestHit = default;

        Vector3 bodyCenter = currentPosition + Vector3.up * (m_bodyVerticalOffset * scaleFactor);
        float headDist = m_headLeadDistance * scaleFactor;
        float tailDist = m_tailTrailDistance * scaleFactor;
        float bodyLength = headDist + tailDist;
        float verticalSpan = m_bodyVerticalHalfSpan * scaleFactor;
        float halfWidth = m_bodyHalfWidth * scaleFactor;

        Vector3 rightDir = Vector3.Cross(Vector3.up, moveDir);
        rightDir = rightDir.sqrMagnitude > 0.0001f ? rightDir.normalized : Vector3.right;

        bool foundValidFlag = false;
        bool hitExcludedWindowFlag = false;
        float bestSqrDist = float.PositiveInfinity;

        // 1. 体中心の頭〜尻尾レイ（最優先）
        TestSegmentBothWays(
            bodyCenter - moveDir * tailDist,
            bodyCenter + moveDir * headDist,
            bodyCenter,
            ref foundValidFlag,
            ref hitExcludedWindowFlag,
            ref bestSqrDist,
            ref bestHit);

        // 2. 上段・下段の頭〜尻尾レイ（傾斜壁での取りこぼし防止）
        if (verticalSpan > 0.01f)
        {
            Vector3 upperCenter = bodyCenter + Vector3.up * verticalSpan;
            TestSegmentBothWays(
                upperCenter - moveDir * tailDist,
                upperCenter + moveDir * headDist,
                bodyCenter,
                ref foundValidFlag,
                ref hitExcludedWindowFlag,
                ref bestSqrDist,
                ref bestHit);

            Vector3 lowerCenter = bodyCenter - Vector3.up * verticalSpan;
            TestSegmentBothWays(
                lowerCenter - moveDir * tailDist,
                lowerCenter + moveDir * headDist,
                bodyCenter,
                ref foundValidFlag,
                ref hitExcludedWindowFlag,
                ref bestSqrDist,
                ref bestHit);
        }

        // 3. 体の左右幅レイ（壁へ斜め／ほぼ平行に進入した際の取りこぼし防止）
        if (halfWidth > 0.01f)
        {
            TestSegmentBothWays(
                bodyCenter - rightDir * halfWidth,
                bodyCenter + rightDir * halfWidth,
                bodyCenter,
                ref foundValidFlag,
                ref hitExcludedWindowFlag,
                ref bestSqrDist,
                ref bestHit);
        }

        // 窓にヒットしている場合は窓裏の壁ヒットを採用しない
        if (hitExcludedWindowFlag)
        {
            return false;
        }

        return foundValidFlag;
    }

    private void TestSegmentBothWays(
        Vector3 pointA,
        Vector3 pointB,
        Vector3 referenceCenter,
        ref bool foundValidFlag,
        ref bool hitExcludedWindowFlag,
        ref float bestSqrDist,
        ref RaycastHit bestHit)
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

            EvaluateSingleRay(entry, pointA, dir, dist, referenceCenter, ref foundValidFlag, ref hitExcludedWindowFlag, ref bestSqrDist, ref bestHit);
            EvaluateSingleRay(entry, pointB, -dir, dist, referenceCenter, ref foundValidFlag, ref hitExcludedWindowFlag, ref bestSqrDist, ref bestHit);
        }
    }

    private void EvaluateSingleRay(
        WallColliderEntry entry,
        Vector3 origin,
        Vector3 dir,
        float maxDist,
        Vector3 referenceCenter,
        ref bool foundValidFlag,
        ref bool hitExcludedWindowFlag,
        ref float bestSqrDist,
        ref RaycastHit bestHit)
    {
        if (!entry.Collider.Raycast(new Ray(origin, dir), out RaycastHit hit, maxDist))
        {
            return;
        }

        if (Mathf.Abs(hit.normal.y) > m_maxWallNormalAbsY)
        {
            return;
        }

        // 立体ドア等で廊下外側向きの裏面ヒットを除外（廊下内側向きの面のみ採用）
        if (m_enforceCorridorInwardNormalFlag && Mathf.Abs(hit.normal.x) > 0.25f)
        {
            float toCorridorCenterX = m_corridorCenterX - hit.point.x;
            if (Mathf.Abs(toCorridorCenterX) > 1.0f && hit.normal.x * toCorridorCenterX < 0f)
            {
                return;
            }
        }

        if (entry.IsExcludedTriangle(hit.triangleIndex))
        {
            hitExcludedWindowFlag = true;
            return;
        }

        // 窓のすぐ裏（0.10m 後ろ）に重なる wall paper への裏ヒットを除外
        if (IsWindowDirectlyInFrontOfHit(entry, hit))
        {
            hitExcludedWindowFlag = true;
            return;
        }

        float sqrDist = (hit.point - referenceCenter).sqrMagnitude;
        if (!foundValidFlag || sqrDist < bestSqrDist)
        {
            foundValidFlag = true;
            bestSqrDist = sqrDist;
            bestHit = hit;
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
        GameObject ghostObject,
        GameObject particlePrefab,
        Vector3 worldPosition,
        Quaternion wallAlignedRotation,
        float startTime)
    {
        GameObject fxObject = Instantiate(particlePrefab, worldPosition, wallAlignedRotation);
        fxObject.transform.localScale = particlePrefab.transform.localScale * m_particleScale;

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
            bool isHamonFlag = psName.IndexOf("hamon", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isHamonFlag && m_emitHamonImmediatelyFlag)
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
            GhostObject = ghostObject,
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

    private void StopAllActiveSessionsImmediately()
    {
        foreach (KeyValuePair<int, ActiveWallPassSession> pair in m_activeSessionsByGhostId)
        {
            StopSessionAndScheduleDestroy(pair.Value);
        }

        m_activeSessionsByGhostId.Clear();
    }

    private void BuildWallColliderEntries()
    {
        m_wallColliderEntries.Clear();
        m_hasBuiltEntriesFlag = true;

        HashSet<MeshCollider> addedSet = new HashSet<MeshCollider>();

        if (m_wallMeshCollider != null && addedSet.Add(m_wallMeshCollider))
        {
            AddWallColliderEntry(m_wallMeshCollider, m_wallMeshRenderer);
        }

        if (m_wallMeshColliders != null)
        {
            for (int i = 0; i < m_wallMeshColliders.Count; i++)
            {
                MeshCollider col = m_wallMeshColliders[i];
                if (col != null && addedSet.Add(col))
                {
                    AddWallColliderEntry(col, null);
                }
            }
        }
    }

    private void AddWallColliderEntry(MeshCollider col, Renderer explicitRenderer)
    {
        WallColliderEntry entry = new WallColliderEntry { Collider = col };
        Mesh sharedMesh = col.sharedMesh;
        Renderer targetRenderer = explicitRenderer != null ? explicitRenderer : col.GetComponentInParent<Renderer>();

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

    private bool IsVisibleForEffect(Vector3 worldPosition)
    {
        if (!m_onlyWhenInCameraViewFlag)
        {
            return true;
        }

        EnsureCameraFrustumCached();
        if (m_cachedCamera == null || m_cachedFrustumPlanes == null)
        {
            return true;
        }

        if (m_maxEffectDistanceFromCamera > 0f)
        {
            float sqrDist = (worldPosition - m_cachedCamera.transform.position).sqrMagnitude;
            if (sqrDist > m_maxEffectDistanceFromCamera * m_maxEffectDistanceFromCamera)
            {
                return false;
            }
        }

        Bounds checkBounds = new Bounds(worldPosition, Vector3.one * 2.0f);
        return GeometryUtility.TestPlanesAABB(m_cachedFrustumPlanes, checkBounds);
    }

    private void EnsureCameraFrustumCached()
    {
        if (m_cachedFrustumFrame == Time.frameCount)
        {
            return;
        }

        m_cachedFrustumFrame = Time.frameCount;
        m_cachedCamera = ResolveActiveCamera();
        m_cachedFrustumPlanes = m_cachedCamera != null
            ? GeometryUtility.CalculateFrustumPlanes(m_cachedCamera)
            : null;
    }

    private GameObject ResolveCachedPrefabForGhost(GameObject ghostObject, int ghostId)
    {
        if (m_cachedPrefabByGhostId.TryGetValue(ghostId, out GameObject cached))
        {
            return cached;
        }

        GameObject resolved = ResolvePrefabByGhostColor(ghostObject);
        m_cachedPrefabByGhostId[ghostId] = resolved;
        return resolved;
    }

    private GameObject ResolvePrefabByGhostColor(GameObject ghostObject)
    {
        Renderer[] renderers = ghostObject.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer targetRenderer = renderers[i];
            if (targetRenderer == null || targetRenderer.sharedMaterial == null)
            {
                continue;
            }

            string matName = targetRenderer.sharedMaterial.name.ToLowerInvariant();
            if (matName.Contains("dark_blue") || matName.Contains("darkblue"))
            {
                return m_darkBlueWallPassPrefab != null ? m_darkBlueWallPassPrefab : m_defaultWallPassPrefab;
            }
            if (matName.Contains("orange"))
            {
                return m_orangeWallPassPrefab != null ? m_orangeWallPassPrefab : m_defaultWallPassPrefab;
            }
            if (matName.Contains("purple") || matName.Contains("parple"))
            {
                return m_purpleWallPassPrefab != null ? m_purpleWallPassPrefab : m_defaultWallPassPrefab;
            }
            if (matName.Contains("red"))
            {
                return m_redWallPassPrefab != null ? m_redWallPassPrefab : m_defaultWallPassPrefab;
            }
            if (matName.Contains("blue"))
            {
                return m_blueWallPassPrefab != null ? m_blueWallPassPrefab : m_defaultWallPassPrefab;
            }
        }

        string objName = ghostObject.name;
        if (objName.Contains("GhostE"))
        {
            return m_darkBlueWallPassPrefab != null ? m_darkBlueWallPassPrefab : m_defaultWallPassPrefab;
        }
        if (objName.Contains("GhostD"))
        {
            return m_redWallPassPrefab != null ? m_redWallPassPrefab : m_defaultWallPassPrefab;
        }
        if (objName.Contains("GhostC"))
        {
            return m_purpleWallPassPrefab != null ? m_purpleWallPassPrefab : m_defaultWallPassPrefab;
        }
        if (objName.Contains("GhostB"))
        {
            return m_orangeWallPassPrefab != null ? m_orangeWallPassPrefab : m_defaultWallPassPrefab;
        }
        if (objName.Contains("GhostA"))
        {
            return m_blueWallPassPrefab != null ? m_blueWallPassPrefab : m_defaultWallPassPrefab;
        }

        return m_defaultWallPassPrefab;
    }

    private static Camera ResolveActiveCamera()
    {
        if (Camera.main != null && Camera.main.isActiveAndEnabled)
        {
            return Camera.main;
        }

        Camera[] allCameras = Camera.allCameras;
        for (int i = 0; i < allCameras.Length; i++)
        {
            if (allCameras[i] != null && allCameras[i].isActiveAndEnabled)
            {
                return allCameras[i];
            }
        }

        return null;
    }
}
