//-----------------------------------------------
// HallwaySimultaneousSpawnTrigger.cs
// 制作日：2026/12/10
// 概要：廊下突入時（GP 0 通過時）に複数フレームへ分散してオバケと出現パーティクルを
//       非表示のまま事前生成（プリウォーム）しておき、指定 GimmickPoint 到達時に
//       1 体ずつ指定間隔（既定 0.1 秒・0 で一斉出現）でパーティクル先行→オバケ 0→元スケール拡大
//       （群れオバケは透明フェードイン＋軽い浮き上がり併用）で出現させ、廊下 BGM へ切り替えるギミック
//-----------------------------------------------
using System.Collections;
using System.Collections.Generic;
using TeamToon;
using UnityEngine;
using YasudaHaruto;

public enum HALLWAY_STAGGER_ORDER_TYPE // 時間差出現の並び順タイプ
{
    NEAR_TO_FAR, // カメラに近い手前から奥へ順番に出現
    RANDOM,      // ランダムな順番で出現
    ROUTE_ORDER  // ルート登録順・群れ順に出現
}

public class HallwaySimultaneousSpawnTrigger : GimmickSpline
{
    private const float DEFAULT_PARTICLE_MIN_LIFETIME = 0.5f;
    private const float MIN_VALID_BOUNDS_EXTENT = 0.01f;

    private enum STAGGER_TARGET_KIND_TYPE // 時間差出現エントリの対象種別
    {
        OYOGU_GHOST, // 廊下を泳ぐオバケ
        SWARM_GHOST, // シャンデリア下の群れオバケ
        CONDUCTOR    // 指揮棒オバケ
    }

    private struct StaggerRevealEntry
    {
        public STAGGER_TARGET_KIND_TYPE KindType;
        public OyoguSwarmPatrolRoute OyoguRoute;
        public OyoguSwarmGhost OyoguGhost;
        public int SwarmIndex;
        public SwarmGhost SwarmGhost;
        public ConductorGhostManager ConductorManager;
        public bool AllowParticleFlag;
        public float SortSqrDistance;
    }

    private class GhostPopInAnimation
    {
        public Transform TargetTransform;
        public Vector3 TargetScale;
        public Vector3 StartPosition;
        public Vector3 TargetPosition;
        public bool AnimatePositionFlag;
        public TeamToonMaterialBlend ToonBlend;
        public bool AnimateFadeFlag;
        public float DelayRemaining;
        public float Elapsed;
        public float Duration;
    }

    [Header("一斉出現対象")]
    [Tooltip("廊下を泳ぐオバケの巡回ルート一覧")]
    [SerializeField] private List<OyoguSwarmPatrolRoute> m_oyoguPatrolRoutes = new List<OyoguSwarmPatrolRoute>();

    [Tooltip("シャンデリア下の群れオバケ制御コンポーネント")]
    [SerializeField] private SwarmGhostStealthBattleController m_swarmStealthController;

    [Tooltip("指揮棒オバケのステルス戦闘コントローラー（優先使用・新仕様）")]
    [SerializeField] private ConductorStealthBattleController m_conductorStealthController;

    [Tooltip("指揮棒オバケのスポーントリガー（旧 PageRewardBattle 互換用）")]
    [SerializeField] private PageRewardBattle m_conductorSpawnTrigger;

    [Tooltip("生成された指揮棒オバケを取得するための ActiveEnemyManager")]
    [SerializeField] private ActiveEnemyManager m_activeEnemyManager;

    [Header("時間差出現設定")]
    [Tooltip("オバケを 1 体ずつ出現させる時間間隔（秒。0 で従来通り同時一斉出現）")]
    [SerializeField, Min(0f)] private float m_staggerSpawnInterval = 0.1f;

    [Tooltip("時間差出現の順番（手前から奥／ランダム／登録順）")]
    [SerializeField] private HALLWAY_STAGGER_ORDER_TYPE m_staggerOrderType = HALLWAY_STAGGER_ORDER_TYPE.NEAR_TO_FAR;

    [Tooltip("基準アンカーより奥の見えないオバケは待ち時間を消費せず裏で即時有効化するか")]
    [SerializeField] private bool m_revealHiddenFarGhostsImmediatelyFlag = true;

    [Header("オバケ出現ポップイン演出（0→元スケール拡大・フェード・浮き上がり）")]
    [Tooltip("パーティクルに続いてオバケを 0 から元スケールへ滑らかに拡大表示するか")]
    [SerializeField] private bool m_enableGhostScalePopInFlag = true;

    [Tooltip("パーティクル再生開始からオバケの拡大開始までの先行時間（秒）")]
    [SerializeField, Min(0f)] private float m_ghostRevealDelayAfterParticle = 0.05f;

    [Tooltip("オバケが 0 から元のスケールまで拡大する時間（秒）")]
    [SerializeField, Min(0.01f)] private float m_ghostScaleUpDuration = 0.35f;

    [Tooltip("拡大終盤の軽い弾み（オーバーシュート量。0 で素直なイージング）")]
    [SerializeField, Range(0f, 0.3f)] private float m_ghostScaleOvershoot = 0.08f;

    [Tooltip("TeamToonMaterialBlend を持つオバケ（群れオバケ）で透明→実体化フェードを併用するか")]
    [SerializeField] private bool m_enableSwarmFadeInFlag = true;

    [Tooltip("群れオバケ出現時に下からふわっと浮き上がる高さ（m。0 で浮き上がりなし）")]
    [SerializeField, Min(0f)] private float m_swarmRiseOffsetY = 0.25f;

    [Tooltip("泳ぐオバケ出現時、煙の中心から通常巡回速度へ加速し切るまでの時間（秒。0 で即通常速度）")]
    [SerializeField, Min(0f)] private float m_oyoguRevealSpeedRampDuration = 0.45f;

    [Header("出現パーティクル設定（Ghost_hokori_Blue 等）")]
    [Tooltip("色別未設定時・既定フォールバック用のパーティクルプレハブ")]
    [SerializeField] private GameObject m_spawnParticlePrefab;

    [Tooltip("出現するオバケの色に対応したパーティクルプレハブへ自動切替するか")]
    [SerializeField] private bool m_useColorMatchedParticlesFlag = true;

    [Tooltip("青オバケ（A）用のパーティクルプレハブ")]
    [SerializeField] private GameObject m_blueParticlePrefab;

    [Tooltip("オレンジオバケ（B）用のパーティクルプレハブ")]
    [SerializeField] private GameObject m_orangeParticlePrefab;

    [Tooltip("紫オバケ（C）用のパーティクルプレハブ")]
    [SerializeField] private GameObject m_purpleParticlePrefab;

    [Tooltip("赤オバケ（D）用のパーティクルプレハブ")]
    [SerializeField] private GameObject m_redParticlePrefab;

    [Tooltip("濃青オバケ（E）用のパーティクルプレハブ")]
    [SerializeField] private GameObject m_darkBlueParticlePrefab;

    [Tooltip("パーティクル基準スケール算出用の参照サイズ（m）")]
    [SerializeField, Min(0.1f)] private float m_baseReferenceGhostSize = 1.2f;

    [Tooltip("全体のパーティクルスケール倍率")]
    [SerializeField, Min(0.05f)] private float m_globalParticleScaleMultiplier = 1.0f;

    [Tooltip("廊下を泳ぐオバケ用のパーティクルスケール倍率")]
    [SerializeField, Min(0.05f)] private float m_oyoguParticleScaleMultiplier = 1.0f;

    [Tooltip("シャンデリア下の群れオバケ用のパーティクルスケール倍率")]
    [SerializeField, Min(0.05f)] private float m_swarmParticleScaleMultiplier = 0.95f;

    [Tooltip("指揮棒オバケ用のパーティクルスケール倍率")]
    [SerializeField, Min(0.05f)] private float m_conductorParticleScaleMultiplier = 1.35f;

    [Tooltip("パーティクルスケールの最小値")]
    [SerializeField, Min(0.05f)] private float m_minParticleScale = 0.3f;

    [Tooltip("パーティクルスケールの最大値")]
    [SerializeField, Min(0.1f)] private float m_maxParticleScale = 4.5f;

    [Tooltip("パーティクル自動破棄の追加猶予時間（秒）")]
    [SerializeField, Min(0f)] private float m_particleExtraDestroyDelay = 0.5f;

    [Tooltip("カメラ近距離のパーティクルを控えめにする距離範囲（m。X=最小距離, Y=通常サイズへ戻る距離。Y<=Xで無効）")]
    [SerializeField] private Vector2 m_nearParticleScaleDistanceRange = new Vector2(4.0f, 13.0f);

    [Tooltip("最小距離時のパーティクルスケール倍率（最手前の煙でオバケが隠れるのを防ぐ）")]
    [SerializeField, Range(0.2f, 1.0f)] private float m_nearParticleMinScaleMultiplier = 0.55f;

    [Header("負荷軽減（奥のパーティクル除外・間引き）")]
    [Tooltip("基準アンカー（シャンデリア下の群れ）より奥のオバケにはパーティクルを生成しない")]
    [SerializeField] private bool m_excludeBeyondDepthAnchorFlag = true;

    [Tooltip("パーティクル生成の奥行き上限基準（例：SwarmGhostEvent_SWN）")]
    [SerializeField] private Transform m_particleMaxDepthAnchor;

    [Tooltip("基準アンカー距離に加える奥行き余白（m。群れ全体を含めるための余裕）")]
    [SerializeField, Min(0f)] private float m_depthAnchorMargin = 2.5f;

    [Tooltip("シャンデリア下の群れオバケに出すパーティクルの最大数（0で全個体に出す）")]
    [SerializeField, Min(0)] private int m_swarmMaxParticleCount = 8;

    [Tooltip("泳ぐオバケ同士でパーティクルを間引く最小距離（m。0で間引きなし）")]
    [SerializeField, Min(0f)] private float m_oyoguMinParticleSpacing = 0f;

    [Header("廊下突入時の事前分散プリウォーム")]
    [Tooltip("廊下突入時（OnHallwayEntryHit）に複数フレームへ分散して非表示事前生成を行うか")]
    [SerializeField] private bool m_enableHallwayEntryPrewarmFlag = true;

    [Tooltip("事前生成時に 1 フレームあたり生成するオバケ体数")]
    [SerializeField, Min(1)] private int m_ghostsPerPrewarmFrame = 4;

    [Tooltip("事前生成する出現パーティクルのプール数")]
    [SerializeField, Min(0)] private int m_prewarmParticlePoolCount = 32;

    [Tooltip("事前生成時に 1 フレームあたり生成するパーティクル数")]
    [SerializeField, Min(1)] private int m_particlesPerPrewarmFrame = 4;

    [Header("カメラ視界判定")]
    [Tooltip("カメラの視界に入っているオバケのみにパーティクルを再生するか")]
    [SerializeField] private bool m_onlyVisibleInCameraFlag = true;

    [Tooltip("遮蔽物判定（Raycast）も行うか（通常はOFFで視錐台判定のみ）")]
    [SerializeField] private bool m_checkLineOfSightFlag = false;

    [Tooltip("遮蔽物判定に使用するレイヤーマスク")]
    [SerializeField] private LayerMask m_occlusionLayerMask = ~0;

    [Header("BGM 切り替え")]
    [Tooltip("出現タイミングで廊下 BGM に切り替える AreaBgmTrigger")]
    [SerializeField] private AreaBgmTrigger m_hallwayBgmTrigger;

    [Tooltip("廊下突入時（OnHallwayEntryHit）に奥からの漏れ音プレビューを自動開始するか")]
    [SerializeField] private bool m_enableBgmPreviewOnEntryFlag = false;

    [Tooltip("廊下突入から漏れ音プレビュー開始までの待ち時間（秒）")]
    [SerializeField, Min(0f)] private float m_bgmPreviewDelayOnEntry = 2.0f;

    [Header("重複発火防止")]
    [SerializeField] private bool m_triggerOnceFlag = true;

    [Header("出現 SE 設定")]
    [Tooltip("オバケ一斉出現時に再生する SE ID")]
    [SerializeField] private string m_ghostSpawnSeId = "GhostSpawn_SE";
    [Tooltip("出現 SE の再生回数")]
    [SerializeField, Min(1)] private int m_ghostSpawnSePlayCount = 2;
    [Tooltip("1 回目の出現 SE までの遅延時間（秒）")]
    [SerializeField, Min(0f)] private float m_ghostSpawnSeFirstDelay = 0f;
    [Tooltip("出現 SE を時間差再生する間隔（秒）")]
    [SerializeField, Min(0f)] private float m_ghostSpawnSeInterval = 0.6f;

    private readonly List<OyoguSwarmGhost> m_tempOyoguGhosts = new List<OyoguSwarmGhost>();
    private readonly List<Vector3> m_spawnedOyoguParticlePositions = new List<Vector3>();
    private readonly List<Bounds> m_tempSwarmVisibleBounds = new List<Bounds>();
    private readonly Dictionary<GameObject, Queue<GameObject>> m_particlePoolsByPrefab = new Dictionary<GameObject, Queue<GameObject>>();
    private readonly List<GhostPopInAnimation> m_activePopInAnimations = new List<GhostPopInAnimation>();

    private Coroutine m_prewarmCoroutine;
    private Coroutine m_staggerRevealCoroutine;
    private Coroutine m_bgmPreviewDelayCoroutine;
    private Coroutine m_ghostSpawnSeCoroutine;
    private ConductorGhostManager m_prewarmedConductorManager;
    private bool m_hasStartedPrewarmFlag = false;
    private bool m_hasTriggeredFlag = false;

    private bool HasConductorSpawnTargetFlag => m_conductorStealthController != null || m_conductorSpawnTrigger != null;

    private void Awake()
    {
        if (m_hallwayBgmTrigger == null)
        {
            m_hallwayBgmTrigger = GetComponent<AreaBgmTrigger>();
        }
    }

    private void Update()
    {
        UpdateActivePopInAnimations(Time.deltaTime);
    }

    private void OnDisable()
    {
        FinalizeAllPopInAnimations();
    }

    private void OnDestroy()
    {
        if (m_prewarmCoroutine != null)
        {
            StopCoroutine(m_prewarmCoroutine);
            m_prewarmCoroutine = null;
        }

        if (m_staggerRevealCoroutine != null)
        {
            StopCoroutine(m_staggerRevealCoroutine);
            m_staggerRevealCoroutine = null;
        }

        if (m_bgmPreviewDelayCoroutine != null)
        {
            StopCoroutine(m_bgmPreviewDelayCoroutine);
            m_bgmPreviewDelayCoroutine = null;
        }

        if (m_ghostSpawnSeCoroutine != null)
        {
            StopCoroutine(m_ghostSpawnSeCoroutine);
            m_ghostSpawnSeCoroutine = null;
        }

        FinalizeAllPopInAnimations();
        ClearUnusedParticlePool();
    }

    // Sp_Hallway (1) 0 地点等の HitReceiverController.m_onHit 接続用
    public void OnHallwayEntryHit(HitData hitData)
    {
        StartPrewarm();
        StartHallwayBgmPreviewOnEntry();
    }

    private void StartHallwayBgmPreviewOnEntry()
    {
        if (!m_enableBgmPreviewOnEntryFlag || m_hasTriggeredFlag || m_hallwayBgmTrigger == null)
        {
            return;
        }

        if (m_bgmPreviewDelayCoroutine != null)
        {
            return;
        }

        if (m_bgmPreviewDelayOnEntry <= 0f)
        {
            m_hallwayBgmTrigger.TriggerBgmPreview();
            return;
        }

        m_bgmPreviewDelayCoroutine = StartCoroutine(DelayedBgmPreviewRoutine());
    }

    private IEnumerator DelayedBgmPreviewRoutine()
    {
        yield return new WaitForSeconds(m_bgmPreviewDelayOnEntry);

        m_bgmPreviewDelayCoroutine = null;
        if (!m_hasTriggeredFlag && m_hallwayBgmTrigger != null)
        {
            m_hallwayBgmTrigger.TriggerBgmPreview();
        }
    }

    // 複数フレームへ分散して非表示事前生成（プリウォーム）を開始する
    public void StartPrewarm()
    {
        if (!m_enableHallwayEntryPrewarmFlag || m_hasStartedPrewarmFlag || m_hasTriggeredFlag)
        {
            return;
        }

        m_hasStartedPrewarmFlag = true;
        m_prewarmCoroutine = StartCoroutine(PrewarmRoutine());
    }

    // HitReceiverController.m_onHit 接続用（出現トリガー）
    public void OnSpawnTriggerHit(HitData hitData)
    {
        TriggerSimultaneousSpawn();
    }

    // 廊下の3種オバケ出現（m_staggerSpawnInterval > 0 なら 1 体ずつ時間差、0 なら同時一斉）＋廊下BGM切り替えを実行する
    public void TriggerSimultaneousSpawn()
    {
        if (m_triggerOnceFlag && m_hasTriggeredFlag)
        {
            return;
        }

        m_hasTriggeredFlag = true;

        if (m_bgmPreviewDelayCoroutine != null)
        {
            StopCoroutine(m_bgmPreviewDelayCoroutine);
            m_bgmPreviewDelayCoroutine = null;
        }

        if (m_prewarmCoroutine != null)
        {
            StopCoroutine(m_prewarmCoroutine);
            m_prewarmCoroutine = null;
        }

        if (m_staggerRevealCoroutine != null)
        {
            StopCoroutine(m_staggerRevealCoroutine);
            m_staggerRevealCoroutine = null;
        }

        // 1. BGM を寝室から廊下へ切り替え
        if (m_hallwayBgmTrigger != null)
        {
            m_hallwayBgmTrigger.TriggerBgm();
        }

        // 2. オバケ出現 SE を時間差再生
        StartGhostSpawnSeSequence();

        if (m_staggerSpawnInterval > 0f)
        {
            m_staggerRevealCoroutine = StartCoroutine(StaggeredRevealRoutine());
            return;
        }

        ExecuteImmediateSimultaneousSpawn();
    }

    private void StartGhostSpawnSeSequence()
    {
        if (string.IsNullOrEmpty(m_ghostSpawnSeId) || m_ghostSpawnSePlayCount <= 0)
        {
            return;
        }

        if (m_ghostSpawnSeCoroutine != null)
        {
            StopCoroutine(m_ghostSpawnSeCoroutine);
            m_ghostSpawnSeCoroutine = null;
        }

        m_ghostSpawnSeCoroutine = StartCoroutine(GhostSpawnSeRoutine());
    }

    private IEnumerator GhostSpawnSeRoutine()
    {
        if (m_ghostSpawnSeFirstDelay > 0f)
        {
            yield return new WaitForSeconds(m_ghostSpawnSeFirstDelay);
        }

        for (int i = 0; i < m_ghostSpawnSePlayCount; i++)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySE(m_ghostSpawnSeId, transform.position);
            }

            if (i < m_ghostSpawnSePlayCount - 1 && m_ghostSpawnSeInterval > 0f)
            {
                yield return new WaitForSeconds(m_ghostSpawnSeInterval);
            }
        }

        m_ghostSpawnSeCoroutine = null;
    }

    private void ExecuteImmediateSimultaneousSpawn()
    {
        Camera targetCamera = ResolveActiveCamera();
        Plane[] frustumPlanes = targetCamera != null
            ? GeometryUtility.CalculateFrustumPlanes(targetCamera)
            : null;
        float maxParticleDistance = ResolveMaxParticleDistance(targetCamera);

        SpawnOyoguPatrolRoutesImmediate(targetCamera, frustumPlanes, maxParticleDistance);
        SpawnChandelierSwarmImmediate(targetCamera, frustumPlanes, maxParticleDistance);
        SpawnConductorGhostImmediate(targetCamera, frustumPlanes, maxParticleDistance);

        ClearUnusedParticlePool();
    }

    private IEnumerator StaggeredRevealRoutine()
    {
        Camera initialCamera = ResolveActiveCamera();
        Vector3 initialCamPos = initialCamera != null ? initialCamera.transform.position : transform.position;
        float initialMaxParticleDist = ResolveMaxParticleDistance(initialCamera);
        bool skipFarStaggerFlag = m_revealHiddenFarGhostsImmediatelyFlag && !float.IsPositiveInfinity(initialMaxParticleDist);
        float maxDistSqr = skipFarStaggerFlag ? initialMaxParticleDist * initialMaxParticleDist : float.PositiveInfinity;

        List<StaggerRevealEntry> staggerQueue = new List<StaggerRevealEntry>(80);

        // 1. 廊下を泳ぐオバケを準備し、手前を時間差キュー・奥（非表示領域）を即時有効化に振り分け
        if (m_oyoguPatrolRoutes != null)
        {
            for (int i = 0; i < m_oyoguPatrolRoutes.Count; i++)
            {
                OyoguSwarmPatrolRoute route = m_oyoguPatrolRoutes[i];
                if (route == null)
                {
                    continue;
                }

                route.PrepareStaggeredPatrol();

                m_tempOyoguGhosts.Clear();
                route.CollectSpawnedGhosts(m_tempOyoguGhosts);

                for (int j = 0; j < m_tempOyoguGhosts.Count; j++)
                {
                    OyoguSwarmGhost ghost = m_tempOyoguGhosts[j];
                    if (ghost == null)
                    {
                        continue;
                    }

                    float sqrDist = (ghost.transform.position - initialCamPos).sqrMagnitude;
                    if (skipFarStaggerFlag && sqrDist > maxDistSqr)
                    {
                        route.RevealPatrolGhost(ghost);
                        continue;
                    }

                    staggerQueue.Add(new StaggerRevealEntry
                    {
                        KindType = STAGGER_TARGET_KIND_TYPE.OYOGU_GHOST,
                        OyoguRoute = route,
                        OyoguGhost = ghost,
                        AllowParticleFlag = true,
                        SortSqrDistance = sqrDist
                    });
                }
            }

            m_tempOyoguGhosts.Clear();
        }

        // 2. シャンデリア下の群れオバケを準備（代表パーティクル許可インデックスを均等選出）
        if (m_swarmStealthController != null)
        {
            m_swarmStealthController.PrepareStaggeredSwarmSpawn();
            IReadOnlyList<SwarmGhost> swarmGhosts = m_swarmStealthController.SpawnedGhosts;
            if (swarmGhosts != null && swarmGhosts.Count > 0)
            {
                HashSet<int> particleAllowedIndices = BuildUniformIndexSet(swarmGhosts.Count, m_swarmMaxParticleCount);

                for (int i = 0; i < swarmGhosts.Count; i++)
                {
                    SwarmGhost ghost = swarmGhosts[i];
                    if (ghost == null)
                    {
                        continue;
                    }

                    float sqrDist = (ghost.transform.position - initialCamPos).sqrMagnitude;
                    staggerQueue.Add(new StaggerRevealEntry
                    {
                        KindType = STAGGER_TARGET_KIND_TYPE.SWARM_GHOST,
                        SwarmIndex = i,
                        SwarmGhost = ghost,
                        AllowParticleFlag = particleAllowedIndices == null || particleAllowedIndices.Contains(i),
                        SortSqrDistance = sqrDist
                    });
                }
            }
        }

        // 3. 指揮棒オバケを準備（奥の見えない位置なら裏で即時有効化）
        if (HasConductorSpawnTargetFlag)
        {
            ConductorGhostManager manager = m_prewarmedConductorManager;
            if (manager == null)
            {
                manager = SpawnConductorManagerInternal();
                if (manager != null)
                {
                    manager.gameObject.SetActive(false);
                }
                m_prewarmedConductorManager = manager;
            }

            if (manager != null)
            {
                ConductorGhost conductorGhost = manager.GetComponentInChildren<ConductorGhost>(true);
                Vector3 targetPos = conductorGhost != null ? conductorGhost.transform.position : manager.transform.position;
                float sqrDist = (targetPos - initialCamPos).sqrMagnitude;

                if (skipFarStaggerFlag && sqrDist > maxDistSqr)
                {
                    if (!manager.gameObject.activeSelf)
                    {
                        manager.gameObject.SetActive(true);
                    }
                }
                else
                {
                    staggerQueue.Add(new StaggerRevealEntry
                    {
                        KindType = STAGGER_TARGET_KIND_TYPE.CONDUCTOR,
                        ConductorManager = manager,
                        AllowParticleFlag = true,
                        SortSqrDistance = sqrDist
                    });
                }
            }
        }

        // 4. 指定された順番へ並べ替え
        SortStaggerQueue(staggerQueue);

        // 5. 1 体ずつ m_staggerSpawnInterval 秒間隔で出現＋パーティクル再生＋拡大ポップイン
        m_spawnedOyoguParticlePositions.Clear();
        float minSpacingSqr = m_oyoguMinParticleSpacing * m_oyoguMinParticleSpacing;

        for (int i = 0; i < staggerQueue.Count; i++)
        {
            StaggerRevealEntry entry = staggerQueue[i];
            RevealStaggerEntryWithParticle(entry, minSpacingSqr);

            if (i + 1 < staggerQueue.Count && m_staggerSpawnInterval > 0f)
            {
                yield return new WaitForSeconds(m_staggerSpawnInterval);
            }
        }

        m_spawnedOyoguParticlePositions.Clear();
        ClearUnusedParticlePool();
        m_staggerRevealCoroutine = null;
    }

    private void SortStaggerQueue(List<StaggerRevealEntry> queue)
    {
        if (queue == null || queue.Count <= 1)
        {
            return;
        }

        switch (m_staggerOrderType)
        {
            case HALLWAY_STAGGER_ORDER_TYPE.NEAR_TO_FAR:
                queue.Sort((a, b) => a.SortSqrDistance.CompareTo(b.SortSqrDistance));
                break;

            case HALLWAY_STAGGER_ORDER_TYPE.RANDOM:
                for (int i = queue.Count - 1; i > 0; i--)
                {
                    int swapIndex = Random.Range(0, i + 1);
                    StaggerRevealEntry temp = queue[i];
                    queue[i] = queue[swapIndex];
                    queue[swapIndex] = temp;
                }
                break;

            case HALLWAY_STAGGER_ORDER_TYPE.ROUTE_ORDER:
            default:
                break;
        }
    }

    private void RevealStaggerEntryWithParticle(StaggerRevealEntry entry, float minOyoguSpacingSqr)
    {
        GameObject targetObject = null;
        Vector3 fallbackSize = Vector3.one;
        float scaleMultiplier = 1f;
        bool isOyoguFlag = false;
        bool isSwarmFlag = false;

        switch (entry.KindType)
        {
            case STAGGER_TARGET_KIND_TYPE.OYOGU_GHOST:
                if (entry.OyoguRoute == null || entry.OyoguGhost == null)
                {
                    return;
                }
                entry.OyoguRoute.RevealPatrolGhost(entry.OyoguGhost, m_oyoguRevealSpeedRampDuration);
                targetObject = entry.OyoguGhost.gameObject;
                fallbackSize = new Vector3(1.2f, 1.4f, 1.5f);
                scaleMultiplier = m_oyoguParticleScaleMultiplier;
                isOyoguFlag = true;
                break;

            case STAGGER_TARGET_KIND_TYPE.SWARM_GHOST:
                if (m_swarmStealthController == null || entry.SwarmGhost == null)
                {
                    return;
                }
                m_swarmStealthController.RevealSingleSwarmGhostAt(entry.SwarmIndex);
                targetObject = entry.SwarmGhost.gameObject;
                fallbackSize = new Vector3(0.55f, 0.75f, 0.75f);
                scaleMultiplier = m_swarmParticleScaleMultiplier;
                isSwarmFlag = true;
                break;

            case STAGGER_TARGET_KIND_TYPE.CONDUCTOR:
                if (entry.ConductorManager == null)
                {
                    return;
                }
                if (!entry.ConductorManager.gameObject.activeSelf)
                {
                    entry.ConductorManager.gameObject.SetActive(true);
                }
                ConductorGhost conductorGhost = entry.ConductorManager.GetComponentInChildren<ConductorGhost>(true);
                targetObject = conductorGhost != null ? conductorGhost.gameObject : entry.ConductorManager.gameObject;
                fallbackSize = new Vector3(1.88f, 1.40f, 0.80f);
                scaleMultiplier = m_conductorParticleScaleMultiplier;
                break;
        }

        if (targetObject == null)
        {
            return;
        }

        bool spawnedParticleFlag = false;

        // フルスケール状態の Bounds で先にパーティクルを再生する
        GameObject particlePrefab = entry.AllowParticleFlag ? ResolveParticlePrefabForTarget(targetObject) : null;
        if (particlePrefab != null)
        {
            Camera liveCamera = ResolveActiveCamera();
            Plane[] frustumPlanes = liveCamera != null
                ? GeometryUtility.CalculateFrustumPlanes(liveCamera)
                : null;
            float maxParticleDistance = ResolveMaxParticleDistance(liveCamera);

            if (TryResolveVisibleTargetBounds(
                targetObject,
                fallbackSize,
                liveCamera,
                frustumPlanes,
                maxParticleDistance,
                out Bounds worldBounds))
            {
                bool skipBySpacingFlag = isOyoguFlag && minOyoguSpacingSqr > 0f &&
                    IsTooCloseToExisting(worldBounds.center, m_spawnedOyoguParticlePositions, minOyoguSpacingSqr);

                if (!skipBySpacingFlag)
                {
                    float scale = CalculateParticleScale(worldBounds, scaleMultiplier, liveCamera);
                    SpawnScaledParticle(particlePrefab, worldBounds.center, scale);
                    spawnedParticleFlag = true;

                    if (isOyoguFlag)
                    {
                        m_spawnedOyoguParticlePositions.Add(worldBounds.center);
                    }
                }
            }
        }

        // パーティクル再生後に 0 → 元スケール拡大（群れオバケは透明フェード＋軽い浮き上がり併用）を開始
        if (isOyoguFlag || isSwarmFlag)
        {
            float delaySeconds = spawnedParticleFlag ? m_ghostRevealDelayAfterParticle : 0f;
            StartGhostPopInAnimation(targetObject, isSwarmFlag, delaySeconds);
        }
    }

    private void StartGhostPopInAnimation(GameObject targetObject, bool isSwarmGhostFlag, float delaySeconds)
    {
        if (!m_enableGhostScalePopInFlag || targetObject == null)
        {
            return;
        }

        Transform targetTransform = targetObject.transform;
        Vector3 targetScale = targetTransform.localScale;
        if (targetScale.sqrMagnitude <= 0.00001f)
        {
            return;
        }

        Vector3 targetPos = targetTransform.position;
        bool animatePositionFlag = isSwarmGhostFlag && m_swarmRiseOffsetY > 0.001f;
        Vector3 startPos = animatePositionFlag ? targetPos - Vector3.up * m_swarmRiseOffsetY : targetPos;

        TeamToonMaterialBlend toonBlend = null;
        bool animateFadeFlag = false;
        if (isSwarmGhostFlag && m_enableSwarmFadeInFlag)
        {
            toonBlend = targetObject.GetComponentInChildren<TeamToonMaterialBlend>(true);
            if (toonBlend != null)
            {
                toonBlend.blend = 1f;
                animateFadeFlag = true;
            }
        }

        targetTransform.localScale = Vector3.zero;
        if (animatePositionFlag)
        {
            targetTransform.position = startPos;
        }

        m_activePopInAnimations.Add(new GhostPopInAnimation
        {
            TargetTransform = targetTransform,
            TargetScale = targetScale,
            StartPosition = startPos,
            TargetPosition = targetPos,
            AnimatePositionFlag = animatePositionFlag,
            ToonBlend = toonBlend,
            AnimateFadeFlag = animateFadeFlag,
            DelayRemaining = Mathf.Max(0f, delaySeconds),
            Elapsed = 0f,
            Duration = Mathf.Max(0.01f, m_ghostScaleUpDuration)
        });
    }

    private void UpdateActivePopInAnimations(float deltaTime)
    {
        if (m_activePopInAnimations.Count == 0)
        {
            return;
        }

        for (int i = m_activePopInAnimations.Count - 1; i >= 0; i--)
        {
            GhostPopInAnimation anim = m_activePopInAnimations[i];
            if (anim.TargetTransform == null)
            {
                m_activePopInAnimations.RemoveAt(i);
                continue;
            }

            if (anim.DelayRemaining > 0f)
            {
                anim.DelayRemaining -= deltaTime;
                if (anim.DelayRemaining > 0f)
                {
                    continue;
                }

                anim.Elapsed += -anim.DelayRemaining;
                anim.DelayRemaining = 0f;
            }
            else
            {
                anim.Elapsed += deltaTime;
            }

            float t = Mathf.Clamp01(anim.Elapsed / anim.Duration);
            float scaleFactor = EvaluatePopInScaleFactor(t);
            anim.TargetTransform.localScale = anim.TargetScale * scaleFactor;

            if (anim.AnimatePositionFlag)
            {
                float moveT = 1f - Mathf.Pow(1f - t, 3f);
                anim.TargetTransform.position = Vector3.Lerp(anim.StartPosition, anim.TargetPosition, moveT);
            }

            if (anim.AnimateFadeFlag && anim.ToonBlend != null)
            {
                // 序盤から滑らかに実体化させる
                float fadeT = 1f - Mathf.Pow(1f - t, 2f);
                anim.ToonBlend.blend = 1f - fadeT;
            }

            if (t >= 1f)
            {
                ApplyPopInFinalState(anim);
                m_activePopInAnimations.RemoveAt(i);
            }
        }
    }

    private float EvaluatePopInScaleFactor(float t)
    {
        if (t <= 0f)
        {
            return 0f;
        }

        if (t >= 1f)
        {
            return 1f;
        }

        if (m_ghostScaleOvershoot <= 0.0001f)
        {
            return 1f - Mathf.Pow(1f - t, 3f);
        }

        // EaseOutBack 相当：0 から開始し終盤でわずかにオーバーシュートして 1.0 に収束
        float c1 = Mathf.Clamp(m_ghostScaleOvershoot * 17f, 0f, 5f);
        float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    private void FinalizeAllPopInAnimations()
    {
        for (int i = 0; i < m_activePopInAnimations.Count; i++)
        {
            ApplyPopInFinalState(m_activePopInAnimations[i]);
        }

        m_activePopInAnimations.Clear();
    }

    private static void ApplyPopInFinalState(GhostPopInAnimation anim)
    {
        if (anim == null || anim.TargetTransform == null)
        {
            return;
        }

        anim.TargetTransform.localScale = anim.TargetScale;

        if (anim.AnimatePositionFlag)
        {
            anim.TargetTransform.position = anim.TargetPosition;
        }

        if (anim.AnimateFadeFlag && anim.ToonBlend != null)
        {
            anim.ToonBlend.blend = 0f;
        }
    }

    private static HashSet<int> BuildUniformIndexSet(int totalCount, int maxSelectCount)
    {
        if (maxSelectCount <= 0 || totalCount <= maxSelectCount)
        {
            return null;
        }

        HashSet<int> selected = new HashSet<int>();
        float step = (float)totalCount / maxSelectCount;
        for (int i = 0; i < maxSelectCount; i++)
        {
            int index = Mathf.Clamp(Mathf.FloorToInt((i + 0.5f) * step), 0, totalCount - 1);
            selected.Add(index);
        }

        return selected;
    }

    private IEnumerator PrewarmRoutine()
    {
        yield return null;

        int ghostsPerFrame = Mathf.Max(1, m_ghostsPerPrewarmFrame);

        if (m_oyoguPatrolRoutes != null)
        {
            for (int i = 0; i < m_oyoguPatrolRoutes.Count; i++)
            {
                OyoguSwarmPatrolRoute route = m_oyoguPatrolRoutes[i];
                if (route == null)
                {
                    continue;
                }

                while (!m_hasTriggeredFlag && !route.PrewarmPatrolGhostsStep(ghostsPerFrame))
                {
                    yield return null;
                }

                if (m_hasTriggeredFlag)
                {
                    m_prewarmCoroutine = null;
                    yield break;
                }

                yield return null;
            }
        }

        if (m_swarmStealthController != null)
        {
            while (!m_hasTriggeredFlag && !m_swarmStealthController.PrewarmSwarmGridStep(ghostsPerFrame))
            {
                yield return null;
            }

            if (m_hasTriggeredFlag)
            {
                m_prewarmCoroutine = null;
                yield break;
            }

            yield return null;
        }

        if (!m_hasTriggeredFlag && HasConductorSpawnTargetFlag && m_prewarmedConductorManager == null)
        {
            m_prewarmedConductorManager = SpawnConductorManagerInternal();
            if (m_prewarmedConductorManager != null)
            {
                m_prewarmedConductorManager.gameObject.SetActive(false);
            }

            yield return null;
        }

        if (!m_hasTriggeredFlag && m_prewarmParticlePoolCount > 0)
        {
            List<GameObject> poolPrefabs = CollectPrewarmParticlePrefabs();
            if (poolPrefabs.Count > 0)
            {
                int perFrame = Mathf.Max(1, m_particlesPerPrewarmFrame);
                int created = 0;
                while (!m_hasTriggeredFlag && created < m_prewarmParticlePoolCount)
                {
                    int batch = Mathf.Min(perFrame, m_prewarmParticlePoolCount - created);
                    for (int i = 0; i < batch; i++)
                    {
                        GameObject prefab = poolPrefabs[(created + i) % poolPrefabs.Count];
                        GameObject fxObj = CreatePreparedParticleInstance(prefab, Vector3.zero, false);
                        EnqueueParticleToPool(prefab, fxObj);
                    }

                    created += batch;
                    yield return null;
                }
            }
        }

        m_prewarmCoroutine = null;
    }

    private float ResolveMaxParticleDistance(Camera targetCamera)
    {
        if (!m_excludeBeyondDepthAnchorFlag || m_particleMaxDepthAnchor == null || targetCamera == null)
        {
            return float.PositiveInfinity;
        }

        return Vector3.Distance(targetCamera.transform.position, m_particleMaxDepthAnchor.position) + m_depthAnchorMargin;
    }

    private void SpawnOyoguPatrolRoutesImmediate(Camera targetCamera, Plane[] frustumPlanes, float maxParticleDistance)
    {
        if (m_oyoguPatrolRoutes == null)
        {
            return;
        }

        m_spawnedOyoguParticlePositions.Clear();
        float minSpacingSqr = m_oyoguMinParticleSpacing * m_oyoguMinParticleSpacing;

        for (int i = 0; i < m_oyoguPatrolRoutes.Count; i++)
        {
            OyoguSwarmPatrolRoute route = m_oyoguPatrolRoutes[i];
            if (route == null)
            {
                continue;
            }

            route.StartPatrol();

            m_tempOyoguGhosts.Clear();
            route.CollectSpawnedGhosts(m_tempOyoguGhosts);

            for (int j = 0; j < m_tempOyoguGhosts.Count; j++)
            {
                OyoguSwarmGhost ghost = m_tempOyoguGhosts[j];
                if (ghost == null)
                {
                    continue;
                }

                bool visibleFlag = TryResolveVisibleTargetBounds(
                    ghost.gameObject,
                    new Vector3(1.2f, 1.4f, 1.5f),
                    targetCamera,
                    frustumPlanes,
                    maxParticleDistance,
                    out Bounds worldBounds);

                bool spawnedParticleFlag = false;
                if (visibleFlag)
                {
                    GameObject particlePrefab = ResolveParticlePrefabForTarget(ghost.gameObject);
                    bool skipBySpacingFlag = minSpacingSqr > 0f &&
                        IsTooCloseToExisting(worldBounds.center, m_spawnedOyoguParticlePositions, minSpacingSqr);
                    if (particlePrefab != null && !skipBySpacingFlag)
                    {
                        float scale = CalculateParticleScale(worldBounds, m_oyoguParticleScaleMultiplier, targetCamera);
                        SpawnScaledParticle(particlePrefab, worldBounds.center, scale);
                        m_spawnedOyoguParticlePositions.Add(worldBounds.center);
                        spawnedParticleFlag = true;
                    }

                    route.RevealPatrolGhost(ghost, m_oyoguRevealSpeedRampDuration);
                    StartGhostPopInAnimation(ghost.gameObject, false, spawnedParticleFlag ? m_ghostRevealDelayAfterParticle : 0f);
                }
            }
        }

        m_tempOyoguGhosts.Clear();
        m_spawnedOyoguParticlePositions.Clear();
    }

    private void SpawnChandelierSwarmImmediate(Camera targetCamera, Plane[] frustumPlanes, float maxParticleDistance)
    {
        if (m_swarmStealthController == null)
        {
            return;
        }

        m_swarmStealthController.SpawnSwarmGrid();

        IReadOnlyList<SwarmGhost> spawnedGhosts = m_swarmStealthController.SpawnedGhosts;
        if (spawnedGhosts == null)
        {
            return;
        }

        m_tempSwarmVisibleBounds.Clear();
        List<SwarmGhost> visibleGhosts = new List<SwarmGhost>(spawnedGhosts.Count);
        for (int i = 0; i < spawnedGhosts.Count; i++)
        {
            SwarmGhost ghost = spawnedGhosts[i];
            if (ghost == null)
            {
                continue;
            }

            if (TryResolveVisibleTargetBounds(
                ghost.gameObject,
                new Vector3(0.55f, 0.75f, 0.75f),
                targetCamera,
                frustumPlanes,
                maxParticleDistance,
                out Bounds worldBounds))
            {
                m_tempSwarmVisibleBounds.Add(worldBounds);
                visibleGhosts.Add(ghost);
            }
        }

        int visibleCount = m_tempSwarmVisibleBounds.Count;
        if (visibleCount == 0)
        {
            return;
        }

        if (m_swarmMaxParticleCount > 0 && visibleCount > m_swarmMaxParticleCount)
        {
            float step = (float)visibleCount / m_swarmMaxParticleCount;
            for (int i = 0; i < m_swarmMaxParticleCount; i++)
            {
                int index = Mathf.Clamp(Mathf.FloorToInt((i + 0.5f) * step), 0, visibleCount - 1);
                GameObject particlePrefab = ResolveParticlePrefabForTarget(visibleGhosts[index].gameObject);
                if (particlePrefab != null)
                {
                    Bounds targetBounds = m_tempSwarmVisibleBounds[index];
                    float scale = CalculateParticleScale(targetBounds, m_swarmParticleScaleMultiplier, targetCamera);
                    SpawnScaledParticle(particlePrefab, targetBounds.center, scale);
                }
            }
        }
        else
        {
            for (int i = 0; i < visibleCount; i++)
            {
                GameObject particlePrefab = ResolveParticlePrefabForTarget(visibleGhosts[i].gameObject);
                if (particlePrefab != null)
                {
                    Bounds targetBounds = m_tempSwarmVisibleBounds[i];
                    float scale = CalculateParticleScale(targetBounds, m_swarmParticleScaleMultiplier, targetCamera);
                    SpawnScaledParticle(particlePrefab, targetBounds.center, scale);
                }
            }
        }

        for (int i = 0; i < visibleGhosts.Count; i++)
        {
            StartGhostPopInAnimation(visibleGhosts[i].gameObject, true, m_ghostRevealDelayAfterParticle);
        }

        m_tempSwarmVisibleBounds.Clear();
    }

    private void SpawnConductorGhostImmediate(Camera targetCamera, Plane[] frustumPlanes, float maxParticleDistance)
    {
        if (!HasConductorSpawnTargetFlag)
        {
            return;
        }

        ConductorGhostManager spawnedManager = m_prewarmedConductorManager;
        if (spawnedManager != null)
        {
            if (!spawnedManager.gameObject.activeSelf)
            {
                spawnedManager.gameObject.SetActive(true);
            }
        }
        else
        {
            spawnedManager = SpawnConductorManagerInternal();
        }

        if (spawnedManager == null)
        {
            return;
        }

        ConductorGhost conductorGhost = spawnedManager.GetComponentInChildren<ConductorGhost>(true);
        GameObject targetObject = conductorGhost != null ? conductorGhost.gameObject : spawnedManager.gameObject;

        GameObject particlePrefab = ResolveParticlePrefabForTarget(targetObject);
        if (particlePrefab != null &&
            TryResolveVisibleTargetBounds(
            targetObject,
            new Vector3(1.88f, 1.40f, 0.80f),
            targetCamera,
            frustumPlanes,
            maxParticleDistance,
            out Bounds worldBounds))
        {
            float scale = CalculateParticleScale(worldBounds, m_conductorParticleScaleMultiplier, targetCamera);
            SpawnScaledParticle(particlePrefab, worldBounds.center, scale);
        }
    }

    private ConductorGhostManager SpawnConductorManagerInternal()
    {
        if (m_conductorStealthController != null)
        {
            m_conductorStealthController.SpawnConductorEncounter();
            if (m_conductorStealthController.ConductorManager != null)
            {
                return m_conductorStealthController.ConductorManager;
            }

            return FindFirstObjectByType<ConductorGhostManager>(FindObjectsInactive.Include);
        }

        if (m_conductorSpawnTrigger == null)
        {
            return null;
        }

        List<EnemyBase> activeEnemies = m_activeEnemyManager != null
            ? m_activeEnemyManager.GetActiveEnemies()
            : null;
        int previousCount = activeEnemies != null ? activeEnemies.Count : 0;

        m_conductorSpawnTrigger.SpawnStart();

        if (activeEnemies != null)
        {
            for (int i = previousCount; i < activeEnemies.Count; i++)
            {
                if (activeEnemies[i] is ConductorGhostManager manager)
                {
                    return manager;
                }
            }
        }

        return FindFirstObjectByType<ConductorGhostManager>(FindObjectsInactive.Include);
    }

    private bool TryResolveVisibleTargetBounds(
        GameObject targetObject,
        Vector3 fallbackSize,
        Camera targetCamera,
        Plane[] frustumPlanes,
        float maxParticleDistance,
        out Bounds worldBounds)
    {
        worldBounds = default;
        if (targetObject == null)
        {
            return false;
        }

        worldBounds = CalculateTargetWorldBounds(targetObject, fallbackSize);

        if (!float.IsPositiveInfinity(maxParticleDistance) && targetCamera != null)
        {
            float distFromCamera = Vector3.Distance(targetCamera.transform.position, worldBounds.center);
            if (distFromCamera > maxParticleDistance)
            {
                return false;
            }
        }

        return IsBoundsInCameraView(targetCamera, frustumPlanes, worldBounds);
    }

    private static bool IsTooCloseToExisting(Vector3 position, List<Vector3> existingPositions, float minSpacingSqr)
    {
        for (int i = 0; i < existingPositions.Count; i++)
        {
            if ((position - existingPositions[i]).sqrMagnitude < minSpacingSqr)
            {
                return true;
            }
        }

        return false;
    }

    private Bounds CalculateTargetWorldBounds(GameObject targetObject, Vector3 fallbackSize)
    {
        Renderer[] renderers = targetObject.GetComponentsInChildren<Renderer>(false);
        bool hasBoundsFlag = false;
        Bounds combinedBounds = new Bounds(targetObject.transform.position, fallbackSize);

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer targetRenderer = renderers[i];
            if (targetRenderer == null || !targetRenderer.enabled)
            {
                continue;
            }

            Bounds rendererBounds = targetRenderer.bounds;
            if (rendererBounds.size.sqrMagnitude <= MIN_VALID_BOUNDS_EXTENT * MIN_VALID_BOUNDS_EXTENT)
            {
                continue;
            }

            if (!hasBoundsFlag)
            {
                combinedBounds = rendererBounds;
                hasBoundsFlag = true;
            }
            else
            {
                combinedBounds.Encapsulate(rendererBounds);
            }
        }

        if (!hasBoundsFlag)
        {
            Vector3 lossy = targetObject.transform.lossyScale;
            Vector3 scaledFallback = new Vector3(
                fallbackSize.x * Mathf.Max(0.1f, Mathf.Abs(lossy.x)),
                fallbackSize.y * Mathf.Max(0.1f, Mathf.Abs(lossy.y)),
                fallbackSize.z * Mathf.Max(0.1f, Mathf.Abs(lossy.z)));
            combinedBounds = new Bounds(targetObject.transform.position, scaledFallback);
        }

        return combinedBounds;
    }

    private bool IsBoundsInCameraView(Camera targetCamera, Plane[] frustumPlanes, Bounds worldBounds)
    {
        if (!m_onlyVisibleInCameraFlag)
        {
            return true;
        }

        if (targetCamera == null || frustumPlanes == null)
        {
            return false;
        }

        if (!GeometryUtility.TestPlanesAABB(frustumPlanes, worldBounds))
        {
            return false;
        }

        Vector3 viewportPoint = targetCamera.WorldToViewportPoint(worldBounds.center);
        if (viewportPoint.z <= targetCamera.nearClipPlane || viewportPoint.z > targetCamera.farClipPlane)
        {
            return false;
        }

        if (m_checkLineOfSightFlag)
        {
            Vector3 cameraPosition = targetCamera.transform.position;
            Vector3 toTarget = worldBounds.center - cameraPosition;
            float distance = toTarget.magnitude;
            if (distance > 0.2f &&
                Physics.Raycast(cameraPosition, toTarget / distance, distance - 0.15f, m_occlusionLayerMask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }
        }

        return true;
    }

    private float CalculateParticleScale(Bounds worldBounds, float typeScaleMultiplier, Camera targetCamera)
    {
        Vector3 size = worldBounds.size;
        float maxAxis = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
        float avgAxis = (size.x + size.y + size.z) / 3f;
        float representativeSize = (maxAxis + avgAxis) * 0.5f;

        float nearMultiplier = 1f;
        if (targetCamera != null &&
            m_nearParticleScaleDistanceRange.y > m_nearParticleScaleDistanceRange.x &&
            m_nearParticleScaleDistanceRange.y > 0f)
        {
            float distanceFromCamera = Vector3.Distance(targetCamera.transform.position, worldBounds.center);
            float distT = Mathf.InverseLerp(
                m_nearParticleScaleDistanceRange.x,
                m_nearParticleScaleDistanceRange.y,
                distanceFromCamera);
            nearMultiplier = Mathf.Lerp(m_nearParticleMinScaleMultiplier, 1f, distT);
        }

        float baseRef = Mathf.Max(0.1f, m_baseReferenceGhostSize);
        float rawScale = (representativeSize / baseRef) * typeScaleMultiplier * m_globalParticleScaleMultiplier * nearMultiplier;
        return Mathf.Clamp(rawScale, m_minParticleScale, m_maxParticleScale);
    }

    private GameObject ResolveParticlePrefabForTarget(GameObject targetObject)
    {
        if (!m_useColorMatchedParticlesFlag || targetObject == null)
        {
            return m_spawnParticlePrefab;
        }

        // 1. ボディマテリアル名から色を判定（dark_blue は blue より先に判定）
        Renderer[] renderers = targetObject.GetComponentsInChildren<Renderer>(true);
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
                return m_darkBlueParticlePrefab != null ? m_darkBlueParticlePrefab : m_spawnParticlePrefab;
            }

            if (matName.Contains("orange"))
            {
                return m_orangeParticlePrefab != null ? m_orangeParticlePrefab : m_spawnParticlePrefab;
            }

            if (matName.Contains("purple") || matName.Contains("parple"))
            {
                return m_purpleParticlePrefab != null ? m_purpleParticlePrefab : m_spawnParticlePrefab;
            }

            if (matName.Contains("red"))
            {
                return m_redParticlePrefab != null ? m_redParticlePrefab : m_spawnParticlePrefab;
            }

            if (matName.Contains("blue"))
            {
                return m_blueParticlePrefab != null ? m_blueParticlePrefab : m_spawnParticlePrefab;
            }
        }

        // 2. フォールバック：プレハブ／オブジェクト名の末尾 A〜E で判定
        string objName = targetObject.name;
        if (objName.Contains("GhostE"))
        {
            return m_darkBlueParticlePrefab != null ? m_darkBlueParticlePrefab : m_spawnParticlePrefab;
        }
        if (objName.Contains("GhostD"))
        {
            return m_redParticlePrefab != null ? m_redParticlePrefab : m_spawnParticlePrefab;
        }
        if (objName.Contains("GhostC"))
        {
            return m_purpleParticlePrefab != null ? m_purpleParticlePrefab : m_spawnParticlePrefab;
        }
        if (objName.Contains("GhostB"))
        {
            return m_orangeParticlePrefab != null ? m_orangeParticlePrefab : m_spawnParticlePrefab;
        }
        if (objName.Contains("GhostA"))
        {
            return m_blueParticlePrefab != null ? m_blueParticlePrefab : m_spawnParticlePrefab;
        }

        return m_spawnParticlePrefab;
    }

    private List<GameObject> CollectPrewarmParticlePrefabs()
    {
        List<GameObject> prefabs = new List<GameObject>(5);
        if (m_useColorMatchedParticlesFlag)
        {
            AddUniquePrefab(prefabs, m_blueParticlePrefab);
            AddUniquePrefab(prefabs, m_orangeParticlePrefab);
            AddUniquePrefab(prefabs, m_purpleParticlePrefab);
            AddUniquePrefab(prefabs, m_redParticlePrefab);
            AddUniquePrefab(prefabs, m_darkBlueParticlePrefab);
        }

        if (prefabs.Count == 0)
        {
            AddUniquePrefab(prefabs, m_spawnParticlePrefab);
        }

        return prefabs;
    }

    private static void AddUniquePrefab(List<GameObject> list, GameObject prefab)
    {
        if (prefab != null && !list.Contains(prefab))
        {
            list.Add(prefab);
        }
    }

    private void EnqueueParticleToPool(GameObject prefab, GameObject instance)
    {
        if (prefab == null || instance == null)
        {
            return;
        }

        if (!m_particlePoolsByPrefab.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            m_particlePoolsByPrefab[prefab] = queue;
        }

        queue.Enqueue(instance);
    }

    private GameObject CreatePreparedParticleInstance(GameObject particlePrefab, Vector3 worldPosition, bool activeOnCreateFlag)
    {
        GameObject fxObject = Instantiate(particlePrefab, worldPosition, Quaternion.identity);
        ParticleSystem[] particleSystems = fxObject.GetComponentsInChildren<ParticleSystem>(true);

        for (int i = 0; i < particleSystems.Length; i++)
        {
            ParticleSystem ps = particleSystems[i];
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }

        if (!activeOnCreateFlag)
        {
            fxObject.SetActive(false);
        }

        return fxObject;
    }

    private void SpawnScaledParticle(GameObject particlePrefab, Vector3 worldPosition, float particleScale)
    {
        if (particlePrefab == null)
        {
            return;
        }

        GameObject fxObject = null;
        if (m_particlePoolsByPrefab.TryGetValue(particlePrefab, out Queue<GameObject> queue))
        {
            while (queue.Count > 0 && fxObject == null)
            {
                fxObject = queue.Dequeue();
            }
        }

        if (fxObject == null)
        {
            fxObject = CreatePreparedParticleInstance(particlePrefab, worldPosition, true);
        }
        else
        {
            fxObject.transform.SetPositionAndRotation(worldPosition, Quaternion.identity);
            fxObject.SetActive(true);
        }

        fxObject.transform.localScale = particlePrefab.transform.localScale * particleScale;

        ParticleSystem[] particleSystems = fxObject.GetComponentsInChildren<ParticleSystem>(true);
        float maxLifetime = DEFAULT_PARTICLE_MIN_LIFETIME;

        for (int i = 0; i < particleSystems.Length; i++)
        {
            ParticleSystem ps = particleSystems[i];
            ParticleSystem.MainModule main = ps.main;
            float psDuration = main.duration + main.startLifetime.constantMax;
            if (psDuration > maxLifetime)
            {
                maxLifetime = psDuration;
            }

            ps.Play(true);
        }

        Destroy(fxObject, maxLifetime + m_particleExtraDestroyDelay);
    }

    private void ClearUnusedParticlePool()
    {
        foreach (KeyValuePair<GameObject, Queue<GameObject>> pair in m_particlePoolsByPrefab)
        {
            Queue<GameObject> queue = pair.Value;
            while (queue.Count > 0)
            {
                GameObject pooled = queue.Dequeue();
                if (pooled != null)
                {
                    Destroy(pooled);
                }
            }
        }

        m_particlePoolsByPrefab.Clear();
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

    private void OnDrawGizmos()
    {
        OnGizmosMyPosition();
    }
}
