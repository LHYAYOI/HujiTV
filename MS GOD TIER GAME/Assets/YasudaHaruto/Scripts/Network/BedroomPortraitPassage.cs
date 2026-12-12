using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    /// <summary>寝室の三つの演出をレールの走行距離で順に発火する。位置は既存の各ギミックで編集する。</summary>
    public sealed class BedroomPortraitPassage : MonoBehaviour
    {
        [SerializeField] private CartController m_cart;
        [SerializeField] private SplineContainer m_bedroom;
        [SerializeField] private BedRoomPortraitDirector m_director;
        [SerializeField] private StealthBattleController m_firstBattle;
        [SerializeField] private GimmickSplineStop m_corner;
        [SerializeField] private GimmickSplineStop m_cast;
        [SerializeField] private GimmickSplineRange m_bedViewRange;
        [SerializeField] private BedRoomOscillatingBedGate m_gate;
        [SerializeField] private GimmickSplineSwitchPoint m_exit;
        private int m_next;

        private void LateUpdate()
        {
            if (m_cart.CurrentSpline != m_bedroom) return;
            float reached = m_cart.SplineOffset;
            // 物理更新の間に出口の球を通過しても、同じ乗換先・設定で廊下へ接続する。
            if (m_next == 3 && m_exit && reached >= m_exit.GimmickPoint)
            {
                m_exit.Switch(CartHit());
                enabled = false;
                return;
            }
            if (!m_cart.IsMoving || m_cart.Speed <= 0f) return;
            // 時間切れ時は額縁の地点を先に通る。反撃と消滅が完了するまで額縁を待たせる。
            if (m_next == 0 && m_firstBattle.StateType != STEALTH_BATTLE_STATE_TYPE.COMPLETED)
                return;
            if (m_next == 0 && reached >= m_corner.GimmickPoint)
            {
                m_next++;
                m_director.OnCornerEscapeStopHit(CartHit());
            }
            else if (m_next == 1 && reached >= m_cast.GimmickPoint)
            {
                // 固定浮遊の場合は昇降ゲートでの再停車を省く。
                m_next = m_gate ? 2 : 3;
                // 停車と注視を同じ到達判定で開始し、魔法を見届けて区間を出ると通常視点に戻す。
                var hit = CartHit();
                m_bedViewRange.EnterRange(hit);
                m_director.OnTopWallStopHit(hit);
            }
            else if (m_next == 2 && reached >= m_gate.GimmickPoint)
            {
                m_next++;
                m_gate.OnGateStopHit(CartHit());
            }
        }

        private HitData CartHit()
        {
            var hit = new HitData();
            hit.SetHitObject(m_cart.gameObject);
            return hit;
        }
    }
}
