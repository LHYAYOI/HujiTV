using UnityEngine;

namespace YasudaHaruto.RollerCoaster
{
    /// <summary>出口の口を、着地後に残っている直線距離に合わせて開く。</summary>
    public sealed class RollerCoasterExitMouth : MonoBehaviour
    {
        [SerializeField] private GameObject model;
        [SerializeField] private AnimationClip opening;
        [Tooltip("車体が口に届く何メートル手前で全開にするか")]
        [SerializeField, Min(0f)] private float clearance = 2.5f;
        private float startDistance;
        private float openedAt;
        private Transform rider;

        public void ResetClosed()
        {
            rider = null;
            opening.SampleAnimation(model, 0f);
        }

        public void BeginOpening(Transform cart)
        {
            rider = cart;
            startDistance = RemainingDistance();
            openedAt = Time.time;
        }

        private float RemainingDistance() =>
            Vector3.Dot(rider.position - transform.position, transform.forward);

        private void LateUpdate()
        {
            if (!rider) return;
            float remaining = RemainingDistance();
            float progress = remaining <= clearance ? 1f : Mathf.InverseLerp(startDistance, clearance, remaining);
            // 原作クリップは序盤に長い予備動作がある。視点が戻った直後から顎が動く区間を使う。
            float anticipation = Mathf.SmoothStep(0f, 1f, (Time.time - openedAt) / .55f);
            float clipProgress = Mathf.Lerp(.48f * anticipation, 1f, progress);
            opening.SampleAnimation(model, clipProgress * opening.length);
            if (progress >= 1f) rider = null;
        }
    }
}
