//-----------------------------------------------
// OyoguSwarmPatrolRoute.cs
// 制作日：2026/12/07
// 概要：SplineContainer の巡回経路に沿って OyoguSwarmGhostA〜E を等速ループ巡回させるコンポーネント
//-----------------------------------------------
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Splines;

[RequireComponent(typeof(SplineContainer))]
public class OyoguSwarmPatrolRoute : MonoBehaviour
{
    private const int DISTANCE_TABLE_SAMPLE_COUNT = 256;
    private const int GIZMO_SAMPLE_COUNT = 96;
    private const int GIZMO_ARROW_COUNT = 4;

    private static readonly int g_visibilityPropertyId = Shader.PropertyToID("_Visibility");
    private static readonly int g_outlineWidthPropertyId = Shader.PropertyToID("_OutlineWidth");
    private static readonly int g_emissionColorPropertyId = Shader.PropertyToID("_EmissionColor");

    private class PatrolGhostEntry
    {
        public OyoguSwarmGhost Ghost;
        public float CurrentDistance;
        public float Speed;
        public float LateralOffset;
        public float VerticalOffset;
        public float BobPhase;
        public float RollAngle;
        public float SpeedRampElapsed;
        public float SpeedRampDuration;
    }

    [Header("巡回経路")]
    [Tooltip("巡回に使用する SplineContainer（未設定時は同一 GameObject から自動取得）")]
    [SerializeField] private SplineContainer m_patrolSpline;

    [Header("出現させるオバケ設定（OyoguSwarmGhostA〜E）")]
    [SerializeField] private List<OyoguSwarmGhost> m_ghostPrefabs = new List<OyoguSwarmGhost>();

    [Tooltip("この巡回経路に出現させるオバケの数")]
    [SerializeField, Min(0)] private int m_ghostCount = 12;

    [Header("移動速度・方向設定")]
    [Tooltip("この巡回経路の基本移動速度（m/s）")]
    [SerializeField, Min(0.1f)] private float m_moveSpeed = 3.5f;

    [Tooltip("個体ごとの移動速度のランダム揺らぎ（±m/s。0で全員同一速度）")]
    [SerializeField, Min(0f)] private float m_speedJitter = 0.0f;

    [Tooltip("進行方向を反転するか")]
    [SerializeField] private bool m_reverseDirectionFlag = false;

    [Tooltip("進行方向への旋回追従速度（度/秒）")]
    [SerializeField, Min(30f)] private float m_turnFollowSpeed = 360f;

    [Tooltip("モデルの向き補正（オイラー角）")]
    [SerializeField] private Vector3 m_rotationOffset = Vector3.zero;

    [Header("並び方・泳ぎのばらつき設定")]
    [Tooltip("等間隔配置に対する前後距離のランダム揺らぎ（±m）")]
    [SerializeField, Min(0f)] private float m_positionSpacingJitter = 0.6f;

    [Tooltip("経路中心からの左右ばらつき幅（±m）")]
    [SerializeField, Min(0f)] private float m_lateralSpread = 0.45f;

    [Tooltip("経路中心からの上下ばらつき幅（±m）")]
    [SerializeField, Min(0f)] private float m_verticalSpread = 0.35f;

    [Tooltip("泳ぎの上下ふわふわ振幅（m）")]
    [SerializeField, Min(0f)] private float m_bobAmplitude = 0.16f;

    [Tooltip("泳ぎの上下ふわふわ周波数（Hz）")]
    [SerializeField, Min(0f)] private float m_bobFrequency = 0.7f;

    [Tooltip("泳ぎ時のZ軸傾き揺らぎ（±度）")]
    [SerializeField, Range(0f, 45f)] private float m_rollAngleMax = 12f;

    [Tooltip("個体スケールのランダム倍率（X=最小, Y=最大）")]
    [SerializeField] private Vector2 m_scaleRange = new Vector2(0.88f, 1.12f);

    [Header("開始タイミング・軽量化設定")]
    [Tooltip("Start() で自動出現して巡回を開始するか（OFF時は外部から StartPatrol() で開始）")]
    [SerializeField] private bool m_spawnOnStartFlag = true;

    [Tooltip("生成した巡回オバケのみ影の投影・受影をOFFにして負荷を軽減するか")]
    [SerializeField] private bool m_disableShadowsOnSpawnedGhostsFlag = true;

    [Header("背景向け視覚抑制設定（MaterialPropertyBlock）")]
    [Tooltip("ON にするとこの経路の巡回オバケの濃さ・アウトライン・目の発光を控えめにする（元マテリアル未変更）")]
    [SerializeField] private bool m_enableVisualSubtletyFlag = false;

    [Tooltip("ToonMaster の _Visibility に掛ける倍率（本体・リム・ハローの濃さ）")]
    [SerializeField, Range(0f, 1f)] private float m_ghostVisibilityMultiplier = 0.48f;

    [Tooltip("ToonMaster の _OutlineWidth に掛ける倍率（半透明時の黒枠浮きを防止）")]
    [SerializeField, Range(0f, 1f)] private float m_ghostOutlineWidthMultiplier = 0.25f;

    [Tooltip("目（URP/Lit）の _EmissionColor に掛ける倍率（暗所での目の光り過ぎを抑制）")]
    [SerializeField, Range(0f, 1f)] private float m_eyeEmissionMultiplier = 0.25f;

    [Header("退散演出設定（DisperseAndStopPatrol）")]
    [Tooltip("ON にすると退散トリガー（DisperseAndStopPatrol）が呼ばれても退散せず巡回を継続する")]
    [SerializeField] private bool m_preventDisperseFlag = false;

    [Tooltip("退散して消滅するまでの所要時間（秒）")]
    [SerializeField, Min(0.1f)] private float m_disperseDuration = 1.25f;

    [Tooltip("退散時に上（天井側）へ逃げる高さ（m）")]
    [SerializeField, Min(0f)] private float m_disperseRiseHeight = 2.8f;

    [Tooltip("退散時に左右の壁側へ広がる距離（m）")]
    [SerializeField, Min(0f)] private float m_disperseSideSpread = 4.2f;

    [Tooltip("退散時に奥（-Z方向）へ少し引く距離（m）")]
    [SerializeField, Min(0f)] private float m_disperseBackOffset = 1.5f;

    [Header("壁すり抜けパーティクル連携")]
    [Tooltip("未設定時は親階層から OyoguSwarmWallPassEffect を自動取得")]
    [SerializeField] private OyoguSwarmWallPassEffect m_wallPassEffect;

    [Header("Scene View ギズモ表示")]
    [SerializeField] private bool m_drawGizmosFlag = true;
    [SerializeField] private Color m_gizmoColor = new Color(1.0f, 0.12f, 0.12f, 0.95f);

    private readonly List<PatrolGhostEntry> m_entries = new List<PatrolGhostEntry>();
    private Vector3[] m_samplePositions;
    private float[] m_distanceTable;
    private float m_totalLength = 0f;
    private bool m_hasDistanceTableFlag = false;
    private bool m_isPatrollingFlag = false;
    private bool m_isDispersingFlag = false;
    private Coroutine m_disperseCoroutine;

    public int GhostCount => m_ghostCount;
    public float MoveSpeed => m_moveSpeed;
    public bool IsPatrollingFlag => m_isPatrollingFlag;
    public bool IsPrewarmCompletedFlag => m_entries.Count >= m_ghostCount;
    public bool PreventDisperseFlag => m_preventDisperseFlag;

    // 実行時に退散抑止フラグを切り替える
    public void SetPreventDisperseFlag(bool preventFlag)
    {
        m_preventDisperseFlag = preventFlag;
    }

    // 現在生成されている巡回オバケ一覧を引数リストへ追加する
    public void CollectSpawnedGhosts(List<OyoguSwarmGhost> results)
    {
        if (results == null)
        {
            return;
        }

        for (int i = 0; i < m_entries.Count; i++)
        {
            if (m_entries[i].Ghost != null)
            {
                results.Add(m_entries[i].Ghost);
            }
        }
    }

    private void Awake()
    {
        if (m_patrolSpline == null)
        {
            m_patrolSpline = GetComponent<SplineContainer>();
        }

        if (m_wallPassEffect == null)
        {
            m_wallPassEffect = GetComponentInParent<OyoguSwarmWallPassEffect>();
        }
    }

    private void Start()
    {
        if (m_spawnOnStartFlag)
        {
            StartPatrol();
        }
    }

    private void OnDestroy()
    {
        if (m_disperseCoroutine != null)
        {
            StopCoroutine(m_disperseCoroutine);
            m_disperseCoroutine = null;
        }

        ClearPatrolGhosts();
    }

    private void Update()
    {
        if (!m_isPatrollingFlag || m_patrolSpline == null || m_totalLength <= 0.001f)
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        float directionSign = m_reverseDirectionFlag ? -1f : 1f;
        float timeNow = Time.time;

        for (int i = m_entries.Count - 1; i >= 0; i--)
        {
            PatrolGhostEntry entry = m_entries[i];
            if (entry.Ghost == null)
            {
                m_entries.RemoveAt(i);
                continue;
            }

            if (!entry.Ghost.gameObject.activeSelf)
            {
                continue;
            }

            float speedMultiplier = 1f;
            if (entry.SpeedRampDuration > 0.001f && entry.SpeedRampElapsed < entry.SpeedRampDuration)
            {
                entry.SpeedRampElapsed += deltaTime;
                float rampT = Mathf.Clamp01(entry.SpeedRampElapsed / entry.SpeedRampDuration);
                // 序盤は煙の中心付近に留まり、拡大終盤から滑らかに巡回速度へ加速する（EaseInCubic）
                speedMultiplier = rampT * rampT * rampT;
            }

            entry.CurrentDistance = WrapDistance(entry.CurrentDistance + entry.Speed * speedMultiplier * directionSign * deltaTime);
            UpdateEntryTransform(entry, timeNow, deltaTime, false);
        }
    }

    // 指定体数ずつ非表示で事前生成する（完了したら true を返す）
    public bool PrewarmPatrolGhostsStep(int maxSpawnCount)
    {
        if (m_entries.Count >= m_ghostCount || m_ghostCount <= 0)
        {
            return true;
        }

        if (!EnsureDistanceTableReady())
        {
            return true;
        }

        int spawnLimit = Mathf.Max(1, maxSpawnCount);
        SpawnPatrolGhostsRange(spawnLimit, false);
        return m_entries.Count >= m_ghostCount;
    }

    // 時間差出現用に全個体を非表示のまま揃えて巡回待機状態にする
    public void PrepareStaggeredPatrol()
    {
        if (!EnsureDistanceTableReady())
        {
            return;
        }

        if (m_entries.Count < m_ghostCount && m_ghostCount > 0)
        {
            SpawnPatrolGhostsRange(m_ghostCount - m_entries.Count, false);
        }

        m_isPatrollingFlag = true;
    }

    // 指定した 1 体の巡回オバケだけを有効化して泳ぎを開始させる（speedRampDuration > 0 で煙の中心から加速して泳ぎ出す）
    public bool RevealPatrolGhost(OyoguSwarmGhost targetGhost, float speedRampDuration = 0f)
    {
        if (m_isDispersingFlag || targetGhost == null)
        {
            return false;
        }

        float timeNow = Time.time;
        for (int i = 0; i < m_entries.Count; i++)
        {
            PatrolGhostEntry entry = m_entries[i];
            if (entry.Ghost != targetGhost)
            {
                continue;
            }

            if (!targetGhost.gameObject.activeSelf)
            {
                targetGhost.gameObject.SetActive(true);
                RandomizeSwimAnimationPhase(targetGhost.gameObject);
            }

            entry.SpeedRampElapsed = 0f;
            entry.SpeedRampDuration = Mathf.Max(0f, speedRampDuration);

            UpdateEntryTransform(entry, timeNow, 0f, true);
            m_isPatrollingFlag = true;
            return true;
        }

        return false;
    }

    // 巡回を開始する（未生成分があれば補完し、非表示の事前生成個体を一斉表示する）
    public void StartPatrol()
    {
        if (m_isDispersingFlag)
        {
            return;
        }

        if (!EnsureDistanceTableReady())
        {
            return;
        }

        if (m_entries.Count < m_ghostCount && m_ghostCount > 0)
        {
            SpawnPatrolGhostsRange(m_ghostCount - m_entries.Count, true);
        }

        float timeNow = Time.time;
        for (int i = 0; i < m_entries.Count; i++)
        {
            PatrolGhostEntry entry = m_entries[i];
            if (entry.Ghost == null)
            {
                continue;
            }

            if (!entry.Ghost.gameObject.activeSelf)
            {
                entry.Ghost.gameObject.SetActive(true);
                RandomizeSwimAnimationPhase(entry.Ghost.gameObject);
            }

            UpdateEntryTransform(entry, timeNow, 0f, true);
        }

        m_isPatrollingFlag = true;
    }

    private bool EnsureDistanceTableReady()
    {
        if (m_hasDistanceTableFlag && m_totalLength > 0.001f)
        {
            return true;
        }

        if (m_patrolSpline == null)
        {
            m_patrolSpline = GetComponent<SplineContainer>();
        }

        if (m_patrolSpline == null || m_patrolSpline.Spline == null || m_patrolSpline.Spline.Count < 2)
        {
            Debug.LogWarning("[OyoguSwarmPatrolRoute] 有効な SplineContainer が設定されていません。", this);
            return false;
        }

        RebuildDistanceTable();
        m_hasDistanceTableFlag = m_totalLength > 0.001f;
        return m_hasDistanceTableFlag;
    }

    // HitReceiverController 等の UnityEvent から巡回開始するための受け口
    public void StartPatrolOnHit(HitData hitData)
    {
        StartPatrol();
    }

    // HitReceiverController 等の UnityEvent から巡回オバケを退散・停止させるための受け口
    public void DisperseAndStopPatrolOnHit(HitData hitData)
    {
        DisperseAndStopPatrol();
    }

    // 巡回中のオバケを左右の壁・天井方向へ自然に散らして縮小消滅させ、このルートの巡回を終了する
    public void DisperseAndStopPatrol()
    {
        if (m_preventDisperseFlag || m_isDispersingFlag)
        {
            return;
        }

        m_isDispersingFlag = true;
        m_isPatrollingFlag = false;

        if (m_entries.Count == 0)
        {
            return;
        }

        if (m_disperseCoroutine != null)
        {
            StopCoroutine(m_disperseCoroutine);
        }

        m_disperseCoroutine = StartCoroutine(DisperseRoutine());
    }

    private IEnumerator DisperseRoutine()
    {
        List<OyoguSwarmGhost> activeGhosts = new List<OyoguSwarmGhost>(m_entries.Count);
        List<Vector3> startPositions = new List<Vector3>(m_entries.Count);
        List<Vector3> targetPositions = new List<Vector3>(m_entries.Count);
        List<Vector3> startScales = new List<Vector3>(m_entries.Count);

        float centerX = transform.position.x;

        for (int i = 0; i < m_entries.Count; i++)
        {
            OyoguSwarmGhost ghost = m_entries[i].Ghost;
            if (ghost == null)
            {
                continue;
            }

            if (!ghost.gameObject.activeSelf)
            {
                Destroy(ghost.gameObject);
                continue;
            }

            Vector3 startPos = ghost.transform.position;
            float sideSign = startPos.x < centerX ? -1f : 1f;
            float sideDist = m_disperseSideSpread * Random.Range(0.75f, 1.15f);
            float riseDist = m_disperseRiseHeight * Random.Range(0.75f, 1.15f);
            float backDist = m_disperseBackOffset * Random.Range(0.2f, 1.0f);

            Vector3 targetPos = startPos
                + Vector3.right * (sideSign * sideDist)
                + Vector3.up * riseDist
                + Vector3.back * backDist;

            activeGhosts.Add(ghost);
            startPositions.Add(startPos);
            targetPositions.Add(targetPos);
            startScales.Add(ghost.transform.localScale);
        }

        m_entries.Clear();

        float duration = Mathf.Max(0.1f, m_disperseDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float moveT = t * t; // EaseInQuad で巡回から滑らかに加速して逃げる

            float shrinkT = t >= 0.55f ? Mathf.Clamp01((t - 0.55f) / 0.45f) : 0f;
            float scaleMul = 1f - shrinkT * shrinkT;

            for (int i = 0; i < activeGhosts.Count; i++)
            {
                OyoguSwarmGhost ghost = activeGhosts[i];
                if (ghost == null)
                {
                    continue;
                }

                Vector3 prevPos = ghost.transform.position;
                Vector3 nextPos = Vector3.Lerp(startPositions[i], targetPositions[i], moveT);
                ghost.transform.position = nextPos;
                ghost.transform.localScale = startScales[i] * scaleMul;

                if (m_wallPassEffect != null)
                {
                    m_wallPassEffect.CheckWallPassAndSpawn(ghost.gameObject, prevPos, nextPos);
                }

                Vector3 moveDir = nextPos - prevPos;
                if (moveDir.sqrMagnitude > 0.00001f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(moveDir.normalized, Vector3.up)
                        * Quaternion.Euler(m_rotationOffset);
                    ghost.transform.rotation = Quaternion.RotateTowards(
                        ghost.transform.rotation,
                        lookRot,
                        m_turnFollowSpeed * Time.deltaTime);
                }
            }

            yield return null;
        }

        for (int i = 0; i < activeGhosts.Count; i++)
        {
            if (activeGhosts[i] != null)
            {
                Destroy(activeGhosts[i].gameObject);
            }
        }

        m_disperseCoroutine = null;
    }

    // 巡回を停止する（必要に応じて生成済み個体を削除）
    public void StopPatrol(bool clearGhostsFlag = false)
    {
        m_isPatrollingFlag = false;
        if (clearGhostsFlag)
        {
            ClearPatrolGhosts();
        }
    }

    // 巡回中のオバケをすべて削除する
    public void ClearPatrolGhosts()
    {
        for (int i = 0; i < m_entries.Count; i++)
        {
            if (m_entries[i].Ghost != null)
            {
                Destroy(m_entries[i].Ghost.gameObject);
            }
        }

        m_entries.Clear();
        m_isPatrollingFlag = false;
    }

    // 実行時にこの経路の移動速度を変更する
    public void SetMoveSpeed(float newSpeed)
    {
        m_moveSpeed = Mathf.Max(0.1f, newSpeed);
        for (int i = 0; i < m_entries.Count; i++)
        {
            m_entries[i].Speed = ResolveIndividualSpeed();
        }
    }

    // 実行時にこの経路のオバケ数を変更して再配置する
    public void SetGhostCount(int newCount)
    {
        m_ghostCount = Mathf.Max(0, newCount);
        if (m_isPatrollingFlag)
        {
            ClearPatrolGhosts();
            StartPatrol();
        }
    }

    private void SpawnPatrolGhostsRange(int maxCountToSpawn, bool activeOnSpawnFlag)
    {
        List<OyoguSwarmGhost> validPrefabs = CollectValidPrefabs();
        if (validPrefabs.Count == 0)
        {
            Debug.LogWarning("[OyoguSwarmPatrolRoute] OyoguSwarmGhost Prefab リストが空です。", this);
            return;
        }

        float baseStep = m_totalLength / Mathf.Max(1, m_ghostCount);
        float maxJitter = Mathf.Min(m_positionSpacingJitter, baseStep * 0.45f);
        float minScale = Mathf.Max(0.1f, Mathf.Min(m_scaleRange.x, m_scaleRange.y));
        float maxScale = Mathf.Max(minScale, Mathf.Max(m_scaleRange.x, m_scaleRange.y));
        float timeNow = Time.time;

        int startIndex = m_entries.Count;
        int endIndex = Mathf.Min(m_ghostCount, startIndex + Mathf.Max(0, maxCountToSpawn));

        for (int i = startIndex; i < endIndex; i++)
        {
            OyoguSwarmGhost prefab = validPrefabs[Random.Range(0, validPrefabs.Count)];
            OyoguSwarmGhost ghost = Instantiate(prefab, transform);

            float scaleMul = Random.Range(minScale, maxScale);
            ghost.transform.localScale *= scaleMul;

            if (m_disableShadowsOnSpawnedGhostsFlag)
            {
                DisableShadowsOnInstance(ghost.gameObject);
            }

            if (m_enableVisualSubtletyFlag)
            {
                ApplyVisualSubtletyOnInstance(ghost.gameObject);
            }

            if (activeOnSpawnFlag)
            {
                RandomizeSwimAnimationPhase(ghost.gameObject);
            }

            float jitter = maxJitter > 0f ? Random.Range(-maxJitter, maxJitter) : 0f;
            float startDistance = WrapDistance(baseStep * i + jitter);

            PatrolGhostEntry entry = new PatrolGhostEntry
            {
                Ghost = ghost,
                CurrentDistance = startDistance,
                Speed = ResolveIndividualSpeed(),
                LateralOffset = m_lateralSpread > 0f ? Random.Range(-m_lateralSpread, m_lateralSpread) : 0f,
                VerticalOffset = m_verticalSpread > 0f ? Random.Range(-m_verticalSpread, m_verticalSpread) : 0f,
                BobPhase = Random.Range(0f, Mathf.PI * 2f),
                RollAngle = m_rollAngleMax > 0f ? Random.Range(-m_rollAngleMax, m_rollAngleMax) : 0f
            };

            UpdateEntryTransform(entry, timeNow, 0f, true);

            if (!activeOnSpawnFlag)
            {
                ghost.gameObject.SetActive(false);
            }

            m_entries.Add(entry);
        }
    }

    private void UpdateEntryTransform(PatrolGhostEntry entry, float timeNow, float deltaTime, bool immediateRotationFlag)
    {
        float t = GetNormalizedTFromDistance(entry.CurrentDistance);
        Vector3 splinePosition = m_patrolSpline.EvaluatePosition(t);
        Vector3 tangent = m_patrolSpline.EvaluateTangent(t);

        if (m_reverseDirectionFlag)
        {
            tangent = -tangent;
        }

        Vector3 forward = tangent.sqrMagnitude > 0.0001f ? tangent.normalized : entry.Ghost.transform.forward;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        if (right.sqrMagnitude <= 0.0001f)
        {
            right = Vector3.right;
        }
        else
        {
            right.Normalize();
        }

        float bobY = m_bobAmplitude > 0f && m_bobFrequency > 0f
            ? Mathf.Sin(timeNow * m_bobFrequency * Mathf.PI * 2f + entry.BobPhase) * m_bobAmplitude
            : 0f;

        Vector3 targetPosition = splinePosition
            + right * entry.LateralOffset
            + Vector3.up * (entry.VerticalOffset + bobY);

        Vector3 previousPosition = entry.Ghost.transform.position;
        entry.Ghost.transform.position = targetPosition;

        if (!immediateRotationFlag && m_wallPassEffect != null && entry.Ghost.gameObject.activeSelf)
        {
            m_wallPassEffect.CheckWallPassAndSpawn(entry.Ghost.gameObject, previousPosition, targetPosition);
        }

        Quaternion lookRotation = Quaternion.LookRotation(forward, Vector3.up);
        Quaternion targetRotation = lookRotation
            * Quaternion.Euler(m_rotationOffset)
            * Quaternion.Euler(0f, 0f, entry.RollAngle);

        if (immediateRotationFlag || deltaTime <= 0f)
        {
            entry.Ghost.transform.rotation = targetRotation;
        }
        else
        {
            entry.Ghost.transform.rotation = Quaternion.RotateTowards(
                entry.Ghost.transform.rotation,
                targetRotation,
                m_turnFollowSpeed * deltaTime);
        }
    }

    private void RebuildDistanceTable()
    {
        m_samplePositions = new Vector3[DISTANCE_TABLE_SAMPLE_COUNT + 1];
        m_distanceTable = new float[DISTANCE_TABLE_SAMPLE_COUNT + 1];
        m_totalLength = 0f;

        for (int i = 0; i <= DISTANCE_TABLE_SAMPLE_COUNT; i++)
        {
            float t = i / (float)DISTANCE_TABLE_SAMPLE_COUNT;
            m_samplePositions[i] = m_patrolSpline.EvaluatePosition(t);

            if (i > 0)
            {
                m_totalLength += Vector3.Distance(m_samplePositions[i - 1], m_samplePositions[i]);
            }

            m_distanceTable[i] = m_totalLength;
        }
    }

    private float GetNormalizedTFromDistance(float distance)
    {
        if (m_distanceTable == null || m_totalLength <= 0.001f)
        {
            return 0f;
        }

        float clamped = Mathf.Clamp(distance, 0f, m_totalLength);
        int low = 0;
        int high = DISTANCE_TABLE_SAMPLE_COUNT;

        while (low < high)
        {
            int mid = (low + high) / 2;
            if (m_distanceTable[mid] < clamped)
            {
                low = mid + 1;
            }
            else
            {
                high = mid;
            }
        }

        int upperIndex = low;
        int lowerIndex = Mathf.Max(0, upperIndex - 1);
        float segmentLength = m_distanceTable[upperIndex] - m_distanceTable[lowerIndex];
        float ratio = segmentLength > 0.0001f
            ? (clamped - m_distanceTable[lowerIndex]) / segmentLength
            : 0f;

        float lowerT = lowerIndex / (float)DISTANCE_TABLE_SAMPLE_COUNT;
        float upperT = upperIndex / (float)DISTANCE_TABLE_SAMPLE_COUNT;
        return Mathf.Lerp(lowerT, upperT, ratio);
    }

    private float WrapDistance(float distance)
    {
        if (m_totalLength <= 0.001f)
        {
            return 0f;
        }

        float wrapped = distance % m_totalLength;
        if (wrapped < 0f)
        {
            wrapped += m_totalLength;
        }

        return wrapped;
    }

    private float ResolveIndividualSpeed()
    {
        float jitter = m_speedJitter > 0f ? Random.Range(-m_speedJitter, m_speedJitter) : 0f;
        return Mathf.Max(0.1f, m_moveSpeed + jitter);
    }

    private List<OyoguSwarmGhost> CollectValidPrefabs()
    {
        List<OyoguSwarmGhost> validList = new List<OyoguSwarmGhost>();
        if (m_ghostPrefabs == null)
        {
            return validList;
        }

        for (int i = 0; i < m_ghostPrefabs.Count; i++)
        {
            if (m_ghostPrefabs[i] != null)
            {
                validList.Add(m_ghostPrefabs[i]);
            }
        }

        return validList;
    }

    private static void DisableShadowsOnInstance(GameObject ghostObject)
    {
        Renderer[] renderers = ghostObject.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].shadowCastingMode = ShadowCastingMode.Off;
            renderers[i].receiveShadows = false;
        }
    }

    private void ApplyVisualSubtletyOnInstance(GameObject ghostObject)
    {
        Renderer[] renderers = ghostObject.GetComponentsInChildren<Renderer>(true);
        MaterialPropertyBlock propertyBlock = new MaterialPropertyBlock();

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer targetRenderer = renderers[i];
            if (targetRenderer == null)
            {
                continue;
            }

            Material[] sharedMaterials = targetRenderer.sharedMaterials;
            if (sharedMaterials == null || sharedMaterials.Length == 0)
            {
                continue;
            }

            for (int matIndex = 0; matIndex < sharedMaterials.Length; matIndex++)
            {
                Material mat = sharedMaterials[matIndex];
                if (mat == null)
                {
                    continue;
                }

                bool hasVisibilityFlag = mat.HasProperty(g_visibilityPropertyId);
                bool hasOutlineWidthFlag = mat.HasProperty(g_outlineWidthPropertyId);
                bool hasEmissionColorFlag = mat.HasProperty(g_emissionColorPropertyId);

                if (!hasVisibilityFlag && !hasOutlineWidthFlag && !hasEmissionColorFlag)
                {
                    continue;
                }

                propertyBlock.Clear();
                targetRenderer.GetPropertyBlock(propertyBlock, matIndex);

                if (hasVisibilityFlag)
                {
                    float baseVisibility = mat.GetFloat(g_visibilityPropertyId);
                    propertyBlock.SetFloat(g_visibilityPropertyId, baseVisibility * m_ghostVisibilityMultiplier);
                }

                if (hasOutlineWidthFlag)
                {
                    float baseOutlineWidth = mat.GetFloat(g_outlineWidthPropertyId);
                    propertyBlock.SetFloat(g_outlineWidthPropertyId, baseOutlineWidth * m_ghostOutlineWidthMultiplier);
                }

                if (hasEmissionColorFlag && !hasVisibilityFlag)
                {
                    // 目など ToonMaster 以外の URP/Lit 発光パーツの輝度を抑える
                    Color baseEmission = mat.GetColor(g_emissionColorPropertyId);
                    propertyBlock.SetColor(g_emissionColorPropertyId, baseEmission * m_eyeEmissionMultiplier);
                }

                targetRenderer.SetPropertyBlock(propertyBlock, matIndex);
            }
        }
    }

    private static void RandomizeSwimAnimationPhase(GameObject ghostObject)
    {
        Animator animator = ghostObject.GetComponent<Animator>();
        if (animator == null)
        {
            animator = ghostObject.GetComponentInChildren<Animator>();
        }

        if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            animator.Play(stateInfo.fullPathHash, 0, Random.value);
        }
    }

    private void OnDrawGizmos()
    {
        if (!m_drawGizmosFlag)
        {
            return;
        }

        SplineContainer spline = m_patrolSpline != null ? m_patrolSpline : GetComponent<SplineContainer>();
        if (spline == null || spline.Spline == null || spline.Spline.Count < 2)
        {
            return;
        }

        Gizmos.color = m_gizmoColor;

        Vector3 prevPoint = spline.EvaluatePosition(0f);
        for (int i = 1; i <= GIZMO_SAMPLE_COUNT; i++)
        {
            float t = i / (float)GIZMO_SAMPLE_COUNT;
            Vector3 currPoint = spline.EvaluatePosition(t);
            Gizmos.DrawLine(prevPoint, currPoint);
            prevPoint = currPoint;
        }

        // 進行方向が判別しやすいように矢印を描画
        for (int i = 0; i < GIZMO_ARROW_COUNT; i++)
        {
            float t = (i + 0.25f) / GIZMO_ARROW_COUNT;
            Vector3 pos = spline.EvaluatePosition(t);
            Vector3 tangent = spline.EvaluateTangent(t);
            if (m_reverseDirectionFlag)
            {
                tangent = -tangent;
            }

            if (tangent.sqrMagnitude <= 0.0001f)
            {
                continue;
            }

            Vector3 dir = tangent.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            if (side.sqrMagnitude <= 0.0001f)
            {
                side = Vector3.right;
            }
            else
            {
                side.Normalize();
            }

            const float ARROW_LENGTH = 1.2f;
            const float ARROW_HALF_WIDTH = 0.55f;
            Vector3 backPos = pos - dir * ARROW_LENGTH;
            Gizmos.DrawLine(pos, backPos + side * ARROW_HALF_WIDTH);
            Gizmos.DrawLine(pos, backPos - side * ARROW_HALF_WIDTH);
        }
    }
}
