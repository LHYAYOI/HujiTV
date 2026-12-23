using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    /// <summary>壁の部屋の事前配置物。座標とライトの設定はシーン側で編集する。</summary>
    public sealed class WallRoomLighting : MonoBehaviour
    {
        [SerializeField] private Transform m_ceiling;
        [SerializeField] private Light m_corner;
        [SerializeField] private Light m_exit;

        public Light Corner => m_corner;
        public Light Exit => m_exit;

        private void Awake()
        {
            // 編集時は点灯状態で配置できる。ゲームでは撃退・再発進まで光を隠す。
            if (m_corner) m_corner.gameObject.SetActive(false);
            if (m_exit) m_exit.gameObject.SetActive(false);
            if (!m_ceiling) return;

            var tint = WallRoomCeiling.BackingColor();
            foreach (var panel in m_ceiling.GetComponentsInChildren<MeshRenderer>(true))
                panel.SetPropertyBlock(tint);
        }
    }
}
