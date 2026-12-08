using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto.WallRoom
{
    /// <summary>分岐が選択した行先を読み、分岐用のレールを残したまま部屋の表示を切り替える。</summary>
    public sealed class WallRoomBranch : MonoBehaviour
    {
        [SerializeField] private GimmickSplineSwitchPoint m_choice;
        [SerializeField] private SplineController2 m_secondBranch;
        [SerializeField] private CartController m_cart;
        [SerializeField] private SplineContainer m_roomTrack;
        [SerializeField] private GameObject m_wallRoom;
        [SerializeField] private Transform[] m_otherRooms;
        private bool[] m_previousActive;

        private void Awake()
        {
            m_previousActive = new bool[m_otherRooms.Length];
        }

        private void LateUpdate()
        {
            // 部屋に入った後は、分岐用デバッグキーが押されても戦闘を中断しない。
            bool selected = m_cart.CurrentSpline == m_roomTrack ||
                m_choice.TargetSplineController == m_secondBranch;
            if (m_wallRoom.activeSelf == selected) return;

            m_wallRoom.SetActive(selected);
            for (int i = 0; i < m_otherRooms.Length; i++)
            {
                GameObject room = m_otherRooms[i].gameObject;
                if (selected) m_previousActive[i] = room.activeSelf;
                room.SetActive(!selected && m_previousActive[i]);
            }
        }
    }
}
