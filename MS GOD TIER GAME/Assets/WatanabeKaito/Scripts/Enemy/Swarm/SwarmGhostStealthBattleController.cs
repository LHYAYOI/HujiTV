//-----------------------------------------------
// SwarmGhostStealthBattleController.cs
// 制作日：2026/12/07
// 概要：vs群れオバケ（シャンデリア下にSwarmGhostA〜Eを5×2×3体不揃い配置→机の陰からシャンデリア落下／時間切れ突進攻撃）を制御するクラス
//-----------------------------------------------
using System.Collections;
using System.Collections.Generic;
using hatake;
using UnityEngine;
using UnityEngine.Events;

public enum SWARM_STEALTH_STATE_TYPE // 群れオバケステルス戦闘の状態タイプ
{
    NONE,               // 未開始
    SPAWNED,            // 滞留出現済み
    STEALTH_BATTLE,     // 机前停止・ビネット・シャンデリア照準猶予中
    CHANDELIER_FALLING, // シャンデリア落下・群れ撃破待機中
    MOVING_TO_DETECTED, // 時間切れ後に図5バレ位置へ移動中
    DETECTED_CHARGE,    // バレ停止・突進攻撃中
    COMPLETED           // 完了済み
}

public class SwarmGhostStealthBattleController : MonoBehaviour
{
    [Header("共通ステルス演出コントローラー（ビネット・ズーム・カメラ復帰）")]
    [SerializeField] private StealthBattleController m_stealthBattleController;

    [Header("参照データ")]
    [SerializeField] private BattleData m_battleData;

    [Header("停止ギミック")]
    [Tooltip("机の目の前で停止する GimmickSplineStop")]
    [SerializeField] private GimmickSplineStop m_stealthStop;

    [Tooltip("時間切れ後に前進して停止する GimmickSplineStop")]
    [SerializeField] private GimmickSplineStop m_detectedStop;

    [Header("ステルス中の継続移動設定")]
    [Tooltip("Stealth 到達時に停止せず、時間切れと同時刻に Detected 位置へ到達するよう移動し続けるか")]
    [SerializeField] private bool m_moveDuringStealthFlag = true;

    [Header("シャンデリア参照")]
    [SerializeField] private TargetableObject m_chandelierTargetable;
    [SerializeField] private ChandelierBreakable m_chandelierBreakable;
    [SerializeField] private Rigidbody m_chandelierRigidbody;

    [Header("群れオバケ生成設定（SwarmGhostA〜E）")]
    [SerializeField] private List<SwarmGhost> m_swarmGhostPrefabs = new List<SwarmGhost>();

    [Tooltip("配置の中心基準（未設定時はシャンデリア直下を自動計算）")]
    [SerializeField] private Transform m_swarmCenterAnchor;

    [Tooltip("基準アンカーからのオフセット")]
    [SerializeField] private Vector3 m_swarmAnchorOffset = Vector3.zero;

    [Tooltip("縦（Y方向）の配置数")]
    [SerializeField, Min(1)] private int m_verticalCount = 5;

    [Tooltip("横（X方向）の配置数")]
    [SerializeField, Min(1)] private int m_horizontalCount = 2;

    [Tooltip("奥（Z方向）の配置数")]
    [SerializeField, Min(1)] private int m_depthCount = 3;

    [Tooltip("横(X)・縦(Y)・奥(Z)の基準間隔（m）")]
    [SerializeField] private Vector3 m_gridSpacing = new Vector3(1.25f, 0.52f, 1.05f);

    [Tooltip("不揃い感を出すためのランダム位置揺らぎ（±m）")]
    [SerializeField] private Vector3 m_positionJitter = new Vector3(0.35f, 0.14f, 0.30f);

    [Tooltip("不揃い感を出すためのランダムY回転揺らぎ（±度。180で全方向360°ランダム）")]
    [SerializeField, Range(0f, 180f)] private float m_randomYawJitter = 25f;

    [Tooltip("ランダムスケール倍率の最小値")]
    [SerializeField, Min(0.1f)] private float m_minScaleMultiplier = 0.88f;

    [Tooltip("ランダムスケール倍率の最大値")]
    [SerializeField, Min(0.1f)] private float m_maxScaleMultiplier = 1.15f;

    [Tooltip("生成時の床下限Y（床めり込み防止）")]
    [SerializeField] private float m_minSpawnWorldY = -1.25f;

    [Tooltip("出現時に透明からフェードインせず即表示するか")]
    [SerializeField] private bool m_immediateVisibleOnSpawnFlag = true;

    [Header("カメラ注視・照準設定")]
    [Tooltip("カメラが少し上を向く際の注視点（未設定時はシャンデリア位置＋オフセットを使用）")]
    [SerializeField] private Transform m_stealthLookTarget;

    [Tooltip("m_stealthLookTarget 未設定時のシャンデリア基準オフセット")]
    [SerializeField] private Vector3 m_stealthLookTargetOffset = new Vector3(0f, -0.55f, 0f);

    [Tooltip("停止時にカメラを上向きにする補間時間（秒）")]
    [SerializeField, Min(0f)] private float m_stealthCameraLookDuration = 1.0f;

    [Tooltip("停止してからシャンデリア照準を有効にするまでの待ち時間（秒）")]
    [SerializeField, Min(0f)] private float m_targetAppearDelay = 0.6f;

    [Header("シャンデリア落下成功時の待機設定")]
    [Tooltip("シャンデリア落下で群れを撃破してからワゴン発進までの余韻時間（秒）")]
    [SerializeField, Min(0f)] private float m_postChandelierDefeatDelay = 0.9f;

    [Tooltip("シャンデリア落下完了待機の安全タイムアウト（秒）")]
    [SerializeField, Min(1f)] private float m_chandelierFallSafetyTimeout = 6.0f;

    [Header("時間切れ バレ〜突進攻撃設定")]
    [Tooltip("時間切れ後に群れオバケ方向へカメラを向ける補間時間（秒）")]
    [SerializeField, Min(0f)] private float m_detectedCameraLookDuration = 1.2f;

    [Tooltip("時間切れ時の群れ注視オフセット")]
    [SerializeField] private Vector3 m_detectedLookTargetOffset = new Vector3(0f, 0.2f, 0f);

    [Tooltip("到着後、全びっくりマーク表示開始から突進開始までの短い間（秒）")]
    [SerializeField, Min(0f)] private float m_detectedPreChargeDelay = 0.5f;

    [Tooltip("びっくりマーク演出参照（設定時は各マーク表示タイミングと同時に周辺オバケから順次振り向き開始）")]
    [SerializeField] private DetectedAlertEffect m_detectedAlertEffect;

    [Tooltip("突進攻撃の移動速度（m/s）。0以下なら SwarmGhost Prefab 既定値（3.0）を使用")]
    [SerializeField, Min(0f)] private float m_chargeSpeed = 0.0f;

    [Tooltip("突進時にカメラを通り過ぎてデストロイするまでの通過距離（m）")]
    [SerializeField, Min(0.5f)] private float m_chargePassDistance = 2.5f;

    [Tooltip("振り向き完了後、突撃開始までの最小遅延（秒）")]
    [SerializeField, Min(0f)] private float m_chargeMinDelay = 0.0f;

    [Tooltip("振り向き完了後の突撃開始タイミングに加えるランダム揺らぎ（秒）")]
    [SerializeField, Min(0f)] private float m_chargeRandomDelayJitter = 0.08f;

    [Tooltip("先頭1体がプレイヤーを通過した際のダメージ量")]
    [SerializeField, Min(0)] private int m_chargeDamage = 2;

    [Tooltip("突進攻撃完了待機の安全タイムアウト（秒）")]
    [SerializeField, Min(1f)] private float m_chargeSafetyTimeout = 14.0f;

    [Header("突撃 SE 設定")]
    [Tooltip("群れオバケの突撃開始時に再生する SE ID")]
    [SerializeField] private string m_chargeSeId = "GhostCharge_SE";
    [Tooltip("突撃開始から SE 再生までの遅延（秒）")]
    [SerializeField, Min(0f)] private float m_chargeSeDelay = 0f;

    [Header("カメラ正面復帰設定")]
    [SerializeField] private bool m_returnToFpsCameraOnDefeatFlag = true;
    [SerializeField] private bool m_returnToFpsCameraAfterChargeFlag = true;

    [Header("イベントフック（「！」表示は保留・将来接続用）")]
    [SerializeField] private UnityEvent m_onDetectedByGhosts;
    [SerializeField] private UnityEvent m_onEncounterCompleted;

    [Header("撃破時セリフ設定")]
    [Tooltip("シャンデリア落下で群れを撃破した際に表示するセリフデータ")]
    [SerializeField] private DeathTextData m_deathTextData;
    [SerializeField] private Vector3 m_deathTextOffset = new Vector3(0f, 1.0f, 0f);

    private const float DETECTED_ARRIVAL_EPSILON = 0.05f;
    private const float DETECTED_EARLY_TRIGGER_TOLERANCE = 0.25f;

    private readonly List<SwarmGhost> m_spawnedGhosts = new List<SwarmGhost>();
    private readonly List<Quaternion> m_prewarmedRotations = new List<Quaternion>();

    private SWARM_STEALTH_STATE_TYPE m_stateType = SWARM_STEALTH_STATE_TYPE.NONE;
    private Coroutine m_activeCoroutine;
    private Coroutine m_lookTargetMoveCoroutine;
    private GameObject m_runtimeLookTargetObject;
    private bool m_hasRegisteredLookTargetFlag = false;
    private bool m_hasChandelierBrokenFlag = false;
    private bool m_hasBoundChandelierBreakFlag = false;
    private bool m_hasEnabledChandelierTargetFlag = false;
    private bool m_hasDefeatedSwarmFlag = false;
    private bool m_hasDealtChargeDamageFlag = false;
    private bool m_isPrewarmInitializedFlag = false;
    private int m_prewarmNextIndex = 0;
    private Vector3 m_prewarmCenter;
    private float m_prewarmMaxSpawnY;
    private Quaternion m_prewarmBaseRotation;
    private List<SwarmGhost> m_prewarmValidPrefabs;
    private CartController m_activeCart;
    private float m_savedCartSpeed = 0f;
    private bool m_hasSavedCartSpeedFlag = false;
    private bool m_stealthMovingActiveFlag = false;
    private float m_detectedTargetSplineOffset = 0f;
    private bool m_reachedDetectedColliderFlag = false;
    private float m_stealthRemainingTime = 0f;

    public SWARM_STEALTH_STATE_TYPE StateType => m_stateType;
    public IReadOnlyList<SwarmGhost> SpawnedGhosts => m_spawnedGhosts;
    public bool IsPrewarmCompletedFlag => m_stateType != SWARM_STEALTH_STATE_TYPE.NONE
        || (m_isPrewarmInitializedFlag && m_prewarmNextIndex >= m_verticalCount * m_horizontalCount * m_depthCount);

    private void Awake()
    {
        if (m_stealthBattleController == null)
        {
            m_stealthBattleController = GetComponent<StealthBattleController>();
        }

        if (m_detectedAlertEffect == null)
        {
            m_detectedAlertEffect = GetComponent<DetectedAlertEffect>();
        }

        if (m_chandelierTargetable != null)
        {
            m_chandelierTargetable.SetTargetable(false);
        }
    }

    private void OnEnable()
    {
        BindChandelierBreakEvent();
    }

    private void OnDisable()
    {
        UnbindChandelierBreakEvent();

        if (m_activeCoroutine != null)
        {
            StopCoroutine(m_activeCoroutine);
            m_activeCoroutine = null;
        }

        StopLookTargetMove();
        m_stealthBattleController?.StopStealthWatchTick();
        m_hasRegisteredLookTargetFlag = false;
    }

    private void OnDestroy()
    {
        if (m_runtimeLookTargetObject != null)
        {
            Destroy(m_runtimeLookTargetObject);
            m_runtimeLookTargetObject = null;
        }
    }

    // 図1・2：群れオバケ出現トリガー到達時（HitReceiverController.m_onHit 向け）
    public void OnSpawnTriggerHit(HitData hitData)
    {
        SpawnSwarmGrid();
    }

    // 指定体数ずつ非表示でシャンデリア下グリッドを事前生成する（完了したら true を返す）
    public bool PrewarmSwarmGridStep(int maxSpawnCount)
    {
        if (m_stateType != SWARM_STEALTH_STATE_TYPE.NONE)
        {
            return true;
        }

        int totalCount = m_verticalCount * m_horizontalCount * m_depthCount;
        if (totalCount <= 0)
        {
            return true;
        }

        if (!m_isPrewarmInitializedFlag)
        {
            m_prewarmValidPrefabs = CollectValidPrefabs();
            if (m_prewarmValidPrefabs.Count == 0)
            {
                Debug.LogWarning("[SwarmGhostStealthBattleController] SwarmGhost Prefab リストが空です。", this);
                return true;
            }

            m_spawnedGhosts.Clear();
            m_prewarmedRotations.Clear();
            m_hasDefeatedSwarmFlag = false;
            m_prewarmNextIndex = 0;

            m_prewarmCenter = ResolveSwarmCenterPosition();
            m_prewarmMaxSpawnY = ResolveMaxSpawnWorldY(m_prewarmCenter);

            Vector3 lookRefPos = m_stealthStop != null ? m_stealthStop.transform.position : transform.position;
            Vector3 baseForward = lookRefPos - m_prewarmCenter;
            baseForward.y = 0f;
            if (baseForward.sqrMagnitude <= 0.0001f)
            {
                baseForward = Vector3.forward;
            }
            baseForward.Normalize();

            m_prewarmBaseRotation = Quaternion.LookRotation(baseForward, Vector3.up);
            m_isPrewarmInitializedFlag = true;
        }

        if (m_prewarmValidPrefabs == null || m_prewarmValidPrefabs.Count == 0)
        {
            return true;
        }

        float minScale = Mathf.Min(m_minScaleMultiplier, m_maxScaleMultiplier);
        float maxScale = Mathf.Max(m_minScaleMultiplier, m_maxScaleMultiplier);
        int endIndex = Mathf.Min(totalCount, m_prewarmNextIndex + Mathf.Max(1, maxSpawnCount));
        int xzLayerSize = m_horizontalCount * m_depthCount;

        for (int k = m_prewarmNextIndex; k < endIndex; k++)
        {
            int iy = k / xzLayerSize;
            int rem = k % xzLayerSize;
            int ix = rem / m_depthCount;
            int iz = rem % m_depthCount;

            float baseY = (iy - (m_verticalCount - 1) * 0.5f) * m_gridSpacing.y;
            float baseX = (ix - (m_horizontalCount - 1) * 0.5f) * m_gridSpacing.x;
            float baseZ = (iz - (m_depthCount - 1) * 0.5f) * m_gridSpacing.z;

            Vector3 jitter = new Vector3(
                Random.Range(-m_positionJitter.x, m_positionJitter.x),
                Random.Range(-m_positionJitter.y, m_positionJitter.y),
                Random.Range(-m_positionJitter.z, m_positionJitter.z));

            Vector3 spawnPos = m_prewarmCenter + new Vector3(baseX, baseY, baseZ) + jitter;
            spawnPos.y = Mathf.Clamp(spawnPos.y, m_minSpawnWorldY, m_prewarmMaxSpawnY);

            Quaternion spawnRot = m_prewarmBaseRotation * Quaternion.Euler(0f, Random.Range(-m_randomYawJitter, m_randomYawJitter), 0f);
            SwarmGhost prefab = m_prewarmValidPrefabs[Random.Range(0, m_prewarmValidPrefabs.Count)];

            SwarmGhost ghost = Instantiate(prefab, spawnPos, spawnRot);
            float scaleMul = Random.Range(minScale, maxScale);
            ghost.transform.localScale *= scaleMul;
            ghost.gameObject.SetActive(false);

            m_spawnedGhosts.Add(ghost);
            m_prewarmedRotations.Add(spawnRot);
        }

        m_prewarmNextIndex = endIndex;
        return m_prewarmNextIndex >= totalCount;
    }

    // 時間差出現用に全 30 体を非表示のまま揃えて SPAWNED 状態にする
    public void PrepareStaggeredSwarmSpawn()
    {
        if (m_stateType != SWARM_STEALTH_STATE_TYPE.NONE)
        {
            return;
        }

        int totalCount = m_verticalCount * m_horizontalCount * m_depthCount;
        if (totalCount > 0)
        {
            PrewarmSwarmGridStep(totalCount);
        }

        if (m_chandelierTargetable != null)
        {
            m_chandelierTargetable.SetTargetable(false);
        }

        m_stateType = SWARM_STEALTH_STATE_TYPE.SPAWNED;
    }

    // 指定インデックスの群れオバケ 1 体だけを有効化して待機状態にする
    public bool RevealSingleSwarmGhostAt(int index)
    {
        if (index < 0 || index >= m_spawnedGhosts.Count)
        {
            return false;
        }

        SwarmGhost ghost = m_spawnedGhosts[index];
        if (ghost == null)
        {
            return false;
        }

        if (!ghost.gameObject.activeSelf)
        {
            ghost.gameObject.SetActive(true);
            ghost.ConfigureStealthIdle(m_immediateVisibleOnSpawnFlag, false, Random.value);
            if (index < m_prewarmedRotations.Count)
            {
                ghost.transform.rotation = m_prewarmedRotations[index];
            }
        }

        return true;
    }

    // 時間差出現の未表示分が残っていればすべて即座に有効化する（停止点到達時の安全保証）
    public void RevealAllRemainingSwarmGhosts()
    {
        for (int i = 0; i < m_spawnedGhosts.Count; i++)
        {
            SwarmGhost ghost = m_spawnedGhosts[i];
            if (ghost == null || ghost.gameObject.activeSelf)
            {
                continue;
            }

            RevealSingleSwarmGhostAt(i);
        }
    }

    // シャンデリア直下に SwarmGhostA〜E を縦×横×奥（5×2×3体）で不揃いにランダム配置する
    public void SpawnSwarmGrid()
    {
        if (m_stateType != SWARM_STEALTH_STATE_TYPE.NONE)
        {
            return;
        }

        if (m_isPrewarmInitializedFlag)
        {
            int totalCount = m_verticalCount * m_horizontalCount * m_depthCount;
            if (m_prewarmNextIndex < totalCount)
            {
                PrewarmSwarmGridStep(totalCount - m_prewarmNextIndex);
            }

            for (int i = 0; i < m_spawnedGhosts.Count; i++)
            {
                SwarmGhost ghost = m_spawnedGhosts[i];
                if (ghost == null)
                {
                    continue;
                }

                ghost.gameObject.SetActive(true);
                ghost.ConfigureStealthIdle(m_immediateVisibleOnSpawnFlag, false, Random.value);
                if (i < m_prewarmedRotations.Count)
                {
                    ghost.transform.rotation = m_prewarmedRotations[i];
                }
            }

            if (m_chandelierTargetable != null)
            {
                m_chandelierTargetable.SetTargetable(false);
            }

            m_stateType = SWARM_STEALTH_STATE_TYPE.SPAWNED;
            return;
        }

        List<SwarmGhost> validPrefabs = CollectValidPrefabs();
        if (validPrefabs.Count == 0)
        {
            Debug.LogWarning("[SwarmGhostStealthBattleController] SwarmGhost Prefab リストが空です。", this);
            return;
        }

        m_spawnedGhosts.Clear();
        m_hasDefeatedSwarmFlag = false;

        Vector3 center = ResolveSwarmCenterPosition();
        float maxSpawnY = ResolveMaxSpawnWorldY(center);

        // プレイヤーが接近してくる方向（停止点方向）を基準の正面とする
        Vector3 lookRefPos = m_stealthStop != null ? m_stealthStop.transform.position : transform.position;
        Vector3 baseForward = lookRefPos - center;
        baseForward.y = 0f;
        if (baseForward.sqrMagnitude <= 0.0001f)
        {
            baseForward = Vector3.forward;
        }
        baseForward.Normalize();

        Quaternion baseRotation = Quaternion.LookRotation(baseForward, Vector3.up);
        float minScale = Mathf.Min(m_minScaleMultiplier, m_maxScaleMultiplier);
        float maxScale = Mathf.Max(m_minScaleMultiplier, m_maxScaleMultiplier);

        for (int iy = 0; iy < m_verticalCount; iy++)
        {
            float baseY = (iy - (m_verticalCount - 1) * 0.5f) * m_gridSpacing.y;

            for (int ix = 0; ix < m_horizontalCount; ix++)
            {
                float baseX = (ix - (m_horizontalCount - 1) * 0.5f) * m_gridSpacing.x;

                for (int iz = 0; iz < m_depthCount; iz++)
                {
                    float baseZ = (iz - (m_depthCount - 1) * 0.5f) * m_gridSpacing.z;

                    Vector3 jitter = new Vector3(
                        Random.Range(-m_positionJitter.x, m_positionJitter.x),
                        Random.Range(-m_positionJitter.y, m_positionJitter.y),
                        Random.Range(-m_positionJitter.z, m_positionJitter.z));

                    Vector3 spawnPos = center + new Vector3(baseX, baseY, baseZ) + jitter;
                    spawnPos.y = Mathf.Clamp(spawnPos.y, m_minSpawnWorldY, maxSpawnY);

                    Quaternion spawnRot = baseRotation * Quaternion.Euler(0f, Random.Range(-m_randomYawJitter, m_randomYawJitter), 0f);
                    SwarmGhost prefab = validPrefabs[Random.Range(0, validPrefabs.Count)];

                    SwarmGhost ghost = Instantiate(prefab, spawnPos, spawnRot);
                    float scaleMul = Random.Range(minScale, maxScale);
                    ghost.transform.localScale *= scaleMul;
                    ghost.ConfigureStealthIdle(m_immediateVisibleOnSpawnFlag, false, Random.value);
                    // SwarmGhost.Awake() の TurnToPlayerImmediately() 上書きを打ち消してランダムY回転を反映
                    ghost.transform.rotation = spawnRot;

                    m_spawnedGhosts.Add(ghost);
                }
            }
        }

        if (m_chandelierTargetable != null)
        {
            m_chandelierTargetable.SetTargetable(false);
        }

        m_stateType = SWARM_STEALTH_STATE_TYPE.SPAWNED;
    }

    // 図3：机の目の前停止点到達時（HitReceiverController.m_onHit 向け）
    public void OnStealthStopReached(HitData hitData)
    {
        if (m_stateType == SWARM_STEALTH_STATE_TYPE.NONE)
        {
            SpawnSwarmGrid();
        }
        else
        {
            RevealAllRemainingSwarmGhosts();
        }

        if (m_stateType != SWARM_STEALTH_STATE_TYPE.SPAWNED)
        {
            return;
        }

        CaptureCartAndSavedSpeed(hitData);

        if (m_hasDefeatedSwarmFlag || CountAliveGhosts() == 0)
        {
            CompleteByChandelierImmediate();
            return;
        }

        m_stateType = SWARM_STEALTH_STATE_TYPE.STEALTH_BATTLE;
        ConfigureStealthMovementStart(hitData);

        // 少し上を向いてシャンデリア＋群れオバケを視界に収める（図4）
        LookAtStealthChandelierView();

        // 共通 StealthBattleController でビネット＋ズームインを開始
        if (m_stealthBattleController != null)
        {
            m_stealthBattleController.BeginStealthPresentation();
        }

        if (m_activeCoroutine != null)
        {
            StopCoroutine(m_activeCoroutine);
        }

        m_activeCoroutine = StartCoroutine(StealthBattleRoutine());
    }

    // 図5：時間切れ前進後のバレ停止点到達時（HitReceiverController.m_onHit 向け）
    public void OnDetectedStopReached(HitData hitData)
    {
        RevealAllRemainingSwarmGhosts();

        if (m_activeCart == null && hitData != null)
        {
            CaptureCartAndSavedSpeed(hitData);
        }

        // ステルス継続移動中に Detected コライダーへ到達した場合の同期処理
        if (m_stateType == SWARM_STEALTH_STATE_TYPE.STEALTH_BATTLE && m_stealthMovingActiveFlag)
        {
            if (IsChandelierTriggeredOrSwarmDefeated() || CountAliveGhosts() == 0)
            {
                return;
            }

            m_reachedDetectedColliderFlag = true;
            if (m_stealthRemainingTime <= DETECTED_EARLY_TRIGGER_TOLERANCE)
            {
                EndStealthVisualsForTimeout();
                StartDetectedChargeSequence(hitData);
            }
            else
            {
                // 残り時間がまだある場合は Detected 位置で静止して時間切れを待つ
                StopCartImmediately();
            }

            return;
        }

        // シャンデリア落下で既に撃破済みならバレ停止点を通過する
        if (m_stateType != SWARM_STEALTH_STATE_TYPE.MOVING_TO_DETECTED)
        {
            return;
        }

        if (m_hasDefeatedSwarmFlag || CountAliveGhosts() == 0)
        {
            m_stateType = SWARM_STEALTH_STATE_TYPE.COMPLETED;
            RestoreSavedCartSpeed();
            m_onEncounterCompleted?.Invoke();
            return;
        }

        StartDetectedChargeSequence(hitData);
    }

    private IEnumerator StealthBattleRoutine()
    {
        m_hasEnabledChandelierTargetFlag = false;

        float totalStealthDuration = GetTotalStealthDuration();
        float totalElapsed = 0f;
        float delayElapsed = 0f;
        while (delayElapsed < m_targetAppearDelay)
        {
            if (IsChandelierTriggeredOrSwarmDefeated())
            {
                BeginChandelierFallSequence();
                yield break;
            }

            float dt = Time.deltaTime;
            delayElapsed += dt;
            totalElapsed += dt;
            if (m_stealthMovingActiveFlag)
            {
                m_stealthRemainingTime = Mathf.Max(0f, totalStealthDuration - totalElapsed);
                UpdateStealthCartSpeed(m_stealthRemainingTime);
            }
            yield return null;
        }

        if (IsChandelierTriggeredOrSwarmDefeated())
        {
            BeginChandelierFallSequence();
            yield break;
        }

        // シャンデリアに照準を表示可能にする
        if (m_chandelierTargetable != null)
        {
            m_chandelierTargetable.SetTargetable(true);
            m_hasEnabledChandelierTargetFlag = true;
        }

        bool initialHasTimeLimitFlag = m_battleData != null && m_battleData.HasTimeLimit;
        if (initialHasTimeLimitFlag)
        {
            m_stealthBattleController?.BeginStealthWatchTick();
        }

        float battleElapsed = 0f;
        while (m_stateType == SWARM_STEALTH_STATE_TYPE.STEALTH_BATTLE)
        {
            yield return null;
            float dt = Time.deltaTime;
            battleElapsed += dt;
            totalElapsed += dt;

            if (m_stealthMovingActiveFlag)
            {
                m_stealthRemainingTime = Mathf.Max(0f, totalStealthDuration - totalElapsed);
                UpdateStealthCartSpeed(m_stealthRemainingTime);
            }

            if (IsChandelierTriggeredOrSwarmDefeated())
            {
                BeginChandelierFallSequence();
                yield break;
            }

            bool hasTimeLimitFlag = m_battleData != null && m_battleData.HasTimeLimit;
            if (hasTimeLimitFlag && battleElapsed >= m_battleData.BattleTime)
            {
                m_activeCoroutine = null;
                HandleStealthTimeUp();
                yield break;
            }

            if (hasTimeLimitFlag)
            {
                m_stealthBattleController?.UpdateStealthWatchTick(battleElapsed, m_battleData.BattleTime, dt);
            }
        }
    }

    private void BeginChandelierFallSequence()
    {
        if (m_stateType == SWARM_STEALTH_STATE_TYPE.CHANDELIER_FALLING ||
            m_stateType == SWARM_STEALTH_STATE_TYPE.COMPLETED)
        {
            return;
        }

        m_stealthBattleController?.StopStealthWatchTick();
        m_stateType = SWARM_STEALTH_STATE_TYPE.CHANDELIER_FALLING;

        if (m_chandelierTargetable != null)
        {
            m_chandelierTargetable.SetTargetable(false);
        }

        m_activeCoroutine = StartCoroutine(ChandelierFallAndDefeatRoutine());
    }

    private IEnumerator ChandelierFallAndDefeatRoutine()
    {
        Vector3 swarmCenter = GetCurrentSwarmCenterPosition();
        float triggerHeightY = swarmCenter.y + 0.8f;
        float waitElapsed = 0f;

        while (waitElapsed < m_chandelierFallSafetyTimeout && !m_hasDefeatedSwarmFlag)
        {
            bool chandelierBrokenFlag = m_hasChandelierBrokenFlag ||
                                        (m_chandelierBreakable != null && m_chandelierBreakable.IsBroken);
            bool chandelierReachedSwarmFlag = m_chandelierRigidbody != null &&
                                              !m_chandelierRigidbody.isKinematic &&
                                              m_chandelierRigidbody.transform.position.y <= triggerHeightY;

            if (chandelierBrokenFlag || chandelierReachedSwarmFlag)
            {
                DefeatAllSwarmGhosts();
                break;
            }

            waitElapsed += Time.deltaTime;
            yield return null;
        }

        if (!m_hasDefeatedSwarmFlag)
        {
            DefeatAllSwarmGhosts();
        }

        // 撃破・落下演出を少し見せる余韻
        if (m_postChandelierDefeatDelay > 0f)
        {
            yield return new WaitForSeconds(m_postChandelierDefeatDelay);
        }

        if (m_stealthBattleController != null)
        {
            m_stealthBattleController.EndStealthPresentation();
            if (m_returnToFpsCameraOnDefeatFlag)
            {
                StopLookTargetMove();
                m_hasRegisteredLookTargetFlag = false;
                m_stealthBattleController.ReturnCameraToFrontSmoothly();
            }
        }

        m_stateType = SWARM_STEALTH_STATE_TYPE.COMPLETED;
        m_activeCoroutine = null;

        RestoreSavedCartSpeed();
        m_onEncounterCompleted?.Invoke();
    }

    private void CompleteByChandelierImmediate()
    {
        m_stealthBattleController?.StopStealthWatchTick();

        if (m_chandelierTargetable != null)
        {
            m_chandelierTargetable.SetTargetable(false);
        }

        if (m_stealthBattleController != null && m_returnToFpsCameraOnDefeatFlag)
        {
            StopLookTargetMove();
            m_hasRegisteredLookTargetFlag = false;
            m_stealthBattleController.ReturnCameraToFrontSmoothly();
        }

        m_stateType = SWARM_STEALTH_STATE_TYPE.COMPLETED;
        RestoreSavedCartSpeed();
        m_onEncounterCompleted?.Invoke();
    }

    private void EndStealthVisualsForTimeout()
    {
        // 時間切れ：シャンデリア照準とビネット・ズームを解除し、群れオバケ方向へカメラを向ける
        if (m_chandelierTargetable != null)
        {
            m_chandelierTargetable.SetTargetable(false);
        }

        if (m_stealthBattleController != null)
        {
            m_stealthBattleController.PlayStealthTimeUpSe();
            m_stealthBattleController.EndStealthPresentation();
        }

        LookAtSwarmGhosts();
    }

    private void HandleStealthTimeUp()
    {
        EndStealthVisualsForTimeout();

        if (m_stealthMovingActiveFlag)
        {
            bool reachedDetectedPositionFlag = m_reachedDetectedColliderFlag
                || m_activeCart == null
                || (m_detectedTargetSplineOffset - m_activeCart.SplineOffset) <= DETECTED_ARRIVAL_EPSILON;

            if (reachedDetectedPositionFlag)
            {
                StartDetectedChargeSequence(null);
                return;
            }
        }

        BeginMoveToDetectedPosition();
    }

    private void BeginMoveToDetectedPosition()
    {
        m_stealthMovingActiveFlag = false;
        m_stateType = SWARM_STEALTH_STATE_TYPE.MOVING_TO_DETECTED;
        m_activeCoroutine = null;

        RestoreSavedCartSpeed();
    }

    private void StartDetectedChargeSequence(HitData hitData)
    {
        m_stealthMovingActiveFlag = false;
        m_stateType = SWARM_STEALTH_STATE_TYPE.DETECTED_CHARGE;

        if (m_activeCart != null)
        {
            StopCartImmediately();
        }
        else if (m_detectedStop != null && hitData != null)
        {
            m_detectedStop.StopHit(hitData);
        }

        if (m_activeCoroutine != null)
        {
            StopCoroutine(m_activeCoroutine);
        }

        m_activeCoroutine = StartCoroutine(DetectedChargeRoutine());
    }

    private IEnumerator DetectedChargeRoutine()
    {
        // びっくりマークの表示タイミング（上から順）に合わせて、周辺オバケから順次振り向きを開始する
        if (m_detectedAlertEffect != null && m_detectedAlertEffect.SlotCount > 0)
        {
            yield return RunWaveTurnAndAlertsRoutine();
        }
        else
        {
            // フォールバック：全個体を通常速度で一斉振り向き開始
            for (int i = 0; i < m_spawnedGhosts.Count; i++)
            {
                if (m_spawnedGhosts[i] != null)
                {
                    m_spawnedGhosts[i].SetTurnToPlayerFlag(true);
                }
            }
        }

        // 追加演出フック
        m_onDetectedByGhosts?.Invoke();

        // 全びっくりマーク出現後の短い見せ間（この間も通常速度で振り向きが進行する）
        if (m_detectedPreChargeDelay > 0f)
        {
            yield return new WaitForSeconds(m_detectedPreChargeDelay);
        }

        m_hasDealtChargeDamageFlag = false;
        Transform cameraTransform = Camera.main != null ? Camera.main.transform : null;

        List<SwarmGhost> chargers = new List<SwarmGhost>();
        for (int i = 0; i < m_spawnedGhosts.Count; i++)
        {
            if (m_spawnedGhosts[i] != null)
            {
                chargers.Add(m_spawnedGhosts[i]);
            }
        }

        // 各個体は振り向き完了後に微小なランダム揺らぎで順に突撃する
        int remainingCount = chargers.Count;
        if (remainingCount > 0 && AudioManager.Instance != null && !string.IsNullOrEmpty(m_chargeSeId))
        {
            Vector3 chargeOrigin = m_swarmCenterAnchor != null ? m_swarmCenterAnchor.position : transform.position;
            AudioManager.Instance.PlaySE(m_chargeSeId, chargeOrigin, m_chargeSeDelay);
        }

        float maxPostTurnDelay = m_chargeMinDelay + m_chargeRandomDelayJitter;
        for (int i = 0; i < chargers.Count; i++)
        {
            SwarmGhost ghost = chargers[i];
            ghost.StartChargeAndDestroy(
                cameraTransform,
                m_chargePassDistance,
                m_chargeSpeed,
                m_chargeMinDelay,
                maxPostTurnDelay,
                HandleFirstGhostReachedPlayer,
                () => remainingCount--);
        }

        float waitElapsed = 0f;
        while (remainingCount > 0 && waitElapsed < m_chargeSafetyTimeout)
        {
            waitElapsed += Time.deltaTime;
            yield return null;
        }

        for (int i = 0; i < chargers.Count; i++)
        {
            if (chargers[i] != null)
            {
                Destroy(chargers[i].gameObject);
            }
        }

        m_spawnedGhosts.Clear();
        m_hasDefeatedSwarmFlag = true;
        m_stateType = SWARM_STEALTH_STATE_TYPE.COMPLETED;
        m_activeCoroutine = null;

        if (m_stealthBattleController != null && m_returnToFpsCameraAfterChargeFlag)
        {
            StopLookTargetMove();
            m_hasRegisteredLookTargetFlag = false;
            m_stealthBattleController.ReturnCameraToFrontSmoothly();
        }

        RestoreSavedCartSpeed();
        m_onEncounterCompleted?.Invoke();
    }

    private IEnumerator RunWaveTurnAndAlertsRoutine()
    {
        m_detectedAlertEffect.PrepareForWaveAlerts();

        int slotCount = m_detectedAlertEffect.SlotCount;
        List<int> validSlotIndices = new List<int>(slotCount);
        List<Vector3> slotWorldPositions = new List<Vector3>(slotCount);
        for (int i = 0; i < slotCount; i++)
        {
            if (m_detectedAlertEffect.TryGetSlotWorldPosition(i, out Vector3 worldPos))
            {
                validSlotIndices.Add(i);
                slotWorldPositions.Add(worldPos);
            }
        }

        int groupCount = validSlotIndices.Count;
        if (groupCount == 0)
        {
            for (int i = 0; i < m_spawnedGhosts.Count; i++)
            {
                if (m_spawnedGhosts[i] != null)
                {
                    m_spawnedGhosts[i].SetTurnToPlayerFlag(true);
                }
            }
            yield break;
        }

        // カメラ基準の2D画面投影面（右・上）で、各オバケを最も近いびっくりマークのグループへ割り当てる
        Transform camTransform = Camera.main != null ? Camera.main.transform : null;
        Vector3 viewRight = camTransform != null ? camTransform.right : Vector3.right;
        Vector3 viewUp = camTransform != null ? camTransform.up : Vector3.up;

        Vector2[] slotProjected = new Vector2[groupCount];
        List<SwarmGhost>[] groups = new List<SwarmGhost>[groupCount];
        for (int g = 0; g < groupCount; g++)
        {
            Vector3 p = slotWorldPositions[g];
            slotProjected[g] = new Vector2(Vector3.Dot(p, viewRight), Vector3.Dot(p, viewUp));
            groups[g] = new List<SwarmGhost>();
        }

        for (int i = 0; i < m_spawnedGhosts.Count; i++)
        {
            SwarmGhost ghost = m_spawnedGhosts[i];
            if (ghost == null)
            {
                continue;
            }

            Vector3 gp = ghost.transform.position;
            Vector2 ghostProjected = new Vector2(Vector3.Dot(gp, viewRight), Vector3.Dot(gp, viewUp));

            int nearestGroup = 0;
            float nearestSqrDist = float.MaxValue;
            for (int g = 0; g < groupCount; g++)
            {
                float sqrDist = (ghostProjected - slotProjected[g]).sqrMagnitude;
                if (sqrDist < nearestSqrDist)
                {
                    nearestSqrDist = sqrDist;
                    nearestGroup = g;
                }
            }

            groups[nearestGroup].Add(ghost);
        }

        // 各スロットの設定済みタイミング（m_initialDelay / m_staggerInterval 等）に達した瞬間に、
        // びっくりマーク表示と周辺オバケグループの振り向き開始を同時に実行する
        float[] targetDelays = new float[groupCount];
        bool[] triggeredFlags = new bool[groupCount];
        for (int g = 0; g < groupCount; g++)
        {
            targetDelays[g] = m_detectedAlertEffect.GetSlotDelaySeconds(validSlotIndices[g]);
        }

        int triggeredCount = 0;
        float waveElapsed = 0f;
        while (triggeredCount < groupCount)
        {
            for (int g = 0; g < groupCount; g++)
            {
                if (!triggeredFlags[g] && waveElapsed >= targetDelays[g])
                {
                    triggeredFlags[g] = true;
                    triggeredCount++;

                    m_detectedAlertEffect.PlaySingleSlotAlert(validSlotIndices[g]);
                    StartTurningGroup(groups[g]);
                }
            }

            if (triggeredCount < groupCount)
            {
                yield return null;
                waveElapsed += Time.deltaTime;
            }
        }

        // 念のため全生存個体の振り向きフラグを確実にONにする
        for (int i = 0; i < m_spawnedGhosts.Count; i++)
        {
            if (m_spawnedGhosts[i] != null)
            {
                m_spawnedGhosts[i].SetTurnToPlayerFlag(true);
            }
        }
    }

    private static void StartTurningGroup(List<SwarmGhost> group)
    {
        for (int i = 0; i < group.Count; i++)
        {
            if (group[i] != null)
            {
                group[i].SetTurnToPlayerFlag(true);
            }
        }
    }

    private void DefeatAllSwarmGhosts()
    {
        if (m_hasDefeatedSwarmFlag)
        {
            return;
        }

        m_hasDefeatedSwarmFlag = true;

        if (m_deathTextData != null && CountAliveGhosts() > 0)
        {
            EnemyDeathTextHub.RequestPlayText(GetCurrentSwarmCenterPosition() + m_deathTextOffset, m_deathTextData);
        }

        for (int i = 0; i < m_spawnedGhosts.Count; i++)
        {
            SwarmGhost ghost = m_spawnedGhosts[i];
            if (ghost != null)
            {
                ghost.Die();
            }
        }

        m_spawnedGhosts.Clear();
    }

    private void HandleFirstGhostReachedPlayer()
    {
        if (m_hasDealtChargeDamageFlag || PlayerController.Instance == null || m_chargeDamage <= 0)
        {
            return;
        }

        m_hasDealtChargeDamageFlag = true;
        byte damage = (byte)Mathf.Clamp(m_chargeDamage, 1, byte.MaxValue);
        PlayerController.Instance.TakeDamage(damage);
    }

    private bool IsChandelierTriggeredOrSwarmDefeated()
    {
        if (m_hasDefeatedSwarmFlag)
        {
            return true;
        }

        if (m_hasChandelierBrokenFlag)
        {
            return true;
        }

        if (m_chandelierBreakable != null && m_chandelierBreakable.IsBroken)
        {
            return true;
        }

        if (m_chandelierRigidbody != null && !m_chandelierRigidbody.isKinematic)
        {
            return true;
        }

        if (m_stateType == SWARM_STEALTH_STATE_TYPE.STEALTH_BATTLE &&
            m_hasEnabledChandelierTargetFlag &&
            m_chandelierTargetable != null &&
            !m_chandelierTargetable.IsTargetable())
        {
            return true;
        }

        return false;
    }

    private List<SwarmGhost> CollectValidPrefabs()
    {
        List<SwarmGhost> validList = new List<SwarmGhost>();
        if (m_swarmGhostPrefabs == null)
        {
            return validList;
        }

        for (int i = 0; i < m_swarmGhostPrefabs.Count; i++)
        {
            if (m_swarmGhostPrefabs[i] != null)
            {
                validList.Add(m_swarmGhostPrefabs[i]);
            }
        }

        return validList;
    }

    private int CountAliveGhosts()
    {
        int count = 0;
        for (int i = 0; i < m_spawnedGhosts.Count; i++)
        {
            if (m_spawnedGhosts[i] != null)
            {
                count++;
            }
        }

        return count;
    }

    private Vector3 ResolveSwarmCenterPosition()
    {
        if (m_swarmCenterAnchor != null)
        {
            return m_swarmCenterAnchor.position + m_swarmAnchorOffset;
        }

        if (m_chandelierTargetable != null)
        {
            Vector3 chPos = m_chandelierTargetable.transform.position;
            return new Vector3(chPos.x, 0.25f, chPos.z) + m_swarmAnchorOffset;
        }

        return transform.position + m_swarmAnchorOffset;
    }

    private float ResolveMaxSpawnWorldY(Vector3 center)
    {
        if (m_chandelierTargetable != null)
        {
            BoxCollider col = m_chandelierTargetable.GetComponent<BoxCollider>();
            if (col != null)
            {
                return col.bounds.min.y - 0.55f;
            }

            return m_chandelierTargetable.transform.position.y - 0.9f;
        }

        return center.y + 1.6f;
    }

    public Vector3 GetCurrentSwarmCenterPosition()
    {
        Vector3 sum = Vector3.zero;
        int count = 0;
        for (int i = 0; i < m_spawnedGhosts.Count; i++)
        {
            if (m_spawnedGhosts[i] != null)
            {
                sum += m_spawnedGhosts[i].transform.position;
                count++;
            }
        }

        return count > 0 ? sum / count : ResolveSwarmCenterPosition();
    }

    private void LookAtStealthChandelierView()
    {
        Vector3 lookPosition;
        if (m_stealthLookTarget != null)
        {
            lookPosition = m_stealthLookTarget.position;
        }
        else if (m_chandelierTargetable != null)
        {
            lookPosition = m_chandelierTargetable.transform.position + m_stealthLookTargetOffset;
        }
        else
        {
            lookPosition = GetCurrentSwarmCenterPosition() + Vector3.up * 1.2f;
        }

        SwitchBattleCameraToLookAt(lookPosition, m_stealthCameraLookDuration);
    }

    private void LookAtSwarmGhosts()
    {
        Vector3 lookPosition = GetCurrentSwarmCenterPosition() + m_detectedLookTargetOffset;
        SwitchBattleCameraToLookAt(lookPosition, m_detectedCameraLookDuration);
    }

    private void SwitchBattleCameraToLookAt(Vector3 worldPosition, float duration)
    {
        if (CameraManager.Instance == null)
        {
            return;
        }

        bool alreadyBattleCameraFlag = CameraManager.Instance.GetCurrentCamera().GetCameraName() == "BattleCamera";

        // 既に BattleCamera で同一の注視オブジェクトを見ている場合は、オブジェクト位置を滑らかに補間移動させる
        if (alreadyBattleCameraFlag && m_runtimeLookTargetObject != null && m_hasRegisteredLookTargetFlag)
        {
            StartLookTargetMove(worldPosition, duration);
            return;
        }

        StopLookTargetMove();

        if (m_runtimeLookTargetObject == null)
        {
            m_runtimeLookTargetObject = new GameObject($"{gameObject.name}_LookTarget");
        }

        m_runtimeLookTargetObject.transform.position = worldPosition;

        if (!alreadyBattleCameraFlag)
        {
            CameraManager.Instance.ResetCameraOrientation();
        }

        CameraManager.Instance.RegisterLookTarget(m_runtimeLookTargetObject);
        CameraManager.Instance.SetLookTarget(duration);
        m_hasRegisteredLookTargetFlag = true;

        if (!alreadyBattleCameraFlag)
        {
            CameraManager.Instance.SwitchCamera("BattleCamera");
        }
    }

    private void StartLookTargetMove(Vector3 targetWorldPosition, float duration)
    {
        StopLookTargetMove();

        if (m_runtimeLookTargetObject == null)
        {
            return;
        }

        if (duration <= 0f)
        {
            m_runtimeLookTargetObject.transform.position = targetWorldPosition;
            return;
        }

        m_lookTargetMoveCoroutine = StartCoroutine(MoveLookTargetRoutine(targetWorldPosition, duration));
    }

    private void StopLookTargetMove()
    {
        if (m_lookTargetMoveCoroutine != null)
        {
            StopCoroutine(m_lookTargetMoveCoroutine);
            m_lookTargetMoveCoroutine = null;
        }
    }

    private IEnumerator MoveLookTargetRoutine(Vector3 targetWorldPosition, float duration)
    {
        Vector3 startPosition = m_runtimeLookTargetObject.transform.position;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (m_runtimeLookTargetObject == null)
            {
                m_lookTargetMoveCoroutine = null;
                yield break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t < 0.5f
                ? 4f * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
            m_runtimeLookTargetObject.transform.position = Vector3.Lerp(startPosition, targetWorldPosition, eased);
            yield return null;
        }

        if (m_runtimeLookTargetObject != null)
        {
            m_runtimeLookTargetObject.transform.position = targetWorldPosition;
        }

        m_lookTargetMoveCoroutine = null;
    }

    private void BindChandelierBreakEvent()
    {
        if (m_chandelierBreakable == null || m_hasBoundChandelierBreakFlag)
        {
            return;
        }

        m_chandelierBreakable.OnBreak.AddListener(HandleChandelierBreak);
        m_hasBoundChandelierBreakFlag = true;
    }

    private void UnbindChandelierBreakEvent()
    {
        if (m_chandelierBreakable == null || !m_hasBoundChandelierBreakFlag)
        {
            return;
        }

        m_chandelierBreakable.OnBreak.RemoveListener(HandleChandelierBreak);
        m_hasBoundChandelierBreakFlag = false;
    }

    private void HandleChandelierBreak(Vector3 point, Vector3 normal, float strength)
    {
        m_hasChandelierBrokenFlag = true;
        DefeatAllSwarmGhosts();
    }

    private void CaptureCartAndSavedSpeed(HitData hitData)
    {
        CartController cart = hitData != null ? hitData.GetHitObjectComponent<CartController>() : null;
        if (cart == null)
        {
            cart = m_activeCart;
        }

        if (cart == null)
        {
            return;
        }

        m_activeCart = cart;
        if (m_hasSavedCartSpeedFlag)
        {
            return;
        }

        float currentSpeed = cart.Speed;
        // 既存シーンで GimmickSplineStop.StopHit が先行実行されていた場合は進入前速度を復元して取得する
        if (Mathf.Abs(currentSpeed) <= 0.0001f && m_stealthStop != null)
        {
            m_stealthStop.Move();
            currentSpeed = cart.Speed;
        }

        if (Mathf.Abs(currentSpeed) <= 0.0001f)
        {
            currentSpeed = cart.BaseSpeed;
        }

        m_savedCartSpeed = currentSpeed;
        m_hasSavedCartSpeedFlag = true;
    }

    private void ConfigureStealthMovementStart(HitData hitData)
    {
        m_reachedDetectedColliderFlag = false;

        float totalDuration = GetTotalStealthDuration();
        bool canContinuousMoveFlag = m_moveDuringStealthFlag
            && HasValidTimeLimitFlag()
            && totalDuration > 0f
            && m_detectedStop != null
            && m_activeCart != null;

        if (!canContinuousMoveFlag)
        {
            m_stealthMovingActiveFlag = false;
            if (m_activeCart != null)
            {
                StopCartImmediately();
            }
            else if (m_stealthStop != null && hitData != null)
            {
                m_stealthStop.StopHit(hitData);
            }
            return;
        }

        m_stealthMovingActiveFlag = true;
        m_detectedTargetSplineOffset = ComputeDetectedTargetSplineOffset(m_activeCart);
        m_stealthRemainingTime = totalDuration;
        UpdateStealthCartSpeed(m_stealthRemainingTime);
    }

    private bool HasValidTimeLimitFlag()
    {
        return m_battleData != null && m_battleData.HasTimeLimit && m_battleData.BattleTime > 0f;
    }

    private float GetTotalStealthDuration()
    {
        float battleTime = m_battleData != null ? Mathf.Max(0f, m_battleData.BattleTime) : 0f;
        return Mathf.Max(0f, m_targetAppearDelay) + battleTime;
    }

    private float ComputeDetectedTargetSplineOffset(CartController cart)
    {
        float targetOffset = m_detectedStop.GimmickPoint;
        float hitMargin = 0f;

        SphereCollider detectedSphere = m_detectedStop.GetComponent<SphereCollider>();
        if (detectedSphere != null)
        {
            Vector3 lossyScale = m_detectedStop.transform.lossyScale;
            float maxScale = Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Max(Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z)));
            hitMargin += detectedSphere.radius * maxScale;
        }

        BoxCollider cartBox = cart.GetComponent<BoxCollider>();
        if (cartBox != null)
        {
            hitMargin += cartBox.size.z * 0.5f * Mathf.Abs(cart.transform.lossyScale.z);
        }

        float adjustedOffset = targetOffset - hitMargin;
        return adjustedOffset > cart.SplineOffset ? adjustedOffset : targetOffset;
    }

    private void UpdateStealthCartSpeed(float remainingTime)
    {
        if (!m_stealthMovingActiveFlag || m_activeCart == null || m_reachedDetectedColliderFlag)
        {
            return;
        }

        float remainingDistance = m_detectedTargetSplineOffset - m_activeCart.SplineOffset;
        if (remainingDistance <= 0f)
        {
            m_activeCart.SetSpeed(0f);
            return;
        }

        float safeTime = Mathf.Max(remainingTime, Time.deltaTime, 0.0001f);
        float desiredSpeed = remainingDistance / safeTime;
        float maxSpeed = Mathf.Max(Mathf.Abs(m_savedCartSpeed), 1f);
        m_activeCart.SetSpeed(Mathf.Clamp(desiredSpeed, 0f, maxSpeed));
    }

    private void StopCartImmediately()
    {
        if (m_activeCart != null)
        {
            m_activeCart.SetSpeed(0f);
        }
    }

    private void RestoreSavedCartSpeed()
    {
        m_stealthMovingActiveFlag = false;

        if (m_activeCart != null && m_hasSavedCartSpeedFlag)
        {
            m_activeCart.SetSpeed(m_savedCartSpeed);
            return;
        }

        m_stealthStop?.Move();
        m_detectedStop?.Move();
    }
}
