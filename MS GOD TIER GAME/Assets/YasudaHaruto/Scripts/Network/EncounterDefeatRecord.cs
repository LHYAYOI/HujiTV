using System.Collections.Generic;
using UnityEngine;

namespace YasudaHaruto
{
    // Stable gameplay identities. The reward screen can map each species to its illustration.
    public enum ENCOUNTER_SPECIES { MINI_GHOST, CHARGING_SWARM, MAESTRO, SPIDER, WALL, POLTERGEIST }

    /// <summary>上画面の1プレイ分の撃破記録。結果シーンからも参照できる。</summary>
    [RequireComponent(typeof(BattleManager))]
    public sealed class EncounterDefeatRecord : MonoBehaviour
    {
        private static readonly List<ENCOUNTER_SPECIES> s_defeated = new();
        public static IReadOnlyList<ENCOUNTER_SPECIES> DefeatOrder => s_defeated;
        private BattleManager m_battles;

        public static bool WasDefeated(ENCOUNTER_SPECIES species) => s_defeated.Contains(species);

        // The main gameplay scene is loaded once per new game, including a server restart.
        private void Awake()
        {
            s_defeated.Clear();
            m_battles = GetComponent<BattleManager>();
        }

        private void OnEnable()
        {
            m_battles.EnemiesCleared += OnEnemiesCleared;
            //GroupLeader.SwarmDefeated += OnSwarmDefeated;
        }

        private void OnDisable()
        {
            m_battles.EnemiesCleared -= OnEnemiesCleared;
            //GroupLeader.SwarmDefeated -= OnSwarmDefeated;
        }

        private static void OnEnemiesCleared(IReadOnlyList<EnemyBase> participants)
        {
            // Objects killed early may already have finished their destruction animation.
            // These flags are managed fields and remain readable on the captured C# instances.
            if (participants.Count == 1 && participants[0] is ConductorGhostManager maestro && maestro.WasDefeated)
            {
                Record(ENCOUNTER_SPECIES.MAESTRO);
                return;
            }

            if (participants.Count == 1 && participants[0] is PoltergeistController poltergeist && poltergeist.WasDefeated)
            {
                Record(ENCOUNTER_SPECIES.POLTERGEIST);
                return;
            }

            if (participants.Count == 0)
                return;
            foreach (var enemy in participants)
                if (!(enemy is MiniGhostEnemy mini) || !mini.GetIsDying())
                    return;

            Record(ENCOUNTER_SPECIES.MINI_GHOST);
        }

        private void OnSwarmDefeated(GroupLeader leader)
        {
            if (leader.gameObject.scene == gameObject.scene)
                Record(ENCOUNTER_SPECIES.MINI_GHOST);
        }

        // 寝室の2戦は通常戦闘とは別系統。両方の全滅イベントから同じ種を記録する。
        // 時間切れでも呼ばれる m_onEncounterCompleted には接続しない。
        public void RecordBedroomGhostClear() => Record(ENCOUNTER_SPECIES.MINI_GHOST);

        // Bound to SpiderController.m_onDeadFinished on the normal route.
        public void RecordSpiderDefeat() => Record(ENCOUNTER_SPECIES.SPIDER);

        internal static void Record(ENCOUNTER_SPECIES species)
        {
            if (s_defeated.Contains(species)) return;
            s_defeated.Add(species);
            Debug.Log($"Encounter defeated: {species}");
        }
    }
}
