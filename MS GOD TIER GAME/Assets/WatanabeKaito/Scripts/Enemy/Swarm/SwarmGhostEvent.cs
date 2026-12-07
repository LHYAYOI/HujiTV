
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Splines;

public class SwarmGhostEvent : SplineMoveEnemy
{

    [SerializeField] private GroupLeader m_groupLeader;

    [Header("移動設定")]
    [SerializeField] private bool m_loopFlag = true;

    [Header("回転補正")]
    [SerializeField] private Vector3 m_rotationOffset;

    [Header("ステルス滞留・突進設定")]
    [Tooltip("ONまたはスプライン未設定時はスポーン地点で滞留する")]
    [SerializeField] private bool m_stayAtSpawnPositionFlag = false;

    [Tooltip("突進攻撃の移動速度（m/s）")]
    [SerializeField, Min(0.5f)] private float m_chargeSpeed = 12.0f;

    [Tooltip("突進時にプレイヤーカメラを通り過ぎる距離（m）")]
    [SerializeField, Min(0.5f)] private float m_chargePassDistance = 5.0f;

    [Tooltip("突進開始までの最小遅延（秒）")]
    [SerializeField, Min(0f)] private float m_chargeMinDelay = 0.0f;

    [Tooltip("突進開始までの最大遅延（秒）")]
    [SerializeField, Min(0f)] private float m_chargeMaxDelay = 0.8f;

    [Tooltip("突進前の予備動作待ち（秒）")]
    [SerializeField, Min(0f)] private float m_chargePreMoveDelay = 0.25f;

    [Tooltip("EnemyData の攻撃力が 0 以下のときに使用する突進ダメージ")]
    [SerializeField, Min(0)] private int m_fallbackChargeDamage = 2;

    [Tooltip("滞留モード時にシャンデリア落下判定へ使う Trigger Collider サイズ")]
    [SerializeField] private Vector3 m_stealthTriggerColliderSize = new Vector3(3.5f, 2.2f, 3.5f);

    // スプラインのサンプリング数
    private const int SAMPLE_COUNT = 200;

    // スプラインの位置・距離テーブル
    private Vector3[] m_samplePositions;
    private float[] m_distanceTable;

    // スプライン全体の長さ
    private float m_totalLength = 0.0f;

    // 現在の移動距離
    private float m_currentDistance = 0.0f;

    // 移動中かどうか
    private bool m_isMovingFlag = false;

    // 撃破・消滅完了済みかどうか
    private bool m_isDefeatedFlag = false;

    // 突進攻撃中かどうか
    private bool m_isChargingFlag = false;

    public GroupLeader GroupLeader => m_groupLeader;

    public bool IsDefeatedFlag => m_isDefeatedFlag || (m_groupLeader != null && m_groupLeader.IsDeadFlag);

    public bool IsChargingFlag => m_isChargingFlag;

    public event Action OnDefeated;

    void Start()
    {
       
    }

    private void OnDestroy()
    {
        if (m_groupLeader != null)
        {
            m_groupLeader.OnAllGhostsDefeated -= HandleGroupLeaderDefeated;
        }
    }

    protected override void Update()
    {
        if (m_stayAtSpawnPositionFlag || m_targetSpline == null || m_isDefeatedFlag || m_isChargingFlag)
        {
            return;
        }

        base.Update();
    }

    
    public override void Initialize()
    {
        if (m_groupLeader != null)
        {
            m_groupLeader.OnAllGhostsDefeated -= HandleGroupLeaderDefeated;
            m_groupLeader.OnAllGhostsDefeated += HandleGroupLeaderDefeated;
        }

        if (m_stayAtSpawnPositionFlag || m_targetSpline == null)
        {
            m_stayAtSpawnPositionFlag = true;
            m_isMovingFlag = false;
            transform.position = m_spawnPosition;

            if (m_groupLeader != null)
            {
                m_groupLeader.SpawnAllSwarmGhost();
            }
            return;
        }

        // スプラインの始点に移動
        transform.position = m_targetSpline.EvaluatePosition(0f);
        m_groupLeader.SpawnAllSwarmGhost();
        StartSplineMovement();
    }

    // ステルス戦闘向けの滞留設定を適用する（既存シーンの Prefab 設定には影響しない）
    public void ConfigureStealthLingering(int spawnCountOverride, Vector2 lingerDistanceMinMax, float spawnIntervalOverride)
    {
        m_stayAtSpawnPositionFlag = true;
        m_isMovingFlag = false;

        BoxCollider boxCollider = GetComponent<BoxCollider>();
        if (boxCollider != null)
        {
            boxCollider.isTrigger = true;
            boxCollider.center = Vector3.zero;
            boxCollider.size = m_stealthTriggerColliderSize;
        }

        if (m_groupLeader != null)
        {
            m_groupLeader.ConfigureLingeringOverride(spawnCountOverride, lingerDistanceMinMax, spawnIntervalOverride);
        }
    }

    // シャンデリア落下による撃破を外部からも確実に発火させるフォールバック口
    public void TriggerChandelierDefeat()
    {
        if (IsDefeatedFlag)
        {
            return;
        }

        if (m_groupLeader != null)
        {
            m_groupLeader.DeadAnimationAllOyoguSwarmGhosts();
        }
        else
        {
            HandleGroupLeaderDefeated();
        }
    }

    // 滞留中の群れオバケで突進攻撃を行い、カメラ通過後にデストロイする
    public void TriggerChargeAttackAndDestroy(Transform target, Action onAllFinished)
    {
        if (IsDefeatedFlag || m_isChargingFlag)
        {
            onAllFinished?.Invoke();
            return;
        }

        m_isChargingFlag = true;
        m_isMovingFlag = false;

        Transform resolvedTarget = target;
        if (resolvedTarget == null && Camera.main != null)
        {
            resolvedTarget = Camera.main.transform;
        }
        if (resolvedTarget == null)
        {
            resolvedTarget = m_playerPosition;
        }

        if (m_groupLeader == null)
        {
            FinishChargeAndCleanup(onAllFinished);
            return;
        }

        m_groupLeader.StartChargeAttackAndDestroy(
            resolvedTarget,
            m_chargeSpeed,
            m_chargePassDistance,
            m_chargeMinDelay,
            m_chargeMaxDelay,
            m_chargePreMoveDelay,
            ExecuteChargeDamage,
            () => FinishChargeAndCleanup(onAllFinished));
    }

    // 群れの中心ワールド座標を取得する
    public Vector3 GetSwarmCenterPosition()
    {
        if (m_groupLeader != null)
        {
            return m_groupLeader.GetSwarmCenterPosition();
        }

        return transform.position;
    }

    private void ExecuteChargeDamage()
    {
        if (PlayerController.Instance == null)
        {
            return;
        }

        int rawDamage = (m_enemyData != null && m_enemyData.m_attack > 0)
            ? m_enemyData.m_attack
            : m_fallbackChargeDamage;

        if (rawDamage > 0)
        {
            byte damage = (byte)Mathf.Clamp(rawDamage, 1, byte.MaxValue);
            PlayerController.Instance.TakeDamage(damage);
        }
    }

    private void FinishChargeAndCleanup(Action onAllFinished)
    {
        m_isChargingFlag = false;
        m_isDefeatedFlag = true;

        if (m_activeEnemyManager != null)
        {
            m_activeEnemyManager.RemoveActiveEnemy(this);
        }

        onAllFinished?.Invoke();
        Destroy(gameObject);
    }

    private void HandleGroupLeaderDefeated()
    {
        if (m_isDefeatedFlag)
        {
            return;
        }

        m_isDefeatedFlag = true;
        m_isMovingFlag = false;

        if (m_activeEnemyManager != null)
        {
            m_activeEnemyManager.RemoveActiveEnemy(this);
        }

        OnDefeated?.Invoke();
    }

    public override void BattleStart()
    {
    }

    public override void BattleEnd()
    {
        m_isMovingFlag = false;

        m_groupLeader.RemoveAllOyoguSwarmGhosts();
    }


    // スプライン移動を初期化
    public void StartSplineMovement()
    {
        if (m_targetSpline == null)
        {
            return;
        }

        // スプラインの距離テーブルを作成
        CreateDistanceTable();

        if (m_totalLength <= 0.001f)
        {
            return;
        }

        // 現在の位置に最も近いスプライン上の地点を探す
        float nearestDistance = float.MaxValue;
        int nearestIndex = 0;

        for (int i = 0; i <= SAMPLE_COUNT; i++)
        {
            float distance = (
                m_samplePositions[i] - transform.position
            ).sqrMagnitude;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestIndex = i;
            }
        }

        // 最も近い位置から移動を開始
        m_currentDistance = m_distanceTable[nearestIndex];

        m_isMovingFlag = true;

        // 初期位置と回転を更新
        UpdateSplineTransform();
    }


    // スプラインの距離テーブルを作成
    private void CreateDistanceTable()
    {
        m_samplePositions = new Vector3[SAMPLE_COUNT + 1];
        m_distanceTable = new float[SAMPLE_COUNT + 1];

        m_totalLength = 0.0f;

        for (int i = 0; i <= SAMPLE_COUNT; i++)
        {
            float t = i / (float)SAMPLE_COUNT;

            m_samplePositions[i] =
                m_targetSpline.EvaluatePosition(t);

            if (i > 0)
            {
                float distance = Vector3.Distance(
                    m_samplePositions[i - 1],
                    m_samplePositions[i]
                );

                m_totalLength += distance;
            }

            m_distanceTable[i] = m_totalLength;
        }
    }


    

    // 移動距離からスプラインの補間値を取得
    private float GetInterpolationFromDistance(float distance)
    {
        int low = 0;
        int high = SAMPLE_COUNT;

        // 二分探索で距離に対応する区間を探す
        while (low < high)
        {
            int middle = (low + high) / 2;

            if (m_distanceTable[middle] < distance)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        int upperIndex = low;
        int lowerIndex = Mathf.Max(0, upperIndex - 1);

        float segmentLength =
            m_distanceTable[upperIndex] -
            m_distanceTable[lowerIndex];

        float ratio = 0.0f;

        if (segmentLength > 0.0001f)
        {
            ratio =
                (distance - m_distanceTable[lowerIndex]) /
                segmentLength;
        }

        float lowerT = lowerIndex / (float)SAMPLE_COUNT;
        float upperT = upperIndex / (float)SAMPLE_COUNT;

        return Mathf.Lerp(lowerT, upperT, ratio);
    }


    // 親オブジェクトの位置と回転を更新
    private void UpdateSplineTransform()
    {
        float t = GetInterpolationFromDistance(m_currentDistance);

        // スプライン上の位置に移動
        transform.position =
            m_targetSpline.EvaluatePosition(t);

        // スプラインの進行方向を取得
        Vector3 tangent =
            m_targetSpline.EvaluateTangent(t);

        Vector3 up =
            m_targetSpline.EvaluateUpVector(t);

        if (tangent.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        if (up.sqrMagnitude <= 0.0001f)
        {
            up = Vector3.up;
        }

        // 進行方向に回転
        Quaternion targetRotation = Quaternion.LookRotation(
            tangent.normalized,
            up.normalized
        );

        transform.rotation =
            targetRotation * Quaternion.Euler(m_rotationOffset);
    }

    public bool GetIsMoving()
    {
        return m_isMovingFlag;
    }

}
