using System.Collections;
using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    /// <summary>StageSpline が開始区間を決めた後、寝室から乗車した場合だけ起床演出を開始する。</summary>
    [DefaultExecutionOrder(100)]
    public sealed class BedroomWakeUpEntry : MonoBehaviour
    {
        [SerializeField] private CartController m_cart;
        [SerializeField] private SplineContainer m_bedroom;
        [SerializeField] private BedRoomWakeUpLookAround m_wakeUp;
        [SerializeField] private MeshRenderer m_entryPartition;
        [SerializeField] private GameObject m_entryBookshelf;
        [SerializeField] private Material m_bookshelfMaterial;

        [SerializeField, Tooltip("正面を向いたまま、一拍置いてから発進する")]
        private bool m_forwardStart;
        private bool m_holdingCart;

        private IEnumerator Start()
        {
            DressEntryPartition();
            return LookAround();
        }

        // 最初の左カーブで正面右に見える仮壁だけを本棚に置換。元の BoxCollider は残し、通行範囲には手を加えない。
        private void DressEntryPartition()
        {
            if (!m_entryPartition || !m_entryBookshelf) return;
            var shelfMesh = m_entryBookshelf.GetComponentInChildren<MeshRenderer>();
            if (!shelfMesh) return;
            var bounds = shelfMesh.bounds;
            if (bounds.size.x <= 0f || bounds.size.y <= 0f || bounds.size.z <= 0f) return;

            // FBX のインポート時の回転を維持したまま、幅・高さ・奥行きを壁に合わせる。
            var mount = new GameObject("Bedroom entry bookshelf").transform;
            mount.SetParent(m_entryPartition.transform, false);
            mount.localRotation = Quaternion.Euler(0f, -90f, 0f);
            var shelf = Instantiate(m_entryBookshelf, mount, false);
            mount.localScale = new Vector3(1f / bounds.size.x, 1f / bounds.size.y, 1f / bounds.size.z);
            shelf.transform.localPosition -= bounds.center;
            // 元の FBX は別の小物用テクスチャを参照しているので、この棚だけ材質を指定する。
            if (m_bookshelfMaterial)
                shelf.GetComponentInChildren<MeshRenderer>().sharedMaterial = m_bookshelfMaterial;
            m_entryPartition.enabled = false;
        }

        public void BeginDeparture() => StartCoroutine(LookAround());

        private IEnumerator LookAround()
        {
            if (m_cart.CurrentSpline != m_bedroom || m_cart.SplineOffset >= 1f || !m_cart.enabled)
                yield break;

            // 開始地点の速度ギミックも SetSpeed を呼ぶ。見回し中は走行更新そのものを止める。
            m_holdingCart = true;
            m_cart.enabled = false;
            if (m_forwardStart)
            {
                // 元の起床演出と同じ間と加速カーブを使い、視点はFPSのままにする。
                m_cart.SetSpeed(0f);
                yield return new WaitForSeconds(.65f);
                // 入口の速度ギミックが毎フレーム速度を更新するため、発進中だけ距離を直接補間する。
                // SmoothStep の積分で、停止状態からこの区間の低速走行へつなぐ。
                const float seconds = 1.1f;
                const float cruiseSpeed = .7f;
                float start = m_cart.SplineOffset;
                float elapsed = 0f;
                while (elapsed < seconds)
                {
                    if (!m_holdingCart || !m_cart || m_cart.CurrentSpline != m_bedroom)
                    {
                        ReleaseCart();
                        yield break;
                    }
                    elapsed = Mathf.Min(seconds, elapsed + Time.deltaTime);
                    float u = elapsed / seconds;
                    float distance = cruiseSpeed * seconds * u * u * u * (1f - .5f * u);
                    m_cart.SetSpline(m_bedroom, start + distance, false, true);
                    yield return null;
                }
                m_cart.SetSpeed(cruiseSpeed);
                ReleaseCart();
                yield break;
            }
            m_wakeUp.StartLookAround();
            yield return null;
            var cameras = CameraManager.Instance;
            // カメラ名はブレンド開始の1フレーム前に切り替わる。完了した状態が続くまで待つ。
            float settledSeconds = 0f;
            while (cameras && settledSeconds < .25f)
            {
                bool forward = cameras.GetCurrentCamera().GetCameraName() == "FPSCamera" &&
                    !cameras.IsCameraBlending();
                settledSeconds = forward ? settledSeconds + Mathf.Min(Time.deltaTime, .1f) : 0f;
                yield return null;
            }
            ReleaseCart();
        }

        private void OnDisable() => ReleaseCart();

        private void ReleaseCart()
        {
            if (!m_holdingCart) return;
            m_holdingCart = false;
            // 途中の区間へワープした場合、シーン破棄で先にワゴンが消えることがある。
            if (m_cart) m_cart.enabled = true;
        }
    }
}
