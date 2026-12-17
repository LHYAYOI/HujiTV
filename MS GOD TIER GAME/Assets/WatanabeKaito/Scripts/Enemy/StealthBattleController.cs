//-----------------------------------------------
// StealthBattleController.cs
// 制作日：2026/12/06
// 概要：ステルス戦闘（黒ビネット・カメラズーム・一拍後照準・時間切れ前進バレ反撃）を制御する共通クラス
//-----------------------------------------------
using System;
using System.Collections;
using System.Collections.Generic;
using Hatake.ScreenFx;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;
using YasudaHaruto;

public enum STEALTH_BATTLE_STATE_TYPE // ステルス戦闘の状態タイプ
{
    NONE,                 // 未開始
    SPAWNED,              // スポーン済み・ステルス待機中
    STEALTH_BATTLE,       // ステルス停止・照準猶予中
    MOVING_TO_DETECTED,   // 時間切れ後にバレ位置へ移動中
    DETECTED_RETALIATION, // バレ停止・反撃と消滅中
    COMPLETED             // 完了済み
}

public enum STEALTH_WAIT_MODE_TYPE // ステルス未発見時の待機方式
{
    SPLINE_OR_HOVER,        // 既存：スプライン巡回または左右フヨフヨ
    FIXED_IDLE_LOOK_TARGET, // 固定位置で指定対象を見てアイドル待機（談笑など）
    CATCH_BALL_PAIR         // 2体が向かい合って投げアニメでキャッチボール待機
}

public class StealthBattleController : MonoBehaviour
{
    [Serializable]
    public class StealthGhostSpawnConfig // ステルス戦闘用のオバケ生成・待機設定
    {
        [Tooltip("EnemySpawnManager のスポーンID")]
        public int m_spawnId;

        [Tooltip("左右フヨフヨの基準位置（未設定時はスポーン位置を使用）")]
        public Transform m_hoverAnchor;

        [Tooltip("左右移動の片側幅（m）")]
        public float m_hoverHorizontalAmplitude = 0.45f;

        [Tooltip("左右移動の角速度（rad/s）")]
        public float m_hoverHorizontalSpeed = 1.6f;

        [Tooltip("上下揺れの片側幅（m）")]
        public float m_hoverVerticalAmplitude = 0.12f;

        [Tooltip("上下揺れの角速度（rad/s）")]
        public float m_hoverVerticalSpeed = 2.1f;

        [Tooltip("フヨフヨ位相オフセット（rad）")]
        public float m_hoverPhaseOffset = 0f;
    }

    [Header("参照マネージャー")]
    [SerializeField] private BattleData m_battleData;
    [SerializeField] private EnemySpawnManager m_enemyManager;
    [SerializeField] private ActiveEnemyManager m_activeEnemyManager;
    [SerializeField] private ScreenEdgeFx m_stealthEdgeFx;

    [Header("停止ギミック")]
    [SerializeField] private GimmickSplineStop m_stealthStop;
    [SerializeField] private GimmickSplineStop m_detectedStop;

    [Header("報酬ページ設定（任意）")]
    [SerializeField] private RoutePageRewards m_rewards;
    [SerializeField] private PageData m_rewardPage;

    [Header("移動モード設定")]
    [Tooltip("ステルス未発見時の待機挙動（既定: 既存スプライン/フヨフヨ）")]
    [SerializeField] private STEALTH_WAIT_MODE_TYPE m_waitModeType = STEALTH_WAIT_MODE_TYPE.SPLINE_OR_HOVER;

    [Tooltip("FIXED_IDLE_LOOK_TARGET 時にオバケが見続ける注視対象（額縁など）")]
    [SerializeField] private Transform m_idleLookTarget;

    [Tooltip("チェックを外すと変更前のスプライン上を進行方向を向いて移動（既定）。チェック時のみ左右サイン波フヨフヨを使用")]
    [SerializeField] private bool m_useSineHoverOverrideFlag = false;

    [Tooltip("ステルス中のスプライン移動速度（通常Prefabは1.0）")]
    [SerializeField, Min(0f)] private float m_stealthSplineMoveSpeed = 0.5f;

    [Tooltip("スプラインの進む方向（+1 / -1）をオバケごとにランダムにするか")]
    [SerializeField] private bool m_randomizeSplineDirectionFlag = true;

    [Header("キャッチボール待機設定（CATCH_BALL_PAIR時）")]
    [Tooltip("キャッチボールで投げ合う見た目用プレハブ（当たり判定と弾スクリプトは自動無効化）")]
    [SerializeField] private GameObject m_catchBallVisualPrefab;

    [Tooltip("キャッチボール用見た目オブジェクトのスケール倍率")]
    [SerializeField, Min(0.1f)] private float m_catchBallVisualScale = 1.35f;

    [Tooltip("1投ごとの間隔（秒・ghost_mini_throw_clip の長さに合わせて調整）")]
    [SerializeField, Min(0.2f)] private float m_catchBallThrowInterval = 2.4f;

    [Tooltip("投げアニメ開始からボールが手を離れるまでの遅延（秒・Animator未検出時のフォールバック用）")]
    [SerializeField, Min(0f)] private float m_catchBallReleaseDelay = 1.6f;

    [Tooltip("throwアニメーション内の実リリース正規化時刻（0〜1：ghost_mini_throw_clip の手振り切り頂点は約0.63）")]
    [SerializeField, Range(0.1f, 0.95f)] private float m_catchBallReleaseNormalizedTime = 0.63f;

    [Tooltip("投げたボールが相手に届くまでの飛行時間（秒）")]
    [SerializeField, Min(0.1f)] private float m_catchBallFlightDuration = 0.65f;

    [Tooltip("キャッチ着弾の何秒前に受け手の振りかぶり（tThrow）を先行開始するか（0で着弾同時）")]
    [SerializeField, Min(0f)] private float m_catchBallCatchAnticipation = 0.35f;

    [Tooltip("キャッチボールの放物線高さ（m）")]
    [SerializeField, Min(0f)] private float m_catchBallArcHeight = 0.65f;

    [Tooltip("キャッチボールで保持追従させる手ボーン名（未検出時は R_Hand → ThrowFirePoint へフォールバック）")]
    [SerializeField] private string m_catchBallHandBoneName = "R_Hand_End";

    [Tooltip("手ボーン追従時のローカル位置オフセット")]
    [SerializeField] private Vector3 m_catchBallHandLocalOffset = Vector3.zero;

    [Tooltip("発射位置未設定時の手元オフセット")]
    [SerializeField] private Vector3 m_catchBallFallbackHandOffset = new Vector3(0f, 0.85f, 0f);

    [Tooltip("キャッチボールでボールを投げる時に鳴らす SE ID")]
    [SerializeField] private string m_catchBallThrowSeId = "GhostCatchBallThrow_SE";

    [Tooltip("キャッチボールでボールをキャッチした時に鳴らす SE ID")]
    [SerializeField] private string m_catchBallCatchSeId = "GhostCatch_SE";

    [Tooltip("投擲リリース正規化時刻よりどれだけ前に投擲SEを先行再生するか（音声立ち上がり補正用）")]
    [SerializeField, Range(0f, 0.35f)] private float m_catchBallThrowSeLeadNormalizedTime = 0.12f;

    [Header("出現・待機設定")]
    [SerializeField] private List<StealthGhostSpawnConfig> m_spawnConfigs = new List<StealthGhostSpawnConfig>();

    [Header("ステルス黒ビネット演出")]
    [SerializeField] private Color m_stealthVignetteColor = Color.black;
    [SerializeField, Range(0f, 1f)] private float m_stealthVignetteWeight = 0.85f;
    [SerializeField, Min(0f)] private float m_stealthVignetteFadeInDuration = 0.35f;
    [SerializeField, Min(0f)] private float m_stealthVignetteFadeOutDuration = 0.3f;

    [Header("ステルス開始ズーム演出")]
    [Tooltip("ステルス開始時にカメラを少しズームインさせるか（ビネットと同時に再生）")]
    [SerializeField] private bool m_enableStealthZoomFlag = true;

    [Tooltip("ビネットのWeight増減をカメラのズームイン／アウト進行度と完全同期させるか")]
    [SerializeField] private bool m_syncVignetteWithZoomFlag = true;

    [Tooltip("ステルス開始時に縮小するFOV量（度）。大きいほど強くズームイン（例: 8で 60°→52°）")]
    [SerializeField, Range(0f, 30f)] private float m_stealthZoomFovReduction = 8.0f;

    [Tooltip("ズームインにかける時間（秒）")]
    [SerializeField, Min(0f)] private float m_stealthZoomInDuration = 0.35f;

    [Tooltip("ステルス終了時に元のFOVへ戻す時間（秒）")]
    [SerializeField, Min(0f)] private float m_stealthZoomOutDuration = 0.3f;

    [Header("照準設定（制限時間は BattleData を参照）")]
    [Tooltip("ワゴンからオバケが見えてから照準が出現するまでの待ち時間（秒）")]
    [SerializeField, Min(0f)] private float m_targetAppearDelay = 0.8f;

    [Header("時間切れ・バレ後の反撃設定")]
    [Tooltip("残存オバケ同士のびっくりマーク・びっくり音の時間差（秒）")]
    [SerializeField, Min(0f)] private float m_detectedAlertStaggerSeconds = 0.15f;

    [Tooltip("残存オバケ同士の投擲開始の微小時間差（秒）")]
    [SerializeField, Min(0f)] private float m_retaliationStaggerSeconds = 0.15f;

    [Tooltip("投擲後からドロン消滅開始までの短い余韻（秒）")]
    [SerializeField, Min(0f)] private float m_retaliationPostThrowDelay = 0.35f;

    [Tooltip("反撃完了待機の安全タイムアウト（秒）")]
    [SerializeField, Min(1f)] private float m_retaliationSafetyTimeout = 12.0f;

    [Header("カメラ注視・正面復帰設定")]
    [Tooltip("完了時のFPSカメラ復帰およびトロッコ再発進を外部演出（額縁逃走の見送り等）へ委譲するか")]
    [SerializeField] private bool m_deferResumeOnCompletedFlag = false;

    [Tooltip("制限時間内にオバケを全て倒したら、オバケの位置を見上げず滑らかにFPSカメラ（正面）へ戻すか")]
    [SerializeField] private bool m_returnToFpsCameraOnDefeatAllFlag = true;

    [Tooltip("時間切れでオバケに見つかる時、カメラを残存オバケの方向へ向けるか")]
    [SerializeField] private bool m_lookAtGhostsOnDetectedFlag = true;

    [Tooltip("見つかった後の投擲・ドロン消滅が終わったらFPSカメラ（正面）へ戻すか")]
    [SerializeField] private bool m_returnToFpsCameraAfterRetaliationFlag = true;

    [Tooltip("オバケ方向へカメラを向ける補間時間（秒）")]
    [SerializeField, Min(0f)] private float m_detectedCameraLookDuration = 2.0f;

    [Tooltip("残存オバケ中心への注視オフセット")]
    [SerializeField] private Vector3 m_detectedLookTargetOffset = Vector3.zero;

    [Header("イベントフック（「！」エフェクト差し込み用）")]
    [SerializeField] private UnityEvent m_onDetectedByGhosts;
    [SerializeField] private UnityEvent m_onAllDefeated;
    [SerializeField] private UnityEvent m_onEncounterCompleted;

    [Header("ステルス時計SE設定")]
    [Tooltip("ステルス制限時間中に繰り返し鳴らす時計音の SE ID")]
    [SerializeField] private string m_watchTickSeId = "Watch_SE";

    [Tooltip("ステルス時間切れの瞬間に鳴らす SE ID")]
    [SerializeField] private string m_timeUpSeId = "ClockTimeUp_SE";

    [Tooltip("ステルス開始直後の時計音の鳴動間隔（秒）")]
    [SerializeField, Min(0.05f)] private float m_watchStartInterval = 1.0f;

    [Tooltip("時間切れ直前の時計音の鳴動間隔（秒）")]
    [SerializeField, Min(0.05f)] private float m_watchEndInterval = 0.2f;

    [Tooltip("時間切れに近づくほど速くする加速カーブの指数（1=線形、値が大きいほど終盤に急加速）")]
    [SerializeField, Range(0.5f, 4.0f)] private float m_watchAccelerationPower = 1.8f;

    private readonly List<MiniGhostEnemy> m_ghosts = new List<MiniGhostEnemy>();
    private readonly List<Vector3> m_lastPositions = new List<Vector3>();

    private STEALTH_BATTLE_STATE_TYPE m_stateType = STEALTH_BATTLE_STATE_TYPE.NONE;
    private Coroutine m_activeCoroutine;
    private Coroutine m_cameraResetCoroutine;
    private Coroutine m_vignetteCoroutine;
    private Coroutine m_zoomCoroutine;
    private Coroutine m_catchBallCoroutine;
    private GameObject m_catchBallVisualInstance;
    private Vector3 m_catchBallWorldScale = Vector3.one;
    private readonly Dictionary<MiniGhostEnemy, Transform> m_catchBallHandCache = new Dictionary<MiniGhostEnemy, Transform>();
    private CinemachineCamera m_zoomedCamera;
    private float m_zoomBaseFov;
    private bool m_hasZoomedCameraFlag;
    private CinemachineCamera m_lastZoomedCamera;
    private float m_lastZoomBaseFov;
    private bool m_hasLastZoomBaseFovFlag;
    private bool m_allSpawnedFlag;
    private GameObject m_detectedLookTargetObject;
    private bool m_trackingDetectedLookTargetFlag;
    private bool m_watchTickActiveFlag;
    private bool m_watchFirstTickPendingFlag;
    private float m_watchTickTimer;
    private bool m_timeUpSePlayedFlag;

    public STEALTH_BATTLE_STATE_TYPE StateType => m_stateType;

    private void Awake()
    {
        if (m_stealthEdgeFx != null)
        {
            m_stealthEdgeFx.Grunge.color = m_stealthVignetteColor;
            m_stealthEdgeFx.GrungeWeight = 0f;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (m_stealthEdgeFx != null)
        {
            m_stealthEdgeFx.Grunge.color = m_stealthVignetteColor;
        }
    }
#endif

    private void OnDisable()
    {
        m_trackingDetectedLookTargetFlag = false;
        if (m_cameraResetCoroutine != null)
        {
            StopCoroutine(m_cameraResetCoroutine);
            m_cameraResetCoroutine = null;
        }
        if (m_vignetteCoroutine != null)
        {
            StopCoroutine(m_vignetteCoroutine);
            m_vignetteCoroutine = null;
        }
        if (m_zoomCoroutine != null)
        {
            StopCoroutine(m_zoomCoroutine);
            m_zoomCoroutine = null;
        }
        StopCatchBallRoutine();
        StopStealthWatchTick();
        RestoreStealthCameraZoomImmediate();
        if (m_stealthEdgeFx != null)
        {
            m_stealthEdgeFx.GrungeWeight = 0f;
        }
    }

    private void OnDestroy()
    {
        StopCatchBallRoutine();
        if (m_detectedLookTargetObject != null)
        {
            Destroy(m_detectedLookTargetObject);
            m_detectedLookTargetObject = null;
        }
    }

    private void Update()
    {
        if (m_trackingDetectedLookTargetFlag && m_detectedLookTargetObject != null)
        {
            if (TryGetSurvivingGhostsCenter(out Vector3 ghostsCenter))
            {
                m_detectedLookTargetObject.transform.position = Vector3.Lerp(
                    m_detectedLookTargetObject.transform.position,
                    ghostsCenter + m_detectedLookTargetOffset,
                    1f - Mathf.Exp(-10f * Time.deltaTime));
            }
        }
    }

    // 出現トリガー到達時（HitReceiverController.m_onHit 向け）
    public void OnSpawnTriggerHit(HitData hitData)
    {
        SpawnGhosts();
    }

    // オバケを出現させ、図2位置で左右フヨフヨ待機させる
    public void SpawnGhosts()
    {
        if (m_stateType != STEALTH_BATTLE_STATE_TYPE.NONE)
        {
            return;
        }

        if (m_enemyManager == null || m_activeEnemyManager == null)
        {
            Debug.LogWarning("[StealthBattleController] EnemySpawnManager / ActiveEnemyManager が未設定です。", this);
            return;
        }

        m_ghosts.Clear();
        m_lastPositions.Clear();

        List<EnemyBase> activeList = m_activeEnemyManager.GetActiveEnemies();
        Vector3 stealthViewOrigin = m_stealthStop != null ? m_stealthStop.transform.position : transform.position;

        foreach (StealthGhostSpawnConfig config in m_spawnConfigs)
        {
            int previousCount = activeList.Count;
            m_enemyManager.SpawnEnemy(config.m_spawnId);

            for (int i = previousCount; i < activeList.Count; i++)
            {
                if (activeList[i] is MiniGhostEnemy miniGhost)
                {
                    if (m_waitModeType == STEALTH_WAIT_MODE_TYPE.FIXED_IDLE_LOOK_TARGET)
                    {
                        Vector3 fixedPos = config.m_hoverAnchor != null
                            ? config.m_hoverAnchor.position
                            : miniGhost.transform.position;
                        Vector3 lookDir = m_idleLookTarget != null
                            ? m_idleLookTarget.position - fixedPos
                            : (config.m_hoverAnchor != null ? config.m_hoverAnchor.forward : transform.forward);
                        miniGhost.ConfigureStealthFixedIdle(fixedPos, lookDir);
                    }
                    else if (m_waitModeType == STEALTH_WAIT_MODE_TYPE.CATCH_BALL_PAIR)
                    {
                        Vector3 fixedPos = config.m_hoverAnchor != null
                            ? config.m_hoverAnchor.position
                            : miniGhost.transform.position;
                        Vector3 initialDir = config.m_hoverAnchor != null
                            ? config.m_hoverAnchor.forward
                            : transform.forward;
                        miniGhost.ConfigureStealthCatchBall(fixedPos, initialDir);
                    }
                    else if (!m_useSineHoverOverrideFlag && miniGhost.GetTargetSpline() != null)
                    {
                        float initialProgress = Mathf.Repeat(config.m_hoverPhaseOffset / (Mathf.PI * 2f), 1f);
                        miniGhost.ConfigureStealthSplinePatrol(
                            initialProgress,
                            m_stealthSplineMoveSpeed,
                            m_randomizeSplineDirectionFlag);
                    }
                    else
                    {
                        Vector3 hoverCenter = config.m_hoverAnchor != null
                            ? config.m_hoverAnchor.position
                            : miniGhost.transform.position;

                        Vector3 toGhostHorizontal = hoverCenter - stealthViewOrigin;
                        toGhostHorizontal.y = 0f;
                        if (toGhostHorizontal.sqrMagnitude <= 0.0001f)
                        {
                            toGhostHorizontal = transform.forward;
                            toGhostHorizontal.y = 0f;
                        }
                        toGhostHorizontal.Normalize();

                        // カメラ視線に対して水平な左右軸と、プレイヤーに気付いていない横向き基準方向
                        Vector3 hoverRightAxis = Vector3.Cross(Vector3.up, toGhostHorizontal).normalized;
                        if (hoverRightAxis.sqrMagnitude <= 0.0001f)
                        {
                            hoverRightAxis = Vector3.right;
                        }

                        Vector3 idleFacing = hoverRightAxis;
                        miniGhost.ConfigureStealthHover(
                            hoverCenter,
                            hoverRightAxis,
                            idleFacing,
                            config.m_hoverHorizontalAmplitude,
                            config.m_hoverHorizontalSpeed,
                            config.m_hoverVerticalAmplitude,
                            config.m_hoverVerticalSpeed,
                            config.m_hoverPhaseOffset);
                    }

                    m_ghosts.Add(miniGhost);
                    m_lastPositions.Add(miniGhost.transform.position);
                }
            }
        }

        m_allSpawnedFlag = m_ghosts.Count == m_spawnConfigs.Count;
        m_stateType = STEALTH_BATTLE_STATE_TYPE.SPAWNED;

        // CATCH_BALL_PAIR時は m_stateType=SPAWNED 確定後に向きを揃えてキャッチボール演出を開始する
        if (m_waitModeType == STEALTH_WAIT_MODE_TYPE.CATCH_BALL_PAIR && m_ghosts.Count >= 2)
        {
            OrientCatchBallPair();
            StartCatchBallRoutine();
        }
    }

    // 図2ステルス停止点到達時（HitReceiverController.m_onHit 向け）
    public void OnStealthStopReached(HitData hitData)
    {
        if (m_stateType == STEALTH_BATTLE_STATE_TYPE.NONE)
        {
            SpawnGhosts();
        }

        if (m_stateType != STEALTH_BATTLE_STATE_TYPE.SPAWNED)
        {
            return;
        }

        PruneDefeatedGhosts(out Vector3 _);
        if (m_ghosts.Count == 0)
        {
            StopCatchBallRoutine();
            m_stateType = STEALTH_BATTLE_STATE_TYPE.COMPLETED;
            if (!m_deferResumeOnCompletedFlag)
            {
                if (m_returnToFpsCameraOnDefeatAllFlag)
                {
                    ReturnCameraToFrontSmoothly();
                }

                m_stealthStop?.Move();
            }

            m_onAllDefeated?.Invoke();
            m_onEncounterCompleted?.Invoke();
            return;
        }

        m_stateType = STEALTH_BATTLE_STATE_TYPE.STEALTH_BATTLE;
        if (!StartStealthCameraZoomIn())
        {
            ShowStealthVignette();
        }

        if (m_activeCoroutine != null)
        {
            StopCoroutine(m_activeCoroutine);
        }

        m_activeCoroutine = StartCoroutine(StealthBattleRoutine());
    }

    // 図4 / vsゴースト×3図3 のバレ停止点到達時（HitReceiverController.m_onHit 向け）
    public void OnDetectedStopReached(HitData hitData)
    {
        // 制限時間内に全員倒していた場合はバレ停止点を通過する
        if (m_stateType != STEALTH_BATTLE_STATE_TYPE.MOVING_TO_DETECTED)
        {
            return;
        }

        PruneDefeatedGhosts(out Vector3 _);
        if (m_ghosts.Count == 0)
        {
            m_stateType = STEALTH_BATTLE_STATE_TYPE.COMPLETED;
            m_onEncounterCompleted?.Invoke();
            return;
        }

        m_stateType = STEALTH_BATTLE_STATE_TYPE.DETECTED_RETALIATION;

        // 反撃・消滅中に1体ずつ消えて注視中心が左右にブレないよう、停止時点の残存オバケ中心で固定する
        LockDetectedLookTargetPosition();

        if (m_detectedStop != null && hitData != null)
        {
            m_detectedStop.StopHit(hitData);
        }

        m_onDetectedByGhosts?.Invoke();

        if (m_activeCoroutine != null)
        {
            StopCoroutine(m_activeCoroutine);
        }

        m_activeCoroutine = StartCoroutine(DetectedRetaliationRoutine());
    }

    private IEnumerator StealthBattleRoutine()
    {
        // ワゴンからオバケが見えてから一拍置いて照準を出現させる
        float delayElapsed = 0f;
        while (delayElapsed < m_targetAppearDelay)
        {
            delayElapsed += Time.deltaTime;
            yield return null;
        }

        PruneDefeatedGhosts(out Vector3 lastDefeatPosition);
        if (m_ghosts.Count == 0)
        {
            CompleteByAllDefeated(lastDefeatPosition);
            yield break;
        }

        foreach (MiniGhostEnemy ghost in m_ghosts)
        {
            if (ghost != null)
            {
                ghost.SetStealthTargetable(true);
            }
        }

        bool initialHasTimeLimitFlag = m_battleData != null && m_battleData.HasTimeLimit;
        if (initialHasTimeLimitFlag)
        {
            BeginStealthWatchTick();
        }

        float battleElapsed = 0f;
        while (m_ghosts.Count > 0)
        {
            yield return null;
            float dt = Time.deltaTime;
            battleElapsed += dt;

            if (PruneDefeatedGhosts(out Vector3 latestDefeatPos))
            {
                lastDefeatPosition = latestDefeatPos;
            }

            if (m_ghosts.Count == 0)
            {
                CompleteByAllDefeated(lastDefeatPosition);
                yield break;
            }

            bool hasTimeLimitFlag = m_battleData != null && m_battleData.HasTimeLimit;
            if (hasTimeLimitFlag && battleElapsed >= m_battleData.BattleTime)
            {
                BeginMoveToDetectedPosition();
                yield break;
            }

            if (hasTimeLimitFlag)
            {
                UpdateStealthWatchTick(battleElapsed, m_battleData.BattleTime, dt);
            }
        }
    }

    private void CompleteByAllDefeated(Vector3 lastDefeatPosition)
    {
        StopCatchBallRoutine();
        StopStealthWatchTick();

        if (m_allSpawnedFlag && m_rewards != null && m_rewardPage != null)
        {
            m_rewards.Drop(m_rewardPage, lastDefeatPosition);
        }

        if (!StartStealthCameraZoomOut())
        {
            HideStealthVignette();
        }
        m_stateType = STEALTH_BATTLE_STATE_TYPE.COMPLETED;
        m_activeCoroutine = null;

        if (!m_deferResumeOnCompletedFlag)
        {
            if (m_returnToFpsCameraOnDefeatAllFlag)
            {
                ReturnCameraToFrontSmoothly();
            }

            m_stealthStop?.Move();
        }

        m_onAllDefeated?.Invoke();
        m_onEncounterCompleted?.Invoke();
    }

    private void BeginMoveToDetectedPosition()
    {
        StopCatchBallRoutine();
        PlayStealthTimeUpSe();

        // 時間切れ：照準と黒ビネットを消してワゴンをバレ位置まで進める
        foreach (MiniGhostEnemy ghost in m_ghosts)
        {
            if (ghost != null)
            {
                ghost.SetStealthTargetable(false);
            }
        }

        if (!StartStealthCameraZoomOut())
        {
            HideStealthVignette();
        }
        m_stateType = STEALTH_BATTLE_STATE_TYPE.MOVING_TO_DETECTED;
        m_activeCoroutine = null;

        if (m_lookAtGhostsOnDetectedFlag)
        {
            StartLookingAtSurvivingGhosts();
        }

        m_stealthStop?.Move();
    }

    private IEnumerator DetectedRetaliationRoutine()
    {
        List<MiniGhostEnemy> survivors = new List<MiniGhostEnemy>();
        foreach (MiniGhostEnemy ghost in m_ghosts)
        {
            if (ghost != null && !ghost.GetIsDying())
            {
                survivors.Add(ghost);
            }
        }

        int remainingCount = survivors.Count;
        for (int i = 0; i < survivors.Count; i++)
        {
            MiniGhostEnemy ghost = survivors[i];
            float stagger = i * m_retaliationStaggerSeconds;
            float alertDelay = i * m_detectedAlertStaggerSeconds;
            ghost.TriggerDetectedThrowAndVanish(
                stagger,
                m_retaliationPostThrowDelay,
                () => remainingCount--,
                alertDelay);
        }

        float waitElapsed = 0f;
        while (remainingCount > 0 && waitElapsed < m_retaliationSafetyTimeout)
        {
            waitElapsed += Time.deltaTime;
            yield return null;
        }

        // 念のためアクティブ管理に残っている残存オバケを解除する
        if (m_activeEnemyManager != null)
        {
            foreach (MiniGhostEnemy ghost in survivors)
            {
                if (ghost != null)
                {
                    m_activeEnemyManager.RemoveActiveEnemy(ghost);
                }
            }
        }

        m_ghosts.Clear();
        m_lastPositions.Clear();
        m_stateType = STEALTH_BATTLE_STATE_TYPE.COMPLETED;
        m_activeCoroutine = null;

        if (!m_deferResumeOnCompletedFlag)
        {
            StopLookingAtSurvivingGhosts();
            m_detectedStop?.Move();
        }
        else
        {
            m_trackingDetectedLookTargetFlag = false;
        }

        m_onEncounterCompleted?.Invoke();
    }

    // 外部演出（額縁逃走の見送り等）完了後にカメラ復帰とトロッコ再発進を実行する
    public void ResumeFromExternalEvent()
    {
        m_trackingDetectedLookTargetFlag = false;
        ReturnCameraToFrontSmoothly();
        m_stealthStop?.Move();
        m_detectedStop?.Move();
    }

    private bool PruneDefeatedGhosts(out Vector3 lastDefeatPosition)
    {
        bool removedAnyFlag = false;
        lastDefeatPosition = m_stealthStop != null ? m_stealthStop.transform.position : transform.position;
        List<EnemyBase> activeList = m_activeEnemyManager != null ? m_activeEnemyManager.GetActiveEnemies() : null;

        for (int i = m_ghosts.Count - 1; i >= 0; i--)
        {
            MiniGhostEnemy ghost = m_ghosts[i];
            if (ghost != null)
            {
                m_lastPositions[i] = ghost.transform.position;
            }

            bool aliveFlag = ghost != null && !ghost.GetIsDying() && (activeList == null || activeList.Contains(ghost));
            if (aliveFlag)
            {
                continue;
            }

            lastDefeatPosition = m_lastPositions[i];
            m_ghosts.RemoveAt(i);
            m_lastPositions.RemoveAt(i);
            removedAnyFlag = true;
        }

        return removedAnyFlag;
    }

    // 外部のステルス戦闘コントローラーからも共通利用するビネット＋ズーム開始処理
    public void BeginStealthPresentation()
    {
        if (!StartStealthCameraZoomIn())
        {
            ShowStealthVignette();
        }
    }

    // 外部のステルス戦闘コントローラーからも共通利用するビネット＋ズーム終了処理
    public void EndStealthPresentation()
    {
        if (!StartStealthCameraZoomOut())
        {
            HideStealthVignette();
        }
    }

    public void ShowStealthVignette()
    {
        if (m_stealthEdgeFx == null)
        {
            return;
        }

        m_stealthEdgeFx.Grunge.color = m_stealthVignetteColor;
        StartStealthVignetteFade(m_stealthVignetteWeight, m_stealthVignetteFadeInDuration);
    }

    public void HideStealthVignette()
    {
        if (m_stealthEdgeFx == null)
        {
            return;
        }

        StartStealthVignetteFade(0f, m_stealthVignetteFadeOutDuration);
    }

    private void StartStealthVignetteFade(float targetWeight, float duration)
    {
        if (m_vignetteCoroutine != null)
        {
            StopCoroutine(m_vignetteCoroutine);
            m_vignetteCoroutine = null;
        }

        if (duration <= 0f)
        {
            m_stealthEdgeFx.GrungeWeight = targetWeight;
            return;
        }

        m_vignetteCoroutine = StartCoroutine(StealthVignetteFadeRoutine(targetWeight, duration));
    }

    private IEnumerator StealthVignetteFadeRoutine(float targetWeight, float duration)
    {
        float startWeight = m_stealthEdgeFx.GrungeWeight;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (m_stealthEdgeFx == null)
            {
                m_vignetteCoroutine = null;
                yield break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            m_stealthEdgeFx.GrungeWeight = Mathf.Lerp(startWeight, targetWeight, eased);
            yield return null;
        }

        if (m_stealthEdgeFx != null)
        {
            m_stealthEdgeFx.GrungeWeight = targetWeight;
        }

        m_vignetteCoroutine = null;
    }

    private bool StartStealthCameraZoomIn()
    {
        if (!m_enableStealthZoomFlag || m_stealthZoomFovReduction <= 0f)
        {
            return false;
        }

        CinemachineCamera activeCamera = ResolveActiveStealthCamera();
        if (activeCamera == null)
        {
            return false;
        }

        if (!m_hasZoomedCameraFlag || m_zoomedCamera != activeCamera)
        {
            RestoreStealthCameraZoomImmediate();
            m_zoomedCamera = activeCamera;
            m_zoomBaseFov = activeCamera.Lens.FieldOfView;
            m_hasZoomedCameraFlag = true;
            m_lastZoomedCamera = activeCamera;
            m_lastZoomBaseFov = m_zoomBaseFov;
            m_hasLastZoomBaseFovFlag = true;
        }

        bool syncVignetteFlag = m_syncVignetteWithZoomFlag && m_stealthEdgeFx != null;
        if (syncVignetteFlag)
        {
            m_stealthEdgeFx.Grunge.color = m_stealthVignetteColor;
        }

        float targetFov = Mathf.Clamp(m_zoomBaseFov - m_stealthZoomFovReduction, 15f, 120f);
        StartStealthCameraZoomTransition(
            m_zoomedCamera,
            targetFov,
            m_stealthZoomInDuration,
            false,
            syncVignetteFlag,
            m_stealthVignetteWeight);

        return syncVignetteFlag;
    }

    private bool StartStealthCameraZoomOut()
    {
        if (!m_hasZoomedCameraFlag || m_zoomedCamera == null)
        {
            return false;
        }

        bool syncVignetteFlag = m_syncVignetteWithZoomFlag && m_stealthEdgeFx != null;
        StartStealthCameraZoomTransition(
            m_zoomedCamera,
            m_zoomBaseFov,
            m_stealthZoomOutDuration,
            true,
            syncVignetteFlag,
            0f);

        return syncVignetteFlag;
    }

    private void StartStealthCameraZoomTransition(
        CinemachineCamera targetCamera,
        float targetFov,
        float duration,
        bool clearTrackedCameraOnCompleteFlag,
        bool syncVignetteFlag,
        float targetVignetteWeight)
    {
        if (m_zoomCoroutine != null)
        {
            StopCoroutine(m_zoomCoroutine);
            m_zoomCoroutine = null;
        }

        // シャンデリア着弾等の外部 CameraZoom コルーチンがステルス終了後の FOV を上書きしないよう停止する
        StopExternalCameraZoom(targetCamera);

        if (syncVignetteFlag && m_vignetteCoroutine != null)
        {
            StopCoroutine(m_vignetteCoroutine);
            m_vignetteCoroutine = null;
        }

        if (duration <= 0f)
        {
            targetCamera.Lens.FieldOfView = targetFov;
            if (syncVignetteFlag && m_stealthEdgeFx != null)
            {
                m_stealthEdgeFx.GrungeWeight = targetVignetteWeight;
            }

            if (clearTrackedCameraOnCompleteFlag)
            {
                m_zoomedCamera = null;
                m_hasZoomedCameraFlag = false;
            }

            return;
        }

        m_zoomCoroutine = StartCoroutine(
            StealthZoomRoutine(
                targetCamera,
                targetFov,
                duration,
                clearTrackedCameraOnCompleteFlag,
                syncVignetteFlag,
                targetVignetteWeight));
    }

    private IEnumerator StealthZoomRoutine(
        CinemachineCamera targetCamera,
        float targetFov,
        float duration,
        bool clearTrackedCameraOnCompleteFlag,
        bool syncVignetteFlag,
        float targetVignetteWeight)
    {
        float startFov = targetCamera.Lens.FieldOfView;
        float startVignetteWeight = (syncVignetteFlag && m_stealthEdgeFx != null) ? m_stealthEdgeFx.GrungeWeight : 0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (targetCamera == null)
            {
                break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            targetCamera.Lens.FieldOfView = Mathf.Lerp(startFov, targetFov, eased);

            if (syncVignetteFlag && m_stealthEdgeFx != null)
            {
                m_stealthEdgeFx.GrungeWeight = Mathf.Lerp(startVignetteWeight, targetVignetteWeight, eased);
            }

            yield return null;
        }

        if (targetCamera != null)
        {
            if (clearTrackedCameraOnCompleteFlag)
            {
                StopExternalCameraZoom(targetCamera);
            }
            targetCamera.Lens.FieldOfView = targetFov;
        }

        if (syncVignetteFlag && m_stealthEdgeFx != null)
        {
            m_stealthEdgeFx.GrungeWeight = targetVignetteWeight;
        }

        if (clearTrackedCameraOnCompleteFlag)
        {
            m_zoomedCamera = null;
            m_hasZoomedCameraFlag = false;
        }

        m_zoomCoroutine = null;
    }

    private void RestoreStealthCameraZoomImmediate()
    {
        if (m_hasZoomedCameraFlag && m_zoomedCamera != null)
        {
            StopExternalCameraZoom(m_zoomedCamera);
            m_zoomedCamera.Lens.FieldOfView = m_zoomBaseFov;
        }

        m_zoomedCamera = null;
        m_hasZoomedCameraFlag = false;
    }

    private void StopExternalCameraZoom(CinemachineCamera targetCamera)
    {
        if (targetCamera == null)
        {
            return;
        }

        CameraZoom cameraZoom = targetCamera.GetComponent<CameraZoom>();
        if (cameraZoom == null)
        {
            return;
        }

        if (cameraZoom.isActiveAndEnabled)
        {
            cameraZoom.ChangeFOV(0f, targetCamera.Lens.FieldOfView);
        }
        else
        {
            cameraZoom.StopAllCoroutines();
        }
    }

    private CinemachineCamera ResolveActiveStealthCamera()
    {
        if (CameraManager.Instance == null)
        {
            return null;
        }

        CinemachineCamera currentCamera = CameraManager.Instance.GetCurrentCamera().GetCamera();
        if (currentCamera != null)
        {
            return currentCamera;
        }

        CinemachineCamera battleCamera = CameraManager.Instance.GetCameraByName("BattleCamera").GetCamera();
        CinemachineCamera fpsCamera = CameraManager.Instance.GetCameraByName("FPSCamera").GetCamera();

        if (battleCamera != null && (fpsCamera == null || battleCamera.Priority > fpsCamera.Priority))
        {
            return battleCamera;
        }

        return fpsCamera;
    }

    private void StartLookingAtSurvivingGhosts()
    {
        if (CameraManager.Instance == null)
        {
            return;
        }

        if (m_cameraResetCoroutine != null)
        {
            StopCoroutine(m_cameraResetCoroutine);
            m_cameraResetCoroutine = null;
        }

        if (!TryGetSurvivingGhostsCenter(out Vector3 ghostsCenter))
        {
            return;
        }

        if (m_detectedLookTargetObject == null)
        {
            m_detectedLookTargetObject = new GameObject($"{gameObject.name}_DetectedLookTarget");
        }

        m_detectedLookTargetObject.transform.position = ghostsCenter + m_detectedLookTargetOffset;

        bool alreadyBattleCameraFlag = CameraManager.Instance.GetCurrentCamera().GetCameraName() == "BattleCamera";
        if (!alreadyBattleCameraFlag)
        {
            // FPSCamera（正面）から滑らかにオバケ方向へ振り向かせるため正面起点に揃える
            CameraManager.Instance.ResetCameraOrientation();
        }

        CameraManager.Instance.RegisterLookTarget(m_detectedLookTargetObject);
        CameraManager.Instance.SetLookTarget(m_detectedCameraLookDuration);

        if (!alreadyBattleCameraFlag)
        {
            CameraManager.Instance.SwitchCamera("BattleCamera");
        }

        m_trackingDetectedLookTargetFlag = true;
    }

    private void LockDetectedLookTargetPosition()
    {
        if (m_detectedLookTargetObject != null && TryGetSurvivingGhostsCenter(out Vector3 ghostsCenter))
        {
            m_detectedLookTargetObject.transform.position = ghostsCenter + m_detectedLookTargetOffset;
        }

        m_trackingDetectedLookTargetFlag = false;
    }

    private void StopLookingAtSurvivingGhosts()
    {
        m_trackingDetectedLookTargetFlag = false;

        if (!m_returnToFpsCameraAfterRetaliationFlag)
        {
            return;
        }

        ReturnCameraToFrontSmoothly();
    }

    public void ReturnCameraToFrontSmoothly()
    {
        m_trackingDetectedLookTargetFlag = false;

        if (CameraManager.Instance == null)
        {
            return;
        }

        CameraManager.Instance.SwitchCamera("FPSCamera");

        if (m_cameraResetCoroutine != null)
        {
            StopCoroutine(m_cameraResetCoroutine);
        }

        // FPSCamera へのブレンド完了後に BattleCamera の古い LookAt（オバケ位置）を解除する
        m_cameraResetCoroutine = StartCoroutine(ResetBattleCameraAfterBlendRoutine());
    }

    private IEnumerator ResetBattleCameraAfterBlendRoutine()
    {
        // Priority 変更後に CinemachineBrain がブレンドを開始するまで待機（開始前の即リセットによる瞬間移動を防ぐ）
        float startWaitElapsed = 0f;
        const float MAX_START_WAIT_SECONDS = 0.25f;
        while (startWaitElapsed < MAX_START_WAIT_SECONDS)
        {
            if (CameraManager.Instance == null ||
                CameraManager.Instance.GetCurrentCamera().GetCameraName() == "BattleCamera")
            {
                m_cameraResetCoroutine = null;
                yield break;
            }

            if (CameraManager.Instance.IsCameraBlending())
            {
                break;
            }

            startWaitElapsed += Time.deltaTime;
            yield return null;
        }

        // FPSCamera へのブレンドが完全に終わるまで待機する
        float blendWaitElapsed = 0f;
        const float MAX_BLEND_WAIT_SECONDS = 3.5f;
        while (blendWaitElapsed < MAX_BLEND_WAIT_SECONDS)
        {
            if (CameraManager.Instance == null ||
                CameraManager.Instance.GetCurrentCamera().GetCameraName() == "BattleCamera")
            {
                // 次のバトルカメラへ既に切り替わっている場合はリセットしない
                m_cameraResetCoroutine = null;
                yield break;
            }

            if (!CameraManager.Instance.IsCameraBlending())
            {
                break;
            }

            blendWaitElapsed += Time.deltaTime;
            yield return null;
        }

        if (CameraManager.Instance != null &&
            CameraManager.Instance.GetCurrentCamera().GetCameraName() != "BattleCamera")
        {
            // 進行中の注視補間コルーチンも含めて解除し、BattleCamera を正面向きへリセットする
            CameraManager.Instance.RegisterLookTarget(null);
            CameraManager.Instance.SetLookTarget(0f);
            CameraManager.Instance.ResetCameraOrientation();

            // 念のため FPSCamera 復帰後にも BattleCamera の外部 CameraZoom を止め、基準 FOV へ戻す
            CinemachineCamera battleCamera = CameraManager.Instance.GetCameraByName("BattleCamera").GetCamera();
            if (battleCamera != null && m_hasLastZoomBaseFovFlag && m_lastZoomedCamera == battleCamera)
            {
                StopExternalCameraZoom(battleCamera);
                if (m_zoomCoroutine == null)
                {
                    battleCamera.Lens.FieldOfView = m_lastZoomBaseFov;
                }
            }
        }

        m_cameraResetCoroutine = null;
    }

    private bool TryGetSurvivingGhostsCenter(out Vector3 center)
    {
        Vector3 sum = Vector3.zero;
        int count = 0;

        foreach (MiniGhostEnemy ghost in m_ghosts)
        {
            if (ghost != null)
            {
                sum += ghost.transform.position;
                count++;
            }
        }

        if (count == 0)
        {
            center = Vector3.zero;
            return false;
        }

        center = sum / count;
        return true;
    }

    private void OrientCatchBallPair()
    {
        if (m_ghosts.Count < 2 || m_ghosts[0] == null || m_ghosts[1] == null)
        {
            return;
        }

        Vector3 posA = m_ghosts[0].transform.position;
        Vector3 posB = m_ghosts[1].transform.position;
        m_ghosts[0].ConfigureStealthCatchBall(posA, posB - posA);
        m_ghosts[1].ConfigureStealthCatchBall(posB, posA - posB);
    }

    private void StartCatchBallRoutine()
    {
        StopCatchBallRoutine();
        m_catchBallCoroutine = StartCoroutine(CatchBallRoutine());
    }

    private void StopCatchBallRoutine()
    {
        if (m_catchBallCoroutine != null)
        {
            StopCoroutine(m_catchBallCoroutine);
            m_catchBallCoroutine = null;
        }

        if (m_catchBallVisualInstance != null)
        {
            Destroy(m_catchBallVisualInstance);
            m_catchBallVisualInstance = null;
        }

        m_catchBallHandCache.Clear();
    }

    private GameObject EnsureCatchBallVisual(Vector3 initialPosition)
    {
        if (m_catchBallVisualInstance != null)
        {
            return m_catchBallVisualInstance;
        }

        if (m_catchBallVisualPrefab != null)
        {
            m_catchBallVisualInstance = Instantiate(m_catchBallVisualPrefab, initialPosition, Quaternion.identity);
            m_catchBallVisualInstance.transform.localScale *= m_catchBallVisualScale;
            m_catchBallWorldScale = m_catchBallVisualInstance.transform.localScale;
            foreach (Collider col in m_catchBallVisualInstance.GetComponentsInChildren<Collider>(true))
            {
                col.enabled = false;
            }
            foreach (Rigidbody rb in m_catchBallVisualInstance.GetComponentsInChildren<Rigidbody>(true))
            {
                rb.isKinematic = true;
                rb.detectCollisions = false;
            }
            foreach (MonoBehaviour mb in m_catchBallVisualInstance.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb != null)
                {
                    mb.enabled = false;
                }
            }
        }
        else
        {
            m_catchBallVisualInstance = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            m_catchBallVisualInstance.name = "CatchBallProp";
            m_catchBallVisualInstance.transform.position = initialPosition;
            m_catchBallVisualInstance.transform.localScale = Vector3.one * (0.25f * m_catchBallVisualScale);
            m_catchBallWorldScale = m_catchBallVisualInstance.transform.localScale;
            Collider sphereCol = m_catchBallVisualInstance.GetComponent<Collider>();
            if (sphereCol != null)
            {
                sphereCol.enabled = false;
            }
        }

        return m_catchBallVisualInstance;
    }

    private Transform ResolveCatchBallHandTransform(MiniGhostEnemy ghost)
    {
        if (ghost == null)
        {
            return null;
        }

        if (m_catchBallHandCache.TryGetValue(ghost, out Transform cached) && cached != null)
        {
            return cached;
        }

        Transform found = null;
        if (!string.IsNullOrEmpty(m_catchBallHandBoneName))
        {
            found = FindChildTransformByName(ghost.transform, m_catchBallHandBoneName);
        }

        if (found == null)
        {
            found = FindChildTransformByName(ghost.transform, "R_Hand");
        }

        if (found == null)
        {
            found = ghost.GetThrowFirePoint();
        }

        if (found != null)
        {
            m_catchBallHandCache[ghost] = found;
        }

        return found;
    }

    private static Transform FindChildTransformByName(Transform root, string targetName)
    {
        if (root == null || string.IsNullOrEmpty(targetName))
        {
            return null;
        }

        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == targetName)
            {
                return child;
            }
        }

        return null;
    }

    private Vector3 ResolveCatchBallHandPosition(MiniGhostEnemy ghost)
    {
        if (ghost == null)
        {
            return transform.position;
        }

        Transform hand = ResolveCatchBallHandTransform(ghost);
        if (hand != null)
        {
            return hand.TransformPoint(m_catchBallHandLocalOffset);
        }

        return ghost.transform.position + m_catchBallFallbackHandOffset;
    }

    private void AttachCatchBallToHand(GameObject ball, MiniGhostEnemy ghost)
    {
        if (ball == null || ghost == null)
        {
            return;
        }

        Transform hand = ResolveCatchBallHandTransform(ghost);
        ball.transform.SetParent(null, true);
        ball.transform.localScale = m_catchBallWorldScale;

        if (hand != null)
        {
            ball.transform.position = hand.TransformPoint(m_catchBallHandLocalOffset);
            ball.transform.rotation = hand.rotation;
            ball.transform.SetParent(hand, true);
        }
        else
        {
            ball.transform.position = ghost.transform.position + m_catchBallFallbackHandOffset;
        }
    }

    private void DetachCatchBallFromHand(GameObject ball)
    {
        if (ball == null)
        {
            return;
        }

        ball.transform.SetParent(null, true);
        ball.transform.localScale = m_catchBallWorldScale;
    }

    private IEnumerator CatchBallRoutine()
    {
        int throwerIndex = 0;
        bool throwerAlreadyTriggeredFlag = false;
        float throwerPreTriggerElapsed = 0f;

        while (m_ghosts.Count >= 2 &&
               (m_stateType == STEALTH_BATTLE_STATE_TYPE.SPAWNED || m_stateType == STEALTH_BATTLE_STATE_TYPE.STEALTH_BATTLE))
        {
            MiniGhostEnemy thrower = m_ghosts[throwerIndex];
            MiniGhostEnemy catcher = m_ghosts[1 - throwerIndex];

            if (thrower == null || catcher == null ||
                thrower.GetIsDying() || catcher.GetIsDying() ||
                thrower.StealthDetectedFlag || catcher.StealthDetectedFlag)
            {
                break;
            }

            GameObject ball = EnsureCatchBallVisual(ResolveCatchBallHandPosition(thrower));
            ball.SetActive(true);
            AttachCatchBallToHand(ball, thrower);

            // 初回のみここで振りかぶり開始（2投目以降はキャッチ直前に先行開始済み）
            if (!throwerAlreadyTriggeredFlag)
            {
                thrower.PlayStealthThrowAnimation();
                throwerPreTriggerElapsed = 0f;
                // CrossFadeInFixedTime が Animator へ反映されるのを1フレーム待ってから normalizedTime を監視する
                yield return null;
            }

            // Animator の throw ステート実進捗（normalizedTime）に直接同期してリリースする（累積ズレ 0）
            float safetyTimeout = Mathf.Max(m_catchBallReleaseDelay, 1.8f) + 1.5f;
            float releaseElapsed = throwerPreTriggerElapsed;
            bool enteredThrowStateFlag = false;
            bool throwSePlayedFlag = false;
            float throwSeTriggerNormTime = Mathf.Max(0f, m_catchBallReleaseNormalizedTime - m_catchBallThrowSeLeadNormalizedTime);

            while (releaseElapsed < safetyTimeout)
            {
                if (thrower == null || catcher == null ||
                    thrower.GetIsDying() || catcher.GetIsDying() ||
                    thrower.StealthDetectedFlag || catcher.StealthDetectedFlag)
                {
                    StopCatchBallRoutine();
                    yield break;
                }

                if (thrower.TryGetStealthThrowNormalizedTime(out float throwNormTime))
                {
                    enteredThrowStateFlag = true;
                    if (!throwSePlayedFlag && throwNormTime >= throwSeTriggerNormTime)
                    {
                        throwSePlayedFlag = true;
                        PlayCatchBallSe(m_catchBallThrowSeId, ResolveCatchBallHandPosition(thrower));
                    }

                    if (throwNormTime >= m_catchBallReleaseNormalizedTime)
                    {
                        break;
                    }
                }
                else if (enteredThrowStateFlag)
                {
                    // throw ステートを抜け切った場合は即リリースへ移行
                    break;
                }
                else if (releaseElapsed >= m_catchBallReleaseDelay)
                {
                    // Animator 未検出時のフォールバック
                    break;
                }

                releaseElapsed += Time.deltaTime;
                yield return null;
            }

            // リリース瞬間に手ボーンから切り離し、その時点の手座標から相手の手ボーンへ放物線飛行
            Vector3 startPos = ResolveCatchBallHandPosition(thrower);
            if (!throwSePlayedFlag)
            {
                PlayCatchBallSe(m_catchBallThrowSeId, startPos);
            }
            DetachCatchBallFromHand(ball);
            if (ball != null)
            {
                ball.transform.position = startPos;
            }

            Vector3 endPos = ResolveCatchBallHandPosition(catcher);
            float anticipation = Mathf.Clamp(
                m_catchBallCatchAnticipation,
                0f,
                m_catchBallFlightDuration);
            float preTriggerTime = Mathf.Max(0f, m_catchBallFlightDuration - anticipation);
            bool catcherPreTriggeredFlag = false;
            float catcherPreTriggerElapsed = 0f;

            float flightElapsed = 0f;
            while (flightElapsed < m_catchBallFlightDuration)
            {
                if (thrower == null || catcher == null ||
                    thrower.GetIsDying() || catcher.GetIsDying() ||
                    thrower.StealthDetectedFlag || catcher.StealthDetectedFlag)
                {
                    StopCatchBallRoutine();
                    yield break;
                }

                float dt = Time.deltaTime;
                flightElapsed += dt;

                // キャッチ着弾のタイミングでちょうど振りかぶり動作に入るよう受け手アニメを先行再生
                if (!catcherPreTriggeredFlag && flightElapsed >= preTriggerTime)
                {
                    catcher.PlayStealthThrowAnimation();
                    catcherPreTriggeredFlag = true;
                    catcherPreTriggerElapsed = 0f;
                }
                else if (catcherPreTriggeredFlag)
                {
                    catcherPreTriggerElapsed += dt;
                }

                float t = Mathf.Clamp01(flightElapsed / m_catchBallFlightDuration);
                endPos = ResolveCatchBallHandPosition(catcher);
                Vector3 pos = Vector3.Lerp(startPos, endPos, t);
                pos.y += Mathf.Sin(Mathf.PI * t) * m_catchBallArcHeight;

                if (ball != null)
                {
                    ball.transform.position = pos;
                    ball.transform.Rotate(Vector3.right * (360f * dt), Space.Self);
                }

                yield return null;
            }

            // 先行時間が0の場合は着弾と同時に受け手の振りかぶりを開始
            if (!catcherPreTriggeredFlag)
            {
                catcher.PlayStealthThrowAnimation();
                catcherPreTriggeredFlag = true;
                catcherPreTriggerElapsed = 0f;
                yield return null;
            }

            AttachCatchBallToHand(ball, catcher);
            PlayCatchBallSe(m_catchBallCatchSeId, ResolveCatchBallHandPosition(catcher));

            throwerIndex = 1 - throwerIndex;
            throwerAlreadyTriggeredFlag = catcherPreTriggeredFlag;
            throwerPreTriggerElapsed = catcherPreTriggerElapsed;
        }

        StopCatchBallRoutine();
    }

    // ステルス制限時間カウント開始時に時計音ループを開始する
    public void BeginStealthWatchTick()
    {
        m_watchTickActiveFlag = true;
        m_watchFirstTickPendingFlag = true;
        m_watchTickTimer = 0f;
        m_timeUpSePlayedFlag = false;
    }

    // ステルス制限時間の経過に応じて時計音を鳴らし、時間切れが近づくほど間隔を短くする
    public void UpdateStealthWatchTick(float elapsedSeconds, float totalDuration, float deltaTime)
    {
        if (!m_watchTickActiveFlag || totalDuration <= 0.001f)
        {
            return;
        }

        if (m_watchFirstTickPendingFlag)
        {
            m_watchFirstTickPendingFlag = false;
            m_watchTickTimer = 0f;
            PlayStealthSe(m_watchTickSeId);
            return;
        }

        float progress = Mathf.Clamp01(elapsedSeconds / totalDuration);
        float curvedProgress = Mathf.Pow(progress, m_watchAccelerationPower);
        float startInterval = Mathf.Max(0.05f, m_watchStartInterval);
        float endInterval = Mathf.Clamp(m_watchEndInterval, 0.05f, startInterval);
        float currentInterval = Mathf.Lerp(startInterval, endInterval, curvedProgress);

        m_watchTickTimer += deltaTime;
        if (m_watchTickTimer >= currentInterval)
        {
            m_watchTickTimer -= currentInterval;
            if (m_watchTickTimer > currentInterval)
            {
                m_watchTickTimer = 0f;
            }

            PlayStealthSe(m_watchTickSeId);
        }
    }

    // ステルス時計音を停止する
    public void StopStealthWatchTick()
    {
        m_watchTickActiveFlag = false;
        m_watchFirstTickPendingFlag = false;
        m_watchTickTimer = 0f;
    }

    // ステルス時間切れの瞬間に時計音を止めて時間切れSEを1回再生する
    public void PlayStealthTimeUpSe()
    {
        StopStealthWatchTick();
        if (m_timeUpSePlayedFlag)
        {
            return;
        }

        m_timeUpSePlayedFlag = true;
        PlayStealthSe(m_timeUpSeId);
    }

    private static void PlayStealthSe(string seId)
    {
        if (string.IsNullOrEmpty(seId) || AudioManager.Instance == null)
        {
            return;
        }

        AudioManager.Instance.PlaySE(seId);
    }

    private static void PlayCatchBallSe(string seId, Vector3 position)
    {
        if (string.IsNullOrEmpty(seId) || AudioManager.Instance == null)
        {
            return;
        }

        AudioManager.Instance.PlaySE(seId, position);
    }
}
