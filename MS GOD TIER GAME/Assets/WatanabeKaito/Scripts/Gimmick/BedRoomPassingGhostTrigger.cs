//-----------------------------------------------
// BedRoomPassingGhostTrigger.cs
// 概要：寝室②の一般通過ミニオバケ（非戦闘・上の部屋へすり抜ける演出）をトリガー再生するギミック
//-----------------------------------------------
using System.Collections;
using System.Collections.Generic;
using TeamToon;
using UnityEngine;

public class BedRoomPassingGhostTrigger : GimmickSpline
{
    [Header("通過ミニオバケ設定")]
    [Tooltip("演出用に生成するミニオバケのプレハブ（戦闘・当たり判定は自動無効化）")]
    [SerializeField] private GameObject m_ghostPrefab;

    [Tooltip("飛行経路のウェイポイント（2点以上）")]
    [SerializeField] private List<Transform> m_waypoints = new List<Transform>();

    [Header("移動・フェード設定")]
    [Tooltip("開始から終点までの飛行時間（秒）")]
    [SerializeField, Min(0.2f)] private float m_flightDuration = 3.2f;

    [Tooltip("上下フヨフヨ揺れ幅（m）")]
    [SerializeField, Min(0f)] private float m_bobAmplitude = 0.18f;

    [Tooltip("上下フヨフヨ角速度（rad/s）")]
    [SerializeField, Min(0f)] private float m_bobSpeed = 4.0f;

    [Tooltip("終盤で上の部屋へすり抜けて消えるフェード開始割合（0〜1）")]
    [SerializeField, Range(0.1f, 0.99f)] private float m_fadeOutStartRate = 0.78f;

    [Tooltip("モデル正面がローカル-Zの場合はtrue（MiniGhost系）")]
    [SerializeField] private bool m_modelForwardNegativeZFlag = true;

    [Header("重複発火防止")]
    [SerializeField] private bool m_triggerOnceFlag = true;

    private bool m_triggeredFlag;
    private GameObject m_spawnedGhost;
    private Coroutine m_flightCoroutine;

    private void OnDisable()
    {
        if (m_flightCoroutine != null)
        {
            StopCoroutine(m_flightCoroutine);
            m_flightCoroutine = null;
        }

        if (m_spawnedGhost != null)
        {
            Destroy(m_spawnedGhost);
            m_spawnedGhost = null;
        }
    }

    public void OnPassTriggerHit(HitData hitData)
    {
        PlayPassingGhost();
    }

    public void PlayPassingGhost()
    {
        if (m_triggerOnceFlag && m_triggeredFlag)
        {
            return;
        }

        if (m_ghostPrefab == null || m_waypoints == null || m_waypoints.Count < 2)
        {
            Debug.LogWarning("[BedRoomPassingGhostTrigger] プレハブまたはウェイポイントが不足しています。", this);
            return;
        }

        m_triggeredFlag = true;

        if (m_flightCoroutine != null)
        {
            StopCoroutine(m_flightCoroutine);
        }

        m_flightCoroutine = StartCoroutine(FlyThroughRoutine());
    }

    private IEnumerator FlyThroughRoutine()
    {
        List<Vector3> points = new List<Vector3>(m_waypoints.Count);
        foreach (Transform wp in m_waypoints)
        {
            if (wp != null)
            {
                points.Add(wp.position);
            }
        }

        if (points.Count < 2)
        {
            m_flightCoroutine = null;
            yield break;
        }

        if (m_spawnedGhost != null)
        {
            Destroy(m_spawnedGhost);
        }

        m_spawnedGhost = Instantiate(m_ghostPrefab, points[0], Quaternion.identity);
        PrepareDecorativeGhost(m_spawnedGhost);

        TeamToonMaterialBlend toonBlend = m_spawnedGhost.GetComponentInChildren<TeamToonMaterialBlend>(true);
        if (toonBlend != null)
        {
            toonBlend.blend = 0f;
        }

        Vector3 initialScale = m_spawnedGhost.transform.localScale;
        float elapsed = 0f;

        while (elapsed < m_flightDuration)
        {
            if (m_spawnedGhost == null)
            {
                m_flightCoroutine = null;
                yield break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / m_flightDuration);

            Vector3 basePos = EvaluateCatmullRomPath(points, t);
            Vector3 nextPos = EvaluateCatmullRomPath(points, Mathf.Min(1f, t + 0.02f));
            Vector3 moveDir = nextPos - basePos;
            moveDir.y = 0f;

            float bobY = Mathf.Sin(elapsed * m_bobSpeed) * m_bobAmplitude;
            m_spawnedGhost.transform.position = basePos + Vector3.up * bobY;

            if (moveDir.sqrMagnitude > 0.0001f)
            {
                Vector3 lookVec = m_modelForwardNegativeZFlag ? -moveDir.normalized : moveDir.normalized;
                Quaternion targetRot = Quaternion.LookRotation(lookVec, Vector3.up);
                m_spawnedGhost.transform.rotation = Quaternion.Slerp(
                    m_spawnedGhost.transform.rotation,
                    targetRot,
                    1f - Mathf.Exp(-8f * Time.deltaTime));
            }

            if (t >= m_fadeOutStartRate)
            {
                float fadeT = Mathf.Clamp01((t - m_fadeOutStartRate) / Mathf.Max(0.01f, 1f - m_fadeOutStartRate));
                if (toonBlend != null)
                {
                    toonBlend.blend = fadeT;
                }
                else
                {
                    m_spawnedGhost.transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, fadeT);
                }
            }

            yield return null;
        }

        if (m_spawnedGhost != null)
        {
            Destroy(m_spawnedGhost);
            m_spawnedGhost = null;
        }

        m_flightCoroutine = null;
    }

    private void PrepareDecorativeGhost(GameObject ghostObj)
    {
        foreach (Collider col in ghostObj.GetComponentsInChildren<Collider>(true))
        {
            col.enabled = false;
        }

        foreach (TargetableObject targetable in ghostObj.GetComponentsInChildren<TargetableObject>(true))
        {
            targetable.SetTargetable(false);
            targetable.enabled = false;
        }

        foreach (EnemyBase enemy in ghostObj.GetComponentsInChildren<EnemyBase>(true))
        {
            enemy.enabled = false;
        }

        foreach (MiniGhostState state in ghostObj.GetComponentsInChildren<MiniGhostState>(true))
        {
            state.enabled = false;
        }

        foreach (HitReceiverController receiver in ghostObj.GetComponentsInChildren<HitReceiverController>(true))
        {
            receiver.enabled = false;
        }
    }

    private static Vector3 EvaluateCatmullRomPath(List<Vector3> points, float normalizedT)
    {
        int segmentCount = points.Count - 1;
        float scaled = Mathf.Clamp01(normalizedT) * segmentCount;
        int idx = Mathf.Min(Mathf.FloorToInt(scaled), segmentCount - 1);
        float localT = scaled - idx;

        Vector3 p0 = points[Mathf.Max(0, idx - 1)];
        Vector3 p1 = points[idx];
        Vector3 p2 = points[Mathf.Min(points.Count - 1, idx + 1)];
        Vector3 p3 = points[Mathf.Min(points.Count - 1, idx + 2)];

        float t2 = localT * localT;
        float t3 = t2 * localT;

        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * localT +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    private void OnDrawGizmos()
    {
        OnGizmosMyPosition();

        if (m_waypoints == null || m_waypoints.Count < 2)
        {
            return;
        }

        Gizmos.color = Color.cyan;
        for (int i = 0; i < m_waypoints.Count - 1; i++)
        {
            if (m_waypoints[i] != null && m_waypoints[i + 1] != null)
            {
                Gizmos.DrawLine(m_waypoints[i].position, m_waypoints[i + 1].position);
            }
        }
    }
}
