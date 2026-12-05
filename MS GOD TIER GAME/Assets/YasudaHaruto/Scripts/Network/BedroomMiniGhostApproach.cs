using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>寝室の最初の群れ。出現と発見を別々のレール通過地点から通知する。</summary>
    public sealed class BedroomMiniGhostApproach : GimmickSpline
    {
        [SerializeField] private BattleData m_group;
        [SerializeField] private EnemySpawnManager m_spawner;
        [SerializeField] private ActiveEnemyManager m_activeEnemies;
        [SerializeField] private CartController m_cart;
        [SerializeField, Min(0.1f)] private float m_lungeSeconds = 0.65f;
        private readonly List<MiniGhostEnemy> m_ghosts = new();
        private bool m_started;
        private bool m_resolved;

        public void BeginApproach()
        {
            if (m_started) return;
            m_started = true;
            var active = m_activeEnemies.GetActiveEnemies();
            foreach (int id in m_group.SpawnIds)
            {
                int before = active.Count;
                m_spawner.SpawnEnemy(id);
                if (active.Count != before + 1 || !(active[before] is MiniGhostEnemy ghost)) continue;
                m_ghosts.Add(ghost);
                ghost.transform.position = ghost.GetTargetSpline().EvaluatePosition(0f);
                ghost.ChangeState(MINI_GHOST_STATE_TYPE.IDLE);
                // モデルの正面はローカルの -Z。気づくまではトロッコに背を向ける。
                Vector3 towardCart = Vector3.ProjectOnPlane(m_cart.transform.position - ghost.transform.position, Vector3.up);
                if (towardCart.sqrMagnitude > 0.001f) ghost.transform.rotation = Quaternion.LookRotation(towardCart);
                // 弱点の受け付けと死亡演出は既存の敵を使い、通常戦闘の自動旋回・攻撃だけを止める。
                ghost.enabled = false;
                ghost.StartTimeLimit();
            }
        }

        private bool AllDefeated()
        {
            if (m_ghosts.Count == 0 || m_ghosts.Count != m_group.SpawnIds.Count) return false;
            foreach (var ghost in m_ghosts)
                if (!ghost.GetIsDying()) return false;
            return true;
        }

        private void Update()
        {
            if (m_started && !m_resolved && AllDefeated()) FinishVictory();
        }

        private void FinishVictory()
        {
            m_resolved = true;
            EncounterDefeatRecord.Record(ENCOUNTER_SPECIES.MINI_GHOST);
        }

        public void ReachDetectionPoint()
        {
            if (!m_started || m_resolved) return;
            if (AllDefeated())
            {
                FinishVictory();
                return;
            }
            m_resolved = true;
            MiniGhostEnemy attacker = null;
            foreach (var ghost in m_ghosts)
            {
                if (ghost == null || ghost.GetIsDying()) continue;
                m_activeEnemies.RemoveActiveEnemy(ghost);
                ghost.GetTargetableObject().SetTargetable(false);
                // 発見後に飛んできた弾は、この遭遇の結果を変えない。
                foreach (var collider in ghost.GetComponentsInChildren<Collider>()) collider.enabled = false;
                if (attacker == null) attacker = ghost;
                else Destroy(ghost.gameObject, m_lungeSeconds);
            }
            if (attacker != null) StartCoroutine(AttackOnce(attacker));
        }

        private IEnumerator AttackOnce(MiniGhostEnemy attacker)
        {
            var body = attacker.transform;
            Vector3 start = body.position;
            Quaternion idleRotation = body.rotation;
            var animator = attacker.GetComponentInChildren<Animator>();
            if (animator != null) animator.SetTrigger("tKick");
            for (float elapsed = 0f; elapsed < m_lungeSeconds; elapsed += Time.deltaTime)
            {
                Vector3 target = m_cart.transform.position + Vector3.up * 1.2f;
                Vector3 away = start - target;
                float t = elapsed / m_lungeSeconds;
                if (away.sqrMagnitude > 0.001f)
                    body.rotation = Quaternion.Slerp(idleRotation, Quaternion.LookRotation(away), Mathf.Clamp01(t * 3f));
                body.position = Vector3.Lerp(start, target, t * t);
                yield return null;
            }
            // この試作では上画面の被弾演出だけを使う。汚れ通信は従来の通常戦闘専用。
            FindFirstObjectByType<ScreenEffectManager>()?.DoDamageScreen();
            CameraManager.Instance?.ShakeCamera(0.5f, 10);
            Destroy(attacker.gameObject);
        }
    }
}
