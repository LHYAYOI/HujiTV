using System.Collections;
using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    /// <summary>専用シーンを直接Playしたときの本の接続準備。本編へはコピーしない。</summary>
    public sealed class WallRoomBookSession : MonoBehaviour
    {
        [Tooltip("シーン上では無効にし、サーバーのAwakeが完了してから受信購読を開始する。")]
        [SerializeField] private PlayerController m_player;

        private IEnumerator Start()
        {
            // PlayerControllerはOnEnableで一度だけCastMagicReceivedを購読する。
            // サーバーより先に有効化されると、接続と受信は成功しても弾が生成されない。
            m_player.enabled = true;
            yield return new WaitUntil(() => BookNetworkServer.Instance && BookNetworkServer.Instance.IsListening);
            BookNetworkServer.Instance.BeginGame();
        }
    }
}
