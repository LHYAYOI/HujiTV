using UnityEngine;
using UnityEngine.SceneManagement;

namespace YasudaHaruto
{
    public sealed class BedroomDoorSpellGate : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float m_stopDistance = 4f;
        [SerializeField, Min(0.1f)] private float m_departureSeconds = 0.55f;
        private DoorAutoOpen m_door;
        private CartController m_cart;
        private GimmickSplineStop m_stop;
        private TargetableObject m_target;
        private bool m_waiting;
        private bool m_checkedStart;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        private static void Install(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != "Assets/YasudaHaruto/Scenes/Yasuda_GameScene.unity")
                return;

            DoorAutoOpen door = null;
            CartController cart = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (door == null)
                    door = root.GetComponentInChildren<DoorAutoOpen>();
                if (cart == null)
                    cart = root.GetComponentInChildren<CartController>();
            }

            var mesh = door != null ? door.GetComponentInChildren<MeshRenderer>() : null;
            var prefab = Resources.Load<GameObject>("BedroomDoorSpellGate");
            if (mesh == null || cart == null || prefab == null)
            {
                Debug.LogError("Bedroom door gate: missing door, cart or target prefab.");
                return;
            }

            var targetObject = Instantiate(prefab, mesh.bounds.center, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(targetObject, scene);
            var gate = targetObject.GetComponent<BedroomDoorSpellGate>();
            gate.m_door = door;
            gate.m_cart = cart;
            gate.GetComponent<BoxCollider>().enabled = false;
            gate.m_stop = gate.GetComponent<GimmickSplineStop>();
            gate.m_target = gate.GetComponent<TargetableObject>();
            door.enabled = false;
        }

        private void LateUpdate()
        {
            if (m_waiting)
                return;

            Vector3 offset = transform.position - m_cart.transform.position;
            offset.y = 0f;
            // StageSpline が開始位置を適用した後に判定する。廊下の始点は扉の停止範囲内にある。
            // そこで開始した場合は出口を開き、寝室側から接近するカートだけを停止させる。
            if (!m_checkedStart)
            {
                m_checkedStart = true;
                if (offset.sqrMagnitude <= m_stopDistance * m_stopDistance)
                {
                    m_door.enabled = true;
                    m_door.Open();
                    gameObject.SetActive(false);
                    return;
                }
            }
            if (offset.sqrMagnitude > m_stopDistance * m_stopDistance || m_cart.Speed <= 0f)
                return;

            var hit = new HitData();
            hit.SetHitObject(m_cart.gameObject);
            m_stop.StopHit(hit);
            if (m_cart.Speed == 0f)
            {
                // Hold the cart until the opening spell hits.
                m_cart.enabled = false;
                m_waiting = true;
                GetComponent<BoxCollider>().enabled = true;
                m_target.SetTargetable(true);
            }
        }

        public void OnSpellHit(HitData hit)
        {
            if (!m_waiting || m_door.IsOpen || hit?.GetMagicData == null ||
                hit.GetMagicData.MagicType != MAGIC_TYPE.OPEN)
                return;

            m_target.SetTargetable(false);
            m_door.Open();
            m_door.enabled = true;
            m_stop.Move();
            m_cart.SetSpeed(0f);
            m_cart.enabled = true;
            // 命中を合図に乗車視点へ戻し、扉のアニメーションと並行して通常走行速度まで加速する。
            CameraManager.Instance?.SwitchCamera("FPSCamera");
            m_cart.AccelerateCart(m_departureSeconds);
            gameObject.SetActive(false);
        }
    }
}
