using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class GroupLeader : MonoBehaviour
{
    [Header("群れお化けのプレハブリスト")]
    [SerializeField] private List<Transform> m_swarmGhostPrefabs;

    [Header("生成数")]
    [SerializeField] private int m_spawnCount = 10;

    [Header("出現間隔（秒）")]
    [SerializeField] private float m_spawnInterval = 0.1f;

    [Header("リーダーとの距離")]
    [SerializeField] private Vector2 m_distanceMinMax = new Vector2(2f, 5f);

    [Header("停止時のリーダーとの距離")]
    [SerializeField] private Vector2 m_stopDistanceMinMax = new Vector2(0.5f, 1.5f);

    [Header("移動速度")]
    [SerializeField] private Vector2 m_speedMinMax = new Vector2(2f, 5f);

    [Header("角度の回転速度")]
    [SerializeField] private Vector2 m_rotateSpeedMinMax = new Vector2(10f, 60f);

    [Header("目的地の手前で停止する距離")]
    [SerializeField] private float m_stopDistance = 0.1f;

    private List<GameObject> m_activeSwarmGhostList = new List<GameObject>(); // 現在出現している群れお化け
    
    private bool m_isSpawningFlag = false; // 出現処理が重複して実行されるのを防ぐ

    private bool m_isFollowingLeader = true; // リーダーを追従するかどうか

    private bool m_isDead = false; // 死亡フラグ

    private bool m_isStopped = false;

    private bool m_isChargingFlag = false; // 突進攻撃中フラグ

    private bool m_hasNotifiedFirstChargeHitFlag = false; // 先頭個体の通過通知済みフラグ

    private Coroutine m_spawnCoroutine; // 生成コルーチン参照

    private Coroutine m_chargeAttackCoroutine; // 突進攻撃コルーチン参照

    public event System.Action OnAllGhostsDefeated;

    public static event System.Action<GroupLeader> SwarmDefeated;

    public bool IsDeadFlag => m_isDead;

    public bool IsChargingFlag => m_isChargingFlag;

    public int ActiveGhostCount => m_activeSwarmGhostList.Count;

    // 個体ごとの移動情報
    private class ChildData
    {
        public Transform transform;

        // リーダーとの距離
        public float distance;

        // リーダーからの方向（ローカル座標）
        public Vector3 direction;

        // 回転軸
        public Vector3 rotationAxis;

        // 回転速度
        public float rotateSpeed;

        // 移動速度
        public float moveSpeed;

        // Z軸の回転角度
        public float rotationZ;
    }

    private List<ChildData> m_childData = new List<ChildData>();

    private void Update()
    {
        if (m_isDead || m_isChargingFlag)
        {
            return;
        }

        // 生成したお化けを移動させる
        foreach (ChildData child in m_childData)
        {
            UpdateChild(child);
        }

        //if (Keyboard.current != null &&
        //    Keyboard.current.sKey.wasPressedThisFrame)
        //{
        //    RemoveAllOyoguSwarmGhosts();
        //}
    }

    // 生成したお化けの移動情報を登録する
    private void AddChildData(Transform childTransform)
    {
        ChildData data = new ChildData();

        data.transform = childTransform;

        // リーダーからの距離
        data.distance = Random.Range(
            m_distanceMinMax.x,
            m_distanceMinMax.y
        );

        // 初期方向をランダムに設定
        data.direction = Random.onUnitSphere;

        // 回転軸をランダムに設定
        data.rotationAxis = Random.onUnitSphere;

        // 回転方向をランダムに設定
        float direction = 1f;

        if (Random.value < 0.5f)
        {
            direction = -1f;
        }

        // 回転速度
        data.rotateSpeed = Random.Range(
            m_rotateSpeedMinMax.x,
            m_rotateSpeedMinMax.y
        ) * direction;

        // 移動速度
        data.moveSpeed = Random.Range(
            m_speedMinMax.x,
            m_speedMinMax.y
        );

        // Z軸の回転角度をランダムに設定
        data.rotationZ = Random.Range(0f, 360f);

        // 生成時の回転にも反映
        childTransform.rotation = transform.rotation *
            Quaternion.Euler(0f, 0f, data.rotationZ);

        m_childData.Add(data);
    }

    // お化けを移動させる
    private void UpdateChild(ChildData child)
    {
        if (child.transform == null)
        {
            return;
        }

        // リーダーへの追従が解除されている場合
        if (!m_isFollowingLeader)
        {
            // 現在向いている方向へ直進
            child.transform.position +=
                child.transform.forward *
                child.moveSpeed *
                Time.deltaTime;

            return;
        }

        // 3D方向を回転させる
        child.direction = Quaternion.AngleAxis(
            child.rotateSpeed * Time.deltaTime,
            child.rotationAxis
        ) * child.direction;

        // リーダーの位置と回転を反映した目的地
        Vector3 targetPosition = transform.TransformPoint(child.direction * child.distance);

        // お化けから目的地への方向
        Vector3 moveDirection = targetPosition - child.transform.position;

        float distance = moveDirection.magnitude;

        // 目的地の手前まで移動
        if (distance > m_stopDistance)
        {
            child.transform.position = Vector3.MoveTowards(
                child.transform.position,
                targetPosition,
                child.moveSpeed * Time.deltaTime
            );
        }

        // 移動方向へ向く
        if (moveDirection.sqrMagnitude > 0.001f)
        {
            Quaternion lookRotation = Quaternion.LookRotation(moveDirection.normalized);

            // ランダムなZ軸回転を加える
            child.transform.rotation = lookRotation * Quaternion.Euler(0f, 0f, child.rotationZ);
        }
    }

    // 群れお化けとリーダーとの距離を変更する
    public void SetStoppedDistance(bool isStopped)
    {
        m_isStopped = isStopped;

        Vector2 distanceRange = m_distanceMinMax;

        if (m_isStopped)
        {
            distanceRange = m_stopDistanceMinMax;
        }

        // すでに生成されているお化けの距離を変更
        foreach (ChildData child in m_childData)
        {
            if (child.transform == null)
            {
                continue;
            }

            child.distance = Random.Range(
                distanceRange.x,
                distanceRange.y
            );
        }
    }


    // 滞留時の生成数・滞留半径・出現間隔を実行時に上書きする（ステルス滞留用）
    public void ConfigureLingeringOverride(int spawnCount, Vector2 distanceMinMax, float spawnInterval)
    {
        if (spawnCount > 0)
        {
            m_spawnCount = spawnCount;
        }

        if (distanceMinMax.x >= 0f && distanceMinMax.y >= distanceMinMax.x && distanceMinMax.y > 0f)
        {
            m_distanceMinMax = distanceMinMax;
            m_stopDistanceMinMax = distanceMinMax;
            foreach (ChildData child in m_childData)
            {
                if (child.transform != null)
                {
                    child.distance = UnityEngine.Random.Range(m_distanceMinMax.x, m_distanceMinMax.y);
                }
            }
        }

        if (spawnInterval >= 0f)
        {
            m_spawnInterval = spawnInterval;
        }
    }

    // 現在滞留している群れお化けの中心座標を取得する
    public Vector3 GetSwarmCenterPosition()
    {
        Vector3 sum = Vector3.zero;
        int count = 0;

        for (int i = 0; i < m_activeSwarmGhostList.Count; i++)
        {
            GameObject ghost = m_activeSwarmGhostList[i];
            if (ghost != null)
            {
                sum += ghost.transform.position;
                count++;
            }
        }

        return count > 0 ? sum / count : transform.position;
    }

    // 群れお化けを出現させる
    public void SpawnAllSwarmGhost()
    {
        m_spawnCoroutine = StartCoroutine(SpawnAllSwarmGhostCoroutine());
    }

    // 群れお化けを時間差で出現させる
    public IEnumerator SpawnAllSwarmGhostCoroutine()
    {
        if (m_isSpawningFlag)
        {
            yield break;
        }

        m_isSpawningFlag = true;

        // プレハブが設定されていない場合は終了
        if (m_swarmGhostPrefabs == null ||
            m_swarmGhostPrefabs.Count == 0)
        {
            m_isSpawningFlag = false;
            yield break;
        }

        // 指定した数だけ生成
        for (int i = 0; i < m_spawnCount; i++)
        {
            if (m_isDead || m_isChargingFlag)
            {
                break;
            }

            // ランダムにお化けのプレハブを選択
            int randomPrefabIndex = UnityEngine.Random.Range(0, m_swarmGhostPrefabs.Count);

            Transform prefab = m_swarmGhostPrefabs[randomPrefabIndex];

            if (prefab == null)
            {
                continue;
            }

            // お化けを生成
            GameObject swarmGhost = Instantiate(
                prefab.gameObject,
                transform.position,
                transform.rotation,
                transform.parent
            );

            // 出現したお化けをリストに登録
            m_activeSwarmGhostList.Add(swarmGhost);

            // 移動情報を登録
            AddChildData(swarmGhost.transform);

            // 次のお化けが出現するまで待機
            if (m_spawnInterval > 0f)
            {
                yield return new WaitForSeconds(m_spawnInterval);
            }
            else
            {
                yield return null;
            }
        }

        m_isSpawningFlag = false;
        m_spawnCoroutine = null;
    }

    // すべての群れお化けを削除する
    public void DeadAnimationAllOyoguSwarmGhosts()
    {
        if (m_isDead)
        {
            return;
        }

        bool firstDefeatFlag = m_activeSwarmGhostList.Count > 0
            && (!m_isSpawningFlag || m_activeSwarmGhostList.Count == m_spawnCount);

        m_isDead = true;

        if (firstDefeatFlag)
        {
            SwarmDefeated?.Invoke(this);
        }

        if (m_spawnCoroutine != null)
        {
            StopCoroutine(m_spawnCoroutine);
            m_spawnCoroutine = null;
            m_isSpawningFlag = false;
        }

        for (int i = 0; i < m_activeSwarmGhostList.Count; i++)
        {
            GameObject ghostObj = m_activeSwarmGhostList[i];
            if (ghostObj == null)
            {
                continue;
            }

            OyoguSwarmGhost swarmGhost = ghostObj.GetComponent<OyoguSwarmGhost>();

            if (swarmGhost != null)
            {
                swarmGhost.DeadAnimation();
            }
            else
            {
                Destroy(ghostObj);
            }
        }

        // お化けと出現位置の管理リストをクリア
        m_activeSwarmGhostList.Clear();
        m_childData.Clear();

        OnAllGhostsDefeated?.Invoke();
    }

    public void RemoveAllOyoguSwarmGhosts()
    {
        if (m_spawnCoroutine != null)
        {
            StopCoroutine(m_spawnCoroutine);
            m_spawnCoroutine = null;
            m_isSpawningFlag = false;
        }

        for (int i = 0; i < m_activeSwarmGhostList.Count; i++)
        {
            GameObject ghostObj = m_activeSwarmGhostList[i];
            if (ghostObj == null)
            {
                continue;
            }

            OyoguSwarmGhost swarmGhost = ghostObj.GetComponent<OyoguSwarmGhost>();
            if (swarmGhost != null)
            {
                Destroy(swarmGhost.gameObject);
            }
            else
            {
                Destroy(ghostObj);
            }
        }
        // お化けと出現位置の管理リストをクリア
        m_activeSwarmGhostList.Clear();
        m_childData.Clear();
    }

    // 滞留中の全個体をターゲットへ直線突進させ、通過後にデストロイする
    public void StartChargeAttackAndDestroy(
        Transform target,
        float chargeSpeed,
        float passDistance,
        float minDelay,
        float maxDelay,
        float preMoveDelay,
        System.Action onFirstReachTarget,
        System.Action onAllFinished)
    {
        if (m_isDead || m_isChargingFlag)
        {
            onAllFinished?.Invoke();
            return;
        }

        if (m_spawnCoroutine != null)
        {
            StopCoroutine(m_spawnCoroutine);
            m_spawnCoroutine = null;
            m_isSpawningFlag = false;
        }

        m_isChargingFlag = true;
        m_hasNotifiedFirstChargeHitFlag = false;

        m_chargeAttackCoroutine = StartCoroutine(
            ChargeAllAndDestroyRoutine(
                target,
                Mathf.Max(0.5f, chargeSpeed),
                Mathf.Max(0.5f, passDistance),
                Mathf.Max(0f, minDelay),
                Mathf.Max(minDelay, maxDelay),
                Mathf.Max(0f, preMoveDelay),
                onFirstReachTarget,
                onAllFinished));
    }

    private IEnumerator ChargeAllAndDestroyRoutine(
        Transform target,
        float chargeSpeed,
        float passDistance,
        float minDelay,
        float maxDelay,
        float preMoveDelay,
        System.Action onFirstReachTarget,
        System.Action onAllFinished)
    {
        List<GameObject> chargers = new List<GameObject>();
        for (int i = 0; i < m_activeSwarmGhostList.Count; i++)
        {
            if (m_activeSwarmGhostList[i] != null)
            {
                chargers.Add(m_activeSwarmGhostList[i]);
            }
        }

        m_activeSwarmGhostList.Clear();
        m_childData.Clear();

        if (chargers.Count == 0 || target == null)
        {
            for (int i = 0; i < chargers.Count; i++)
            {
                if (chargers[i] != null)
                {
                    Destroy(chargers[i]);
                }
            }

            m_isChargingFlag = false;
            m_isDead = true;
            m_chargeAttackCoroutine = null;
            onAllFinished?.Invoke();
            yield break;
        }

        int remainingCount = chargers.Count;
        for (int i = 0; i < chargers.Count; i++)
        {
            GameObject ghost = chargers[i];
            float delay = UnityEngine.Random.Range(minDelay, maxDelay);
            StartCoroutine(
                ChargeSingleGhostAndDestroyRoutine(
                    ghost,
                    target,
                    chargeSpeed,
                    passDistance,
                    delay,
                    preMoveDelay,
                    onFirstReachTarget,
                    () => remainingCount--));
        }

        float safetyElapsed = 0f;
        const float SAFETY_TIMEOUT_SECONDS = 12.0f;
        while (remainingCount > 0 && safetyElapsed < SAFETY_TIMEOUT_SECONDS)
        {
            safetyElapsed += Time.deltaTime;
            yield return null;
        }

        for (int i = 0; i < chargers.Count; i++)
        {
            if (chargers[i] != null)
            {
                Destroy(chargers[i]);
            }
        }

        m_isChargingFlag = false;
        m_isDead = true;
        m_chargeAttackCoroutine = null;
        onAllFinished?.Invoke();
    }

    private IEnumerator ChargeSingleGhostAndDestroyRoutine(
        GameObject ghost,
        Transform target,
        float chargeSpeed,
        float passDistance,
        float delay,
        float preMoveDelay,
        System.Action onFirstReachTarget,
        System.Action onCompleted)
    {
        if (ghost == null || target == null)
        {
            onCompleted?.Invoke();
            yield break;
        }

        // 遅延の間、プレイヤー方向へ向き直す
        float delayElapsed = 0f;
        while (delayElapsed < delay)
        {
            if (ghost == null || target == null)
            {
                onCompleted?.Invoke();
                yield break;
            }

            RotateGhostTowardTarget(ghost.transform, target.position);
            delayElapsed += Time.deltaTime;
            yield return null;
        }

        if (ghost == null || target == null)
        {
            onCompleted?.Invoke();
            yield break;
        }

        // 突撃アニメーションを再生してから予備動作待ちを行う
        OyoguSwarmGhost oyoguGhost = ghost.GetComponent<OyoguSwarmGhost>();
        if (oyoguGhost != null)
        {
            oyoguGhost.PlayRandomChargeAnimation();
        }

        float windupElapsed = 0f;
        while (windupElapsed < preMoveDelay)
        {
            if (ghost == null || target == null)
            {
                onCompleted?.Invoke();
                yield break;
            }

            RotateGhostTowardTarget(ghost.transform, target.position);
            windupElapsed += Time.deltaTime;
            yield return null;
        }

        if (ghost == null || target == null)
        {
            onCompleted?.Invoke();
            yield break;
        }

        // 突進開始時点のターゲット座標と通過先を決定（SwarmGhost と同方式）
        Vector3 targetPosition = target.position;
        Vector3 direction = targetPosition - ghost.transform.position;
        if (direction.sqrMagnitude > 0.0001f)
        {
            direction.Normalize();
        }
        else
        {
            direction = ghost.transform.forward;
        }

        ghost.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        Vector3 passPosition = targetPosition + direction * passDistance;
        bool hasCrossedFlag = false;

        while (ghost != null && Vector3.Distance(ghost.transform.position, passPosition) > 0.05f)
        {
            Vector3 currentPosition = ghost.transform.position;
            Vector3 nextPosition = Vector3.MoveTowards(
                currentPosition,
                passPosition,
                chargeSpeed * Time.deltaTime);

            ghost.transform.position = nextPosition;

            if (!hasCrossedFlag && HasCrossedTarget(currentPosition, nextPosition, targetPosition, direction))
            {
                hasCrossedFlag = true;
                if (!m_hasNotifiedFirstChargeHitFlag)
                {
                    m_hasNotifiedFirstChargeHitFlag = true;
                    onFirstReachTarget?.Invoke();
                }
            }

            yield return null;
        }

        if (ghost != null)
        {
            Destroy(ghost);
        }

        onCompleted?.Invoke();
    }

    private void RotateGhostTowardTarget(Transform ghostTransform, Vector3 targetPosition)
    {
        Vector3 lookDir = targetPosition - ghostTransform.position;
        if (lookDir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
            ghostTransform.rotation = Quaternion.RotateTowards(
                ghostTransform.rotation,
                targetRot,
                360f * Time.deltaTime);
        }
    }

    private bool HasCrossedTarget(Vector3 currentPosition, Vector3 nextPosition, Vector3 targetPosition, Vector3 direction)
    {
        float currentDistance = Vector3.Dot(currentPosition - targetPosition, direction);
        float nextDistance = Vector3.Dot(nextPosition - targetPosition, direction);
        return currentDistance <= 0f && nextDistance >= 0f;
    }

    // 群れお化けのリーダーへの追従を解除する
    public void ReleaseSwarmGhosts()
    {
        m_isFollowingLeader = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Chandelier"))
        {
            // 吊るされたままのシャンデリア（isKinematic=true）との接触では撃破しない
            Rigidbody chandelierRb = other.attachedRigidbody != null
                ? other.attachedRigidbody
                : other.GetComponentInParent<Rigidbody>();
            if (chandelierRb != null && chandelierRb.isKinematic)
            {
                return;
            }

            DeadAnimationAllOyoguSwarmGhosts();
        }
    }
}