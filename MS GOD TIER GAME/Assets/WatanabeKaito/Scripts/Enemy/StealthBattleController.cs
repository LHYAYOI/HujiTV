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
    [Tooltip("チェックを外すと変更前のスプライン上を進行方向を向いて移動（既定）。チェック時のみ左右サイン波フヨフヨを使用")]
    [SerializeField] private bool m_useSineHoverOverrideFlag = false;

    [Tooltip("ステルス中のスプライン移動速度（通常Prefabは1.0）")]
    [SerializeField, Min(0f)] private float m_stealthSplineMoveSpeed = 0.5f;

    [Tooltip("スプラインの進む方向（+1 / -1）をオバケごとにランダムにするか")]
    [SerializeField] private bool m_randomizeSplineDirectionFlag = true;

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
    [Tooltip("残存オバケ同士の投擲開始の微小時間差（秒）")]
    [SerializeField, Min(0f)] private float m_retaliationStaggerSeconds = 0.15f;

    [Tooltip("投擲後からドロン消滅開始までの短い余韻（秒）")]
    [SerializeField, Min(0f)] private float m_retaliationPostThrowDelay = 0.35f;

    [Tooltip("反撃完了待機の安全タイムアウト（秒）")]
    [SerializeField, Min(1f)] private float m_retaliationSafetyTimeout = 12.0f;

    [Header("カメラ注視・正面復帰設定")]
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
    [SerializeField] private UnityEvent m_onEncounterCompleted;

    private readonly List<MiniGhostEnemy> m_ghosts = new List<MiniGhostEnemy>();
    private readonly List<Vector3> m_lastPositions = new List<Vector3>();

    private STEALTH_BATTLE_STATE_TYPE m_stateType = STEALTH_BATTLE_STATE_TYPE.NONE;
    private Coroutine m_activeCoroutine;
    private Coroutine m_cameraResetCoroutine;
    private Coroutine m_vignetteCoroutine;
    private Coroutine m_zoomCoroutine;
    private CinemachineCamera m_zoomedCamera;
    private float m_zoomBaseFov;
    private bool m_hasZoomedCameraFlag;
    private bool m_allSpawnedFlag;
    private GameObject m_detectedLookTargetObject;
    private bool m_trackingDetectedLookTargetFlag;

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
        RestoreStealthCameraZoomImmediate();
        if (m_stealthEdgeFx != null)
        {
            m_stealthEdgeFx.GrungeWeight = 0f;
        }
    }

    private void OnDestroy()
    {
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
                    if (!m_useSineHoverOverrideFlag && miniGhost.GetTargetSpline() != null)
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
            m_stateType = STEALTH_BATTLE_STATE_TYPE.COMPLETED;
            if (m_returnToFpsCameraOnDefeatAllFlag)
            {
                ReturnCameraToFrontSmoothly();
            }

            m_stealthStop?.Move();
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

        float battleElapsed = 0f;
        while (m_ghosts.Count > 0)
        {
            yield return null;
            battleElapsed += Time.deltaTime;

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
        }
    }

    private void CompleteByAllDefeated(Vector3 lastDefeatPosition)
    {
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

        if (m_returnToFpsCameraOnDefeatAllFlag)
        {
            ReturnCameraToFrontSmoothly();
        }

        m_stealthStop?.Move();
        m_onEncounterCompleted?.Invoke();
    }

    private void BeginMoveToDetectedPosition()
    {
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
            ghost.TriggerDetectedThrowAndVanish(
                stagger,
                m_retaliationPostThrowDelay,
                () => remainingCount--);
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

        StopLookingAtSurvivingGhosts();

        m_detectedStop?.Move();
        m_onEncounterCompleted?.Invoke();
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
            m_zoomedCamera.Lens.FieldOfView = m_zoomBaseFov;
        }

        m_zoomedCamera = null;
        m_hasZoomedCameraFlag = false;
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
}
