using System.Collections;
using UnityEngine;


public class ConductorGhost : MonoBehaviour
{
    [Header("左タンス上の引き出しのTargetable")]
    [SerializeField] private TargetableObject m_upperDrawerTargetable;

    [Header("右タンス上の引き出しのTargetable")]
    [SerializeField] private TargetableObject m_rightUpperDrawerTargetable;

    [Header("右タンス下の引き出しのTargetable")]
    [SerializeField] private TargetableObject m_lowerDrawerTargetable;

    [Header("群れお化けのマネージャー")]
    [SerializeField] private SwarmGhostManager m_swarmGhostManager;

    [Header("右のタンス")]
    [SerializeField] private ChestShaker n_rightChestShaker;

    [Header("左のタンス")]
    [SerializeField] private ChestShaker n_leftChestShaker;

    [Header("アニメーター")]
    [SerializeField] private Animator m_animator;

    [Header("カメラを向く高さの補正")]
    [SerializeField] private float m_cameraHeightOffset = 1.5f;

    [Header("毎フレーム回転する角度")]
    [SerializeField] private float m_turnSpeed = 60f;

    [Header("出現時に向く右タンス方向のターゲット（未設定時は右タンスを使用）")]
    [SerializeField] private Transform m_rightChestLookTarget;

    [Header("左タンス上の引き出し")]
    [SerializeField] private ChestDrawer m_upperChestDrawer;

    [Header("左タンス上の引き出しの隠れる位置")]
    [SerializeField] private Transform m_upperHidePosition;

    [Header("右タンス上の引き出し")]
    [SerializeField] private ChestDrawer m_rightUpperChestDrawer;

    [Header("右タンス上の引き出しの湧き出し位置")]
    [SerializeField] private Transform m_rightUpperEmergePosition;

    [Header("右タンス下の引き出し")]
    [SerializeField] private ChestDrawer m_lowerChestDrawer;

    [Header("右タンス下の引き出しの隠れる位置（湧き出し位置兼用）")]
    [SerializeField] private Transform m_lowerHidePosition;

    [Header("出てきてから隠れるまでのディレイ")]
    [SerializeField] private float m_hideDelay = 1.0f;

    [Header("拡大にかかる時間（秒）")]
    [SerializeField] private float m_expandDuration = 1.0f;

    [Header("縮小にかかる時間（秒）")]
    [SerializeField] private float m_shrinkDuration = 0.5f;

    private Vector3 m_originalScale = Vector3.one; // 元のスケール

    private GameObject m_visualObject; // 見た目ルートのGameObject

    private Renderer[] m_renderers; // 自身の描画コンポーネント一覧

    private bool m_initializedFlag = false; // 初期化済みフラグ

    private bool m_battleStartRequestedFlag = false; // 戦闘開始処理が呼ばれたかどうか

    private bool m_isUpperVisibleFlag = false;   // 左の上段に姿を現わしているかどうか

    private bool m_isLowerVisibleFlag = false;   // 下に姿を現わしているかどうか（新仕様では常にfalse）

    private bool m_isBattleStartedFlag = false; // 戦闘が始まったかどうか

    private bool m_battleEndedFlag = false; // 戦闘が終了（またはクリア退散中）かどうか

    private bool m_upperDrawerLockedFlag = false; // 左タンス上段の引き出しが閉まっているか

    private bool m_rightUpperDrawerLockedFlag = false; // 右タンス上段の引き出しが閉まっているか

    private bool m_lowerDrawerLockedFlag = false; // 右タンス下段の引き出しが閉まっているか

    private bool m_leftUpperClosingFlag = false; // 左タンス上段が閉鎖アニメーション中か

    private bool m_rightUpperMovingFlag = false; // 右タンス上段が開閉アニメーション中か

    private bool m_rightUpperClosingFlag = false; // 右タンス上段が閉鎖アニメーション中か

    private bool m_lowerMovingFlag = false; // 右タンス下段が開閉アニメーション中か

    private bool m_lowerClosingFlag = false; // 右タンス下段が閉鎖アニメーション中か

    private bool m_reopeningRightDrawersFlag = false; // 右タンス開け直し演出中か

    private bool m_isExpandingFlag = false; // 拡大中かどうか

    private bool m_isShrinkingFlag = false; // 縮小中かどうか

    private Coroutine m_introCoroutine; // 導入演出コルーチン

    private Coroutine m_reopenCoroutine; // 右タンス開け直しコルーチン

    private Coroutine m_scaleCoroutine; // 拡大・縮小コルーチン

    private void Awake()
    {
        CacheVisualReferences();

        // バトル開始までは全てのターゲットをOFFにしておく
        SetTargetableSafe(m_upperDrawerTargetable, false);
        SetTargetableSafe(m_rightUpperDrawerTargetable, false);
        SetTargetableSafe(m_lowerDrawerTargetable, false);
    }

    private void Start()
    {
        EnsureInitialized();
    }

    private void CacheVisualReferences()
    {
        if (m_visualObject == null)
        {
            if (m_animator != null && m_animator.gameObject != gameObject)
            {
                m_visualObject = m_animator.gameObject;
            }
            else
            {
                Transform visualTransform = transform.Find("Visual");
                if (visualTransform != null)
                {
                    m_visualObject = visualTransform.gameObject;
                }
            }
        }

        if (m_renderers == null || m_renderers.Length == 0)
        {
            m_renderers = GetComponentsInChildren<Renderer>(true);
        }
    }

    private void EnsureInitialized()
    {
        if (m_initializedFlag)
        {
            return;
        }

        m_initializedFlag = true;
        CacheVisualReferences();

        // 左の上の引き出しの位置に移動して子オブジェクトにする
        if (m_upperHidePosition != null)
        {
            transform.position = m_upperHidePosition.position;
        }

        if (m_upperChestDrawer != null)
        {
            transform.SetParent(m_upperChestDrawer.transform);
        }

        // 元のスケールを保存して最初は完全に非表示にする
        if (transform.localScale.sqrMagnitude > 0.0001f)
        {
            m_originalScale = transform.localScale;
        }

        HideConductorImmediately();

        // 初期状態: 左上・右上・右下の3カ所の引き出しを開けた状態にしておく
        if (m_upperChestDrawer != null)
        {
            m_upperChestDrawer.transform.localPosition = m_upperChestDrawer.GetTargetPosition();
        }

        if (m_rightUpperChestDrawer != null)
        {
            m_rightUpperChestDrawer.transform.localPosition = m_rightUpperChestDrawer.GetTargetPosition();
        }

        if (m_lowerChestDrawer != null)
        {
            m_lowerChestDrawer.transform.localPosition = m_lowerChestDrawer.GetTargetPosition();
        }

        // 出現時は右のタンス方向を向く
        TurnToRightChestImmediately();

        // 初期照準を同期（バトル開始までは全てOFF）
        UpdateDrawerTargetables();

        // 湧き出し元を設定し、初期常駐数（0体なら生成なし）を適用
        if (m_swarmGhostManager != null)
        {
            m_swarmGhostManager.SetRightEmergePoints(m_rightUpperEmergePosition, m_lowerHidePosition);
            m_swarmGhostManager.SpawnInitialResidentGhosts();
        }
    }

    // 見た目（Visual・Renderer）の表示／非表示を切り替える
    private void SetVisualVisible(bool visibleFlag)
    {
        CacheVisualReferences();

        if (m_visualObject != null)
        {
            m_visualObject.SetActive(visibleFlag);
        }

        if (m_renderers != null)
        {
            for (int i = 0; i < m_renderers.Length; i++)
            {
                if (m_renderers[i] != null)
                {
                    m_renderers[i].enabled = visibleFlag;
                }
            }
        }
    }

    // 指揮者オバケを即座に完全非表示（スケール0＋Visual/Renderer無効）にする
    private void HideConductorImmediately()
    {
        if (m_scaleCoroutine != null)
        {
            StopCoroutine(m_scaleCoroutine);
            m_scaleCoroutine = null;
        }

        m_isExpandingFlag = false;
        m_isShrinkingFlag = false;

        if (m_animator != null && m_animator.isActiveAndEnabled)
        {
            m_animator.SetFloat("fSpeed", 0f);
        }

        transform.localScale = Vector3.zero;
        SetVisualVisible(false);
        m_isUpperVisibleFlag = false;
    }

    private void Update()
    {
        if (m_isUpperVisibleFlag)
        {
            TurnToRightChest();
        }

        UpdateDrawerTargetables();
    }

    private void SetTargetableSafe(TargetableObject targetable, bool targetableFlag)
    {
        if (targetable != null)
        {
            targetable.SetTargetable(targetableFlag);
        }
    }

    // 現在の開閉・出現状態に合わせて各引き出しの照準を同期する
    public void UpdateDrawerTargetables()
    {
        // バトル開始（初登場完了）後、かつ指揮者オバケが登場していない時だけターゲットON
        bool canTargetDrawerFlag = m_isBattleStartedFlag
            && !m_battleEndedFlag
            && !m_isUpperVisibleFlag;

        // 左タンス上段（指揮者オバケのタンス）: 開いており閉鎖中でない時に照準可
        bool leftUpperTargetableFlag = canTargetDrawerFlag
            && !m_upperDrawerLockedFlag
            && !m_leftUpperClosingFlag;
        SetTargetableSafe(m_upperDrawerTargetable, leftUpperTargetableFlag);

        // 右タンス上段: 開いており移動中でない時に照準可
        bool rightUpperTargetableFlag = canTargetDrawerFlag
            && !m_rightUpperDrawerLockedFlag
            && !m_rightUpperMovingFlag;
        SetTargetableSafe(m_rightUpperDrawerTargetable, rightUpperTargetableFlag);

        // 右タンス下段: 右上段が閉まった後に自動的に照準が移る
        bool rightLowerTargetableFlag = canTargetDrawerFlag
            && m_rightUpperDrawerLockedFlag
            && !m_lowerDrawerLockedFlag
            && !m_lowerMovingFlag;
        SetTargetableSafe(m_lowerDrawerTargetable, rightLowerTargetableFlag);
    }

    // 右のタンスの湧き出し状態を現在の引き出し開閉状態と同期する
    private void SyncRightEmergeDrawerStates()
    {
        if (m_swarmGhostManager == null)
        {
            return;
        }

        bool rightUpperOpenFlag = !m_rightUpperDrawerLockedFlag && !m_rightUpperClosingFlag;
        bool rightLowerOpenFlag = !m_lowerDrawerLockedFlag && !m_lowerClosingFlag;
        m_swarmGhostManager.UpdateEmergeDrawerStates(rightUpperOpenFlag, rightLowerOpenFlag);
    }

    // 初登場時と2回目以降で完全に同一の登場〜アクション〜縮小非表示フローを実行する
    private IEnumerator PlayConductorAppearSequenceCoroutine(System.Action onMidAction)
    {
        if (m_upperHidePosition != null)
        {
            transform.position = m_upperHidePosition.position;
        }

        if (m_upperChestDrawer != null)
        {
            transform.SetParent(m_upperChestDrawer.transform);
        }

        m_isUpperVisibleFlag = true;
        UpdateDrawerTargetables();
        TurnToRightChestImmediately();

        Coroutine expandCoroutine = StartExpandSequence();

        // アニメーションを再生
        if (m_animator != null && m_animator.isActiveAndEnabled)
        {
            m_animator.SetFloat("fSpeed", 1f);
            m_animator.Play("swing", 0, 0f);
            m_animator.Update(0f);
        }

        yield return expandCoroutine;

        yield return new WaitForSeconds(m_hideDelay * 0.4f);

        if (!m_battleEndedFlag)
        {
            onMidAction?.Invoke();
        }

        yield return new WaitForSeconds(m_hideDelay * 0.4f);

        yield return StartShrinkSequence();

        // 縮み完了と同時に完全非表示にする
        HideConductorImmediately();
    }

    public void StartBattle()
    {
        if (m_battleStartRequestedFlag || m_battleEndedFlag)
        {
            return;
        }

        m_battleStartRequestedFlag = true;
        EnsureInitialized();
        m_introCoroutine = StartCoroutine(StartBattleCoroutine());
    }

    public IEnumerator StartBattleCoroutine()
    {
        SetTargetableSafe(m_upperDrawerTargetable, false);
        SetTargetableSafe(m_rightUpperDrawerTargetable, false);
        SetTargetableSafe(m_lowerDrawerTargetable, false);

        // 既に左の引き出しが閉まっている場合は指揮者オバケを登場させない
        if (m_upperDrawerLockedFlag || m_leftUpperClosingFlag)
        {
            HideConductorImmediately();
            StartSwarmEmergeAndAttacks();

            m_isBattleStartedFlag = true;
            m_introCoroutine = null;
            UpdateDrawerTargetables();
            yield break;
        }

        yield return StartCoroutine(PlayConductorAppearSequenceCoroutine(StartSwarmEmergeAndAttacks));

        m_isBattleStartedFlag = true;
        m_introCoroutine = null;

        UpdateDrawerTargetables();
    }

    private void StartSwarmEmergeAndAttacks()
    {
        if (m_swarmGhostManager == null || m_battleEndedFlag)
        {
            return;
        }

        m_swarmGhostManager.SetRightEmergePoints(m_rightUpperEmergePosition, m_lowerHidePosition);
        m_swarmGhostManager.SpawnInitialResidentGhosts();
        m_swarmGhostManager.StartContinuousEmerge(
            !m_rightUpperDrawerLockedFlag,
            !m_lowerDrawerLockedFlag);
        m_swarmGhostManager.StartResidentAttacks();
    }

    // 左タンス上段を閉めてロックする
    public IEnumerator LockUpperChest()
    {
        if (m_upperDrawerLockedFlag || m_leftUpperClosingFlag || m_isUpperVisibleFlag || m_battleEndedFlag)
        {
            yield break;
        }

        m_leftUpperClosingFlag = true;

        // 待機中・進行中の再出現／導入コルーチンを停止し、左閉鎖後は二度と登場させない
        if (m_reopenCoroutine != null)
        {
            StopCoroutine(m_reopenCoroutine);
            m_reopenCoroutine = null;
        }
        m_reopeningRightDrawersFlag = false;

        if (m_introCoroutine != null)
        {
            StopCoroutine(m_introCoroutine);
            m_introCoroutine = null;
        }

        HideConductorImmediately();
        UpdateDrawerTargetables();

        // 左の上の引き出しを閉める
        if (m_upperChestDrawer != null)
        {
            m_upperChestDrawer.CloseDrawer();
            yield return new WaitUntil(() => m_upperChestDrawer.IsMoveCoroutineFinished());
        }

        // 左のタンスを揺らす
        if (n_leftChestShaker != null)
        {
            n_leftChestShaker.StartUpperChestAnimation();
        }

        m_leftUpperClosingFlag = false;
        m_upperDrawerLockedFlag = true;

        UpdateDrawerTargetables();
    }

    // 右タンス上段を閉める
    public IEnumerator LockRightUpperChest()
    {
        if (m_rightUpperDrawerLockedFlag || m_rightUpperMovingFlag || m_battleEndedFlag)
        {
            yield break;
        }

        m_rightUpperMovingFlag = true;
        m_rightUpperClosingFlag = true;
        UpdateDrawerTargetables();
        SyncRightEmergeDrawerStates();

        if (m_rightUpperChestDrawer != null)
        {
            m_rightUpperChestDrawer.CloseDrawer();
            yield return new WaitUntil(() => m_rightUpperChestDrawer.IsMoveCoroutineFinished());
        }

        // 閉じている途中でマエストロに開け直された場合は閉鎖完了扱いにしない
        if (!m_rightUpperClosingFlag || m_battleEndedFlag)
        {
            yield break;
        }

        if (n_rightChestShaker != null)
        {
            n_rightChestShaker.StartUpperChestAnimation();
        }

        m_rightUpperClosingFlag = false;
        m_rightUpperMovingFlag = false;
        m_rightUpperDrawerLockedFlag = true;

        SyncRightEmergeDrawerStates();

        // 左のタンスが閉まっていなければ指揮者オバケが登場して右のタンスを開け直す
        TryTriggerReopenRightDrawers();
        UpdateDrawerTargetables();
    }

    // 右タンス下段を閉める
    public IEnumerator LockLowerChest()
    {
        if (m_lowerDrawerLockedFlag || m_lowerMovingFlag || m_battleEndedFlag)
        {
            yield break;
        }

        m_lowerMovingFlag = true;
        m_lowerClosingFlag = true;
        UpdateDrawerTargetables();
        SyncRightEmergeDrawerStates();

        // 右の下の引き出しを閉める
        if (m_lowerChestDrawer != null)
        {
            m_lowerChestDrawer.CloseDrawer();
            yield return new WaitUntil(() => m_lowerChestDrawer.IsMoveCoroutineFinished());
        }

        // 閉じている途中でマエストロに開け直された場合は閉鎖完了扱いにしない
        if (!m_lowerClosingFlag || m_battleEndedFlag)
        {
            yield break;
        }

        // 右のタンスを揺らす
        if (n_rightChestShaker != null)
        {
            n_rightChestShaker.StartLowerChestAnimation();
        }

        m_lowerClosingFlag = false;
        m_lowerMovingFlag = false;
        m_lowerDrawerLockedFlag = true;

        SyncRightEmergeDrawerStates();

        // 左のタンスが閉まっていなければ指揮者オバケが登場して右のタンスを開け直す
        TryTriggerReopenRightDrawers();
        UpdateDrawerTargetables();
    }

    // 左の引き出しが開いていて右が1段以上閉まっている時のみ、左の引き出しからオバケマエストロを再出現させる
    private void TryTriggerReopenRightDrawers()
    {
        if (m_battleEndedFlag || m_upperDrawerLockedFlag || m_leftUpperClosingFlag)
        {
            return;
        }

        bool anyRightDrawerClosedFlag = m_rightUpperDrawerLockedFlag
            || m_rightUpperClosingFlag
            || m_lowerDrawerLockedFlag
            || m_lowerClosingFlag;

        if (!anyRightDrawerClosedFlag)
        {
            return;
        }

        if (m_reopeningRightDrawersFlag || m_isUpperVisibleFlag)
        {
            return;
        }

        m_reopenCoroutine = StartCoroutine(ReopenRightDrawersCoroutine());
    }

    // 初登場時と同じ動きで左から登場し、閉まっている右の引き出し（1段のみならその1段、上下両方なら両方）を開け直す
    private IEnumerator ReopenRightDrawersCoroutine()
    {
        m_reopeningRightDrawersFlag = true;

        yield return StartCoroutine(PlayConductorAppearSequenceCoroutine(TriggerReopenClosedRightDrawers));

        m_reopeningRightDrawersFlag = false;
        m_reopenCoroutine = null;

        UpdateDrawerTargetables();
    }

    // 閉まっている右の引き出しを非ブロッキングで開け直す（指揮者オバケの縮小タイミングを初登場時と完全一致させる）
    private void TriggerReopenClosedRightDrawers()
    {
        if (m_battleEndedFlag || m_upperDrawerLockedFlag || m_leftUpperClosingFlag)
        {
            return;
        }

        bool reopenRightUpperFlag = m_rightUpperDrawerLockedFlag || m_rightUpperClosingFlag;
        bool reopenRightLowerFlag = m_lowerDrawerLockedFlag || m_lowerClosingFlag;

        if (reopenRightUpperFlag && m_rightUpperChestDrawer != null)
        {
            m_rightUpperClosingFlag = false;
            m_rightUpperDrawerLockedFlag = false;
            m_rightUpperMovingFlag = true;
            m_rightUpperChestDrawer.OpenDrawer();
            StartCoroutine(FinishRightUpperOpenCoroutine());
        }

        if (reopenRightLowerFlag && m_lowerChestDrawer != null)
        {
            m_lowerClosingFlag = false;
            m_lowerDrawerLockedFlag = false;
            m_lowerMovingFlag = true;
            m_lowerChestDrawer.OpenDrawer();
            StartCoroutine(FinishRightLowerOpenCoroutine());
        }

        SyncRightEmergeDrawerStates();
    }

    private IEnumerator FinishRightUpperOpenCoroutine()
    {
        if (m_rightUpperChestDrawer != null)
        {
            yield return new WaitUntil(() => m_rightUpperChestDrawer.IsMoveCoroutineFinished());
        }

        if (!m_rightUpperClosingFlag)
        {
            m_rightUpperMovingFlag = false;
            SyncRightEmergeDrawerStates();
            UpdateDrawerTargetables();
        }
    }

    private IEnumerator FinishRightLowerOpenCoroutine()
    {
        if (m_lowerChestDrawer != null)
        {
            yield return new WaitUntil(() => m_lowerChestDrawer.IsMoveCoroutineFinished());
        }

        if (!m_lowerClosingFlag)
        {
            m_lowerMovingFlag = false;
            SyncRightEmergeDrawerStates();
            UpdateDrawerTargetables();
        }
    }

    private Vector3 GetRightChestLookTargetPosition()
    {
        if (m_rightChestLookTarget != null)
        {
            return m_rightChestLookTarget.position;
        }

        if (m_rightUpperChestDrawer != null)
        {
            return m_rightUpperChestDrawer.transform.position;
        }

        if (n_rightChestShaker != null)
        {
            return n_rightChestShaker.transform.position;
        }

        return transform.position + Vector3.right;
    }

    // 右のタンスの方向へ即座に向く
    private void TurnToRightChestImmediately()
    {
        Vector3 direction = GetRightChestLookTargetPosition() - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        // Visual が Y=180 回転しているため -direction 側がモデル正面
        transform.rotation = Quaternion.LookRotation(-direction.normalized, Vector3.up);
    }

    // 右のタンスの方向へ滑らかに向く
    private void TurnToRightChest()
    {
        Vector3 direction = GetRightChestLookTargetPosition() - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(-direction.normalized, Vector3.up);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            m_turnSpeed * Time.deltaTime
        );
    }

    private Coroutine StartExpandSequence()
    {
        if (m_scaleCoroutine != null)
        {
            StopCoroutine(m_scaleCoroutine);
            m_scaleCoroutine = null;
        }

        m_isExpandingFlag = false;
        m_isShrinkingFlag = false;
        transform.localScale = Vector3.zero;
        SetVisualVisible(true);
        m_scaleCoroutine = StartCoroutine(ExpandCoroutine());
        return m_scaleCoroutine;
    }

    private Coroutine StartShrinkSequence()
    {
        if (m_scaleCoroutine != null)
        {
            StopCoroutine(m_scaleCoroutine);
            m_scaleCoroutine = null;
        }

        m_isExpandingFlag = false;
        m_isShrinkingFlag = false;
        m_scaleCoroutine = StartCoroutine(ShrinkCoroutine());
        return m_scaleCoroutine;
    }

    // 拡大のコルーチン
    private IEnumerator ExpandCoroutine()
    {
        m_isExpandingFlag = true;

        float elapsed = 0f;
        if (m_expandDuration <= 0f)
        {
            transform.localScale = m_originalScale;
            m_isExpandingFlag = false;
            m_scaleCoroutine = null;
            yield break;
        }
        while (elapsed < m_expandDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / m_expandDuration);
            float easedT = Easing.EaseOutSine(t);
            transform.localScale = Vector3.Lerp(Vector3.zero, m_originalScale, easedT);
            yield return null;
        }
        transform.localScale = m_originalScale;

        m_isExpandingFlag = false;
        m_scaleCoroutine = null;
    }

    // 縮小のコルーチン
    private IEnumerator ShrinkCoroutine()
    {
        m_isShrinkingFlag = true;

        Vector3 startScale = transform.localScale;
        float elapsed = 0f;

        if (m_shrinkDuration <= 0f)
        {
            transform.localScale = Vector3.zero;
            m_isShrinkingFlag = false;
            m_scaleCoroutine = null;
            yield break;
        }

        while (elapsed < m_shrinkDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / m_shrinkDuration);
            float easedT = Easing.EaseInSine(t);
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, easedT);
            yield return null;
        }

        transform.localScale = Vector3.zero;

        m_isShrinkingFlag = false;
        m_scaleCoroutine = null;
    }

    // バトル終了／クリア開始時のロック・照準停止処理
    public void PrepareBattleClear()
    {
        m_battleEndedFlag = true;
        m_reopeningRightDrawersFlag = false;

        if (m_introCoroutine != null)
        {
            StopCoroutine(m_introCoroutine);
            m_introCoroutine = null;
        }

        if (m_reopenCoroutine != null)
        {
            StopCoroutine(m_reopenCoroutine);
            m_reopenCoroutine = null;
        }

        HideConductorImmediately();

        SetTargetableSafe(m_upperDrawerTargetable, false);
        SetTargetableSafe(m_rightUpperDrawerTargetable, false);
        SetTargetableSafe(m_lowerDrawerTargetable, false);

        if (m_swarmGhostManager != null)
        {
            m_swarmGhostManager.StopContinuousEmerge();
        }
    }

    // 群れお化けを段階的に退散させる
    public IEnumerator DisperseAllSwarmGhostsCoroutine(System.Action onPathClearedCallback = null)
    {
        if (m_swarmGhostManager == null)
        {
            onPathClearedCallback?.Invoke();
            yield break;
        }

        yield return StartCoroutine(m_swarmGhostManager.DisperseAllSwarmGhostsCoroutine(onPathClearedCallback));
    }

    // 群れお化けを全て削除する
    public void RemoveAllSwarmGhosts()
    {
        if (m_swarmGhostManager != null)
        {
            m_swarmGhostManager.RemoveAllSwarmGhosts();
        }
    }

    // 群れお化けを全て非アクティブにする
    public void DeactivateAllSwarmGhosts()
    {
        if (m_swarmGhostManager != null)
        {
            m_swarmGhostManager.DeactivateAllSwarmGhosts();
        }
    }

    public bool AreAllDrawersClosedFlag()
    {
        return m_isBattleStartedFlag
            && !m_reopeningRightDrawersFlag
            && m_upperDrawerLockedFlag
            && m_rightUpperDrawerLockedFlag
            && m_lowerDrawerLockedFlag;
    }

    public bool CanCloseLeftUpperDrawerFlag()
    {
        return m_isBattleStartedFlag
            && !m_battleEndedFlag
            && !m_upperDrawerLockedFlag
            && !m_leftUpperClosingFlag
            && !m_isUpperVisibleFlag;
    }

    public bool CanCloseRightUpperDrawerFlag()
    {
        return m_isBattleStartedFlag
            && !m_battleEndedFlag
            && !m_isUpperVisibleFlag
            && !m_rightUpperDrawerLockedFlag
            && !m_rightUpperMovingFlag;
    }

    public bool CanCloseRightLowerDrawerFlag()
    {
        return m_isBattleStartedFlag
            && !m_battleEndedFlag
            && !m_isUpperVisibleFlag
            && m_rightUpperDrawerLockedFlag
            && !m_lowerDrawerLockedFlag
            && !m_lowerMovingFlag;
    }

    public void SetUpperDrawerLockedFlag(bool flag)
    {
        m_upperDrawerLockedFlag = flag;
    }

    public void SetRightUpperDrawerLockedFlag(bool flag)
    {
        m_rightUpperDrawerLockedFlag = flag;
    }

    public void SetLowerDrawerLockedFlag(bool flag)
    {
        m_lowerDrawerLockedFlag = flag;
    }

    public bool GetUpperDrawerLockedFlag()
    {
        return m_upperDrawerLockedFlag;
    }

    public bool GetRightUpperDrawerLockedFlag()
    {
        return m_rightUpperDrawerLockedFlag;
    }

    public bool GetLowerDrawerLockedFlag()
    {
        return m_lowerDrawerLockedFlag;
    }

    public bool GetIsUpperVisibleFlag()
    {
        return m_isUpperVisibleFlag;
    }

    public bool GetIsLowerVisibleFlag()
    {
        return m_isLowerVisibleFlag;
    }

    public int GetSwarmGhostCurrentHealth()
    {
        return m_swarmGhostManager != null ? m_swarmGhostManager.GetCurrentHealth() : 0;
    }
}
