using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>額縁の巡回高度は進行側が決める。こちらは小さな浮遊、目の往復、暴れ方だけを担当。</summary>
    public sealed class SpiralPortrait : MonoBehaviour
    {
        [SerializeField] private Transform leftEye, rightEye;
        private Quaternion leftRest, rightRest;
        private Vector3 shaftCenter;
        private float angryUntil;

        private void Awake()
        {
            shaftCenter = transform.position;
            leftRest = leftEye.localRotation;
            rightRest = rightEye.localRotation;
        }

        public void StartRampage() => angryUntil = Time.time + 1.3f;

        public void Pose(float altitude, Vector3 rider, float scan)
        {
            Vector3 center = shaftCenter;
            center.y = altitude;
            Vector3 facing = Vector3.ProjectOnPlane(rider - center, Vector3.up);
            if (facing.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(facing);
            float t = Time.time;
            float strength = Mathf.Clamp01((angryUntil - t) * 3f);
            transform.position = center + Vector3.up * (.09f * Mathf.Sin(t * 2f) + strength * .4f * Mathf.Abs(Mathf.Sin(t * 12f)))
                + transform.right * (strength * .28f * Mathf.Sin(t * 15f));
            transform.Rotate(0f, 0f, strength * 10f * Mathf.Sin(t * 13f));
            var eyeTurn = Quaternion.Euler(0f, scan * 22f, 0f);
            leftEye.localRotation = leftRest * eyeTurn;
            rightEye.localRotation = rightRest * eyeTurn;
        }
    }
}
