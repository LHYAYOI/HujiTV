using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class MiniGhostAttackState : MiniGhostState
{

    [Header("弾のプレハブリスト")]
    [SerializeField] private List<GameObject> m_bulletPrefabs = new List<GameObject>();

    [Header("弾の速度")]
    [SerializeField] private float m_bulletSpeed = 10f;

    [Header("弾の発射角度（度数）")]
    [SerializeField] private float m_bulletAngle = 45f;

    [Header("照準位置の補正")]
    [SerializeField] private float m_targetHeightOffset = -0.1f;

    [Header("高さの差に応じた補正率")]
    [SerializeField] private float m_heightCorrectionRate = 0.1f;

    [Header("蹴りの弾を生成してから発射するまでの時間（秒）")]
    [SerializeField] private float m_kickBulletDelay = 2f;

    [Header("投げの弾を生成してから発射するまでの時間（秒）")]
    [SerializeField] private float m_throwBulletDelay = 1.7f;

    [Header("発射後から移動までの待ち時間（秒）")]
    [SerializeField] private float m_postShootDelay = 2.0f;

    [Header("振り向きにかかる時間（秒）")]
    [SerializeField] private float m_turnDuration = 1f;

    [Header("投擲 SE 設定")]
    [Tooltip("ものを投げる時に鳴らす SE ID")]
    [SerializeField] private string m_throwSeId = "GhostThrow_SE";

    [Tooltip("弾生成の何秒前に投擲SEを先行再生するか（音声立ち上がり補正用）")]
    [SerializeField, Min(0f)] private float m_throwSeLeadTime = 0.35f;

    private Animator m_animator;    // Animatorコンポーネント
    private Quaternion m_originalRotation;  // 元の向きを保持する変数
    private Coroutine m_attackCoroutine;    // 実行中の攻撃コルーチン
    private readonly List<GameObject> m_spawnedBullets = new List<GameObject>();    // 生成された弾のリスト

    public override void InitializeState(MiniGhostEnemy owner)
    {
        base.InitializeState(owner);
        m_animator = owner.GetComponentInChildren<Animator>();
    }

    public override void EnterState()
    {
        if (m_owner.GetIsDying())
        {
            return;
        }

        if (m_bulletPrefabs == null || m_bulletPrefabs.Count == 0)
        {
            m_owner.ChangeState(MINI_GHOST_STATE_TYPE.MOVE);
            return;
        }

        m_attackCoroutine = StartCoroutine(AttackRoutine());
    }

    public override void ExitState()
    {
        // 状態を抜けた場合は攻撃のコルーチンを停止
        if (m_attackCoroutine != null)
        {
            StopCoroutine(m_attackCoroutine);
            m_attackCoroutine = null;
        }

        // 死亡した場合は生成した弾を削除（ステルス反撃後のドロン消滅時は発射済み弾を残す）
        if (m_owner != null && m_owner.GetIsDying() && !m_owner.KeepBulletsOnDyingFlag)
        {
            DestroySpawnedBullets();
        }
    }

    // ステルス発見後の1発攻撃（投げ・蹴りをランダム選択）を実行し、完了時にコールバックを呼ぶ
    public void StartDetectedThrowOnce(float startDelay, float postThrowDelay, System.Action onThrowCompleted)
    {
        if (m_attackCoroutine != null)
        {
            StopCoroutine(m_attackCoroutine);
            m_attackCoroutine = null;
        }

        m_attackCoroutine = StartCoroutine(DetectedThrowOnceRoutine(startDelay, postThrowDelay, onThrowCompleted));
    }

    private IEnumerator DetectedThrowOnceRoutine(float startDelay, float postThrowDelay, System.Action onThrowCompleted)
    {
        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        if (m_owner == null || m_owner.GetIsDying())
        {
            m_attackCoroutine = null;
            yield break;
        }

        yield return TurnRoutine(true);
        if (m_owner == null || m_owner.GetIsDying())
        {
            m_attackCoroutine = null;
            yield break;
        }

        bool kickFlag = Random.Range(0, 2) == 0;
        Transform firePoint = kickFlag ? m_owner.GetKickFirePoint() : m_owner.GetThrowFirePoint();
        float bulletDelay = kickFlag ? m_kickBulletDelay : m_throwBulletDelay;
        GameObject bulletPrefab = GetRandomBulletPrefab();

        if (m_animator != null)
        {
            m_animator.SetTrigger(kickFlag ? "tKick" : "tThrow");
        }

        if (firePoint != null && bulletPrefab != null)
        {
            yield return WaitBulletDelayWithThrowSe(bulletDelay, firePoint);
            if (m_owner == null || m_owner.GetIsDying())
            {
                m_attackCoroutine = null;
                yield break;
            }

            GameObject bulletObject = Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);
            m_spawnedBullets.Add(bulletObject);

            MiniGhostEnemyBullet bullet = bulletObject.GetComponent<MiniGhostEnemyBullet>();
            if (bullet != null)
            {
                Vector3 spawnPosition = firePoint.position;
                Vector3 targetPosition = m_owner.GetPlayerPosition();
                Vector3 correctedTargetPosition = GetCorrectedTargetPosition(targetPosition, spawnPosition);
                bullet.SetTarget(correctedTargetPosition, m_bulletSpeed, m_bulletAngle);
                bullet.SetAttackValue(m_owner.GetEnemyData().m_attack);
            }
        }

        if (postThrowDelay > 0f)
        {
            yield return new WaitForSeconds(postThrowDelay);
        }

        m_attackCoroutine = null;
        onThrowCompleted?.Invoke();
    }

    // 攻撃のコルーチン
    private IEnumerator AttackRoutine()
    {
        bool isKick = Random.Range(0, 2) == 0;
        m_originalRotation = m_owner.transform.rotation;

        yield return TurnRoutine(true);
        if (m_owner.GetIsDying())
        {
            yield break;
        }

        if (m_animator != null)
        {
            if (isKick)
            {
                m_animator.SetTrigger("tKick");
            }
            else
            {
                m_animator.SetTrigger("tThrow");
            }
        }

        Transform firePoint;

        if (isKick)
        {
            firePoint = m_owner.GetKickFirePoint();
        }
        else
        {
            firePoint = m_owner.GetThrowFirePoint();
        }

        if (firePoint == null)
        {
            FinishAttack();
            yield break;
        }

        GameObject bulletPrefab = GetRandomBulletPrefab();
        if (bulletPrefab == null)
        {
            FinishAttack();
            yield break;
        }

        GameObject bulletObject = null;

        if (isKick)
        {
            yield return WaitBulletDelayWithThrowSe(m_kickBulletDelay, firePoint);
            if (m_owner.GetIsDying())
            {
                yield break;
            }

            bulletObject = Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);
            m_spawnedBullets.Add(bulletObject);
            
        }
        else
        {
            // 投げでは指定時間待ってから弾を生成する。
            yield return WaitBulletDelayWithThrowSe(m_throwBulletDelay, firePoint);
            if (m_owner.GetIsDying())
            {
                yield break;
            }

            bulletObject = Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);
            m_spawnedBullets.Add(bulletObject);
        }

        if (m_owner.GetIsDying() || bulletObject == null)
        {
            yield break;
        }

        Vector3 spawnPosition = firePoint.position;
        Vector3 targetPosition = m_owner.GetPlayerPosition();

        MiniGhostEnemyBullet bullet = bulletObject.GetComponent<MiniGhostEnemyBullet>();
        if (bullet != null)
        {
            Vector3 correctedTargetPosition = GetCorrectedTargetPosition(targetPosition, spawnPosition);

            bullet.SetTarget(correctedTargetPosition, m_bulletSpeed, m_bulletAngle);

            bullet.SetAttackValue(m_owner.GetEnemyData().m_attack);
        }

        yield return new WaitForSeconds(m_postShootDelay);
        if (m_owner.GetIsDying())
        {
            yield break;
        }

        yield return TurnRoutine(false);
        if (m_owner.GetIsDying())
        {
            yield break;
        }

        FinishAttack();
    }

    // 攻撃終了処理
    private void FinishAttack()
    {
        m_attackCoroutine = null;

        if (m_owner != null && !m_owner.GetIsDying())
        {
            m_owner.ChangeState(MINI_GHOST_STATE_TYPE.MOVE);
        }
    }

    // 弾発射待機中に投擲SEを先行再生し、残りの待機時間を消化する
    private IEnumerator WaitBulletDelayWithThrowSe(float bulletDelay, Transform firePoint)
    {
        float leadTime = Mathf.Clamp(m_throwSeLeadTime, 0f, Mathf.Max(0f, bulletDelay));
        float preSeWait = Mathf.Max(0f, bulletDelay - leadTime);
        if (preSeWait > 0f)
        {
            yield return new WaitForSeconds(preSeWait);
        }

        if (m_owner == null || m_owner.GetIsDying())
        {
            yield break;
        }

        if (!string.IsNullOrEmpty(m_throwSeId) && AudioManager.Instance != null)
        {
            Vector3 sePos = firePoint != null ? firePoint.position : m_owner.transform.position;
            AudioManager.Instance.PlaySE(m_throwSeId, sePos);
        }

        if (leadTime > 0f)
        {
            yield return new WaitForSeconds(leadTime);
        }
    }

    // ランダムに弾のプレハブを取得する
    private GameObject GetRandomBulletPrefab()
    {
        if (m_bulletPrefabs == null || m_bulletPrefabs.Count == 0)
        {
            return null;
        }

        int randomIndex = Random.Range(0, m_bulletPrefabs.Count);
        return m_bulletPrefabs[randomIndex];
    }

    // プレイヤーの方向に振り向くコルーチン
    private IEnumerator TurnRoutine(bool turnToPlayer)
    {
        Vector3 playerPosition = m_owner.GetPlayerPosition();
        playerPosition.y -= 1.5f;
        Quaternion startRotation = m_owner.transform.rotation;
        float elapsed = 0f;

        while (elapsed < m_turnDuration)
        {
            if (m_owner.GetIsDying())
            {
                yield break;
            }

            float t;
            if (m_turnDuration <= 0f)
            {
                t = 1f;
            }
            else
            {
                t = Mathf.Clamp01(elapsed / m_turnDuration);
            }

            float easedT;
            if (turnToPlayer)
            {
                easedT = Easing.EaseOutSine(t);
            }
            else
            {
                easedT = Easing.EaseInSine(t);
            }

            Quaternion targetRotation;
            if (turnToPlayer)
            {
                Vector3 direction = playerPosition - m_owner.transform.position;
                if (direction.sqrMagnitude > 0.0001f)
                {
                    targetRotation = Quaternion.LookRotation(-direction.normalized);
                }
                else
                {
                    targetRotation = m_owner.transform.rotation;
                }
            }
            else
            {
                targetRotation = m_originalRotation;
            }

            m_owner.transform.rotation = Quaternion.Slerp(startRotation, targetRotation, easedT);
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (turnToPlayer)
        {
            Vector3 direction = playerPosition - m_owner.transform.position;
            if (direction.sqrMagnitude > 0.0001f)
            {
                m_owner.transform.rotation = Quaternion.LookRotation(-direction.normalized);
            }
        }
        else
        {
            m_owner.transform.rotation = m_originalRotation;
        }
    }

    // 目標位置の高さを補正する
    private Vector3 GetCorrectedTargetPosition(Vector3 targetPosition, Vector3 spawnPosition)
    {
        // 発射位置から見た目標位置の高さの差
        float heightDifference = targetPosition.y - spawnPosition.y;

        // 高さの差に応じて補正する
        float correction = m_targetHeightOffset + heightDifference * m_heightCorrectionRate;

        targetPosition.y += correction;

        return targetPosition;
    }

    // 生成した弾を削除する
    private void DestroySpawnedBullets()
    {
        foreach (GameObject bullet in m_spawnedBullets)
        {
            if (bullet != null)
            {
                Destroy(bullet);
            }
        }

        m_spawnedBullets.Clear();
    }

}
