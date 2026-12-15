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
        [SerializeField] private Shader m_shader;

        private SoftEdgePulse m_edge;
        private bool m_showing;

        private void LateUpdate()
        {
            bool aiming = CanAimFromCover();
            if (aiming == m_showing) return;
            m_showing = aiming;
            if (!aiming)
            {
                m_edge.Clear();
                return;
            }

            if (!m_edge)
            {
                var canvas = new GameObject("Stealth aim vignette", typeof(RectTransform), typeof(Canvas));
                canvas.transform.SetParent(transform, false);
                m_edge = canvas.AddComponent<SoftEdgePulse>();
                m_edge.Configure(Camera.main, m_shader);
            }
            m_edge.Play();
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
            m_showing = false;
            if (m_edge) m_edge.Clear();
        }
    }
}
