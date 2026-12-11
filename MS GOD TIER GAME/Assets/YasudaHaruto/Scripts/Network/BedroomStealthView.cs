using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    /// <summary>寝室の各停止地点で、会話・照準の対象になる2体を同じ画角に収める。</summary>
    public sealed class BedroomStealthView : MonoBehaviour
    {
        [SerializeField] private StealthBattleController m_battle;
        [SerializeField] private Transform m_firstAnchor;
        [SerializeField] private Transform m_secondAnchor;
        [SerializeField, Range(0f, 1f)] private float m_focusWeight = .5f;
        [SerializeField] private CartController m_cart;
        [SerializeField] private SplineContainer m_bedroom;
        [SerializeField] private GimmickSplineRange m_lookRange;
        [SerializeField, Min(0f)] private float m_lookSeconds;


        private Transform m_focus;
        private bool m_framing;

        private void LateUpdate()
        {
            var state = m_battle.StateType;
            bool aiming = state == STEALTH_BATTLE_STATE_TYPE.STEALTH_BATTLE;
            bool approaching = state == STEALTH_BATTLE_STATE_TYPE.SPAWNED
                && m_cart.CurrentSpline == m_bedroom
                && m_cart.SplineOffset >= m_lookRange.GimmickPoint;

            if (approaching || aiming)
            {
                UpdateFraming();
            }
            else
            {
                // 戦闘終了後の視点復帰と額縁の追跡は既存の演出が引き継ぐ。
                m_framing = false;
            }
        }

        private void UpdateFraming()
        {
            // 額縁の出口寄り、またはキャッチボールの中央を注視する。
            // ワゴンの向きで動くマーカーではなく、実際の待機位置を基準にする。
            var cameras = CameraManager.Instance;
            if (!cameras) return;
            if (!m_framing || cameras.GetCurrentCamera().GetCameraName() != "BattleCamera")
            {
                if (!m_focus)
                {
                    m_focus = new GameObject("Encounter look point").transform;
                    m_focus.SetParent(transform, false);
                }
                m_focus.position = Vector3.Lerp(m_firstAnchor.position, m_secondAnchor.position, m_focusWeight)
                    + Vector3.up * .12f;
                cameras.SwitchCamera("BattleCamera");
                cameras.RegisterLookTarget(m_focus.gameObject);
                cameras.SetLookTarget(m_lookSeconds);
                m_framing = true;
            }
        }

        private void OnDisable()
        {
            m_framing = false;
        }
    }
}
