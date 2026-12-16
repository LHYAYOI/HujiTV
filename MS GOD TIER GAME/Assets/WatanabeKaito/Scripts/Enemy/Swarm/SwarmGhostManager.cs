using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SwarmGhostManager : EnemyBase
{
    [Header("群れお化けの一個体リスト")]
    [SerializeField] private List<SwarmGhost> m_swarmGhostPrefabs;

    [Header("出現位置リスト")]
    [SerializeField] private List<Transform> m_spawnPositions;

    [Header("出現間隔（秒）")]
    [SerializeField] private float m_spawnInterval = 0.1f;

    [Header("群れお化けの突撃間隔（秒）")]
    [SerializeField] private float m_attackInterval = 5.0f;

    [Header("Targetable")]
    [SerializeField] private TargetableObject m_targetableObject;

    [Header("群れお化けの最大体力")]
    [SerializeField] private int m_maxHealth = 2;

    [Header("照準表示を許可するか（仕様変更後はfalse）")]
    [SerializeField] private bool m_allowTargetableFlag = false;

    [Header("常駐群れお化けの上限数（0以下で出現位置数を使用）")]
    [SerializeField] private int m_maxResidentCount = 38;

    [Header("初期常駐させる数（0で開始時0体・引き出しから湧き出し）")]
    [SerializeField] private int m_initialResidentCount = 0;

    [Header("湧き出し元のTransform（右上段・右下段）")]
    [SerializeField] private Transform m_rightUpperEmergePoint;
    [SerializeField] private Transform m_rightLowerEmergePoint;

    [Header("湧き出し演出設定")]
    [SerializeField] private float m_emergeInterval = 0.18f;
    [SerializeField, Min(1)] private int m_emergeCountPerSpawn = 2;
    [SerializeField, Min(0f)] private float m_emergeOriginWidthSpread = 0.55f;
    [SerializeField] private float m_emergeMoveDuration = 2.4f;
    [SerializeField] private float m_emergeFadeOutDuration = 0.65f;
    [SerializeField] private Vector3 m_emergeUpperTargetLocalOffset = new Vector3(-0.3f, 0.2f, 0.0f);
    [SerializeField] private Vector3 m_emergeTargetRandomRange = new Vector3(1.6f, 0.9f, 0.5f);
    [SerializeField] private float m_emergeArcHeight = 0.7f;
    [SerializeField] private int m_maxConcurrentEmergingCount = 48;

    [Header("四方飛び出し→壁抜け→定位置移動設定（未使用時は直接移動のみ）")]
    [SerializeField] private bool m_useWallLoopEmergeFlag = false;
    [SerializeField] private bool m_passThroughWallWhenCapReachedFlag = false;
    [SerializeField] private float m_wallBurstHorizontalDistance = 3.8f;
    [SerializeField] private float m_wallBurstUpHeight = 3.2f;
    [SerializeField] private float m_wallOuterDistance = 6.5f;
    [SerializeField] private float m_wallOutwardDuration = 2.2f;
    [SerializeField] private float m_wallInwardDuration = 2.4f;
    [SerializeField, Min(1f)] private float m_overflowWallOuterMultiplier = 1.55f;
    [SerializeField, Min(0.5f)] private float m_overflowOutwardDurationMultiplier = 1.25f;
    [SerializeField, Min(0f)] private float m_residentSlotDepthJitter = 0.55f;
    [SerializeField, Min(0f)] private float m_residentSlotXYJitter = 0.14f;

    [Header("直接移動（引き出し→定位置・天井非貫通）設定")]
    [Tooltip("引き出しから天井を貫通せず定位置へ直接移動する割合（1.0 = 全個体が直接移動）")]
    [SerializeField, Range(0f, 1f)] private float m_directEmergeRatio = 1.0f;
    [SerializeField, Min(0.2f)] private float m_directEmergeDuration = 2.6f;
    [SerializeField, Min(0f)] private float m_directArcHeightMin = 0.35f;
    [SerializeField, Min(0f)] private float m_directArcHeightMax = 1.45f;
    [Tooltip("直接移動の弧の最高点制限（SwarmGhostManager の Y 座標基準。天井・梁未満に収める）")]
    [SerializeField] private float m_directMaxHeightOffset = 2.4f;

    [Header("右引き出しの湧き出し気配演出（淡い光・小さい煙）")]
    [SerializeField] private Light m_rightDrawerEmergeLight;
    [SerializeField] private GameObject m_emergeBurstParticlePrefab;
    [SerializeField, Min(0.05f)] private float m_emergeBurstParticleScale = 0.28f;
    [SerializeField, Min(0.1f)] private float m_emergeBurstParticleLifetime = 1.2f;
    [SerializeField, Min(0f)] private float m_emergeParticleMinInterval = 0.45f;
    [SerializeField, Min(0f)] private float m_emergeLightBaseIntensity = 2.2f;
    [SerializeField, Min(0f)] private float m_emergeLightPulseSpeed = 3.2f;
    [SerializeField, Min(0.05f)] private float m_emergeLightFadeOutDuration = 0.4f;

    [Header("時間切れ・廊下突撃設定")]
    [SerializeField] private int m_corridorChargeCountPerSide = 10;
    [SerializeField] private float m_corridorSpawnSpreadRadius = 1.2f;
    [SerializeField] private float m_corridorChargeSpeed = 7.5f;
    [SerializeField] private float m_corridorConvergeForwardDistance = 4.8f;
    [SerializeField] private float m_corridorConvergeSideSpread = 1.8f;
    [SerializeField] private float m_corridorConvergeHeightOffset = 0.0f;
    [SerializeField] private float m_corridorConvergeHeightSpread = 0.9f;
    [SerializeField] private float m_corridorWaveStaggerDuration = 0.55f;
    [SerializeField] private float m_timeoutChargeSpeed = 0.0f;
    [SerializeField] private float m_timeoutChargePassDistance = 2.8f;
    [SerializeField] private float m_timeoutChargeMinDelay = 0.0f;
    [SerializeField] private float m_timeoutChargeMaxDelay = 0.25f;
    [SerializeField] private float m_timeoutChargeSafetyTimeout = 12.0f;
    [SerializeField] private byte m_timeoutChargeDamage = 2;

    [Header("クリア時の退散演出設定")]
    [SerializeField] private float m_disperseTotalStaggerDuration = 1.4f;
    [SerializeField] private float m_disperseMoveDuration = 1.6f;
    [SerializeField] private float m_disperseFadeOutDuration = 0.5f;
    [SerializeField] private float m_disperseBackDistance = 10.0f;
    [SerializeField] private float m_disperseSideSpread = 6.5f;
    [SerializeField] private float m_disperseUpMin = 0.5f;
    [SerializeField] private float m_disperseUpMax = 4.5f;
    [SerializeField] private float m_battleFinishDelayOnDisperse = 1.8f;

    [Header("撃破・退散時セリフ設定")]
    [SerializeField] private Vector3 m_deathTextOffset = new Vector3(0f, 1.0f, 0f);

    [Header("突撃 SE 設定")]
    [Tooltip("群れオバケの突撃開始時に再生する SE ID")]
    [SerializeField] private string m_chargeSeId = "GhostCharge_SE";
    [Tooltip("突撃開始から SE 再生までの遅延（秒）")]
    [SerializeField, Min(0f)] private float m_chargeSeDelay = 0f;


    private List<SwarmGhost> m_activeSwarmGhostList = new List<SwarmGhost>(); // 現在出現している群れお化け

    private List<Transform> m_activeSpawnPositions = new List<Transform>(); // 現在出現している群れお化けの位置

    private List<Transform> m_availableSpawnPositions = new List<Transform>();  // まだ出現に使用していない位置

    private List<SwarmGhost> m_emergingSwarmGhostList = new List<SwarmGhost>(); // 右タンスから湧き出し移動中の群れお化け

    private List<Transform> m_reservedSpawnPositions = new List<Transform>(); // 常駐合流予定で予約済みの出現位置

    private bool m_isSpawningFlag = false;  // 出現処理が重複して実行されるのを防ぐ

    private float m_attackTimer = 0.0f; // 群れお化けを突撃させるタイマー

    private bool m_isActiveFlag = false; // 群れお化けがアクティブかどうか

    private bool m_isAttackingFlag = false; // 群れお化けが突撃中かどうか

    private bool m_hasFirstGhostReachedTargetFlag = false; // 最初の群れお化けがターゲットに到達したか

    private bool m_emergeActiveFlag = false; // 右タンスからの継続湧き出し有効フラグ

    private bool m_rightUpperEmergeOpenFlag = false; // 右タンス上段から湧き出し可能か

    private bool m_rightLowerEmergeOpenFlag = false; // 右タンス下段から湧き出し可能か

    private float m_emergeTimer = 0.0f; // 湧き出し間隔タイマー

    private int m_emergeSourceToggleIndex = 0; // 上下交互に湧き出させるためのインデックス

    private int m_emergeDirectionIndex = 0; // 四方飛び出しの方向ローテーション用インデックス

    private bool m_dispersingFlag = false; // 退散演出中フラグ

    private bool m_dispersePathClearCompletedFlag = false; // 退散後の進行許可タイミング到達済みフラグ

    private bool m_initialResidentSpawnedFlag = false; // 初期常駐生成済みフラグ

    private Coroutine m_emergeLightFadeCoroutine; // 湧き出しライト消灯コルーチン

    private float m_lastEmergeParticleTime = -10f; // 湧き煙パーティクルの間引きタイマー

    private float m_directEmergeAccumulator = 0f; // 直接移動割合の均等振り分け累積値

    private bool m_hasPlayedDeathTextFlag = false; // 撃破・退散時セリフの重複表示防止フラグ

    private void Start()
    {
        m_currentHealth = m_maxHealth;

        SetTargetableSafe(false);
    }

    public override void Initialize()
    {
    }

    public override void BattleStart()
    {
    }

    public override void BattleEnd()
    {
    }

    private void Update()
    {
        if (m_isActiveFlag && !m_dispersingFlag)
        {
            UpdateAttackTimer();
        }

        if (m_emergeActiveFlag && !m_dispersingFlag)
        {
            UpdateContinuousEmerge();
            UpdateRightDrawerEmergeLightPulse();
        }
    }

    private void UpdateRightDrawerEmergeLightPulse()
    {
        if (m_rightDrawerEmergeLight == null)
        {
            return;
        }

        if (!m_rightUpperEmergeOpenFlag)
        {
            return;
        }

        if (!m_rightDrawerEmergeLight.enabled)
        {
            m_rightDrawerEmergeLight.enabled = true;
        }

        float pulse = 0.78f + 0.22f * Mathf.Sin(Time.time * m_emergeLightPulseSpeed);
        m_rightDrawerEmergeLight.intensity = m_emergeLightBaseIntensity * pulse;
    }

    private void SetRightDrawerEmergeLightActive(bool activeFlag)
    {
        if (m_rightDrawerEmergeLight == null)
        {
            return;
        }

        if (m_emergeLightFadeCoroutine != null)
        {
            StopCoroutine(m_emergeLightFadeCoroutine);
            m_emergeLightFadeCoroutine = null;
        }

        if (activeFlag)
        {
            m_rightDrawerEmergeLight.enabled = true;
            m_rightDrawerEmergeLight.intensity = m_emergeLightBaseIntensity;
        }
        else if (gameObject.activeInHierarchy && m_rightDrawerEmergeLight.enabled)
        {
            m_emergeLightFadeCoroutine = StartCoroutine(FadeOutRightDrawerEmergeLightCoroutine());
        }
        else
        {
            m_rightDrawerEmergeLight.intensity = 0f;
            m_rightDrawerEmergeLight.enabled = false;
        }
    }

    private IEnumerator FadeOutRightDrawerEmergeLightCoroutine()
    {
        float startIntensity = m_rightDrawerEmergeLight != null ? m_rightDrawerEmergeLight.intensity : 0f;
        float duration = Mathf.Max(0.05f, m_emergeLightFadeOutDuration);
        float elapsed = 0f;

        while (elapsed < duration && m_rightDrawerEmergeLight != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            m_rightDrawerEmergeLight.intensity = Mathf.Lerp(startIntensity, 0f, t);
            yield return null;
        }

        if (m_rightDrawerEmergeLight != null)
        {
            m_rightDrawerEmergeLight.intensity = 0f;
            m_rightDrawerEmergeLight.enabled = false;
        }

        m_emergeLightFadeCoroutine = null;
    }

    private void PlayEmergeBurstParticle(Vector3 worldPos)
    {
        if (m_emergeBurstParticlePrefab == null)
        {
            return;
        }

        if (Time.time - m_lastEmergeParticleTime < m_emergeParticleMinInterval)
        {
            return;
        }

        m_lastEmergeParticleTime = Time.time;
        GameObject particleObj = Instantiate(m_emergeBurstParticlePrefab, worldPos, Quaternion.identity);
        particleObj.transform.localScale = Vector3.one * Mathf.Max(0.05f, m_emergeBurstParticleScale);
        Destroy(particleObj, Mathf.Max(0.2f, m_emergeBurstParticleLifetime));
    }

    private void SetTargetableSafe(bool targetableFlag)
    {
        if (m_targetableObject == null)
        {
            return;
        }

        m_targetableObject.SetTargetable(m_allowTargetableFlag && targetableFlag);
    }

    private int GetEffectiveMaxResidentCount()
    {
        if (m_spawnPositions == null || m_spawnPositions.Count == 0)
        {
            return 0;
        }

        if (m_maxResidentCount <= 0)
        {
            return m_spawnPositions.Count;
        }

        return Mathf.Min(m_maxResidentCount, m_spawnPositions.Count);
    }

    private List<SwarmGhost> CollectValidPrefabs()
    {
        List<SwarmGhost> availablePrefabs = new List<SwarmGhost>();
        if (m_swarmGhostPrefabs == null)
        {
            return availablePrefabs;
        }

        for (int i = 0; i < m_swarmGhostPrefabs.Count; i++)
        {
            if (m_swarmGhostPrefabs[i] != null)
            {
                availablePrefabs.Add(m_swarmGhostPrefabs[i]);
            }
        }

        return availablePrefabs;
    }

    // 初期状態として奥（黄色エリア）に常駐の群れお化けを配置する
    public void SpawnInitialResidentGhosts()
    {
        if (m_initialResidentSpawnedFlag || m_dispersingFlag)
        {
            return;
        }

        m_initialResidentSpawnedFlag = true;
        SetTargetableSafe(false);

        int maxCount = GetEffectiveMaxResidentCount();
        if (maxCount <= 0)
        {
            return;
        }

        List<SwarmGhost> availablePrefabs = CollectValidPrefabs();
        if (availablePrefabs.Count == 0)
        {
            return;
        }

        int targetCount = Mathf.Clamp(m_initialResidentCount, 0, maxCount);
        if (targetCount <= 0)
        {
            return;
        }

        List<Transform> candidates = new List<Transform>();
        for (int i = 0; i < m_spawnPositions.Count; i++)
        {
            Transform pos = m_spawnPositions[i];
            if (pos == null || m_activeSpawnPositions.Contains(pos) || m_reservedSpawnPositions.Contains(pos) || candidates.Contains(pos))
            {
                continue;
            }
            candidates.Add(pos);
        }

        while (m_activeSwarmGhostList.Count < targetCount && candidates.Count > 0)
        {
            int posIndex = Random.Range(0, candidates.Count);
            Transform spawnPosition = candidates[posIndex];
            candidates.RemoveAt(posIndex);

            int prefabIndex = Random.Range(0, availablePrefabs.Count);
            SwarmGhost swarmGhost = Instantiate(
                availablePrefabs[prefabIndex],
                spawnPosition.position,
                spawnPosition.rotation,
                transform
            );

            swarmGhost.SetSwarmGhostManager(this);
            swarmGhost.SetInitialPosition(spawnPosition.position);
            swarmGhost.StartMaterialBlend();

            m_activeSwarmGhostList.Add(swarmGhost);
            m_activeSpawnPositions.Add(spawnPosition);
        }
    }

    // 常駐群れお化けの攻撃（突撃）ループを開始する
    public void StartResidentAttacks()
    {
        if (m_dispersingFlag)
        {
            return;
        }

        m_attackTimer = 0.0f;
        m_isActiveFlag = true;
        SetTargetableSafe(false);
    }

    // 湧き出し元Transformを設定する（Inspector未設定時のフォールバック）
    public void SetRightEmergePoints(Transform upperPoint, Transform lowerPoint)
    {
        if (m_rightUpperEmergePoint == null && upperPoint != null)
        {
            m_rightUpperEmergePoint = upperPoint;
        }

        if (m_rightLowerEmergePoint == null && lowerPoint != null)
        {
            m_rightLowerEmergePoint = lowerPoint;
        }
    }

    // 右のタンスからの継続湧き出しを開始する
    public void StartContinuousEmerge(bool rightUpperOpenFlag, bool rightLowerOpenFlag)
    {
        if (m_dispersingFlag)
        {
            return;
        }

        m_rightUpperEmergeOpenFlag = rightUpperOpenFlag;
        m_rightLowerEmergeOpenFlag = rightLowerOpenFlag;
        m_emergeActiveFlag = true;
        m_emergeTimer = m_emergeInterval;
        SetRightDrawerEmergeLightActive(rightUpperOpenFlag);
    }

    // 右のタンスの各引き出し開閉状態を湧き出し処理に反映する
    public void UpdateEmergeDrawerStates(bool rightUpperOpenFlag, bool rightLowerOpenFlag)
    {
        m_rightUpperEmergeOpenFlag = rightUpperOpenFlag;
        m_rightLowerEmergeOpenFlag = rightLowerOpenFlag;
        SetRightDrawerEmergeLightActive(m_emergeActiveFlag && rightUpperOpenFlag);
    }

    // 継続湧き出しを停止する
    public void StopContinuousEmerge()
    {
        m_emergeActiveFlag = false;
        m_rightUpperEmergeOpenFlag = false;
        m_rightLowerEmergeOpenFlag = false;
        SetRightDrawerEmergeLightActive(false);
    }

    private void UpdateContinuousEmerge()
    {
        // 破棄済み参照を掃除
        for (int i = m_emergingSwarmGhostList.Count - 1; i >= 0; i--)
        {
            if (m_emergingSwarmGhostList[i] == null)
            {
                m_emergingSwarmGhostList.RemoveAt(i);
            }
        }

        Transform emergeOrigin = SelectActiveEmergeOrigin();
        if (emergeOrigin == null)
        {
            return;
        }

        if (m_emergingSwarmGhostList.Count >= m_maxConcurrentEmergingCount)
        {
            return;
        }

        m_emergeTimer += Time.deltaTime;
        float interval = Mathf.Max(0.05f, m_emergeInterval);
        if (m_emergeTimer < interval)
        {
            return;
        }

        m_emergeTimer = 0.0f;
        int burstCount = Mathf.Max(1, m_emergeCountPerSpawn);
        for (int i = 0; i < burstCount; i++)
        {
            if (m_emergingSwarmGhostList.Count >= m_maxConcurrentEmergingCount)
            {
                break;
            }
            SpawnEmergingSwarmGhost(emergeOrigin);
        }
    }

    private Transform SelectActiveEmergeOrigin()
    {
        bool upperAvailableFlag = m_rightUpperEmergeOpenFlag && m_rightUpperEmergePoint != null;
        bool lowerAvailableFlag = m_rightLowerEmergeOpenFlag && m_rightLowerEmergePoint != null;

        if (upperAvailableFlag && lowerAvailableFlag)
        {
            m_emergeSourceToggleIndex = (m_emergeSourceToggleIndex + 1) % 2;
            return m_emergeSourceToggleIndex == 0 ? m_rightUpperEmergePoint : m_rightLowerEmergePoint;
        }

        if (upperAvailableFlag)
        {
            return m_rightUpperEmergePoint;
        }

        if (lowerAvailableFlag)
        {
            return m_rightLowerEmergePoint;
        }

        return null;
    }

    private Transform TryReserveFreeResidentPosition()
    {
        int maxCount = GetEffectiveMaxResidentCount();
        if (m_activeSwarmGhostList.Count + m_reservedSpawnPositions.Count >= maxCount)
        {
            return null;
        }

        List<Transform> freePositions = new List<Transform>();
        for (int i = 0; i < m_spawnPositions.Count; i++)
        {
            Transform pos = m_spawnPositions[i];
            if (pos == null || m_activeSpawnPositions.Contains(pos) || m_reservedSpawnPositions.Contains(pos))
            {
                continue;
            }
            freePositions.Add(pos);
        }

        if (freePositions.Count == 0)
        {
            return null;
        }

        Transform chosen = freePositions[Random.Range(0, freePositions.Count)];
        m_reservedSpawnPositions.Add(chosen);
        return chosen;
    }

    private void SpawnEmergingSwarmGhost(Transform emergeOrigin)
    {
        List<SwarmGhost> availablePrefabs = CollectValidPrefabs();
        if (availablePrefabs.Count == 0)
        {
            return;
        }

        int prefabIndex = Random.Range(0, availablePrefabs.Count);
        // 引き出しの幅全体からランダムに湧き出させて重なりを防ぐ
        float widthSpread = m_emergeOriginWidthSpread;
        Vector3 localDrawerOffset = new Vector3(
            Random.Range(-0.18f, 0.18f),
            Random.Range(0.0f, 0.16f),
            Random.Range(-widthSpread, widthSpread));
        Vector3 spawnPos = emergeOrigin.TransformPoint(localDrawerOffset);

        SwarmGhost emergingGhost = Instantiate(
            availablePrefabs[prefabIndex],
            spawnPos,
            emergeOrigin.rotation,
            transform
        );

        emergingGhost.SetSwarmGhostManager(this);
        m_emergingSwarmGhostList.Add(emergingGhost);

        // 引き出し口から小さな煙パーティクルを再生して発生源を視認しやすくする
        PlayEmergeBurstParticle(spawnPos);

        Transform reservedSlot = TryReserveFreeResidentPosition();
        Vector3 targetPos;
        bool destroyOnArrivalFlag;

        if (reservedSlot != null)
        {
            // 常駐上限未満: 空き常駐スロットへ奥行き・XYの立体バラつきを加えて合流する
            Vector3 slotLocalOffset = new Vector3(
                Random.Range(-m_residentSlotXYJitter, m_residentSlotXYJitter),
                Random.Range(-m_residentSlotXYJitter, m_residentSlotXYJitter),
                Random.Range(-m_residentSlotDepthJitter, m_residentSlotDepthJitter));
            targetPos = reservedSlot.position + transform.TransformDirection(slotLocalOffset);
            destroyOnArrivalFlag = false;
        }
        else
        {
            // 常駐上限到達済み: 定位置エリアへ到達した後に消滅する
            if (m_spawnPositions != null && m_spawnPositions.Count > 0)
            {
                Transform refSlot = m_spawnPositions[Random.Range(0, m_spawnPositions.Count)];
                targetPos = refSlot != null ? refSlot.position : transform.position;
                targetPos += new Vector3(
                    Random.Range(-0.4f, 0.4f),
                    Random.Range(-0.25f, 0.35f),
                    Random.Range(-0.25f, 0.25f));
            }
            else
            {
                Vector3 localOffset = m_emergeUpperTargetLocalOffset + new Vector3(
                    Random.Range(-m_emergeTargetRandomRange.x, m_emergeTargetRandomRange.x),
                    Random.Range(-m_emergeTargetRandomRange.y, m_emergeTargetRandomRange.y),
                    Random.Range(-m_emergeTargetRandomRange.z, m_emergeTargetRandomRange.z));
                targetPos = transform.TransformPoint(localOffset);
            }
            destroyOnArrivalFlag = true;
        }

        System.Action<SwarmGhost> onArrived = ghost =>
        {
            m_emergingSwarmGhostList.Remove(ghost);
            if (reservedSlot != null)
            {
                m_reservedSpawnPositions.Remove(reservedSlot);
            }

            if (destroyOnArrivalFlag || m_dispersingFlag || ghost == null)
            {
                return;
            }

            m_activeSwarmGhostList.Add(ghost);
            if (reservedSlot != null)
            {
                m_activeSpawnPositions.Add(reservedSlot);
            }
        };

        // 引き出しから定位置へ直接移動させる（既定は全個体が直接移動）
        bool useDirectRouteFlag = ShouldUseDirectEmergeRouteFlag();

        if (!m_useWallLoopEmergeFlag || useDirectRouteFlag)
        {
            Vector3 directControlPos = Vector3.Lerp(spawnPos, targetPos, 0.45f)
                + Vector3.up * Random.Range(
                    Mathf.Min(m_directArcHeightMin, m_directArcHeightMax),
                    Mathf.Max(m_directArcHeightMin, m_directArcHeightMax))
                + new Vector3(Random.Range(-0.65f, 0.65f), 0f, Random.Range(-0.45f, 0.45f));

            // 天井・梁を貫通しない高さへ制限する
            float maxDirectControlY = transform.position.y + m_directMaxHeightOffset;
            if (directControlPos.y > maxDirectControlY)
            {
                directControlPos.y = maxDirectControlY;
            }

            float directDuration = m_directEmergeDuration * Random.Range(0.85f, 1.15f);
            emergingGhost.StartEmergeMove(
                spawnPos,
                directControlPos,
                targetPos,
                directDuration,
                destroyOnArrivalFlag,
                m_emergeFadeOutDuration,
                onArrived);
        }
        else
        {
            CalculateWallLoopWaypoints(spawnPos, out Vector3 burstApexPos, out Vector3 wallOuterPos);

            if (destroyOnArrivalFlag && m_passThroughWallWhenCapReachedFlag)
            {
                Vector3 exitOuterPos = burstApexPos
                    + (wallOuterPos - burstApexPos) * m_overflowWallOuterMultiplier
                    + Vector3.up * 1.5f;
                float passDuration = m_wallOutwardDuration
                    * m_overflowOutwardDurationMultiplier
                    * Random.Range(0.85f, 1.15f);
                emergingGhost.StartWallPassThroughEmergeMove(
                    spawnPos,
                    burstApexPos,
                    exitOuterPos,
                    passDuration,
                    onArrived);
            }
            else
            {
                emergingGhost.StartWallLoopEmergeMove(
                    spawnPos,
                    burstApexPos,
                    wallOuterPos,
                    targetPos,
                    m_wallOutwardDuration * Random.Range(0.85f, 1.15f),
                    m_wallInwardDuration * Random.Range(0.85f, 1.15f),
                    destroyOnArrivalFlag,
                    m_emergeFadeOutDuration,
                    false,
                    onArrived);
            }
        }
    }

    private bool ShouldUseDirectEmergeRouteFlag()
    {
        if (m_directEmergeRatio <= 0f)
        {
            return false;
        }

        if (m_directEmergeRatio >= 1f)
        {
            return true;
        }

        m_directEmergeAccumulator += m_directEmergeRatio;
        if (m_directEmergeAccumulator >= 1f)
        {
            m_directEmergeAccumulator -= 1f;
            return true;
        }

        return false;
    }

    // 引き出しから上方へ噴水状に広がってから部屋の四方へ飛び出す経由点を算出する
    private void CalculateWallLoopWaypoints(Vector3 spawnPos, out Vector3 burstApexPos, out Vector3 wallOuterPos)
    {
        int dirIndex = m_emergeDirectionIndex % 4;
        m_emergeDirectionIndex = (m_emergeDirectionIndex + 1) % 4;

        Vector3 localDir;
        switch (dirIndex)
        {
            case 0:
                localDir = new Vector3(0.55f, 1.0f, Random.Range(-0.35f, 0.35f));
                break;
            case 1:
                localDir = new Vector3(-0.35f, 1.0f, Random.Range(-0.35f, 0.35f));
                break;
            case 2:
                localDir = new Vector3(Random.Range(-0.35f, 0.45f), 1.0f, 0.55f);
                break;
            default:
                localDir = new Vector3(Random.Range(-0.35f, 0.45f), 1.0f, -0.45f);
                break;
        }

        Vector3 worldDir = transform.TransformDirection(localDir.normalized);
        float burstDist = m_wallBurstHorizontalDistance * Random.Range(0.55f, 0.9f);
        float outerDist = m_wallOuterDistance * Random.Range(0.75f, 1.05f);
        float upHeight = m_wallBurstUpHeight * Random.Range(0.75f, 1.15f);

        burstApexPos = spawnPos + Vector3.up * upHeight + worldDir * (burstDist * 0.35f);
        wallOuterPos = spawnPos + worldDir * outerDist + Vector3.up * (upHeight * 0.85f);
    }

    // 群れオバケの湧き出し元引き出しが閉まったタイミングで四方退散を非同期開始する
    public void StartDisperseAllSwarmGhosts()
    {
        if (m_dispersingFlag)
        {
            return;
        }

        StartCoroutine(DisperseAllSwarmGhostsCoroutine(null));
    }

    // 群れお化けを少しずつ四方へ散り散りに退散させる（既に退散開始済みなら進行許可タイミング完了まで待機）
    public IEnumerator DisperseAllSwarmGhostsCoroutine(System.Action onPathClearedCallback = null)
    {
        if (m_dispersingFlag)
        {
            while (!m_dispersePathClearCompletedFlag)
            {
                yield return null;
            }

            onPathClearedCallback?.Invoke();
            yield break;
        }

        m_dispersingFlag = true;
        m_dispersePathClearCompletedFlag = false;
        m_isActiveFlag = false;
        m_isAttackingFlag = false;
        StopContinuousEmerge();
        SetTargetableSafe(false);

        List<SwarmGhost> allGhosts = new List<SwarmGhost>();
        for (int i = 0; i < m_activeSwarmGhostList.Count; i++)
        {
            if (m_activeSwarmGhostList[i] != null && !allGhosts.Contains(m_activeSwarmGhostList[i]))
            {
                allGhosts.Add(m_activeSwarmGhostList[i]);
            }
        }

        for (int i = 0; i < m_emergingSwarmGhostList.Count; i++)
        {
            if (m_emergingSwarmGhostList[i] != null && !allGhosts.Contains(m_emergingSwarmGhostList[i]))
            {
                allGhosts.Add(m_emergingSwarmGhostList[i]);
            }
        }

        m_activeSwarmGhostList.Clear();
        m_activeSpawnPositions.Clear();
        m_availableSpawnPositions.Clear();
        m_emergingSwarmGhostList.Clear();
        m_reservedSpawnPositions.Clear();

        if (allGhosts.Count == 0)
        {
            m_dispersePathClearCompletedFlag = true;
            onPathClearedCallback?.Invoke();
            yield break;
        }

        // 少しずつ散り散りに退散するよう順番をシャッフル
        for (int i = allGhosts.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            SwarmGhost temp = allGhosts[i];
            allGhosts[i] = allGhosts[swapIndex];
            allGhosts[swapIndex] = temp;
        }

        int remainingCount = allGhosts.Count;
        float staggerStep = (allGhosts.Count > 1)
            ? m_disperseTotalStaggerDuration / (allGhosts.Count - 1)
            : 0f;

        for (int i = 0; i < allGhosts.Count; i++)
        {
            SwarmGhost ghost = allGhosts[i];
            float delay = i * staggerStep + Random.Range(0f, 0.08f);
            Vector3 disperseTarget = CalculateDisperseTargetPosition(ghost.transform.position, i, allGhosts.Count);
            float moveDuration = m_disperseMoveDuration * Random.Range(0.85f, 1.2f);

            ghost.StartDisperse(
                disperseTarget,
                delay,
                moveDuration,
                m_disperseFadeOutDuration,
                _ => { remainingCount--; });
        }

        if (m_battleFinishDelayOnDisperse > 0f)
        {
            float waited = 0f;
            while (waited < m_battleFinishDelayOnDisperse && remainingCount > 0)
            {
                waited += Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            while (remainingCount > 0)
            {
                yield return null;
            }
        }

        m_dispersePathClearCompletedFlag = true;
        onPathClearedCallback?.Invoke();
    }

    private Vector3 CalculateDisperseTargetPosition(Vector3 currentWorldPos, int index, int totalCount)
    {
        // 四方（左・右・奥・上方/外側）へ均等に散り散りに退散させる
        Vector3 localPos = transform.InverseTransformPoint(currentWorldPos);
        int quadrant = index % 4;

        float localX;
        float localY;
        float localZ;

        switch (quadrant)
        {
            case 0: // 左方向（+Xローカル）
                localX = localPos.x + m_disperseSideSpread * Random.Range(0.75f, 1.3f);
                localY = localPos.y + Random.Range(m_disperseUpMin * 0.5f, m_disperseUpMax * 0.85f);
                localZ = localPos.z + m_disperseBackDistance * Random.Range(0.2f, 0.7f);
                break;
            case 1: // 右方向（-Xローカル）
                localX = localPos.x - m_disperseSideSpread * Random.Range(0.75f, 1.3f);
                localY = localPos.y + Random.Range(m_disperseUpMin * 0.5f, m_disperseUpMax * 0.85f);
                localZ = localPos.z + m_disperseBackDistance * Random.Range(0.2f, 0.7f);
                break;
            case 2: // 奥方向（+Zローカル：ドア3つ方向）
                localX = localPos.x + Random.Range(-m_disperseSideSpread * 0.55f, m_disperseSideSpread * 0.55f);
                localY = localPos.y + Random.Range(m_disperseUpMin * 0.4f, m_disperseUpMax * 0.7f);
                localZ = localPos.z + m_disperseBackDistance * Random.Range(0.85f, 1.35f);
                break;
            default: // 上方＋手前斜め外方向（画面外）
                float sideSign = (localPos.x >= 0f) ? 1f : -1f;
                localX = localPos.x + sideSign * m_disperseSideSpread * Random.Range(0.5f, 1.0f);
                localY = localPos.y + Random.Range(m_disperseUpMax * 0.75f, m_disperseUpMax * 1.35f);
                localZ = localPos.z - m_disperseBackDistance * Random.Range(0.15f, 0.45f);
                break;
        }

        return transform.TransformPoint(new Vector3(localX, localY, localZ));
    }

    // 時間切れ時：右引き出しからの湧き出しを停止し、定位置へ向かって移動中の個体のみ四方へ退散させる（定位置の常駐群れは残す）
    public void StopEmergeAndDisperseEmergingGhosts()
    {
        StopContinuousEmerge();

        if (m_emergingSwarmGhostList.Count == 0 && m_reservedSpawnPositions.Count == 0)
        {
            return;
        }

        List<SwarmGhost> emergingSnapshot = new List<SwarmGhost>();
        for (int i = 0; i < m_emergingSwarmGhostList.Count; i++)
        {
            if (m_emergingSwarmGhostList[i] != null && !emergingSnapshot.Contains(m_emergingSwarmGhostList[i]))
            {
                emergingSnapshot.Add(m_emergingSwarmGhostList[i]);
            }
        }

        m_emergingSwarmGhostList.Clear();
        m_reservedSpawnPositions.Clear();

        float moveDuration = Mathf.Max(0.4f, m_disperseMoveDuration * 0.85f);
        for (int i = 0; i < emergingSnapshot.Count; i++)
        {
            SwarmGhost ghost = emergingSnapshot[i];
            if (ghost == null)
            {
                continue;
            }

            Vector3 disperseTarget = CalculateDisperseTargetPosition(ghost.transform.position, i, emergingSnapshot.Count);
            float startDelay = Random.Range(0f, 0.25f);
            ghost.StartDisperse(disperseTarget, startDelay, moveDuration, m_disperseFadeOutDuration, null);
        }
    }

    // 時間切れ突撃：定位置の常駐群れオバケのみを一斉にプレイヤーへ突撃させ、カメラ外でデストロイする
    public IEnumerator ChargeAndDestroyResidentGhostsCoroutine(
        Transform target,
        System.Action onFirstReachPlayer = null,
        System.Action onAllFinished = null)
    {
        Transform resolvedTarget = target != null ? target : (Camera.main != null ? Camera.main.transform : null);
        m_isActiveFlag = false;
        m_isAttackingFlag = false;

        // 定位置に向かって移動中のオバケは突撃させず退散させる
        StopEmergeAndDisperseEmergingGhosts();

        List<SwarmGhost> chargers = new List<SwarmGhost>();
        for (int i = 0; i < m_activeSwarmGhostList.Count; i++)
        {
            if (m_activeSwarmGhostList[i] != null)
            {
                chargers.Add(m_activeSwarmGhostList[i]);
            }
        }

        m_activeSwarmGhostList.Clear();
        m_activeSpawnPositions.Clear();

        if (chargers.Count == 0 || resolvedTarget == null)
        {
            onAllFinished?.Invoke();
            yield break;
        }

        yield return ExecuteChargeAndDestroyBatchCoroutine(chargers, resolvedTarget, onFirstReachPlayer);
        onAllFinished?.Invoke();
    }

    // 時間切れ（マエストロのみ残存）：左右の廊下（暗く見えない奥）から視界正面へ回り込んで突撃させ、カメラ外でデストロイする
    public IEnumerator SpawnAndChargeFromCorridorsCoroutine(
        Transform target,
        Vector3 leftCorridorOrigin,
        Vector3 rightCorridorOrigin,
        bool includeResidentGhostsFlag = true,
        System.Action onFirstReachPlayer = null,
        System.Action onAllFinished = null)
    {
        Transform resolvedTarget = target != null ? target : (Camera.main != null ? Camera.main.transform : null);
        m_isActiveFlag = false;
        m_isAttackingFlag = false;

        List<SwarmGhost> residentChargers = new List<SwarmGhost>();
        if (includeResidentGhostsFlag)
        {
            for (int i = 0; i < m_activeSwarmGhostList.Count; i++)
            {
                if (m_activeSwarmGhostList[i] != null)
                {
                    residentChargers.Add(m_activeSwarmGhostList[i]);
                }
            }
            m_activeSwarmGhostList.Clear();
            m_activeSpawnPositions.Clear();
        }

        List<SwarmGhost> leftCorridorChargers = new List<SwarmGhost>();
        List<SwarmGhost> rightCorridorChargers = new List<SwarmGhost>();

        List<SwarmGhost> availablePrefabs = CollectValidPrefabs();
        if (availablePrefabs.Count > 0 && resolvedTarget != null)
        {
            // カメラ正面の視界内（十字路の中央前方）を回り込み先として算出する
            Vector3 camForward = resolvedTarget.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude <= 0.0001f)
            {
                camForward = -Vector3.forward;
            }
            camForward.Normalize();

            Vector3 convergeCenter = resolvedTarget.position
                + camForward * m_corridorConvergeForwardDistance
                + Vector3.up * m_corridorConvergeHeightOffset;

            int perSide = Mathf.Max(1, m_corridorChargeCountPerSide);
            SpawnCorridorWave(availablePrefabs, leftCorridorOrigin, convergeCenter, perSide, leftCorridorChargers);
            SpawnCorridorWave(availablePrefabs, rightCorridorOrigin, convergeCenter, perSide, rightCorridorChargers);

            int totalCount = residentChargers.Count + leftCorridorChargers.Count + rightCorridorChargers.Count;
            if (totalCount == 0)
            {
                onAllFinished?.Invoke();
                yield break;
            }

            bool hasDealtDamageFlag = false;
            int remainingCount = totalCount;

            System.Action handleReached = () =>
            {
                if (hasDealtDamageFlag)
                {
                    return;
                }

                hasDealtDamageFlag = true;
                if (m_timeoutChargeDamage > 0 && PlayerController.Instance != null)
                {
                    PlayerController.Instance.TakeDamage(m_timeoutChargeDamage);
                }
                onFirstReachPlayer?.Invoke();
            };

            // 残存定位置オバケがいれば通常突撃
            PlayChargeSe(convergeCenter);

            float minDelay = Mathf.Max(0f, m_timeoutChargeMinDelay);
            float maxDelay = Mathf.Max(minDelay, m_timeoutChargeMaxDelay);
            for (int i = 0; i < residentChargers.Count; i++)
            {
                SwarmGhost ghost = residentChargers[i];
                if (ghost == null)
                {
                    remainingCount--;
                    continue;
                }

                ghost.StartChargeAndDestroy(
                    resolvedTarget,
                    m_timeoutChargePassDistance,
                    m_timeoutChargeSpeed,
                    minDelay,
                    maxDelay,
                    handleReached,
                    () => remainingCount--);
            }

            // 左右廊下から視界正面へ大きく回り込んで突撃させる
            Vector3 camRight = resolvedTarget.right;
            camRight.y = 0f;
            if (camRight.sqrMagnitude <= 0.0001f)
            {
                camRight = Vector3.right;
            }
            camRight.Normalize();

            float corridorSpeed = Mathf.Max(3.0f, m_corridorChargeSpeed);
            LaunchCorridorCurvedBatch(
                leftCorridorChargers,
                resolvedTarget,
                convergeCenter,
                camRight,
                -1f,
                corridorSpeed,
                handleReached,
                () => remainingCount--);
            LaunchCorridorCurvedBatch(
                rightCorridorChargers,
                resolvedTarget,
                convergeCenter,
                camRight,
                1f,
                corridorSpeed,
                handleReached,
                () => remainingCount--);

            float elapsed = 0f;
            while (remainingCount > 0 && elapsed < m_timeoutChargeSafetyTimeout)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            DestroyResidualChargers(residentChargers);
            DestroyResidualChargers(leftCorridorChargers);
            DestroyResidualChargers(rightCorridorChargers);
        }
        else if (residentChargers.Count > 0 && resolvedTarget != null)
        {
            yield return ExecuteChargeAndDestroyBatchCoroutine(residentChargers, resolvedTarget, onFirstReachPlayer);
        }

        onAllFinished?.Invoke();
    }

    private void LaunchCorridorCurvedBatch(
        List<SwarmGhost> chargers,
        Transform target,
        Vector3 convergeCenter,
        Vector3 camRight,
        float sideSign,
        float speed,
        System.Action handleReached,
        System.Action onSingleDestroyed)
    {
        int count = chargers.Count;
        float staggerStep = count > 1 ? m_corridorWaveStaggerDuration / (count - 1) : 0f;

        for (int i = 0; i < count; i++)
        {
            SwarmGhost ghost = chargers[i];
            if (ghost == null)
            {
                onSingleDestroyed?.Invoke();
                continue;
            }

            // 左廊下は視界の左寄り〜中央へ、右廊下は視界の右寄り〜中央へ回り込んで視認性を最大化
            float lateralOffset = sideSign * Random.Range(0.2f, m_corridorConvergeSideSpread);
            float verticalOffset = Random.Range(-m_corridorConvergeHeightSpread * 0.45f, m_corridorConvergeHeightSpread);
            float forwardJitter = Random.Range(-0.7f, 0.7f);
            Vector3 forwardDir = target.forward;
            forwardDir.y = 0f;
            if (forwardDir.sqrMagnitude > 0.0001f)
            {
                forwardDir.Normalize();
            }

            Vector3 visiblePoint = convergeCenter
                + camRight * lateralOffset
                + Vector3.up * verticalOffset
                + forwardDir * forwardJitter;

            float delay = i * staggerStep + Random.Range(0f, 0.06f);

            ghost.StartCurvedCorridorChargeAndDestroy(
                target,
                visiblePoint,
                m_timeoutChargePassDistance,
                speed * Random.Range(0.9f, 1.15f),
                delay,
                handleReached,
                onSingleDestroyed);
        }
    }

    private static void DestroyResidualChargers(List<SwarmGhost> chargers)
    {
        for (int i = 0; i < chargers.Count; i++)
        {
            if (chargers[i] != null)
            {
                Destroy(chargers[i].gameObject);
            }
        }
    }

    private void SpawnCorridorWave(
        List<SwarmGhost> availablePrefabs,
        Vector3 origin,
        Vector3 lookTargetPos,
        int count,
        List<SwarmGhost> outputList)
    {
        Vector3 toTarget = lookTargetPos - origin;
        if (toTarget.sqrMagnitude <= 0.0001f)
        {
            toTarget = Vector3.forward;
        }
        Quaternion baseRot = Quaternion.LookRotation(toTarget.normalized, Vector3.up);

        for (int i = 0; i < count; i++)
        {
            Vector3 offset = new Vector3(
                Random.Range(-m_corridorSpawnSpreadRadius, m_corridorSpawnSpreadRadius),
                Random.Range(-m_corridorSpawnSpreadRadius * 0.45f, m_corridorSpawnSpreadRadius * 0.75f),
                Random.Range(-m_corridorSpawnSpreadRadius, m_corridorSpawnSpreadRadius));

            SwarmGhost prefab = availablePrefabs[Random.Range(0, availablePrefabs.Count)];
            SwarmGhost ghost = Instantiate(prefab, origin + offset, baseRot);
            ghost.SetSwarmGhostManager(this);
            ghost.ConfigureStealthIdle(true, true, Random.value);
            ghost.transform.rotation = baseRot;
            outputList.Add(ghost);
        }
    }

    private IEnumerator ExecuteChargeAndDestroyBatchCoroutine(
        List<SwarmGhost> chargers,
        Transform target,
        System.Action onFirstReachPlayer)
    {
        bool hasDealtDamageFlag = false;
        int remainingCount = chargers.Count;

        System.Action handleReached = () =>
        {
            if (hasDealtDamageFlag)
            {
                return;
            }

            hasDealtDamageFlag = true;
            if (m_timeoutChargeDamage > 0 && PlayerController.Instance != null)
            {
                PlayerController.Instance.TakeDamage(m_timeoutChargeDamage);
            }
            onFirstReachPlayer?.Invoke();
        };

        float minDelay = Mathf.Max(0f, m_timeoutChargeMinDelay);
        float maxDelay = Mathf.Max(minDelay, m_timeoutChargeMaxDelay);

        if (chargers.Count > 0)
        {
            PlayChargeSe(transform.position);
        }

        for (int i = 0; i < chargers.Count; i++)
        {
            SwarmGhost ghost = chargers[i];
            if (ghost == null)
            {
                remainingCount--;
                continue;
            }

            ghost.StartChargeAndDestroy(
                target,
                m_timeoutChargePassDistance,
                m_timeoutChargeSpeed,
                minDelay,
                maxDelay,
                handleReached,
                () => remainingCount--);
        }

        float elapsed = 0f;
        while (remainingCount > 0 && elapsed < m_timeoutChargeSafetyTimeout)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        for (int i = 0; i < chargers.Count; i++)
        {
            if (chargers[i] != null)
            {
                Destroy(chargers[i].gameObject);
            }
        }
    }

    public int GetResidentGhostCount()
    {
        int count = 0;
        for (int i = 0; i < m_activeSwarmGhostList.Count; i++)
        {
            if (m_activeSwarmGhostList[i] != null)
            {
                count++;
            }
        }
        return count;
    }

    public bool HasResidentGhostsFlag()
    {
        return GetResidentGhostCount() > 0;
    }

    private void UpdateAttackTimer()
    {
        if (m_activeSwarmGhostList.Count == 0)
        {
            m_attackTimer = 0.0f;
            m_isAttackingFlag = false;
            return;
        }

        // 群れお化けを突撃させるタイマーを更新
        m_attackTimer += Time.deltaTime;

        if (m_attackTimer >= m_attackInterval)
        {
            if (!m_isAttackingFlag)
            {
                // 到達フラグをリセット
                m_hasFirstGhostReachedTargetFlag = false;

                m_isAttackingFlag = true;

                SetTargetableSafe(false);

                AttackAllSwarmGhosts();
            }
        }

        // 群れお化けの突撃が終了したらフラグをリセット
        if (m_isAttackingFlag)
        {
            bool allFinished = true;
            for (int i = 0; i < m_activeSwarmGhostList.Count; i++)
            {
                SwarmGhost swarmGhost = m_activeSwarmGhostList[i];
                if (swarmGhost != null && swarmGhost.GetIsChargingFlag())
                {
                    allFinished = false;
                    break;
                }
            }
            if (allFinished)
            {
                SetTargetableSafe(true);
                m_isAttackingFlag = false;
                m_attackTimer = 0.0f; // タイマーをリセット
            }
        }
    }

    // 全ての群れお化けを突撃させる
    private void AttackAllSwarmGhosts()
    {
        bool launchedAnyFlag = false;
        for (int i = 0; i < m_activeSwarmGhostList.Count; i++)
        {
            SwarmGhost swarmGhost = m_activeSwarmGhostList[i];
            if (swarmGhost != null && !swarmGhost.GetEmergeMoveFlag() && !swarmGhost.GetDisperseFlag())
            {
                swarmGhost.StartCharge();
                launchedAnyFlag = true;
            }
        }

        if (launchedAnyFlag)
        {
            PlayChargeSe(transform.position);
        }
    }

    private void PlayChargeSe(Vector3 position)
    {
        if (AudioManager.Instance != null && !string.IsNullOrEmpty(m_chargeSeId))
        {
            AudioManager.Instance.PlaySE(m_chargeSeId, position, m_chargeSeDelay);
        }
    }

    // 群れお化けを時間差で出現させる
    public IEnumerator SpawnAllSwarmGhostCoroutine()
    {
        SetTargetableSafe(true);

        // 体力を最大値に設定
        SetCurrentHealth(m_maxHealth);

        if (m_isSpawningFlag)
        {
            yield break;
        }

        m_isSpawningFlag = true;

        // プレハブや出現位置が設定されていない場合は終了
        if (m_swarmGhostPrefabs == null ||
            m_swarmGhostPrefabs.Count == 0 ||
            m_spawnPositions == null ||
            m_spawnPositions.Count == 0)
        {
            m_isSpawningFlag = false;
            yield break;
        }

        // nullではないプレハブだけを候補にする
        List<SwarmGhost> availablePrefabs = new List<SwarmGhost>();

        for (int i = 0; i < m_swarmGhostPrefabs.Count; i++)
        {
            if (m_swarmGhostPrefabs[i] != null)
            {
                availablePrefabs.Add(m_swarmGhostPrefabs[i]);
            }
        }

        if (availablePrefabs.Count == 0)
        {
            m_isSpawningFlag = false;
            yield break;
        }

        // 出現候補を初期化
        m_availableSpawnPositions.Clear();

        for (int i = 0; i < m_spawnPositions.Count; i++)
        {
            Transform spawnPosition = m_spawnPositions[i];

            if (spawnPosition == null)
            {
                continue;
            }

            // すでにお化けがいる位置は候補にしない
            if (m_activeSpawnPositions.Contains(spawnPosition))
            {
                continue;
            }

            // 同じ位置が重複して登録されるのを防ぐ
            if (!m_availableSpawnPositions.Contains(spawnPosition))
            {
                m_availableSpawnPositions.Add(spawnPosition);
            }
        }

        // 出現候補がなくなるまで繰り返す
        while (m_availableSpawnPositions.Count > 0)
        {
            // ランダムにお化けのプレハブを選択
            int randomPrefabIndex = Random.Range(0, availablePrefabs.Count);

            // ランダムに出現位置を選択
            int randomPositionIndex = Random.Range(0, m_availableSpawnPositions.Count);

            Transform spawnPosition = m_availableSpawnPositions[randomPositionIndex];

            // 使用した位置を候補リストから削除
            m_availableSpawnPositions.RemoveAt(randomPositionIndex);

            if (spawnPosition == null)
            {
                continue;
            }

            // お化けを子オブジェクトとして生成
            SwarmGhost swarmGhost = Instantiate(
                availablePrefabs[randomPrefabIndex],
                spawnPosition.position,
                spawnPosition.rotation,
                transform
            );

            // Managerを設定
            swarmGhost.SetSwarmGhostManager(this);

            // お化けと出現位置を同じインデックスで登録
            m_activeSwarmGhostList.Add(swarmGhost);
            m_activeSpawnPositions.Add(spawnPosition);

            // マテリアルブレンド開始
            swarmGhost.StartMaterialBlend();

            // 次のお化けが出現するまで待機
            if (m_availableSpawnPositions.Count > 0)
            {
                yield return new WaitForSeconds(m_spawnInterval);
            }
        }

        m_isSpawningFlag = false;

        m_isActiveFlag = true;
    }

    // 群れお化けがターゲットに到達したとき
    public void OnSwarmGhostReachedTarget()
    {
        // すでに別のお化けが到達していたら何もしない
        if (!m_isAttackingFlag || m_hasFirstGhostReachedTargetFlag)
        {
            return;
        }

        // 最初の1体だけ実行する
        m_hasFirstGhostReachedTargetFlag = true;

        // 攻撃
        ExecuteAttack();
    }

    // 攻撃処理
    private void ExecuteAttack()
    {
        PlayerController.Instance.TakeDamage(GetEnemyData().m_attack);
    }

    // ランダムに半分の群れお化けを削除する
    public void RemoveRandomHalfSwarmGhosts()
    {
        int countToRemove = m_activeSwarmGhostList.Count / 2;

        for (int i = 0; i < countToRemove; i++)
        {
            if (m_activeSwarmGhostList.Count == 0)
            {
                break;
            }

            // ランダムに削除するお化けを選択
            int randomIndex = Random.Range(
                0,
                m_activeSwarmGhostList.Count
            );

            // お化けと対応する位置を削除
            RemoveSwarmGhostAt(randomIndex);
        }
    }

    // 指定したインデックスのお化けと出現位置を削除する
    private void RemoveSwarmGhostAt(int index)
    {
        SwarmGhost swarmGhost = m_activeSwarmGhostList[index];

        Transform spawnPosition = m_activeSpawnPositions[index];

        // お化けを削除
        if (swarmGhost != null)
        {
            swarmGhost.Die();
        }

        // お化けがいた位置を候補リストから削除
        if (spawnPosition != null)
        {
            m_availableSpawnPositions.Remove(spawnPosition);
        }

        // お化けと位置を同じインデックスで削除
        m_activeSwarmGhostList.RemoveAt(index);
        m_activeSpawnPositions.RemoveAt(index);
    }

    // すべての群れお化けを削除する
    public void RemoveAllSwarmGhosts()
    {
        if (m_activeSwarmGhostList.Count > 0)
        {
            PlaySwarmDeathTextOnce(m_activeSwarmGhostList);
        }

        for (int i = 0; i < m_activeSwarmGhostList.Count; i++)
        {
            SwarmGhost swarmGhost = m_activeSwarmGhostList[i];

            if (swarmGhost != null)
            {
                swarmGhost.Die();
            }
        }

        // お化けと出現位置の管理リストをクリア
        m_activeSwarmGhostList.Clear();
        m_activeSpawnPositions.Clear();
        m_availableSpawnPositions.Clear();

        m_isActiveFlag = false;

        SetTargetableSafe(false);
    }

    // 全ての群れお化けを非アクティブにする
    public void DeactivateAllSwarmGhosts()
    {
        SetTargetableSafe(false);
        m_isActiveFlag = false;
        StopContinuousEmerge();
    }

    public int GetResidentCount()
    {
        return m_activeSwarmGhostList.Count;
    }

    // 群れの中心位置へ撃破・退散時のセリフを 1 回だけ表示する
    private void PlaySwarmDeathTextOnce(List<SwarmGhost> targetGhosts)
    {
        if (m_hasPlayedDeathTextFlag)
        {
            return;
        }

        Vector3 sumPosition = Vector3.zero;
        int validCount = 0;
        if (targetGhosts != null)
        {
            for (int i = 0; i < targetGhosts.Count; i++)
            {
                if (targetGhosts[i] != null)
                {
                    sumPosition += targetGhosts[i].transform.position;
                    validCount++;
                }
            }
        }

        if (validCount == 0)
        {
            return;
        }

        m_hasPlayedDeathTextFlag = true;
        PlayDeathTextAt((sumPosition / validCount) + m_deathTextOffset);
    }

    public void SetCurrentHealth(int health)
    {
        m_currentHealth = health;
    }

    public int GetCurrentHealth()
    {
        return m_currentHealth;
    }

    public int GetMaxHealth()
    {
        return m_maxHealth;
    }

    public void OnSwarmGhostHit(HitData hitData)
    {
        if (!m_allowTargetableFlag)
        {
            return;
        }

        if (m_isAttackingFlag)
        {
            // 突撃中は無敵
            return;
        }

        if (hitData != null)
        {
            MagicData magicData = hitData.GetMagicData;
            if (magicData != null)
            {
                m_currentHealth--;

                if (m_currentHealth == 1)
                {
                    // 体力が1になったらランダムに半分の群れお化けを削除
                    RemoveRandomHalfSwarmGhosts();
                }
                else if (m_currentHealth <= 0)
                {
                    // 体力が0になったらすべての群れお化けを削除
                    RemoveAllSwarmGhosts();
                }
            }
        }
    }

    //private void OnTriggerEnter(Collider collision)
    //{
    //    if (collision.gameObject.CompareTag("MagicBullet"))
    //    {
    //        if(m_isAttackingFlag) 
    //        {
    //            // 突撃中は無敵
    //            return;
    //        }

    //        m_currentHealth--;

    //        if (m_currentHealth == 1)
    //        {
    //            // 体力が1になったらランダムに半分の群れお化けを削除
    //            RemoveRandomHalfSwarmGhosts();
    //        }
    //        else if (m_currentHealth <= 0)
    //        {
    //            // 体力が0になったらすべての群れお化けを削除
    //            RemoveAllSwarmGhosts();
    //        }
    //    }
    //}
}