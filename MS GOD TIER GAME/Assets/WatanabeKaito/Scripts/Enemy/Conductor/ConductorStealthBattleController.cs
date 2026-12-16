//-----------------------------------------------
// ConductorStealthBattleController.cs
// 制作日：2026/12/11
// 概要：VSオバケマエストロ＆群れオバケのステルス戦闘（常時指揮＆湧き→停止・ビネット・照準→火＆右閉めクリア／時間切れ前進3分岐反撃→通過時湧き停止）を制御するクラス
//-----------------------------------------------
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using YasudaHaruto;

public enum CONDUCTOR_STEALTH_STATE_TYPE // 指揮者オバケステルス戦闘の状態タイプ
{
    NONE,                 // 未開始
    SPAWNED,              // 出現済み・常時指揮＆湧き出し中
    STEALTH_BATTLE,       // 停止・黒ビネット＆ズーム・読み書きタイム中
    CLEARING,             // 両方達成・群れオバケ四方退散中
    MOVING_TO_DETECTED,   // 時間切れ後にバレ停止点へ前進中
    DETECTED_RETALIATION, // バレ停止・3分岐反撃演出中
    COMPLETED             // 完了済み
}

public class ConductorStealthBattleController : MonoBehaviour
{
    [Header("共通ステルス演出コントローラー（ビネット・ズーム・カメラ復帰）")]
    [SerializeField] private StealthBattleController m_stealthBattleController;

    [Header("参照マネージャー・データ")]
    [SerializeField] private BattleData m_battleData;
    [SerializeField] private EnemySpawnManager m_enemyManager;
    [SerializeField] private ActiveEnemyManager m_activeEnemyManager;

    [Tooltip("EnemySpawnManager 上の ConductorGhostManager スポーンID")]
    [SerializeField] private int m_conductorSpawnId = 5;

    [Header("停止ギミック")]
    [Tooltip("図2：十字路手前の読み書きタイム停止用 GimmickSplineStop")]
    [SerializeField] private GimmickSplineStop m_stealthStop;

    [Tooltip("時間切れ後に少し前進して停止するバレ演出用 GimmickSplineStop")]
    [SerializeField] private GimmickSplineStop m_detectedStop;

    [Header("ステルス中の継続移動設定")]
    [Tooltip("Stealth 到達時に停止せず、時間切れと同時刻に Detected 位置へ到達するよう移動し続けるか")]
    [SerializeField] private bool m_moveDuringStealthFlag = true;

    [Header("報酬ページ設定（任意）")]
    [SerializeField] private RoutePageRewards m_rewards;
    [SerializeField] private PageData m_rewardPage;

    [Header("カメラ注視・照準設定")]
    [Tooltip("停止時にカメラが注視する基準（未設定時は左右タンス中央を自動計算）")]
    [SerializeField] private Transform m_stealthLookTarget;

    [SerializeField] private Vector3 m_stealthLookTargetOffset = Vector3.zero;
    [SerializeField, Min(0f)] private float m_stealthCameraLookDuration = 1.0f;

    [Tooltip("停止してから照準を有効にするまでの待ち時間（秒）")]
    [SerializeField, Min(0f)] private float m_targetAppearDelay = 0.6f;

    [Header("時間切れ・びっくりマーク・左右廊下突撃設定")]
    [Tooltip("マエストロ頭上に出すびっくりマーク演出（DetectedAlertEffect）")]
    [SerializeField] private DetectedAlertEffect m_detectedAlertEffect;

    [Tooltip("びっくりマーク用 World Space Canvas（未設定時は自動検索せずそのまま再生）")]
    [SerializeField] private Transform m_alertCanvasTransform;

    [Tooltip("マエストロのみ残存時に左廊下の暗く見えない奥から突撃してくる出現位置")]
    [SerializeField] private Transform m_leftCorridorChargeAnchor;

    [Tooltip("マエストロのみ残存時に右廊下の暗く見えない奥から突撃してくる出現位置")]
    [SerializeField] private Transform m_rightCorridorChargeAnchor;

    [Tooltip("廊下アンカー未設定時のマエストロ基準オフセット（左右距離m）")]
    [SerializeField, Min(2f)] private float m_fallbackCorridorSideDistance = 10.0f;

    [Header("カメラ正面復帰設定")]
    [SerializeField] private bool m_returnToFpsCameraOnDefeatFlag = true;
    [SerializeField] private bool m_returnToFpsCameraAfterTimeoutFlag = true;

    [Header("終了時 Fog 遷移設定")]
    [Tooltip("戦闘終了時に Density を 0 へ遷移させる GimmickSplineFogSetter（任意）")]
    [SerializeField] private GimmickSplineFogSetter m_completionFogSetter;

    [Tooltip("Fog の Density 遷移にかける時間（秒）")]
    [SerializeField, Min(0f)] private float m_fogTransitionDuration = 2.0f;

    [Header("ステルス照準ビネット設定（SoftEdgePulse）")]
    [Tooltip("照準有効中に表示するソフトビネット用シェーダー（Swarm_StealthBattle と同一）")]
    [SerializeField] private Shader m_softEdgeVignetteShader;

    [Header("イベントフック")]
    [SerializeField] private UnityEvent m_onDetectedByMaestro;
    [SerializeField] private UnityEvent m_onCleared;
    [SerializeField] private UnityEvent m_onEncounterCompleted;

    private const float DETECTED_ARRIVAL_EPSILON = 0.05f;
    private const float DETECTED_EARLY_TRIGGER_TOLERANCE = 0.25f;

    private CONDUCTOR_STEALTH_STATE_TYPE m_stateType = CONDUCTOR_STEALTH_STATE_TYPE.NONE;
    private ConductorGhostManager m_conductorManager;
    private Coroutine m_activeCoroutine;
    private Coroutine m_lookTargetMoveCoroutine;
    private Coroutine m_fogTransitionCoroutine;
    private bool m_fogTransitionStartedFlag = false;
    private SoftEdgePulse m_softEdgeVignette;
    private bool m_softEdgeVignetteShowingFlag = false;
    private GameObject m_runtimeLookTargetObject;
    private bool m_hasRegisteredLookTargetFlag = false;
    private bool m_hasPassedThroughFlag = false;
    private CartController m_activeCart;
    private float m_savedCartSpeed = 0f;
    private bool m_hasSavedCartSpeedFlag = false;
    private bool m_stealthMovingActiveFlag = false;
    private float m_detectedTargetSplineOffset = 0f;
    private bool m_reachedDetectedColliderFlag = false;
    private float m_stealthRemainingTime = 0f;

    public CONDUCTOR_STEALTH_STATE_TYPE StateType => m_stateType;
    public ConductorGhostManager ConductorManager => m_conductorManager;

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
    }

    private void OnDisable()
    {
        if (m_activeCoroutine != null)
        {
            StopCoroutine(m_activeCoroutine);
            m_activeCoroutine = null;
        }

        StopLookTargetMove();
        StopCompletionFogTransition();
        HideSoftEdgeVignette();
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

        if (m_softEdgeVignette != null)
        {
            Destroy(m_softEdgeVignette.gameObject);
            m_softEdgeVignette = null;
        }
    }

    // 出現トリガー到達時（HitReceiverController.m_onHit 向け）
    public void OnSpawnTriggerHit(HitData hitData)
    {
        SpawnConductorEncounter();
    }

    // オバケマエストロ＆群れオバケを十字路へ出現させ、常時指揮＆湧き出しを開始する
    public void SpawnConductorEncounter()
    {
        if (m_stateType != CONDUCTOR_STEALTH_STATE_TYPE.NONE)
        {
            return;
        }

        if (m_enemyManager == null || m_activeEnemyManager == null)
        {
            Debug.LogWarning("[ConductorStealthBattleController] EnemySpawnManager / ActiveEnemyManager が未設定です。", this);
            return;
        }

        List<EnemyBase> activeList = m_activeEnemyManager.GetActiveEnemies();
        int previousCount = activeList != null ? activeList.Count : 0;

        m_enemyManager.SpawnEnemy(m_conductorSpawnId);

        if (activeList != null)
        {
            for (int i = activeList.Count - 1; i >= previousCount; i--)
            {
                if (activeList[i] is ConductorGhostManager spawnedManager)
                {
                    m_conductorManager = spawnedManager;
                    break;
                }
            }
        }

        if (m_conductorManager == null)
        {
            m_conductorManager = FindFirstObjectByType<ConductorGhostManager>();
        }

        if (m_conductorManager == null)
        {
            Debug.LogWarning("[ConductorStealthBattleController] ConductorGhostManager の取得に失敗しました。", this);
            return;
        }

        m_conductorManager.SetStealthControlMode(true);
        m_conductorManager.SetStealthTargetsEnabled(false);

        SyncAlertCanvasPosition();
        m_stateType = CONDUCTOR_STEALTH_STATE_TYPE.SPAWNED;
    }

    // 図2：ステルス停止点到達時（HitReceiverController.m_onHit 向け）
    public void OnStealthStopReached(HitData hitData)
    {
        if (m_stateType == CONDUCTOR_STEALTH_STATE_TYPE.NONE)
        {
            SpawnConductorEncounter();
        }

        if (m_stateType != CONDUCTOR_STEALTH_STATE_TYPE.SPAWNED)
        {
            return;
        }

        CaptureCartAndSavedSpeed(hitData);

        if (m_conductorManager == null)
        {
            m_stateType = CONDUCTOR_STEALTH_STATE_TYPE.COMPLETED;
            RestoreSavedCartSpeed();
            NotifyEncounterCompleted();
            return;
        }

        if (m_conductorManager.IsBothClearedFlag())
        {
            BeginClearSequence();
            return;
        }

        m_stateType = CONDUCTOR_STEALTH_STATE_TYPE.STEALTH_BATTLE;
        ConfigureStealthMovementStart(hitData);

        LookAtConductorEncounter();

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

    // 時間切れ前進後のバレ停止点到達時（HitReceiverController.m_onHit 向け）
    public void OnDetectedStopReached(HitData hitData)
    {
        if (m_activeCart == null && hitData != null)
        {
            CaptureCartAndSavedSpeed(hitData);
        }

        // ステルス継続移動中に Detected コライダーへ到達した場合の同期処理
        if (m_stateType == CONDUCTOR_STEALTH_STATE_TYPE.STEALTH_BATTLE && m_stealthMovingActiveFlag)
        {
            if (m_conductorManager == null || m_conductorManager.IsBothClearedFlag())
            {
                return;
            }

            m_reachedDetectedColliderFlag = true;
            if (m_conductorManager.IsBothResolvedOrClosingFlag())
            {
                // クリア直前の引き出し閉鎖アニメ中なら手前で停止してクリア完了を待つ
                StopCartImmediately();
                return;
            }

            if (m_stealthRemainingTime <= DETECTED_EARLY_TRIGGER_TOLERANCE)
            {
                EndStealthForTimeout();
                StartDetectedRetaliationSequence(hitData);
            }
            else
            {
                // 残り時間がまだある場合は Detected 位置で静止して時間切れを待つ
                StopCartImmediately();
            }

            return;
        }

        // 時間内にクリアしていればバレ停止点は素通りする
        if (m_stateType != CONDUCTOR_STEALTH_STATE_TYPE.MOVING_TO_DETECTED)
        {
            return;
        }

        if (m_conductorManager == null)
        {
            m_stateType = CONDUCTOR_STEALTH_STATE_TYPE.COMPLETED;
            RestoreSavedCartSpeed();
            NotifyEncounterCompleted();
            return;
        }

        StartDetectedRetaliationSequence(hitData);
    }

    // VSオバケマエストロ＆群れオバケ通過トリガー到達時（HitReceiverController.m_onHit 向け）
    public void OnPassThroughCrossroadsHit(HitData hitData)
    {
        if (m_hasPassedThroughFlag)
        {
            return;
        }

        m_hasPassedThroughFlag = true;

        // どの分岐でも、右タンスの引き出しが開いていれば通り過ぎた時点で湧きを止める
        if (m_conductorManager != null)
        {
            m_conductorManager.StopRightEmergeOnPassThrough();
        }
    }

    private IEnumerator StealthBattleRoutine()
    {
        float totalStealthDuration = GetTotalStealthDuration();
        float totalElapsed = 0f;
        float delayElapsed = 0f;
        while (delayElapsed < m_targetAppearDelay)
        {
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

        if (m_conductorManager == null)
        {
            CompleteWithoutEnemy();
            yield break;
        }

        // マエストロ本体（火）と右タンス上段（閉める）の照準を有効化
        m_conductorManager.SetStealthTargetsEnabled(true);
        ShowSoftEdgeVignette();

        bool initialHasTimeLimitFlag = m_battleData != null && m_battleData.HasTimeLimit;
        if (initialHasTimeLimitFlag)
        {
            m_stealthBattleController?.BeginStealthWatchTick();
        }

        float battleElapsed = 0f;
        while (m_stateType == CONDUCTOR_STEALTH_STATE_TYPE.STEALTH_BATTLE)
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

            if (m_conductorManager == null)
            {
                CompleteWithoutEnemy();
                yield break;
            }

            if (m_conductorManager.IsBothClearedFlag())
            {
                BeginClearSequence();
                yield break;
            }

            bool bothResolvedOrClosingFlag = m_conductorManager.IsBothResolvedOrClosingFlag();
            if (bothResolvedOrClosingFlag)
            {
                HideSoftEdgeVignette();
                m_stealthBattleController?.StopStealthWatchTick();
            }

            bool hasTimeLimitFlag = m_battleData != null && m_battleData.HasTimeLimit;
            if (hasTimeLimitFlag && battleElapsed >= m_battleData.BattleTime)
            {
                if (bothResolvedOrClosingFlag)
                {
                    if (m_stealthMovingActiveFlag)
                    {
                        StopCartImmediately();
                    }
                    continue;
                }

                m_activeCoroutine = null;
                HandleStealthTimeUp();
                yield break;
            }

            if (hasTimeLimitFlag && !bothResolvedOrClosingFlag)
            {
                m_stealthBattleController?.UpdateStealthWatchTick(battleElapsed, m_battleData.BattleTime, dt);
            }
        }
    }

    private void BeginClearSequence()
    {
        if (m_stateType == CONDUCTOR_STEALTH_STATE_TYPE.CLEARING ||
            m_stateType == CONDUCTOR_STEALTH_STATE_TYPE.COMPLETED)
        {
            return;
        }

        m_stealthMovingActiveFlag = false;
        m_stateType = CONDUCTOR_STEALTH_STATE_TYPE.CLEARING;
        HideSoftEdgeVignette();
        m_stealthBattleController?.StopStealthWatchTick();

        if (m_conductorManager != null)
        {
            m_conductorManager.SetStealthTargetsEnabled(false);
        }

        if (m_stealthBattleController != null)
        {
            m_stealthBattleController.EndStealthPresentation();
        }

        if (m_activeCoroutine != null)
        {
            StopCoroutine(m_activeCoroutine);
        }

        m_activeCoroutine = StartCoroutine(ClearSequenceRoutine());
    }

    private IEnumerator ClearSequenceRoutine()
    {
        if (m_rewards != null && m_rewardPage != null && m_conductorManager != null)
        {
            Vector3 dropPos = m_conductorManager.ConductorGhost != null
                ? m_conductorManager.ConductorGhost.GetEncounterLookCenterWorldPosition()
                : m_conductorManager.transform.position;
            m_rewards.Drop(m_rewardPage, dropPos);
        }

        bool pathClearedFlag = false;
        if (m_conductorManager != null)
        {
            yield return StartCoroutine(m_conductorManager.ClearAndDisperseCoroutine(() => pathClearedFlag = true));
        }
        else
        {
            pathClearedFlag = true;
        }

        if (!pathClearedFlag)
        {
            yield return null;
        }

        if (m_stealthBattleController != null && m_returnToFpsCameraOnDefeatFlag)
        {
            StopLookTargetMove();
            m_hasRegisteredLookTargetFlag = false;
            m_stealthBattleController.ReturnCameraToFrontSmoothly();
        }

        m_stateType = CONDUCTOR_STEALTH_STATE_TYPE.COMPLETED;
        m_activeCoroutine = null;

        RestoreSavedCartSpeed();
        m_onCleared?.Invoke();
        NotifyEncounterCompleted();
    }

    private void EndStealthForTimeout()
    {
        // 時間切れ：照準とビネット・ズームを消し、右引き出しの湧き出し停止＋移動中オバケの退散を行う
        HideSoftEdgeVignette();

        if (m_conductorManager != null)
        {
            m_conductorManager.SetStealthTargetsEnabled(false);
            m_conductorManager.StopRightEmergeAndDisperseEmergingOnTimeout();
        }

        if (m_stealthBattleController != null)
        {
            m_stealthBattleController.PlayStealthTimeUpSe();
            m_stealthBattleController.EndStealthPresentation();
        }

        LookAtConductorEncounter();
    }

    private void HandleStealthTimeUp()
    {
        EndStealthForTimeout();

        if (m_stealthMovingActiveFlag)
        {
            bool reachedDetectedPositionFlag = m_reachedDetectedColliderFlag
                || m_activeCart == null
                || (m_detectedTargetSplineOffset - m_activeCart.SplineOffset) <= DETECTED_ARRIVAL_EPSILON;

            if (reachedDetectedPositionFlag)
            {
                StartDetectedRetaliationSequence(null);
                return;
            }
        }

        BeginMoveToDetectedPosition();
    }

    private void BeginMoveToDetectedPosition()
    {
        m_stealthMovingActiveFlag = false;
        m_stateType = CONDUCTOR_STEALTH_STATE_TYPE.MOVING_TO_DETECTED;
        m_activeCoroutine = null;

        RestoreSavedCartSpeed();
    }

    private void StartDetectedRetaliationSequence(HitData hitData)
    {
        m_stealthMovingActiveFlag = false;
        m_stateType = CONDUCTOR_STEALTH_STATE_TYPE.DETECTED_RETALIATION;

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

        m_activeCoroutine = StartCoroutine(DetectedRetaliationRoutine());
    }

    private IEnumerator DetectedRetaliationRoutine()
    {
        SyncAlertCanvasPosition();

        Transform playerTransform = Camera.main != null ? Camera.main.transform : null;
        ResolveCorridorChargeOrigins(out Vector3 leftCorridorOrigin, out Vector3 rightCorridorOrigin);

        if (m_conductorManager != null)
        {
            yield return StartCoroutine(m_conductorManager.ExecuteTimeoutSequenceCoroutine(
                playerTransform,
                leftCorridorOrigin,
                rightCorridorOrigin,
                PlayMaestroDetectedAlert,
                null));
        }

        if (m_stealthBattleController != null && m_returnToFpsCameraAfterTimeoutFlag)
        {
            StopLookTargetMove();
            m_hasRegisteredLookTargetFlag = false;
            m_stealthBattleController.ReturnCameraToFrontSmoothly();
        }

        m_stateType = CONDUCTOR_STEALTH_STATE_TYPE.COMPLETED;
        m_activeCoroutine = null;

        RestoreSavedCartSpeed();
        NotifyEncounterCompleted();
    }

    private void CompleteWithoutEnemy()
    {
        HideSoftEdgeVignette();
        m_stealthBattleController?.StopStealthWatchTick();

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

        m_stateType = CONDUCTOR_STEALTH_STATE_TYPE.COMPLETED;
        m_activeCoroutine = null;
        RestoreSavedCartSpeed();
        NotifyEncounterCompleted();
    }

    private void PlayMaestroDetectedAlert()
    {
        // Prefab 内蔵のびっくりマークが存在する場合は二重再生せずイベント通知のみ行う
        bool hasPrefabAlertFlag = m_conductorManager != null
            && m_conductorManager.ConductorGhost != null
            && m_conductorManager.ConductorGhost.HasBuiltInAlertEffectFlag();

        if (!hasPrefabAlertFlag)
        {
            SyncAlertCanvasPosition();

            if (m_detectedAlertEffect != null)
            {
                m_detectedAlertEffect.PlayDetectedAlerts();
            }
        }

        m_onDetectedByMaestro?.Invoke();
    }

    private void SyncAlertCanvasPosition()
    {
        if (m_alertCanvasTransform == null || m_conductorManager == null || m_conductorManager.ConductorGhost == null)
        {
            return;
        }

        m_alertCanvasTransform.position = m_conductorManager.ConductorGhost.GetMaestroAlertWorldPosition();
    }

    private void ResolveCorridorChargeOrigins(out Vector3 leftOrigin, out Vector3 rightOrigin)
    {
        Vector3 center = m_conductorManager != null
            ? (m_conductorManager.ConductorGhost != null
                ? m_conductorManager.ConductorGhost.GetEncounterLookCenterWorldPosition()
                : m_conductorManager.transform.position)
            : transform.position;

        Vector3 rightAxis = m_conductorManager != null ? -m_conductorManager.transform.right : Vector3.left;

        leftOrigin = m_leftCorridorChargeAnchor != null
            ? m_leftCorridorChargeAnchor.position
            : center - rightAxis * m_fallbackCorridorSideDistance;

        rightOrigin = m_rightCorridorChargeAnchor != null
            ? m_rightCorridorChargeAnchor.position
            : center + rightAxis * m_fallbackCorridorSideDistance;
    }

    private void LookAtConductorEncounter()
    {
        if (CameraManager.Instance == null)
        {
            return;
        }

        Vector3 lookPos;
        if (m_stealthLookTarget != null)
        {
            lookPos = m_stealthLookTarget.position + m_stealthLookTargetOffset;
        }
        else if (m_conductorManager != null && m_conductorManager.ConductorGhost != null)
        {
            lookPos = m_conductorManager.ConductorGhost.GetEncounterLookCenterWorldPosition() + m_stealthLookTargetOffset;
        }
        else
        {
            lookPos = transform.position + m_stealthLookTargetOffset;
        }

        bool alreadyBattleCameraFlag = CameraManager.Instance.GetCurrentCamera().GetCameraName() == "BattleCamera";

        // 既に BattleCamera で同一の注視オブジェクトを見ている場合は、オブジェクト位置を滑らかに補間移動させる
        if (alreadyBattleCameraFlag && m_runtimeLookTargetObject != null && m_hasRegisteredLookTargetFlag)
        {
            StartLookTargetMove(lookPos, m_stealthCameraLookDuration);
            return;
        }

        StopLookTargetMove();

        if (m_runtimeLookTargetObject == null)
        {
            m_runtimeLookTargetObject = new GameObject($"{gameObject.name}_LookTarget");
        }

        m_runtimeLookTargetObject.transform.position = lookPos;

        if (!alreadyBattleCameraFlag)
        {
            CameraManager.Instance.ResetCameraOrientation();
        }

        CameraManager.Instance.RegisterLookTarget(m_runtimeLookTargetObject);
        CameraManager.Instance.SetLookTarget(m_stealthCameraLookDuration);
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

    private void NotifyEncounterCompleted()
    {
        StartCompletionFogTransition();
        m_onEncounterCompleted?.Invoke();
    }

    private void StartCompletionFogTransition()
    {
        if (m_completionFogSetter == null || m_fogTransitionStartedFlag)
        {
            return;
        }

        m_fogTransitionStartedFlag = true;

        if (m_fogTransitionDuration <= 0f)
        {
            m_completionFogSetter.SetDensity(null, 1f);
            return;
        }

        StopCompletionFogTransition();
        m_fogTransitionCoroutine = StartCoroutine(TransitionCompletionFogRoutine());
    }

    private void StopCompletionFogTransition()
    {
        if (m_fogTransitionCoroutine != null)
        {
            StopCoroutine(m_fogTransitionCoroutine);
            m_fogTransitionCoroutine = null;
        }
    }

    private IEnumerator TransitionCompletionFogRoutine()
    {
        float duration = Mathf.Max(0.0001f, m_fogTransitionDuration);
        float elapsed = 0f;

        if (m_completionFogSetter != null)
        {
            m_completionFogSetter.SetDensity(null, 0f);
        }

        while (elapsed < duration)
        {
            yield return null;
            if (m_completionFogSetter == null)
            {
                m_fogTransitionCoroutine = null;
                yield break;
            }

            elapsed += Time.deltaTime;
            float rate = Mathf.Clamp01(elapsed / duration);
            m_completionFogSetter.SetDensity(null, rate);
        }

        if (m_completionFogSetter != null)
        {
            m_completionFogSetter.SetDensity(null, 1f);
        }

        m_fogTransitionCoroutine = null;
    }

    private void ShowSoftEdgeVignette()
    {
        if (m_softEdgeVignetteShowingFlag || m_softEdgeVignetteShader == null)
        {
            return;
        }

        if (m_softEdgeVignette == null)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                return;
            }

            GameObject canvasObject = new GameObject("Conductor stealth aim vignette", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            m_softEdgeVignette = canvasObject.AddComponent<SoftEdgePulse>();
            m_softEdgeVignette.Configure(mainCamera, m_softEdgeVignetteShader);
        }

        m_softEdgeVignetteShowingFlag = true;
        m_softEdgeVignette.Play();
    }

    private void HideSoftEdgeVignette()
    {
        m_softEdgeVignetteShowingFlag = false;

        if (m_softEdgeVignette != null)
        {
            m_softEdgeVignette.Clear();
        }
    }
}
