using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class PoltergeistController : EnemyBase
{
    [SerializeField] StateMachine m_stateMachine;

    [SerializeField] QuizMasterData m_masterData;

    [SerializeField] List<QuizController> m_quizControllers;
    [SerializeField] List<TargetableObject> m_selectStateColliders;
    [SerializeField] List<TargetableObject> m_stunStateColliders;
    [SerializeField] List<BodyPartMover> m_upperBody;
    [SerializeField] List<BodyPartMover> m_legs;

    [Header("攻撃設定")]
    [SerializeField] Transform m_target;
    [SerializeField] List<GameObject> m_shotObjectPrefabs = new List<GameObject>();
    [SerializeField] bool m_useFixedFlightDuration = true;
    [SerializeField] float m_flightDuration = 1.2f;
    [SerializeField] float m_projectileSpeed = 12.0f;
    [SerializeField] float m_arcHeight = 2.5f;
    [SerializeField] byte m_defaultAttackDamage = 1;

    [Header("移動先読み設定（トロッコ戦闘対応）")]
    [SerializeField] bool m_useTargetPrediction = true;
    [SerializeField] float m_leadTimeMultiplier = 1.0f;
    [SerializeField] float m_extraLeadTime = 0.0f;
    [SerializeField] Vector3 m_targetOffset = Vector3.zero;

    [Header("サイズ・アンカー配置調整")]
    [SerializeField, Range(0.1f, 2.0f), Tooltip("各パーツ（頭・手・足）の大きさ倍率（1.0で元のサイズ）")]
    float m_bodyPartScaleMultiplier = 1.0f;
    [SerializeField, Range(0.0f, 1.0f), Tooltip("アンカーを中心へ寄せる割合（0=元の位置、1=完全に中心）")]
    float m_anchorCenterPull = 0.0f;
    [SerializeField, Tooltip("アンカー配置の軸別倍率（X=左右、Y=上下、Z=前後。通常は1,1,1）")]
    Vector3 m_anchorSpreadAxisScale = Vector3.one;

    [SerializeField] UnityEvent m_onDeadEvent;

    List<BodyPartMover> m_wholeBody;

    float m_appliedBodyPartScaleMultiplier = float.NaN;
    float m_appliedAnchorCenterPull = float.NaN;
    Vector3 m_appliedAnchorSpreadAxisScale = new Vector3(float.NaN, float.NaN, float.NaN);

    int m_attackedCount = 0;

    Transform m_trackedTarget;
    Vector3 m_previousTargetPosition;
    Vector3 m_estimatedTargetVelocity;
    bool m_hasTargetPositionSample;

    public bool WasDefeated { get; private set; }

    // スポナーからの呼び出し用初期化関数
    public override void Initialize() 
    {
        WasDefeated = false;
    }

    // バトル開始時の処理を行う関数
    public override void BattleStart() 
    {
        WasDefeated = false;
        ChangeState("Encounter");
    }

    // バトル終了時の処理を行う関数
    public override void BattleEnd() 
    {
        SelectStateCollidersActivateFlag(false);
        StunStateCollidersActivateFlag(false);
        if (m_activeEnemyManager != null)
        {
            m_activeEnemyManager.RemoveActiveEnemy(this);
        }
    }

    /// <summary>撃破完了を BattleManager / ActiveEnemyManager へ通知する。</summary>
    public void NotifyBattleDefeated()
    {
        WasDefeated = true;
        if (m_activeEnemyManager != null)
        {
            m_activeEnemyManager.RemoveActiveEnemy(this);
        }
    }

    protected override void Awake()
    {
        base.Awake();
        EnsureWholeBody();
        ApplyBodyLayoutIfNeeded(true);
    }

    private void Start()
    {
        EnsureWholeBody();
        ApplyBodyLayoutIfNeeded(false);

        foreach (BodyPartMover leg in m_legs)
        {
            if (leg != null)
            {
                leg.SetIsLegHint(true);
            }
        }

        SelectStateCollidersActivateFlag(false);
        StunStateCollidersActivateFlag(false);
        SetBodyPartsPosition(new Vector3(0, -5, 0));
    }

    private void EnsureWholeBody()
    {
        if (m_wholeBody == null)
        {
            m_wholeBody = m_upperBody.Concat(m_legs).ToList();
        }
    }

    public void ApplyBodyLayoutIfNeeded(bool force = false)
    {
        if (!force &&
            Mathf.Approximately(m_appliedBodyPartScaleMultiplier, m_bodyPartScaleMultiplier) &&
            Mathf.Approximately(m_appliedAnchorCenterPull, m_anchorCenterPull) &&
            m_appliedAnchorSpreadAxisScale == m_anchorSpreadAxisScale)
        {
            return;
        }

        EnsureWholeBody();

        m_appliedBodyPartScaleMultiplier = m_bodyPartScaleMultiplier;
        m_appliedAnchorCenterPull = m_anchorCenterPull;
        m_appliedAnchorSpreadAxisScale = m_anchorSpreadAxisScale;

        float spread = 1.0f - Mathf.Clamp01(m_anchorCenterPull);
        Vector3 anchorSpread = m_anchorSpreadAxisScale * spread;

        foreach (BodyPartMover part in m_wholeBody)
        {
            if (part != null)
            {
                part.ApplyLayoutScale(anchorSpread, m_bodyPartScaleMultiplier);
            }
        }
    }

    private void Update()
    {
        ApplyBodyLayoutIfNeeded(false);

        if (Input.GetKeyDown(KeyCode.P))
        {
            ChangeState("Encounter");
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            ChangeState("Stun");
        }

        if (Input.GetKeyDown(KeyCode.K))
        {
            ChangeState("Death");
        }

        UpdateTargetVelocityTracking();
    }

    private void UpdateTargetVelocityTracking()
    {
        Transform target = ResolveTargetTransform();
        if (target == null)
        {
            m_trackedTarget = null;
            m_hasTargetPositionSample = false;
            m_estimatedTargetVelocity = Vector3.zero;
            return;
        }

        Vector3 currentPosition = target.position;
        if (m_trackedTarget != target || !m_hasTargetPositionSample)
        {
            m_trackedTarget = target;
            m_previousTargetPosition = currentPosition;
            m_estimatedTargetVelocity = Vector3.zero;
            m_hasTargetPositionSample = true;
            return;
        }

        if (Time.deltaTime > 0.0001f)
        {
            Vector3 rawVelocity = (currentPosition - m_previousTargetPosition) / Time.deltaTime;
            m_estimatedTargetVelocity = Vector3.Lerp(m_estimatedTargetVelocity, rawVelocity, 0.35f);
            m_previousTargetPosition = currentPosition;
        }
    }

    public void ChangeState(string stateName) 
    {
        if (m_stateMachine == null) 
        {
            return;
        }

        m_stateMachine.ChangeState(stateName);
    }

    public void SetAnimationTrigger(string triggerName)
    {
        foreach (BodyPartMover part in m_wholeBody)
        {
            if (part != null)
            {
                Animator animator = part.GetAnimator();
                if (animator != null)
                {
                    animator.SetTrigger(triggerName);
                }
            }
        }
    }

    public void ResetAnimationTrigger(string triggerName)
    {
        foreach (BodyPartMover part in m_wholeBody)
        {
            if (part != null)
            {
                Animator animator = part.GetAnimator();
                if (animator != null)
                {
                    animator.ResetTrigger(triggerName);
                }
            }
        }
    }

    public void SetBodyMeshFlag(bool flag) 
    {
        foreach (BodyPartMover part in m_wholeBody)
        {
            if (part != null)
            {
                part.SetMeshActiveFlag(flag);
            }
        }
    }

    public void AddAttackedCount() 
    {
        m_attackedCount++;
    }

    public int GetAttackedCount() 
    {
        return m_attackedCount;
    }

    public void ShootObjectToPlayer()
    {
        List<QuizController> frames = GetUnAttackedPictureFramesLeftToRight();
        foreach (QuizController frame in frames)
        {
            ShootObjectFromFrame(frame);
        }
    }

    /// 全額縁の被攻撃フラグをリセットする（Select開始時に呼ぶ）
    public void ResetPictureFrameAttackedFlags()
    {
        if (m_quizControllers == null)
        {
            return;
        }

        foreach (QuizController controller in m_quizControllers)
        {
            if (controller != null)
            {
                controller.ResetAttackedState();
            }
        }
    }

    // SelectStateで攻撃を当てられていない額縁を、プレイヤー視点で左から順に取得する
    public List<QuizController> GetUnAttackedPictureFramesLeftToRight()
    {
        List<QuizController> result = new List<QuizController>();
        if (m_quizControllers == null)
        {
            return result;
        }

        foreach (QuizController controller in m_quizControllers)
        {
            if (controller == null || controller.IsAttacked())
            {
                continue;
            }

            result.Add(controller);
        }

        return result;
    }

    // 指定した額縁からプレイヤー（移動時は先読み位置）へ弧を描く投射物を発射する
    public PoltergeistAttackProjectile ShootObjectFromFrame(QuizController frame)
    {
        if (frame == null)
        {
            return null;
        }

        Vector3 spawnPosition = frame.GetShootPosition();
        Transform targetTransform = ResolveTargetTransform();

        // 発射位置とターゲット位置から、弾道の目標位置と飛行時間を計算する
        CalculateShotTrajectory(spawnPosition, targetTransform, out Vector3 aimPosition, out float flightDuration);

        GameObject projectileInstance = InstantiateShotObject(spawnPosition);

        if (projectileInstance == null)
        {
            return null;
        }

        PoltergeistAttackProjectile projectile = projectileInstance.GetComponent<PoltergeistAttackProjectile>();

        if (projectile == null)
        {
            projectile = projectileInstance.AddComponent<PoltergeistAttackProjectile>();
        }

        byte damage = ResolveAttackDamage();

        projectile.Launch(spawnPosition, aimPosition, flightDuration, m_arcHeight, damage, targetTransform);

        return projectile;
    }

    public Transform ResolveTargetTransform()
    {
        if (m_target != null)
        {
            return m_target;
        }

        return null;
    }

    
    /// 指定秒数後のターゲット予測位置を返す（トロッコ移動時はスプライン先読み、それ以外は速度ベース予測）
    public Vector3 PredictTargetPosition(Transform targetTransform, float leadTimeSeconds)
    {
        if (targetTransform == null)
        {
            return transform.position + transform.forward * 5.0f + m_targetOffset;
        }

        Vector3 basePosition = targetTransform.position + m_targetOffset;
        if (!m_useTargetPrediction || leadTimeSeconds <= 0.0f)
        {
            return basePosition;
        }

        CartController cart = targetTransform.GetComponentInParent<CartController>();
        if (cart != null)
        {
            if (!cart.IsMoving)
            {
                return basePosition;
            }

            Vector3 cartMoveDelta = cart.PredictPositionAfter(leadTimeSeconds) - cart.transform.position;
            return basePosition + cartMoveDelta;
        }

        return basePosition + m_estimatedTargetVelocity * leadTimeSeconds;
    }

    private void CalculateShotTrajectory(
        Vector3 spawnPosition,
        Transform targetTransform,
        out Vector3 aimPosition,
        out float flightDuration)
    {
        Vector3 baseTargetPos = targetTransform != null
            ? targetTransform.position + m_targetOffset
            : transform.position + transform.forward * 5.0f + m_targetOffset;

        if (m_useFixedFlightDuration || m_projectileSpeed <= 0.01f)
        {
            flightDuration = Mathf.Max(0.1f, m_flightDuration);
            float leadTime = m_useTargetPrediction
                ? Mathf.Max(0.0f, flightDuration * m_leadTimeMultiplier + m_extraLeadTime)
                : 0.0f;
            aimPosition = PredictTargetPosition(targetTransform, leadTime);
            return;
        }

        float speed = Mathf.Max(0.1f, m_projectileSpeed);
        flightDuration = Mathf.Max(0.1f, Vector3.Distance(spawnPosition, baseTargetPos) / speed);
        aimPosition = baseTargetPos;

        if (!m_useTargetPrediction)
        {
            return;
        }

        for (int i = 0; i < 3; i++)
        {
            float leadTime = Mathf.Max(0.0f, flightDuration * m_leadTimeMultiplier + m_extraLeadTime);
            aimPosition = PredictTargetPosition(targetTransform, leadTime);
            flightDuration = Mathf.Max(0.1f, Vector3.Distance(spawnPosition, aimPosition) / speed);
        }
    }

    private GameObject InstantiateShotObject(Vector3 spawnPosition)
    {
        GameObject prefab = SelectShotObjectPrefab();

        if (prefab != null)
        {
            return Instantiate(prefab, spawnPosition, Quaternion.identity);
        }

        return null;
    }

    //ランダムに発射オブジェクト取得
    private GameObject SelectShotObjectPrefab()
    {
        int randomIndex = Random.Range(0, m_shotObjectPrefabs.Count);

        return m_shotObjectPrefabs[randomIndex];
    }

    private byte ResolveAttackDamage()
    {
        if (m_enemyData != null && m_enemyData.m_attack > 0)
        {
            return m_enemyData.m_attack;
        }

        return m_defaultAttackDamage;
    }

    //額縁が全て攻撃されたか
    public void CheckIfIsAllPictureFrameAttacked() 
    {
        foreach (TargetableObject collider in m_selectStateColliders) 
        {
            if (collider == null) 
            {
                continue;
            }

            if(collider.IsTargetable())
            {
                return;
            }
        }

        //スタン状態へ
        ChangeState("Stun");
    }

    public void StunColliderHitProcess() 
    {
        m_attackedCount++;

        CameraManager.Instance.ShakeCamera(1.0f, 10);

        StunStateCollidersActivateFlag(false);

        ChangeState("Attacked");
    }

    public void SelectStateCollidersActivateFlag(bool flag) 
    {
        ActiveAllPictureFrameCollider(m_selectStateColliders, flag);
    }

    public void StunStateCollidersActivateFlag(bool flag)
    {
        ActiveAllPictureFrameCollider(m_stunStateColliders, flag);
    }

    //額縁のコライダーをまた狙えるようにする
    private void ActiveAllPictureFrameCollider(List<TargetableObject> colliderList, bool activeFlag)
    {
        foreach (TargetableObject collider in colliderList)
        {
            if (collider == null)
            {
                continue;
            }

            collider.SetTargetable(activeFlag);
            collider.gameObject.SetActive(activeFlag);
        }
    }

    public void SetBodyPartsPosition(Vector3 position) 
    {
        foreach (BodyPartMover part in m_wholeBody) 
        {
            Vector3 movePosition = part.GetAnchorPosition() + position;
            part.SetAnchorPosition(movePosition);
        }
    }

    //全部移動
    public void MoveAllParts(Vector3 targetPosition,float duration) 
    {
        StartCoroutine(MoveAllPartsRoutine(targetPosition, duration));
    }

    public IEnumerator MoveAllPartsRoutine(Vector3 targetPosition, float duration) 
    {
        float elapsedTime = 0;

        Vector3[] startPosition = new Vector3[m_wholeBody.Count];
        Vector3[] endPosition = new Vector3[m_wholeBody.Count];

        for (int i = 0; i < m_wholeBody.Count; i++)
        {
            startPosition[i] = m_wholeBody[i].GetAnchorPosition();
            endPosition[i] = startPosition[i] + targetPosition;
        }

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float rate = Easing.EaseInOutCubic(elapsedTime / duration);

            rate = Mathf.Clamp01(rate);

            for (int i = 0; i < m_wholeBody.Count; i++)
            {
                Vector3 position = Vector3.Lerp(startPosition[i], endPosition[i], rate);
                m_wholeBody[i].SetAnchorPosition(position);
            }

            yield return null;
        }
    }

    //上半身移動
    public IEnumerator MoveUpperBody(Vector3 targetPosition, float duration)
    {
        yield return MoveBodyPartsRoutine(m_upperBody,targetPosition, duration);
    }

    //足移動
    public IEnumerator MoveLegs(Vector3 targetPosition, float duration)
    {
        yield return MoveBodyPartsRoutine(m_legs, targetPosition, duration);
    }

    //初期位置基準のオフセットへ全部移動（ループ時に足などがズレ続けないようにする）
    public IEnumerator MoveAllPartsToOffsetRoutine(Vector3 offsetFromStart, float duration)
    {
        yield return MoveBodyPartsToOffsetRoutine(m_wholeBody, offsetFromStart, duration);
    }

    //初期位置基準のオフセットへ上半身移動
    public IEnumerator MoveUpperBodyToOffsetRoutine(Vector3 offsetFromStart, float duration)
    {
        yield return MoveBodyPartsToOffsetRoutine(m_upperBody, offsetFromStart, duration);
    }

    private IEnumerator MoveBodyPartsToOffsetRoutine(List<BodyPartMover> parts, Vector3 offsetFromStart, float duration)
    {
        if (parts == null || parts.Count == 0)
        {
            yield break;
        }

        float elapsedTime = 0;

        Vector3[] startPosition = new Vector3[parts.Count];
        Vector3[] endPosition = new Vector3[parts.Count];

        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i] == null)
            {
                continue;
            }

            startPosition[i] = parts[i].GetAnchorPosition();
            endPosition[i] = parts[i].GetAnchorStartPosition() + offsetFromStart;
        }

        if (duration <= 0.0f)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i] != null)
                {
                    parts[i].SetAnchorPosition(endPosition[i]);
                }
            }
            yield break;
        }

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float rate = Easing.EaseInOutCubic(Mathf.Clamp01(elapsedTime / duration));

            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i] == null)
                {
                    continue;
                }

                Vector3 position = Vector3.Lerp(startPosition[i], endPosition[i], rate);
                parts[i].SetAnchorPosition(position);
            }

            yield return null;
        }

        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i] != null)
            {
                parts[i].SetAnchorPosition(endPosition[i]);
            }
        }
    }

    private IEnumerator MoveBodyPartsRoutine(List<BodyPartMover> parts, Vector3 targetPosition, float duration) 
    {
        float elapsedTime = 0;

        Vector3[] startPosition = new Vector3[parts.Count];
        Vector3[] endPosition = new Vector3[parts.Count];

        for (int i = 0; i < parts.Count; i++)
        {
            startPosition[i] = parts[i].GetAnchorPosition();
            endPosition[i] = startPosition[i] + targetPosition;
        }

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float rate = Easing.EaseInOutCubic(elapsedTime / duration);

            rate = Mathf.Clamp01(rate);

            for (int i = 0; i < parts.Count; i++)
            {
                Vector3 position = Vector3.Lerp(startPosition[i], endPosition[i], rate);
                parts[i].SetAnchorPosition(position);
            }

            yield return null;
        }
    }

    public IEnumerator ResetBodyPartsPosition(float duration) 
    {
        yield return ResetBodyPartsPositionRoutine(duration);
    }

    //体の各パーツを元の位置に戻す
    IEnumerator ResetBodyPartsPositionRoutine(float duration) 
    {
        float elapsedTime = 0;

        Vector3[] startPosition = new Vector3[m_wholeBody.Count];
        Vector3[] endPosition = new Vector3[m_wholeBody.Count];

        for (int i = 0; i < m_wholeBody.Count; i++)
        {
            startPosition[i] = m_wholeBody[i].GetAnchorPosition();
            endPosition[i] = m_wholeBody[i].GetAnchorStartPosition();
        }

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float rate = Easing.EaseInOutCubic(elapsedTime / duration);

            rate = Mathf.Clamp01(rate);

            for (int i = 0; i < m_wholeBody.Count; i++)
            {
                Vector3 position = Vector3.Lerp(startPosition[i], endPosition[i], rate);
                m_wholeBody[i].SetAnchorPosition(position);
            }

            yield return null;
        }
    }

    public void OnDeath() 
    {
        m_onDeadEvent?.Invoke();
    }

    public void StartPanting()
    {
        SetPanting(true);
    }

    public void StopPanting()
    {
        SetPanting(false);
    }

    public void SetPanting(bool isPanting)
    {
        if (m_wholeBody == null)
        {
            m_wholeBody = m_upperBody.Concat(m_legs).ToList();
        }

        foreach (BodyPartMover part in m_wholeBody)
        {
            if (part == null)
            {
                continue;
            }

            part.SetPanting(isPanting, isPanting);
        }
    }

    //被弾時の額縁回転・足バタバタ演出を開始する
    public void StartHitReaction(float duration)
    {
        if (m_wholeBody == null)
        {
            m_wholeBody = m_upperBody.Concat(m_legs).ToList();
        }

        foreach (BodyPartMover part in m_wholeBody)
        {
            if (part == null)
            {
                continue;
            }

            part.StartHitReaction(duration);
        }
    }

    //被弾演出を終了して通常の浮遊に戻す
    public void StopHitReaction(bool useTransition = false)
    {
        if (m_wholeBody == null)
        {
            return;
        }

        foreach (BodyPartMover part in m_wholeBody)
        {
            if (part == null)
            {
                continue;
            }

            part.StopHitReaction(useTransition);
        }
    }

    public void RegisterRandomQuizProcess() 
    {
        if (m_masterData == null || m_quizControllers == null)
        {
            return;
        }

        List<QuizData> registeredQuizData = new List<QuizData>();

        foreach (QuizController controller in m_quizControllers) 
        {
            if (controller == null)
            {
                continue;
            }

            QuizData quizData = m_masterData.GetRandomQuizData();

            if (quizData == null) 
            {
                continue;
            }

            int retryCount = 0;
            while (registeredQuizData.Contains(quizData) && retryCount < 32) 
            {
                quizData = m_masterData.GetRandomQuizData();
                retryCount++;
            }

            controller.SetQuizData(quizData);

            registeredQuizData.Add(quizData);
        }
    }

    //全額縁にクイズ用マテリアルを即時適用する
    public void ApplyQuizMaterialsToAllFrames()
    {
        if (m_quizControllers == null)
        {
            return;
        }

        foreach (QuizController controller in m_quizControllers)
        {
            if (controller != null)
            {
                controller.ApplyQuizMaterialImmediate();
            }
        }
    }

    //全額縁に元の絵マテリアルを即時適用する
    public void ApplyDefaultMaterialsToAllFrames()
    {
        if (m_quizControllers == null)
        {
            return;
        }

        foreach (QuizController controller in m_quizControllers)
        {
            if (controller != null)
            {
                controller.ApplyDefaultMaterialImmediate();
            }
        }
    }

    //全額縁を渦演出でクイズ用マテリアルへ切り替える
    public void StartSwirlAllFramesToQuizMaterial(float duration = -1.0f)
    {
        if (m_quizControllers == null)
        {
            return;
        }

        foreach (QuizController controller in m_quizControllers)
        {
            if (controller != null)
            {
                controller.StartSwirlToQuizMaterial(duration);
            }
        }
    }

    //全額縁を渦演出で元の絵マテリアルへ切り替える（開始のみ）
    public void StartSwirlAllFramesToDefaultMaterial(float duration = -1.0f)
    {
        if (m_quizControllers == null)
        {
            return;
        }

        foreach (QuizController controller in m_quizControllers)
        {
            if (controller != null)
            {
                controller.StartSwirlToDefaultMaterial(duration);
            }
        }
    }

    //全額縁を渦演出で元の絵マテリアルへ切り替えて完了まで待機する
    public IEnumerator SwirlAllFramesToDefaultMaterialRoutine(float duration = -1.0f)
    {
        if (m_quizControllers == null || m_quizControllers.Count == 0)
        {
            yield break;
        }

        StartSwirlAllFramesToDefaultMaterial(duration);

        bool isAnySwirling = true;
        while (isAnySwirling)
        {
            isAnySwirling = false;
            foreach (QuizController controller in m_quizControllers)
            {
                if (controller != null && controller.IsSwirling())
                {
                    isAnySwirling = true;
                    break;
                }
            }

            if (isAnySwirling)
            {
                yield return null;
            }
        }
    }

    //撃破演出：全額縁をそれぞれ上方向に向かせて完了まで待機する
    public IEnumerator LookUpAllBodyPartsForDeathRoutine(float duration, float lookUpAngleX, float staggerInterval, float tiltAngleZ, float yawAngleY, float bobAmplitudeY = 0.15f, float bobFrequency = 2.2f)
    {
        if (m_wholeBody == null)
        {
            m_wholeBody = m_upperBody.Concat(m_legs).ToList();
        }

        List<BodyPartMover> validParts = new List<BodyPartMover>();
        for (int i = 0; i < m_wholeBody.Count; i++)
        {
            if (m_wholeBody[i] != null)
            {
                validParts.Add(m_wholeBody[i]);
            }
        }

        if (validParts.Count == 0)
        {
            yield break;
        }

        for (int i = 0; i < validParts.Count; i++)
        {
            BodyPartMover part = validParts[i];
            BodyPartMover.PantPartRole role = part.GetResolvedPartRole();

            //パーツごとに微妙に角度差をつけて絵コンテのように自然な上向き姿勢にする
            float partAngleX = lookUpAngleX;
            float partTiltZ = 0.0f;
            float partYawY = 0.0f;

            switch (role)
            {
                case BodyPartMover.PantPartRole.Head:
                    partAngleX = lookUpAngleX * 1.05f;
                    partTiltZ = tiltAngleZ * 0.45f;
                    partYawY = -yawAngleY * 0.3f;
                    break;
                case BodyPartMover.PantPartRole.RightHand:
                    partAngleX = lookUpAngleX * 0.95f;
                    partTiltZ = -tiltAngleZ;
                    partYawY = -yawAngleY;
                    break;
                case BodyPartMover.PantPartRole.LeftHand:
                    partAngleX = lookUpAngleX * 0.95f;
                    partTiltZ = tiltAngleZ;
                    partYawY = yawAngleY;
                    break;
                case BodyPartMover.PantPartRole.Leg:
                    partAngleX = lookUpAngleX * 1.15f;
                    partTiltZ = ((i % 2 == 0) ? 1.0f : -1.0f) * tiltAngleZ * 0.7f;
                    partYawY = ((i % 2 == 0) ? -1.0f : 1.0f) * yawAngleY * 0.6f;
                    break;
            }

            part.StartDeathLookUp(duration, partAngleX, partTiltZ, partYawY, bobAmplitudeY, bobFrequency);

            if (staggerInterval > 0.0f && i < validParts.Count - 1)
            {
                yield return new WaitForSeconds(staggerInterval);
            }
        }

        //すべての額縁が上向きを完了するまで待機
        bool isAllFinished = false;
        while (!isAllFinished)
        {
            isAllFinished = true;
            for (int i = 0; i < validParts.Count; i++)
            {
                if (!validParts[i].IsDeathLookUpFinished())
                {
                    isAllFinished = false;
                    break;
                }
            }

            if (!isAllFinished)
            {
                yield return null;
            }
        }
    }

    //撃破演出：全額縁を一個ずつ下方向へ自由落下させて完了まで待機する
    public IEnumerator FallBodyPartsOneByOneRoutine(float fallInterval, float gravity, float initialVelocityY, float fallSpinSpeed, float maxFallDistance, bool randomizeOrder)
    {
        if (m_wholeBody == null)
        {
            m_wholeBody = m_upperBody.Concat(m_legs).ToList();
        }

        List<BodyPartMover> fallOrder = new List<BodyPartMover>();
        for (int i = m_wholeBody.Count - 1; i >= 0; i--)
        {
            if (m_wholeBody[i] != null)
            {
                fallOrder.Add(m_wholeBody[i]);
            }
        }

        if (fallOrder.Count == 0)
        {
            yield break;
        }

        if (randomizeOrder)
        {
            for (int i = fallOrder.Count - 1; i > 0; i--)
            {
                int swapIndex = Random.Range(0, i + 1);
                BodyPartMover temp = fallOrder[i];
                fallOrder[i] = fallOrder[swapIndex];
                fallOrder[swapIndex] = temp;
            }
        }

        for (int i = 0; i < fallOrder.Count; i++)
        {
            fallOrder[i].StartDeathFall(gravity, initialVelocityY, fallSpinSpeed, maxFallDistance);

            if (fallInterval > 0.0f && i < fallOrder.Count - 1)
            {
                yield return new WaitForSeconds(fallInterval);
            }
        }

        //すべての額縁が落下しきって画面外に出るまで待機
        bool isAllFallFinished = false;
        while (!isAllFallFinished)
        {
            isAllFallFinished = true;
            for (int i = 0; i < fallOrder.Count; i++)
            {
                if (!fallOrder[i].IsDeathFallFinished())
                {
                    isAllFallFinished = false;
                    break;
                }
            }

            if (!isAllFallFinished)
            {
                yield return null;
            }
        }
    }
}
