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
    [SerializeField] private float m_emergeInterval = 0.25f;
    [SerializeField] private float m_emergeMoveDuration = 1.6f;
    [SerializeField] private float m_emergeFadeOutDuration = 0.45f;
    [SerializeField] private Vector3 m_emergeUpperTargetLocalOffset = new Vector3(-0.3f, 2.2f, 0.2f);
    [SerializeField] private Vector3 m_emergeTargetRandomRange = new Vector3(1.6f, 0.7f, 0.6f);
    [SerializeField] private float m_emergeArcHeight = 0.7f;
    [SerializeField] private int m_maxConcurrentEmergingCount = 16;

    [Header("クリア時の退散演出設定")]
    [SerializeField] private float m_disperseTotalStaggerDuration = 1.4f;
    [SerializeField] private float m_disperseMoveDuration = 1.6f;
    [SerializeField] private float m_disperseFadeOutDuration = 0.5f;
    [SerializeField] private float m_disperseBackDistance = 10.0f;
    [SerializeField] private float m_disperseSideSpread = 6.5f;
    [SerializeField] private float m_disperseUpMin = 0.5f;
    [SerializeField] private float m_disperseUpMax = 4.5f;
    [SerializeField] private float m_battleFinishDelayOnDisperse = 1.8f;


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

    private bool m_dispersingFlag = false; // 退散演出中フラグ

    private bool m_initialResidentSpawnedFlag = false; // 初期常駐生成済みフラグ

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
        }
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
    }

    // 右のタンスの各引き出し開閉状態を湧き出し処理に反映する
    public void UpdateEmergeDrawerStates(bool rightUpperOpenFlag, bool rightLowerOpenFlag)
    {
        m_rightUpperEmergeOpenFlag = rightUpperOpenFlag;
        m_rightLowerEmergeOpenFlag = rightLowerOpenFlag;
    }

    // 継続湧き出しを停止する
    public void StopContinuousEmerge()
    {
        m_emergeActiveFlag = false;
        m_rightUpperEmergeOpenFlag = false;
        m_rightLowerEmergeOpenFlag = false;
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
        SpawnEmergingSwarmGhost(emergeOrigin);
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
        Vector3 spawnPos = emergeOrigin.position + new Vector3(
            Random.Range(-0.15f, 0.15f),
            Random.Range(0.0f, 0.12f),
            Random.Range(-0.15f, 0.15f));

        SwarmGhost emergingGhost = Instantiate(
            availablePrefabs[prefabIndex],
            spawnPos,
            emergeOrigin.rotation,
            transform
        );

        emergingGhost.SetSwarmGhostManager(this);
        m_emergingSwarmGhostList.Add(emergingGhost);

        Transform reservedSlot = TryReserveFreeResidentPosition();
        if (reservedSlot != null)
        {
            // 常駐上限未満: 空き常駐スロットへ向かって合流する
            Vector3 targetPos = reservedSlot.position;
            Vector3 controlPos = Vector3.Lerp(spawnPos, targetPos, 0.5f) + Vector3.up * m_emergeArcHeight;

            emergingGhost.StartEmergeMove(
                spawnPos,
                controlPos,
                targetPos,
                m_emergeMoveDuration,
                false,
                m_emergeFadeOutDuration,
                ghost =>
                {
                    m_emergingSwarmGhostList.Remove(ghost);
                    m_reservedSpawnPositions.Remove(reservedSlot);

                    if (m_dispersingFlag || ghost == null)
                    {
                        return;
                    }

                    m_activeSwarmGhostList.Add(ghost);
                    m_activeSpawnPositions.Add(reservedSlot);
                });
        }
        else
        {
            // 常駐上限到達済み: 常駐する群れ・画面上部方向へ進んだ後に消滅する
            Vector3 localOffset = m_emergeUpperTargetLocalOffset + new Vector3(
                Random.Range(-m_emergeTargetRandomRange.x, m_emergeTargetRandomRange.x),
                Random.Range(-m_emergeTargetRandomRange.y, m_emergeTargetRandomRange.y),
                Random.Range(-m_emergeTargetRandomRange.z, m_emergeTargetRandomRange.z));
            Vector3 targetPos = transform.TransformPoint(localOffset);
            Vector3 controlPos = Vector3.Lerp(spawnPos, targetPos, 0.45f) + Vector3.up * m_emergeArcHeight;

            emergingGhost.StartEmergeMove(
                spawnPos,
                controlPos,
                targetPos,
                m_emergeMoveDuration,
                true,
                m_emergeFadeOutDuration,
                ghost =>
                {
                    m_emergingSwarmGhostList.Remove(ghost);
                });
        }
    }

    // クリア時にすべての群れお化けを少しずつ散り散りに退散させる
    public IEnumerator DisperseAllSwarmGhostsCoroutine(System.Action onPathClearedCallback = null)
    {
        if (m_dispersingFlag)
        {
            onPathClearedCallback?.Invoke();
            yield break;
        }

        m_dispersingFlag = true;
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

        onPathClearedCallback?.Invoke();
    }

    private Vector3 CalculateDisperseTargetPosition(Vector3 currentWorldPos, int index, int totalCount)
    {
        // SwarmGhostManager のローカル +Z 方向がステージ奥（3つのドアがある方向）
        Vector3 localPos = transform.InverseTransformPoint(currentWorldPos);

        // 約6割は後方のドア方向へ散り、約4割は左右・上方の画面外へ散り散りに抜ける
        bool backDoorBiasFlag = (index % 5) < 3;

        float localX;
        float localY;
        float localZ;

        if (backDoorBiasFlag)
        {
            localX = localPos.x + Random.Range(-m_disperseSideSpread * 0.55f, m_disperseSideSpread * 0.55f);
            localY = localPos.y + Random.Range(m_disperseUpMin * 0.4f, m_disperseUpMax * 0.65f);
            localZ = localPos.z + m_disperseBackDistance * Random.Range(0.8f, 1.35f);
        }
        else
        {
            float sideSign = (localPos.x >= 0f) ? 1f : -1f;
            if (Mathf.Abs(localPos.x) < 0.25f)
            {
                sideSign = (Random.value < 0.5f) ? -1f : 1f;
            }

            localX = localPos.x + sideSign * Random.Range(m_disperseSideSpread * 0.6f, m_disperseSideSpread * 1.2f);
            localY = localPos.y + Random.Range(m_disperseUpMin, m_disperseUpMax);
            localZ = localPos.z + m_disperseBackDistance * Random.Range(0.25f, 0.85f);
        }

        return transform.TransformPoint(new Vector3(localX, localY, localZ));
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
        for (int i = 0; i < m_activeSwarmGhostList.Count; i++)
        {
            SwarmGhost swarmGhost = m_activeSwarmGhostList[i];
            if (swarmGhost != null && !swarmGhost.GetEmergeMoveFlag() && !swarmGhost.GetDisperseFlag())
            {
                swarmGhost.StartCharge();
            }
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