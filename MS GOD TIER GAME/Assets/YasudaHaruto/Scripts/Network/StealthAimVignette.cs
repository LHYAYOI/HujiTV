using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>照準が解禁されたステルス戦だけで、乗車画面のソフトビネットを共有する。</summary>
    public sealed class StealthAimVignette : MonoBehaviour
    {
        [SerializeField] private StealthBattleController[] m_bedroomBattles;
        [SerializeField] private ActiveEnemyManager m_enemies;
        [SerializeField] private SwarmGhostStealthBattleController m_hallwayBattle;
        [SerializeField] private ConductorStealthBattleController m_conductorBattle;
        [SerializeField] private TargetableObject m_chandelier;
        [SerializeField, Range(0, 1)] private float m_threat = .6f;
        private HeartbeatVignette m_edge;

        private void LateUpdate()
        {
            if (!CanAimFromCover())
            {
                if (m_edge) m_edge.enabled = false;
                return;
            }

            // Hatake の Volume は有効中だけ生成される。通常走行では残さない。
            if (!m_edge) m_edge = gameObject.AddComponent<HeartbeatVignette>();
            m_edge.enabled = true;
            m_edge.SetManualThreat(m_threat);
        }

        private bool CanAimFromCover()
        {
            // 発表用シーンの指揮者戦では、停車後に照準が解禁されるのを待つ。
            if (m_conductorBattle && m_conductorBattle.StateType == CONDUCTOR_STEALTH_STATE_TYPE.STEALTH_BATTLE)
            {
                var manager = m_conductorBattle.ConductorManager;
                var ghost = manager ? manager.ConductorGhost : null;
                return ghost && (ghost.CanHitMaestroWithFireFlag() || ghost.CanCloseRightUpperDrawerFlag());
            }

            if (m_hallwayBattle.StateType == SWARM_STEALTH_STATE_TYPE.STEALTH_BATTLE &&
                m_chandelier.IsTargetable()) return true;

            foreach (var battle in m_bedroomBattles)
            {
                if (battle.StateType != STEALTH_BATTLE_STATE_TYPE.STEALTH_BATTLE) continue;
                foreach (var enemy in m_enemies.GetActiveEnemies())
                {
                    if (enemy is MiniGhostEnemy ghost && ghost && !ghost.GetIsDying() &&
                        ghost.GetTargetableObject().IsTargetable()) return true;
                }
            }
            return false;
        }

        private void OnDisable()
        {
            if (m_edge) m_edge.enabled = false;
        }
    }
}
