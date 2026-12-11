using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    /// <summary>寝室のステルス停止を走行距離で1度だけ通知する。低い描画頻度でも停止点を飛ばさない。</summary>
    public sealed class BedroomEncounterMarker : MonoBehaviour
    {
        [SerializeField] private CartController m_cart;
        [SerializeField] private SplineContainer m_bedroom;
        [SerializeField] private StealthBattleController m_battle;
        [SerializeField] private GimmickSplineStop m_stop;
        [SerializeField] private GimmickSplineStop m_detectedStop;
        [SerializeField] private BedroomGhostConversation m_intro;
        private bool m_stopped;
        private bool m_holdingForAttack;

        private void Update()
        {
            if (m_holdingForAttack)
            {
                if (m_battle.StateType != STEALTH_BATTLE_STATE_TYPE.DETECTED_RETALIATION)
                    ReleaseCart();
                return;
            }
            if (m_cart.CurrentSpline != m_bedroom || !m_cart.IsMoving) return;
            // 時間切れの後は残った敵にプレイヤーを発見させ、同じワゴンに対して反撃する。
            if (m_battle.StateType == STEALTH_BATTLE_STATE_TYPE.MOVING_TO_DETECTED &&
                m_cart.SplineOffset >= m_detectedStop.GimmickPoint)
            {
                var detectedHit = new HitData();
                detectedHit.SetHitObject(m_cart.gameObject);
                m_battle.OnDetectedStopReached(detectedHit);
                // 近くの速度変更区間が停車速度を書き戻しても、投擲中は扉の停止範囲に入らない。
                if (m_cart.enabled && m_battle.StateType == STEALTH_BATTLE_STATE_TYPE.DETECTED_RETALIATION)
                {
                    m_holdingForAttack = true;
                    m_cart.enabled = false;
                }
                return;
            }
            if (m_stopped || m_cart.Speed <= 0f) return;
            float remaining = m_stop.GimmickPoint - m_cart.SplineOffset;
            if (remaining > 2f) return;
            if (remaining > .35f && m_battle.StateType != STEALTH_BATTLE_STATE_TYPE.NONE) return;
            var hit = new HitData();
            hit.SetHitObject(m_cart.gameObject);
            if (m_battle.StateType == STEALTH_BATTLE_STATE_TYPE.NONE)
            {
                if (m_intro) m_intro.OnSpawnTriggerHit(hit);
                else m_battle.SpawnGhosts();
            }

            // 旧球コライダーの手前側で停車していた位置。速度を保存する StopHit は一度だけ呼ぶ。
            if (remaining > .35f) return;
            m_stopped = true;
            m_stop.StopHit(hit);
            if (m_intro) m_intro.OnStealthStopReached(hit);
            else m_battle.OnStealthStopReached(hit);
        }

        private void OnDisable() => ReleaseCart();

        private void ReleaseCart()
        {
            if (!m_holdingForAttack) return;
            m_holdingForAttack = false;
            m_cart.enabled = true;
        }
    }
}
