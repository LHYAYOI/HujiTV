using System.Collections;
using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto.Tutorial
{
    /// <summary>練習室の固定走路。停車ノットは PracticeRoom、通過中の視点は CaveStory が指定する。</summary>
    public sealed class PracticeRide : MonoBehaviour
    {
        public Transform Escort, Tracks;
        public SplineContainer Route;
        [Min(.5f)] public float Speed = 2.6f;
        [Range(-50, 50)] public float GhostLookAngle = 26;
        public bool Moving { get; private set; }

        private Transform m_cart, m_eye;
        private Vector3 m_offset, m_escortScale;
        private MeshRenderer m_rail;
        private MaterialPropertyBlock m_reveal;
        private PracticeLighting m_lighting;
        private float m_distance, m_yaw, m_length;

        public void Begin(Transform cart, Transform eye)
        {
            m_cart = cart;
            m_escortScale = Escort.localScale;
            m_eye = eye;
            m_offset = Quaternion.Inverse(cart.rotation) * (eye.position - cart.position);
            m_length = Route.CalculateLength();
            m_distance = m_yaw = 0;
            m_rail = Tracks.GetComponentInChildren<MeshRenderer>();
            m_reveal = new MaterialPropertyBlock();
            m_reveal.SetVector("_RevealRange", new Vector4(2.1f, 3.7f, 0, 0));
            m_lighting = new PracticeLighting(Escort);
            Pose(0, 0);
        }

        // 前の課題は全員の完了状態を保持。到着前に次の課題の発射を受け付けない。
        public IEnumerator Travel(PracticeRoom room, int stop)
        {
            Moving = true;
            if (stop > 1)
            {
                for (float t = 0; t < 1 && !room.Cancelled; t += Time.deltaTime / .55f)
                {
                    m_lighting.Set(Mathf.SmoothStep(1, 0, t));
                    yield return null;
                }
            }

            float destination = Route.Spline.ConvertIndexUnit(stop, PathIndexUnit.Knot, PathIndexUnit.Normalized);
            float yaw = room.Story ? room.Story.LookAngle(stop) : stop == 2 ? GhostLookAngle : 0;
            // 暗転中に次の停車位置へ教材を置き、接近中はそこに固定する。
            Escort.SetPositionAndRotation(Route.EvaluatePosition(destination), Heading(destination) * Quaternion.Euler(0, yaw, 0));
            room.Preview(stop);
            m_lighting.Set(0);
            float duration = Mathf.Max(1, (destination - m_distance) * m_length / Speed);
            for (float t = 0; t < 1 && !room.Cancelled; t += Time.deltaTime / duration)
            {
                float turn = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.56f, 1, t));
                float look = Mathf.Lerp(m_yaw, 0, Mathf.SmoothStep(0, 1, t * 3)) + yaw * turn;
                Pose(Mathf.Lerp(m_distance, destination, Mathf.SmoothStep(0, 1, t)), look);
                m_lighting.Set(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f, .97f, t)));
                yield return null;
            }
            if (room.Cancelled) yield break;
            m_distance = destination;
            m_yaw = yaw;
            Pose(destination, yaw);
            m_lighting.Set(1);
            Moving = false;
        }

        internal void StoryPose(float u, float yaw)
        {
            Moving = true;
            Pose(u, yaw);
        }

#if UNITY_EDITOR
        internal void Seek(int knot)
        {
            m_distance = Route.Spline.ConvertIndexUnit(knot, PathIndexUnit.Knot, PathIndexUnit.Normalized);
            Pose(m_distance, 0);
        }
#endif

        internal void FollowNarration()
        {
            // 距離と寸法を同じ比率で縮め、画角を保ったまま出口の内壁より手前に置く。
            // 穴の縁が画面の隅を通過してもワールド空間の字幕を隠さない距離にする。
            const float depth = .055f;
            Escort.localScale = m_escortScale * depth;
            Escort.SetPositionAndRotation(m_eye.position - m_eye.rotation * (m_offset * depth), m_eye.rotation);
        }

        public void Exit(float progress)
        {
            // 走行終了地点より先までレールを残し、寝室へ切り替わる直前に断面を見せない。
            float end = Route.Spline.ConvertIndexUnit(4, PathIndexUnit.Knot, PathIndexUnit.Normalized);
            Pose(Mathf.Lerp(m_distance, end, progress * progress), 0);
        }

        // 垂直区間では進行方向とワールドの上軸が平行になる。車体は線路メッシュと同じ上軸を使う。
        private Quaternion Heading(float u) => Quaternion.LookRotation(Route.EvaluateTangent(u), Route.EvaluateUpVector(u));

        private void Pose(float u, float yaw)
        {
            Vector3 position = Route.EvaluatePosition(u);
            Quaternion heading = Heading(u);
            m_cart.SetPositionAndRotation(position, heading);
            m_eye.SetPositionAndRotation(position + heading * m_offset, heading * Quaternion.Euler(0, yaw, 0));
            m_reveal.SetVector("_RevealCenter", position);
            m_rail.SetPropertyBlock(m_reveal);
        }

        private void OnDisable()
        {
            if (Escort && m_lighting != null) Escort.localScale = m_escortScale;
            m_lighting?.Restore();
            Moving = false;
        }
    }
}
