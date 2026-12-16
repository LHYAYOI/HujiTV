using System.Collections;
using UnityEngine;

public enum CONDUCTOR_ANIM_STATE_TYPE // 指揮者オバケのアニメーション状態種別
{
    HIDDEN,           // 引き出し内に非表示
    IDLE_CONDUCTING,  // 常時指揮棒を振っている待機状態
    WONDERING,        // 群れの引き出しが閉まり不思議がっている状態（wonder → wonder_loop ループ）
    NOTICING_PLAYER,  // 時間切れでプレイヤーに気づき振り向く状態
    COMMAND_ATTACK,   // 突撃命令で指揮棒を振る状態
    FIRE_RETREAT,     // 火をつけるを食らって引っ込む状態
    RETREATING        // 突撃命令後に引き出しへ引っ込む状態
}

public class ConductorGhost : MonoBehaviour
{
    [Header("マエストロ本体のTargetable（火をつける対象）")]
    [SerializeField] private TargetableObject m_maestroTargetable;

    [Header("左タンス上の引き出しのTargetable")]
    [SerializeField] private TargetableObject m_upperDrawerTargetable;

    [Header("右タンス上の引き出しのTargetable（閉める対象）")]
    [SerializeField] private TargetableObject m_rightUpperDrawerTargetable;

    [Header("右タンス下の引き出しのTargetable（新仕様では未使用）")]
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

    [Header("毎フレーム回転する角度（通常時）")]
    [SerializeField] private float m_turnSpeed = 60f;

    [Header("気づき時にプレイヤーへ振り向く回転速度（度/秒）")]
    [SerializeField] private float m_noticeTurnSpeed = 720f;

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

    [Header("右タンス下の引き出し（新仕様では閉じたまま）")]
    [SerializeField] private ChestDrawer m_lowerChestDrawer;

    [Header("右タンス下の引き出しの隠れる位置（未使用フォールバック）")]
    [SerializeField] private Transform m_lowerHidePosition;

    [Header("出てきてから隠れるまでのディレイ（互換保持用）")]
    [SerializeField] private float m_hideDelay = 1.0f;

    [Header("拡大にかかる時間（秒）")]
    [SerializeField] private float m_expandDuration = 0.25f;

    [Header("縮小にかかる時間（秒）")]
    [SerializeField] private float m_shrinkDuration = 0.45f;

    [Header("アニメーション設定（ConductorGhostAC と一致させる）")]
    [Tooltip("常に指揮棒を振るIdleステート名")]
    [SerializeField] private string m_idleConductStateName = "idle";

    [Tooltip("非ループの指揮棒モーションを再再生する間隔（秒。ループクリップ時は未使用）")]
    [SerializeField, Min(0f)] private float m_idleConductReplayInterval = 0.05f;

    [Tooltip("群れ引き出し閉鎖時に不思議がるアニメーション用 Trigger 名")]
    [SerializeField] private string m_wonderTriggerName = "tWonder";

    [Tooltip("群れ引き出し閉鎖時の不思議がりステート名（再生後に wonder_loop へ遷移しループ）")]
    [SerializeField] private string m_wonderStateName = "wonder";

    [Tooltip("不思議がりループステート名（ghost_conductor_wonder_roop_clip）")]
    [SerializeField] private string m_wonderLoopStateName = "wonder_loop";

    [Tooltip("wonder_loop 内で傾きに合わせてはてなマークを出す正規化時間（0〜1）")]
    [SerializeField] private float[] m_wonderTiltNormalizedTimes = new float[] { 0.0f, 0.48f };

    [Tooltip("時間切れでこちらに気づくアニメーション用 Trigger 名")]
    [SerializeField] private string m_noticeTriggerName = "tAware";

    [Tooltip("時間切れ気づきステート名")]
    [SerializeField] private string m_noticeStateName = "aware";

    [Tooltip("気づき演出の長さ（秒。ghost_conductor_aware_clip = 0.967s）")]
    [SerializeField, Min(0.1f)] private float m_noticeDuration = 0.97f;

    [Tooltip("気づきアニメーション再生中に本体もプレイヤー方向へ回転させるか（クリップ側で首を振り向く場合はOFF）")]
    [SerializeField] private bool m_rotateBodyDuringNoticeFlag = false;

    [Tooltip("時間切れで群れへ突撃命令を出すモーション用 Trigger 名")]
    [SerializeField] private string m_commandAttackTriggerName = "tAttack";

    [Tooltip("突撃命令ステート名")]
    [SerializeField] private string m_commandAttackStateName = "attack";

    [Tooltip("突撃命令開始から群れオバケ突撃を開始するまでの時間（秒。振り下ろしに合わせる）")]
    [SerializeField, Min(0.1f)] private float m_commandAttackDuration = 1.35f;

    [Tooltip("群れオバケ突撃開始後、攻撃モーションの余韻を見せてから逃げモーションへ移る待ち時間（秒）")]
    [SerializeField, Min(0f)] private float m_postAttackRetreatDelay = 0.75f;

    [Tooltip("火をつけるを食らったダメージアニメーション用 Trigger 名")]
    [SerializeField] private string m_fireDamageTriggerName = "tDamage";

    [Tooltip("火ダメージステート名")]
    [SerializeField] private string m_fireDamageStateName = "damage";

    [Tooltip("火ダメージアニメーションを再生してから逃げアニメーションへ移行するまでの時間（秒）")]
    [SerializeField, Min(0.05f)] private float m_fireDamageDuration = 1.0f;

    [Tooltip("引き出しへ逃げるアニメーション用 Trigger 名")]
    [SerializeField] private string m_leaveTriggerName = "tLeave";

    [Tooltip("引き出しへ逃げるステート名")]
    [SerializeField] private string m_leaveStateName = "leave";

    [Tooltip("逃げアニメーションの再生時間（秒。ghost_conductor_leave_clip = 1.133s）")]
    [SerializeField, Min(0.1f)] private float m_leaveDuration = 1.13f;

    [Tooltip("逃げアニメーション終盤で引き出し内へ滑らかに縮小して消える時間（秒）")]
    [SerializeField, Min(0f)] private float m_leaveShrinkTailDuration = 0.25f;

    [Tooltip("火リアクションフォールバック時に小刻みに震える振幅（m）")]
    [SerializeField, Min(0f)] private float m_fireShakeAmplitude = 0.08f;

    [Header("気づき・攻撃時の目線（首・頭）追従設定")]
    [SerializeField] private bool m_enableHeadLookAtPlayerFlag = true;
    [SerializeField] private Transform m_neckBoneTransform;
    [SerializeField] private Transform m_headBoneTransform;
    [SerializeField, Range(0f, 1f)] private float m_noticeHeadLookWeight = 1.0f;
    [SerializeField, Range(0f, 1f)] private float m_attackHeadLookWeight = 0.95f;
    [SerializeField, Range(0f, 1f)] private float m_neckLookShare = 0.38f;
    [SerializeField, Min(0.1f)] private float m_headLookBlendSpeed = 5.5f;
    [SerializeField] private float m_headLookTargetYOffset = 0.0f;
    [SerializeField, Range(0f, 120f)] private float m_maxHeadLookYawAngle = 105f;
    [SerializeField, Range(0f, 60f)] private float m_maxHeadLookPitchDownAngle = 40f;
    [SerializeField, Range(0f, 60f)] private float m_maxHeadLookPitchUpAngle = 25f;

    [Header("びっくりマーク演出（Prefab 内蔵）")]
    [SerializeField] private DetectedAlertEffect m_maestroAlertEffect;

    [Header("はてなマーク演出（Prefab 内蔵）")]
    [SerializeField] private DetectedAlertEffect m_maestroWonderEffect;

    [Header("マエストロ強調用ポイントライト（暗い左タンス上の視認性向上）")]
    [SerializeField] private Light m_maestroHighlightLight;

    [Header("びっくりマーク表示オフセット（マエストロ頭上・外部フォールバック用）")]
    [SerializeField] private Vector3 m_alertAnchorOffset = new Vector3(0f, 1.55f, 0f);

    private Vector3 m_originalScale = Vector3.one; // 元のスケール
    private GameObject m_visualObject; // 見た目ルートのGameObject
    private Renderer[] m_renderers; // 自身の描画コンポーネント一覧

    private bool m_initializedFlag = false; // 初期化済みフラグ
    private bool m_isUpperVisibleFlag = false; // 左上段に姿を現しているかどうか
    private bool m_isLowerVisibleFlag = false; // 下段表示フラグ（新仕様では常にfalse）
    private bool m_stealthTargetsEnabledFlag = false; // ステルス読み書きタイムの照準許可フラグ
    private bool m_battleEndedFlag = false; // 戦闘終了（クリア退散中含む）フラグ
    private bool m_timeoutSequenceFlag = false; // 時間切れ反撃演出中フラグ

    private bool m_maestroRetreatingFlag = false; // 火または時間切れで引っ込み中か
    private bool m_maestroRetreatedFlag = false; // マエストロが引っ込み完了したか
    private bool m_upperDrawerLockedFlag = false; // 左タンス上段の引き出しが閉まったか
    private bool m_leftUpperClosingFlag = false; // 左タンス上段が閉鎖アニメーション中か

    private bool m_rightUpperDrawerLockedFlag = false; // 右タンス上段の引き出しが閉まったか
    private bool m_rightUpperMovingFlag = false; // 右タンス上段が開閉アニメーション中か
    private bool m_rightUpperClosingFlag = false; // 右タンス上段が閉鎖アニメーション中か

    private bool m_lowerDrawerLockedFlag = true; // 右タンス下段は新仕様では初期から閉鎖扱い
    private bool m_facePlayerFlag = false; // プレイヤー方向へ振り向き中か
    private Transform m_playerLookTarget; // 気づき時に向くプレイヤーTransform

    private CONDUCTOR_ANIM_STATE_TYPE m_animStateType = CONDUCTOR_ANIM_STATE_TYPE.HIDDEN;
    private float m_idleReplayCooldown = 0f;
    private float m_currentHeadLookWeight = 0f;
    private float m_lastWonderLoopNormalizedTime = -1f;

    private Coroutine m_scaleCoroutine; // 拡大・縮小コルーチン
    private Coroutine m_fireRetreatCoroutine; // 火による引っ込み＋左閉鎖コルーチン
    private Coroutine m_leftDrawerCloseCoroutine; // 左引き出し閉鎖コルーチン

    public CONDUCTOR_ANIM_STATE_TYPE AnimStateType => m_animStateType;

    private void Awake()
    {
        CacheVisualReferences();

        // バトル停止＆一拍後まで全ターゲットをOFFにしておく
        SetTargetableSafe(m_maestroTargetable, false);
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

        if (m_neckBoneTransform == null || m_headBoneTransform == null)
        {
            Transform searchRoot = m_visualObject != null ? m_visualObject.transform : transform;
            if (m_neckBoneTransform == null)
            {
                m_neckBoneTransform = FindChildByNameRecursive(searchRoot, "Neck");
            }
            if (m_headBoneTransform == null)
            {
                m_headBoneTransform = FindChildByNameRecursive(searchRoot, "Head");
            }
        }
    }

    private Transform FindChildByNameRecursive(Transform parent, string targetName)
    {
        if (parent == null)
        {
            return null;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == targetName)
            {
                return child;
            }

            Transform nested = FindChildByNameRecursive(child, targetName);
            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }

    public void EnsureInitialized()
    {
        if (m_initializedFlag)
        {
            return;
        }

        m_initializedFlag = true;
        CacheVisualReferences();

        // 元のスケールを保存
        if (transform.localScale.sqrMagnitude > 0.0001f)
        {
            m_originalScale = transform.localScale;
        }

        // 左右とも上段の引き出しのみ開けた状態にする（右下段は閉じたまま）
        if (m_upperChestDrawer != null)
        {
            m_upperChestDrawer.transform.localPosition = m_upperChestDrawer.GetTargetPosition();
        }

        if (m_rightUpperChestDrawer != null)
        {
            m_rightUpperChestDrawer.transform.localPosition = m_rightUpperChestDrawer.GetTargetPosition();
        }

        m_lowerDrawerLockedFlag = true;

        // 左の上の引き出しの位置に配置して子オブジェクトにする
        if (m_upperHidePosition != null)
        {
            transform.position = m_upperHidePosition.position;
        }

        if (m_upperChestDrawer != null)
        {
            transform.SetParent(m_upperChestDrawer.transform);
        }

        // 出現時からマエストロは奥（右タンス方向）を向いて指揮棒を振り続ける
        transform.localScale = m_originalScale;
        SetVisualVisible(true);
        m_isUpperVisibleFlag = true;
        m_facePlayerFlag = false;
        TurnToRightChestImmediately();
        EnterIdleConductingState();

        // 出現時から右タンス上段より群れオバケを湧き続けさせる
        if (m_swarmGhostManager != null)
        {
            m_swarmGhostManager.SetRightEmergePoints(m_rightUpperEmergePosition, m_lowerHidePosition);
            m_swarmGhostManager.SpawnInitialResidentGhosts();
            m_swarmGhostManager.StartContinuousEmerge(true, false);
        }

        UpdateDrawerTargetables();
    }

    private void Update()
    {
        if (!m_initializedFlag)
        {
            return;
        }

        if (m_isUpperVisibleFlag)
        {
            if (m_facePlayerFlag)
            {
                TurnToPlayer();
            }
            else if (m_animStateType == CONDUCTOR_ANIM_STATE_TYPE.IDLE_CONDUCTING)
            {
                TurnToRightChest();
                UpdateIdleConductingAnimation();
            }
            else if (m_animStateType == CONDUCTOR_ANIM_STATE_TYPE.WONDERING)
            {
                TurnToRightChest();
                UpdateWonderMarkEffect();
            }
        }

        UpdateDrawerTargetables();
    }

    private void LateUpdate()
    {
        if (!m_initializedFlag || !m_enableHeadLookAtPlayerFlag)
        {
            return;
        }

        UpdateHeadLookAtPlayer();
    }

    // 気づき・突撃命令中に首と頭をプレイヤーカメラの目線へ正確に合わせる
    private void UpdateHeadLookAtPlayer()
    {
        float targetWeight = 0f;
        if (m_isUpperVisibleFlag)
        {
            if (m_animStateType == CONDUCTOR_ANIM_STATE_TYPE.NOTICING_PLAYER)
            {
                targetWeight = m_noticeHeadLookWeight;
            }
            else if (m_animStateType == CONDUCTOR_ANIM_STATE_TYPE.COMMAND_ATTACK)
            {
                targetWeight = m_attackHeadLookWeight;
            }
        }

        m_currentHeadLookWeight = Mathf.MoveTowards(
            m_currentHeadLookWeight,
            targetWeight,
            m_headLookBlendSpeed * Time.deltaTime);

        if (m_currentHeadLookWeight <= 0.001f || m_headBoneTransform == null)
        {
            return;
        }

        Transform lookTarget = m_playerLookTarget != null
            ? m_playerLookTarget
            : (Camera.main != null ? Camera.main.transform : null);
        if (lookTarget == null)
        {
            return;
        }

        // L_Eye / R_Eye の中間位置（Head ローカル (0, 0.24, 0.05)）からカメラ目線へのベクトルを算出
        Vector3 eyeOrigin = m_headBoneTransform.TransformPoint(new Vector3(0f, 0.24f, 0.05f));
        Vector3 targetPos = lookTarget.position + Vector3.up * m_headLookTargetYOffset;
        Vector3 toTarget = targetPos - eyeOrigin;
        if (toTarget.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        Vector3 bodyForward = Vector3.ProjectOnPlane(-transform.forward, Vector3.up);
        if (bodyForward.sqrMagnitude <= 0.0001f)
        {
            bodyForward = Vector3.forward;
        }
        bodyForward.Normalize();

        Vector3 dirNormalized = toTarget.normalized;
        Vector3 flatDir = Vector3.ProjectOnPlane(dirNormalized, Vector3.up);
        if (flatDir.sqrMagnitude <= 0.0001f)
        {
            flatDir = bodyForward;
        }
        flatDir.Normalize();

        float yawDeg = Vector3.SignedAngle(bodyForward, flatDir, Vector3.up);
        yawDeg = Mathf.Clamp(yawDeg, -m_maxHeadLookYawAngle, m_maxHeadLookYawAngle);

        float pitchDeg = -Mathf.Asin(Mathf.Clamp(dirNormalized.y, -1f, 1f)) * Mathf.Rad2Deg;
        pitchDeg = Mathf.Clamp(pitchDeg, -m_maxHeadLookPitchUpAngle, m_maxHeadLookPitchDownAngle);

        Quaternion bodyYawRotation = Quaternion.LookRotation(bodyForward, Vector3.up);
        Quaternion clampedLookRotation = bodyYawRotation * Quaternion.Euler(pitchDeg, yawDeg, 0f);

        if (m_neckBoneTransform != null && m_neckLookShare > 0f)
        {
            Quaternion neckTargetRotation = Quaternion.Slerp(bodyYawRotation, clampedLookRotation, m_neckLookShare);
            m_neckBoneTransform.rotation = Quaternion.Slerp(
                m_neckBoneTransform.rotation,
                neckTargetRotation,
                m_currentHeadLookWeight);
        }

        m_headBoneTransform.rotation = Quaternion.Slerp(
            m_headBoneTransform.rotation,
            clampedLookRotation,
            m_currentHeadLookWeight);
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

        if (m_maestroHighlightLight != null)
        {
            m_maestroHighlightLight.enabled = visibleFlag;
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

        if (m_animator != null && m_animator.isActiveAndEnabled)
        {
            m_animator.SetFloat("fSpeed", 0f);
        }

        transform.localScale = Vector3.zero;
        SetVisualVisible(false);
        StopMaestroWonderMark();
        m_isUpperVisibleFlag = false;
        m_currentHeadLookWeight = 0f;
        m_animStateType = CONDUCTOR_ANIM_STATE_TYPE.HIDDEN;
    }

    private void SetTargetableSafe(TargetableObject targetable, bool targetableFlag)
    {
        if (targetable != null)
        {
            targetable.SetTargetable(targetableFlag);
        }
    }

    // ステルス停止＆一拍後の照準ON／時間切れ・クリア時の照準OFFを一括制御する
    public void SetStealthTargetsEnabled(bool enabledFlag)
    {
        m_stealthTargetsEnabledFlag = enabledFlag;
        UpdateDrawerTargetables();
    }

    // 現在の状態に合わせて各照準を同期する
    public void UpdateDrawerTargetables()
    {
        bool canTargetAnyFlag = m_stealthTargetsEnabledFlag
            && !m_battleEndedFlag
            && !m_timeoutSequenceFlag;

        // マエストロ本体（火をつける対象）
        bool maestroTargetableFlag = canTargetAnyFlag
            && m_isUpperVisibleFlag
            && !m_maestroRetreatingFlag
            && !m_maestroRetreatedFlag;
        SetTargetableSafe(m_maestroTargetable, maestroTargetableFlag);

        // 左タンス上段: マエストロ引っ込み後に自動で閉まるためプレイヤー照準は常にOFF
        SetTargetableSafe(m_upperDrawerTargetable, false);

        // 右タンス上段（群れオバケの引き出し・閉める対象）
        bool rightUpperTargetableFlag = canTargetAnyFlag
            && !m_rightUpperDrawerLockedFlag
            && !m_rightUpperMovingFlag;
        SetTargetableSafe(m_rightUpperDrawerTargetable, rightUpperTargetableFlag);

        // 右タンス下段: 新仕様では閉じたまま未使用のため常にOFF
        SetTargetableSafe(m_lowerDrawerTargetable, false);
    }

    //--------------------------------------------------------------------
    // アニメーションフック（クリップ未実装時は仮演出へ安全フォールバック）
    //--------------------------------------------------------------------

    private bool HasAnimatorParameter(string paramName, AnimatorControllerParameterType paramType)
    {
        if (m_animator == null || !m_animator.isActiveAndEnabled || string.IsNullOrEmpty(paramName))
        {
            return false;
        }

        AnimatorControllerParameter[] parameters = m_animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].name == paramName && parameters[i].type == paramType)
            {
                return true;
            }
        }
        return false;
    }

    private bool HasAnimatorState(string stateName)
    {
        if (m_animator == null || !m_animator.isActiveAndEnabled || string.IsNullOrEmpty(stateName))
        {
            return false;
        }

        return m_animator.HasState(0, Animator.StringToHash(stateName));
    }

    private void ResetTriggerSafe(string triggerName)
    {
        if (HasAnimatorParameter(triggerName, AnimatorControllerParameterType.Trigger))
        {
            m_animator.ResetTrigger(triggerName);
        }
    }

    private void ResetAllAnimationTriggers()
    {
        ResetTriggerSafe(m_wonderTriggerName);
        ResetTriggerSafe(m_noticeTriggerName);
        ResetTriggerSafe(m_commandAttackTriggerName);
        ResetTriggerSafe(m_fireDamageTriggerName);
        ResetTriggerSafe(m_leaveTriggerName);
    }

    private void EnterIdleConductingState()
    {
        StopMaestroWonderMark();
        m_animStateType = CONDUCTOR_ANIM_STATE_TYPE.IDLE_CONDUCTING;
        m_idleReplayCooldown = 0f;

        if (m_animator != null && m_animator.isActiveAndEnabled)
        {
            ResetAllAnimationTriggers();
            m_animator.SetFloat("fSpeed", 1f);
            if (HasAnimatorState(m_idleConductStateName))
            {
                m_animator.Play(m_idleConductStateName, 0, 0f);
                m_animator.Update(0f);
            }
        }
    }

    private void UpdateIdleConductingAnimation()
    {
        if (m_animator == null || !m_animator.isActiveAndEnabled || !HasAnimatorState(m_idleConductStateName))
        {
            return;
        }

        AnimatorStateInfo stateInfo = m_animator.GetCurrentAnimatorStateInfo(0);
        if (stateInfo.loop)
        {
            return;
        }

        if (stateInfo.normalizedTime >= 0.98f)
        {
            m_idleReplayCooldown += Time.deltaTime;
            if (m_idleReplayCooldown >= m_idleConductReplayInterval)
            {
                m_idleReplayCooldown = 0f;
                m_animator.SetFloat("fSpeed", 1f);
                m_animator.Play(m_idleConductStateName, 0, 0f);
            }
        }
    }

    // 群れオバケの引き出しが閉まった時に不思議がるモーション（ghost_conductor_wonder_clip → ghost_conductor_wonder_roop_clip ループ）へ移行する
    private void EnterWonderState()
    {
        if (!m_isUpperVisibleFlag || m_maestroRetreatingFlag || m_maestroRetreatedFlag || m_timeoutSequenceFlag || m_battleEndedFlag)
        {
            return;
        }

        if (m_animStateType != CONDUCTOR_ANIM_STATE_TYPE.IDLE_CONDUCTING)
        {
            return;
        }

        m_animStateType = CONDUCTOR_ANIM_STATE_TYPE.WONDERING;
        m_facePlayerFlag = false;
        StopMaestroWonderMark();

        if (m_animator != null && m_animator.isActiveAndEnabled)
        {
            ResetAllAnimationTriggers();
            m_animator.SetFloat("fSpeed", 1f);
            if (HasAnimatorParameter(m_wonderTriggerName, AnimatorControllerParameterType.Trigger))
            {
                m_animator.SetTrigger(m_wonderTriggerName);
            }
            else if (HasAnimatorState(m_wonderStateName))
            {
                m_animator.Play(m_wonderStateName, 0, 0f);
                m_animator.Update(0f);
            }
        }
    }

    // 時間切れでこちらに気づくアニメーション（ghost_conductor_aware_clip）
    private IEnumerator PlayNoticeAnimationCoroutine(Transform playerTransform)
    {
        StopMaestroWonderMark();
        m_animStateType = CONDUCTOR_ANIM_STATE_TYPE.NOTICING_PLAYER;
        m_playerLookTarget = playerTransform != null ? playerTransform : (Camera.main != null ? Camera.main.transform : null);

        bool usedNoticeAnimFlag = false;
        if (HasAnimatorParameter(m_noticeTriggerName, AnimatorControllerParameterType.Trigger))
        {
            ResetAllAnimationTriggers();
            m_animator.SetFloat("fSpeed", 1f);
            m_animator.SetTrigger(m_noticeTriggerName);
            usedNoticeAnimFlag = true;
        }
        else if (HasAnimatorState(m_noticeStateName))
        {
            ResetAllAnimationTriggers();
            m_animator.SetFloat("fSpeed", 1f);
            m_animator.Play(m_noticeStateName, 0, 0f);
            usedNoticeAnimFlag = true;
        }

        // 専用クリップ側で顔を振り向くため、通常は本体回転を止めて二重回転を防ぐ
        m_facePlayerFlag = !usedNoticeAnimFlag || m_rotateBodyDuringNoticeFlag;

        if (!usedNoticeAnimFlag && m_animator != null && m_animator.isActiveAndEnabled)
        {
            // 仮演出：一瞬ピタッと動きを止めて振り向く
            m_animator.SetFloat("fSpeed", 0f);
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.1f, m_noticeDuration);
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    // 突撃命令で指揮棒を振るアニメーション（ghost_conductor_attack_clip）
    private IEnumerator PlayCommandChargeAnimationCoroutine()
    {
        StopMaestroWonderMark();
        m_animStateType = CONDUCTOR_ANIM_STATE_TYPE.COMMAND_ATTACK;
        m_facePlayerFlag = true;

        if (HasAnimatorParameter(m_commandAttackTriggerName, AnimatorControllerParameterType.Trigger))
        {
            ResetAllAnimationTriggers();
            m_animator.SetFloat("fSpeed", 1f);
            m_animator.SetTrigger(m_commandAttackTriggerName);
        }
        else if (HasAnimatorState(m_commandAttackStateName))
        {
            ResetAllAnimationTriggers();
            m_animator.SetFloat("fSpeed", 1f);
            m_animator.Play(m_commandAttackStateName, 0, 0f);
            m_animator.Update(0f);
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.1f, m_commandAttackDuration);
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    // 火をつけるを食らったアニメーション（約1秒）→ 引き出しへ逃げるアニメーションへ移行
    private IEnumerator PlayFireRetreatAnimationCoroutine()
    {
        StopMaestroWonderMark();
        m_animStateType = CONDUCTOR_ANIM_STATE_TYPE.FIRE_RETREAT;
        m_facePlayerFlag = false;

        bool hasDamageAnimFlag = false;
        if (HasAnimatorParameter(m_fireDamageTriggerName, AnimatorControllerParameterType.Trigger))
        {
            ResetAllAnimationTriggers();
            m_animator.SetFloat("fSpeed", 1f);
            m_animator.SetTrigger(m_fireDamageTriggerName);
            hasDamageAnimFlag = true;
        }
        else if (HasAnimatorState(m_fireDamageStateName))
        {
            ResetAllAnimationTriggers();
            m_animator.SetFloat("fSpeed", 1f);
            m_animator.Play(m_fireDamageStateName, 0, 0f);
            hasDamageAnimFlag = true;
        }

        Vector3 baseLocalPos = transform.localPosition;
        float elapsed = 0f;
        float damageDuration = Mathf.Max(0.05f, m_fireDamageDuration);
        while (elapsed < damageDuration)
        {
            elapsed += Time.deltaTime;
            if (!hasDamageAnimFlag && m_fireShakeAmplitude > 0f)
            {
                float shakeX = Mathf.Sin(elapsed * 55f) * m_fireShakeAmplitude;
                float shakeZ = Mathf.Cos(elapsed * 47f) * m_fireShakeAmplitude * 0.5f;
                transform.localPosition = baseLocalPos + new Vector3(shakeX, 0f, shakeZ);
            }
            yield return null;
        }

        transform.localPosition = baseLocalPos;

        yield return StartCoroutine(PlayLeaveAnimationCoroutine());
    }

    // 引き出しへ逃げるアニメーション（ghost_conductor_leave_clip）を再生して非表示にする
    private IEnumerator PlayLeaveAnimationCoroutine()
    {
        bool hasLeaveAnimFlag = false;
        if (HasAnimatorParameter(m_leaveTriggerName, AnimatorControllerParameterType.Trigger))
        {
            ResetAllAnimationTriggers();
            m_animator.SetFloat("fSpeed", 1f);
            m_animator.SetTrigger(m_leaveTriggerName);
            hasLeaveAnimFlag = true;
        }
        else if (HasAnimatorState(m_leaveStateName))
        {
            ResetAllAnimationTriggers();
            m_animator.SetFloat("fSpeed", 1f);
            m_animator.Play(m_leaveStateName, 0, 0f);
            hasLeaveAnimFlag = true;
        }

        if (hasLeaveAnimFlag)
        {
            float totalDuration = Mathf.Max(0.1f, m_leaveDuration);
            float shrinkTail = Mathf.Clamp(m_leaveShrinkTailDuration, 0f, totalDuration);
            float preShrinkDuration = Mathf.Max(0f, totalDuration - shrinkTail);

            float elapsed = 0f;
            while (elapsed < preShrinkDuration)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (shrinkTail > 0f)
            {
                yield return StartShrinkSequence(shrinkTail);
            }
        }
        else
        {
            yield return StartShrinkSequence(m_shrinkDuration);
        }

        HideConductorImmediately();
    }

    // 突撃命令後に引き出しへ引っ込むアニメーション
    private IEnumerator PlayCommandRetreatAnimationCoroutine()
    {
        // 攻撃モーションの余韻が終わるまでは COMMAND_ATTACK のまま目線追従と正面向きを維持する
        if (m_postAttackRetreatDelay > 0f)
        {
            float delayElapsed = 0f;
            while (delayElapsed < m_postAttackRetreatDelay)
            {
                delayElapsed += Time.deltaTime;
                yield return null;
            }
        }

        m_animStateType = CONDUCTOR_ANIM_STATE_TYPE.RETREATING;
        m_facePlayerFlag = false;
        yield return StartCoroutine(PlayLeaveAnimationCoroutine());
    }

    //--------------------------------------------------------------------
    // プレイヤーアクション（マエストロに火／右引き出しを閉める）
    //--------------------------------------------------------------------

    // 互換入口（スタンドアロンで BattleStart が呼ばれた場合に照準を有効化）
    public void StartBattle()
    {
        EnsureInitialized();
        SetStealthTargetsEnabled(true);
    }

    // マエストロに「火をつける」が当たった時：引っ込み完了後に左タンス上段の引き出しも自動で閉める
    public void TriggerFireRetreat()
    {
        if (!CanHitMaestroWithFireFlag())
        {
            return;
        }

        if (m_fireRetreatCoroutine != null)
        {
            return;
        }

        m_fireRetreatCoroutine = StartCoroutine(RetreatMaestroByFireCoroutine());
    }

    public IEnumerator RetreatMaestroByFireCoroutine()
    {
        if (m_maestroRetreatingFlag || m_maestroRetreatedFlag || m_battleEndedFlag)
        {
            yield break;
        }

        m_maestroRetreatingFlag = true;
        UpdateDrawerTargetables();

        yield return StartCoroutine(PlayFireRetreatAnimationCoroutine());

        m_maestroRetreatingFlag = false;
        m_maestroRetreatedFlag = true;
        m_fireRetreatCoroutine = null;

        // 引っ込み終わったら左の引き出しも自動で閉める
        yield return StartCoroutine(CloseLeftUpperDrawerCoroutine());
    }

    private IEnumerator CloseLeftUpperDrawerCoroutine()
    {
        if (m_upperDrawerLockedFlag || m_leftUpperClosingFlag)
        {
            yield break;
        }

        m_leftUpperClosingFlag = true;
        UpdateDrawerTargetables();

        if (m_upperChestDrawer != null)
        {
            m_upperChestDrawer.CloseDrawer();
            yield return new WaitUntil(() => m_upperChestDrawer.IsMoveCoroutineFinished());
        }

        if (n_leftChestShaker != null)
        {
            n_leftChestShaker.StartUpperChestAnimation();
        }

        m_leftUpperClosingFlag = false;
        m_upperDrawerLockedFlag = true;
        m_leftDrawerCloseCoroutine = null;

        UpdateDrawerTargetables();
    }

    // 互換メソッド（左引き出し単独閉鎖）
    public IEnumerator LockUpperChest()
    {
        yield return StartCoroutine(CloseLeftUpperDrawerCoroutine());
    }

    // 右タンス上段（群れオバケの引き出し）を閉める：湧き出しが止まり、真ん中にいる群れオバケが四方に退散する
    public IEnumerator LockRightUpperChest()
    {
        if (m_rightUpperDrawerLockedFlag || m_rightUpperMovingFlag || m_battleEndedFlag)
        {
            yield break;
        }

        m_rightUpperMovingFlag = true;
        m_rightUpperClosingFlag = true;
        UpdateDrawerTargetables();

        // 群れオバケの湧き出しを停止
        if (m_swarmGhostManager != null)
        {
            m_swarmGhostManager.StopContinuousEmerge();
        }

        if (m_rightUpperChestDrawer != null)
        {
            m_rightUpperChestDrawer.CloseDrawer();
            yield return new WaitUntil(() => m_rightUpperChestDrawer.IsMoveCoroutineFinished());
        }

        if (n_rightChestShaker != null)
        {
            n_rightChestShaker.StartUpperChestAnimation();
        }

        m_rightUpperClosingFlag = false;
        m_rightUpperMovingFlag = false;
        m_rightUpperDrawerLockedFlag = true;

        // 群れオバケが出てくる引き出しが閉まったら、真ん中にいる群れオバケを四方へ退散させる
        if (m_swarmGhostManager != null)
        {
            m_swarmGhostManager.StartDisperseAllSwarmGhosts();
        }

        // マエストロがいる状態で群れの引き出しが閉まったら不思議がりモーションへ移行（最終フレームで停止）
        EnterWonderState();

        UpdateDrawerTargetables();
    }

    // 互換メソッド（新仕様では右下段未使用）
    public IEnumerator LockLowerChest()
    {
        m_lowerDrawerLockedFlag = true;
        UpdateDrawerTargetables();
        yield break;
    }

    //--------------------------------------------------------------------
    // 時間切れ 3 分岐シーケンス
    //--------------------------------------------------------------------

    public IEnumerator ExecuteTimeoutSequenceCoroutine(
        Transform playerTransform,
        Vector3 leftCorridorOrigin,
        Vector3 rightCorridorOrigin,
        System.Action onShowMaestroAlert = null,
        System.Action onFirstGhostReachPlayer = null)
    {
        m_timeoutSequenceFlag = true;
        SetStealthTargetsEnabled(false);
        StopRightEmergeAndDisperseEmergingOnTimeout();

        bool maestroRemainingFlag = !m_maestroRetreatedFlag && !m_maestroRetreatingFlag;
        bool rightDrawerOpenFlag = !m_rightUpperDrawerLockedFlag && !m_rightUpperClosingFlag;

        if (maestroRemainingFlag && rightDrawerOpenFlag)
        {
            // 分岐1：マエストロと群れオバケ両方残っている
            // びっくりマーク表示＋振り向く → 指揮棒を振る → 定位置の群れオバケ突撃 → マエストロ引っ込み＋左引き出し閉鎖
            PlayMaestroDetectedAlert();
            onShowMaestroAlert?.Invoke();
            yield return StartCoroutine(PlayNoticeAnimationCoroutine(playerTransform));
            yield return StartCoroutine(PlayCommandChargeAnimationCoroutine());

            bool chargeFinishedFlag = false;
            bool retreatFinishedFlag = false;

            if (m_swarmGhostManager != null)
            {
                StartCoroutine(m_swarmGhostManager.ChargeAndDestroyResidentGhostsCoroutine(
                    playerTransform,
                    onFirstGhostReachPlayer,
                    () => chargeFinishedFlag = true));
            }
            else
            {
                chargeFinishedFlag = true;
            }

            StartCoroutine(RetreatAndCloseLeftAfterCommandCoroutine(() => retreatFinishedFlag = true));

            yield return new WaitUntil(() => chargeFinishedFlag && retreatFinishedFlag);
        }
        else if (maestroRemainingFlag && !rightDrawerOpenFlag)
        {
            // 分岐2：マエストロのみ残っている（右引き出しは閉鎖済み）
            // びっくりマーク表示＋振り向く → 指揮棒を振る → 左右の廊下から群れオバケ突撃 → マエストロ引っ込み＋左引き出し閉鎖
            PlayMaestroDetectedAlert();
            onShowMaestroAlert?.Invoke();
            yield return StartCoroutine(PlayNoticeAnimationCoroutine(playerTransform));
            yield return StartCoroutine(PlayCommandChargeAnimationCoroutine());

            bool chargeFinishedFlag = false;
            bool retreatFinishedFlag = false;

            if (m_swarmGhostManager != null)
            {
                StartCoroutine(m_swarmGhostManager.SpawnAndChargeFromCorridorsCoroutine(
                    playerTransform,
                    leftCorridorOrigin,
                    rightCorridorOrigin,
                    true,
                    onFirstGhostReachPlayer,
                    () => chargeFinishedFlag = true));
            }
            else
            {
                chargeFinishedFlag = true;
            }

            StartCoroutine(RetreatAndCloseLeftAfterCommandCoroutine(() => retreatFinishedFlag = true));

            yield return new WaitUntil(() => chargeFinishedFlag && retreatFinishedFlag);
        }
        else if (!maestroRemainingFlag && rightDrawerOpenFlag)
        {
            // 分岐3：群れオバケのみ残っている（マエストロは火で引っ込み済み／引っ込み中）
            // 定位置の群れオバケがそのまま突撃
            bool chargeFinishedFlag = false;
            if (m_swarmGhostManager != null)
            {
                StartCoroutine(m_swarmGhostManager.ChargeAndDestroyResidentGhostsCoroutine(
                    playerTransform,
                    onFirstGhostReachPlayer,
                    () => chargeFinishedFlag = true));
            }
            else
            {
                chargeFinishedFlag = true;
            }

            yield return new WaitUntil(() => chargeFinishedFlag && !m_maestroRetreatingFlag && !m_leftUpperClosingFlag);
        }
        else
        {
            // 既に両方処理中だった場合は完了を待つ
            yield return new WaitUntil(() => !m_maestroRetreatingFlag && !m_leftUpperClosingFlag && !m_rightUpperClosingFlag);
        }
    }

    private IEnumerator RetreatAndCloseLeftAfterCommandCoroutine(System.Action onFinished)
    {
        if (!m_maestroRetreatedFlag)
        {
            m_maestroRetreatingFlag = true;
            yield return StartCoroutine(PlayCommandRetreatAnimationCoroutine());
            m_maestroRetreatingFlag = false;
            m_maestroRetreatedFlag = true;
        }

        if (!m_upperDrawerLockedFlag)
        {
            if (m_leftDrawerCloseCoroutine == null)
            {
                m_leftDrawerCloseCoroutine = StartCoroutine(CloseLeftUpperDrawerCoroutine());
            }
            yield return new WaitUntil(() => m_upperDrawerLockedFlag);
        }

        onFinished?.Invoke();
    }

    // 十字路通過時に右タンスの引き出しが開いていれば湧き出しを停止する
    public void StopRightEmergeOnPassThrough()
    {
        if (m_swarmGhostManager != null)
        {
            m_swarmGhostManager.StopContinuousEmerge();
        }
    }

    // 時間切れ時に右タンスからの湧き出しを止め、定位置へ移動中の群れオバケを退散させる
    public void StopRightEmergeAndDisperseEmergingOnTimeout()
    {
        if (m_swarmGhostManager != null)
        {
            m_swarmGhostManager.StopEmergeAndDisperseEmergingGhosts();
        }
    }

    //--------------------------------------------------------------------
    // 向き制御・スケール演出
    //--------------------------------------------------------------------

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

    // プレイヤー方向へ素早く振り向く（気づき時）
    private void TurnToPlayer()
    {
        Transform target = m_playerLookTarget != null ? m_playerLookTarget : (Camera.main != null ? Camera.main.transform : null);
        if (target == null)
        {
            return;
        }

        Vector3 targetPos = target.position;
        targetPos.y -= m_cameraHeightOffset * 0.25f;
        Vector3 direction = targetPos - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        // Visual が Y=180 回転しているため -direction 側がモデル正面
        Quaternion targetRotation = Quaternion.LookRotation(-direction.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            m_noticeTurnSpeed * Time.deltaTime
        );
    }

    private Coroutine StartShrinkSequence()
    {
        return StartShrinkSequence(m_shrinkDuration);
    }

    private Coroutine StartShrinkSequence(float duration)
    {
        if (m_scaleCoroutine != null)
        {
            StopCoroutine(m_scaleCoroutine);
            m_scaleCoroutine = null;
        }

        m_scaleCoroutine = StartCoroutine(ShrinkCoroutine(duration));
        return m_scaleCoroutine;
    }

    private IEnumerator ShrinkCoroutine(float duration)
    {
        Vector3 startScale = transform.localScale;
        float elapsed = 0f;

        if (duration <= 0f)
        {
            transform.localScale = Vector3.zero;
            m_scaleCoroutine = null;
            yield break;
        }

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easedT = Easing.EaseInSine(t);
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, easedT);
            yield return null;
        }

        transform.localScale = Vector3.zero;
        m_scaleCoroutine = null;
    }

    //--------------------------------------------------------------------
    // クリア・退散・参照取得
    //--------------------------------------------------------------------

    // バトル終了／クリア開始時のロック・照準停止処理
    public void PrepareBattleClear()
    {
        m_battleEndedFlag = true;
        m_stealthTargetsEnabledFlag = false;
        StopMaestroWonderMark();

        SetTargetableSafe(m_maestroTargetable, false);
        SetTargetableSafe(m_upperDrawerTargetable, false);
        SetTargetableSafe(m_rightUpperDrawerTargetable, false);
        SetTargetableSafe(m_lowerDrawerTargetable, false);

        if (m_swarmGhostManager != null)
        {
            m_swarmGhostManager.StopContinuousEmerge();
        }
    }

    // 群れお化けを四方へ段階的に退散させる
    public IEnumerator DisperseAllSwarmGhostsCoroutine(System.Action onPathClearedCallback = null)
    {
        if (m_swarmGhostManager == null)
        {
            onPathClearedCallback?.Invoke();
            yield break;
        }

        yield return StartCoroutine(m_swarmGhostManager.DisperseAllSwarmGhostsCoroutine(onPathClearedCallback));
    }

    public void RemoveAllSwarmGhosts()
    {
        if (m_swarmGhostManager != null)
        {
            m_swarmGhostManager.RemoveAllSwarmGhosts();
        }
    }

    public void DeactivateAllSwarmGhosts()
    {
        if (m_swarmGhostManager != null)
        {
            m_swarmGhostManager.DeactivateAllSwarmGhosts();
        }
    }

    public void PlayMaestroDetectedAlert()
    {
        StopMaestroWonderMark();

        if (m_maestroAlertEffect == null)
        {
            m_maestroAlertEffect = GetComponentInChildren<DetectedAlertEffect>(true);
        }

        if (m_maestroAlertEffect != null)
        {
            m_maestroAlertEffect.PlayDetectedAlerts();
        }
    }

    // 不思議がりループ（ghost_conductor_wonder_roop_clip）の傾きタイミングに合わせてはてなマークを再生する
    private void UpdateWonderMarkEffect()
    {
        if (m_animator == null || !m_animator.isActiveAndEnabled)
        {
            return;
        }

        if (m_maestroWonderEffect == null || string.IsNullOrEmpty(m_wonderLoopStateName))
        {
            return;
        }

        if (m_wonderTiltNormalizedTimes == null || m_wonderTiltNormalizedTimes.Length == 0)
        {
            return;
        }

        AnimatorStateInfo wonderLoopStateInfo = default;
        bool inWonderLoopFlag = false;

        if (m_animator.IsInTransition(0))
        {
            AnimatorStateInfo nextStateInfo = m_animator.GetNextAnimatorStateInfo(0);
            if (nextStateInfo.IsName(m_wonderLoopStateName))
            {
                wonderLoopStateInfo = nextStateInfo;
                inWonderLoopFlag = true;
            }
        }

        if (!inWonderLoopFlag)
        {
            AnimatorStateInfo currentStateInfo = m_animator.GetCurrentAnimatorStateInfo(0);
            if (currentStateInfo.IsName(m_wonderLoopStateName))
            {
                wonderLoopStateInfo = currentStateInfo;
                inWonderLoopFlag = true;
            }
        }

        if (!inWonderLoopFlag)
        {
            return;
        }

        float currentNormalizedTime = Mathf.Max(0f, wonderLoopStateInfo.normalizedTime);
        float previousNormalizedTime = m_lastWonderLoopNormalizedTime < 0f
            ? -0.0001f
            : m_lastWonderLoopNormalizedTime;

        if (currentNormalizedTime < previousNormalizedTime)
        {
            previousNormalizedTime = -0.0001f;
        }

        int startLoopIndex = Mathf.Max(0, Mathf.FloorToInt(previousNormalizedTime));
        int endLoopIndex = Mathf.Max(0, Mathf.FloorToInt(currentNormalizedTime));
        bool shouldTriggerMarkFlag = false;

        for (int i = 0; i < m_wonderTiltNormalizedTimes.Length && !shouldTriggerMarkFlag; i++)
        {
            float triggerFraction = Mathf.Clamp(m_wonderTiltNormalizedTimes[i], 0f, 0.999f);
            for (int loopIndex = startLoopIndex; loopIndex <= endLoopIndex; loopIndex++)
            {
                float triggerTime = loopIndex + triggerFraction;
                if (triggerTime > previousNormalizedTime && triggerTime <= currentNormalizedTime)
                {
                    shouldTriggerMarkFlag = true;
                    break;
                }
            }
        }

        m_lastWonderLoopNormalizedTime = currentNormalizedTime;

        if (shouldTriggerMarkFlag)
        {
            PlayMaestroWonderMark();
        }
    }

    public void PlayMaestroWonderMark()
    {
        if (m_maestroWonderEffect != null)
        {
            m_maestroWonderEffect.PlayDetectedAlerts(false);
        }
    }

    public void StopMaestroWonderMark()
    {
        m_lastWonderLoopNormalizedTime = -1f;

        if (m_maestroWonderEffect != null)
        {
            m_maestroWonderEffect.StopAndHideAlerts();
        }
    }

    public bool HasBuiltInAlertEffectFlag()
    {
        if (m_maestroAlertEffect == null)
        {
            m_maestroAlertEffect = GetComponentInChildren<DetectedAlertEffect>(true);
        }

        return m_maestroAlertEffect != null && m_maestroAlertEffect.SlotCount > 0;
    }

    public Vector3 GetMaestroAlertWorldPosition()
    {
        return transform.position + m_alertAnchorOffset;
    }

    public Vector3 GetEncounterLookCenterWorldPosition()
    {
        if (m_upperChestDrawer != null && m_rightUpperChestDrawer != null)
        {
            Vector3 mid = (m_upperChestDrawer.transform.position + m_rightUpperChestDrawer.transform.position) * 0.5f;
            mid.y += 0.65f;
            return mid;
        }

        return transform.position + Vector3.up * 0.5f;
    }

    // マエストロ引っ込み（＋左引き出し閉鎖）＆右引き出し閉鎖の両方が完了したか
    public bool AreAllDrawersClosedFlag()
    {
        return m_maestroRetreatedFlag
            && m_upperDrawerLockedFlag
            && m_rightUpperDrawerLockedFlag;
    }

    // 両方とも既に解決済み、または解決アニメーション進行中か（時間切れギリギリ猶予用）
    public bool IsBothResolvedOrClosingFlag()
    {
        bool maestroDoneOrGoingFlag = m_maestroRetreatedFlag || m_maestroRetreatingFlag;
        bool rightDoneOrGoingFlag = m_rightUpperDrawerLockedFlag || m_rightUpperClosingFlag;
        return maestroDoneOrGoingFlag && rightDoneOrGoingFlag;
    }

    public bool CanHitMaestroWithFireFlag()
    {
        return m_stealthTargetsEnabledFlag
            && !m_battleEndedFlag
            && !m_timeoutSequenceFlag
            && m_isUpperVisibleFlag
            && !m_maestroRetreatingFlag
            && !m_maestroRetreatedFlag;
    }

    public bool CanCloseLeftUpperDrawerFlag()
    {
        return false;
    }

    public bool CanCloseRightUpperDrawerFlag()
    {
        return m_stealthTargetsEnabledFlag
            && !m_battleEndedFlag
            && !m_timeoutSequenceFlag
            && !m_rightUpperDrawerLockedFlag
            && !m_rightUpperMovingFlag;
    }

    public bool CanCloseRightLowerDrawerFlag()
    {
        return false;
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

    public bool GetMaestroRetreatedFlag()
    {
        return m_maestroRetreatedFlag;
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
