using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    /// <summary>壁付け燭台1台の点火対象。炎と中央のライトを一緒に切り替える。</summary>
    [DisallowMultipleComponent]
    public sealed class WallCandle : MonoBehaviour
    {
        [SerializeField, Tooltip("3つの炎とライトをまとめた子。燭台本体は常に表示する。")]
        private Transform m_flames;

        public Transform Flames => m_flames;
    }
}
