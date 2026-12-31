using System.Collections;
using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto.Tutorial
{
    /// <summary>練習の最終停車位置から絵本の世界へ。背景は入口を通る前後で分けて描画する。</summary>
    public sealed class CaveStory : MonoBehaviour
    {
        public GameObject Cavern, Prologue, Sleep;
        public Transform Vase, ExitArch, Entrance;
        [Tooltip("落下順に配置。穴の中心は各ベッドのローカル座標から計算する。")]
        public Transform[] Beds;
        [Range(.24f, .78f)] public float HoleRadius = .51f;
        [Tooltip("ベッドを見下ろす間の字幕の中心。画面左端が0、中央が0.5。")]
        [Range(.16f, .30f)] public float FallCaptionX = .21f;
        public float[] StopYaw = { 0, -14, 12, -10, 19 };
        public string Line { get; private set; }
        private Vector3 m_entrySize;

        private static Vector3 Opening(Transform bed) => bed.TransformPoint(Vector3.right * .35f);

        private void Awake()
        {
            gameObject.AddComponent<TutorialStoryArt>().Install(this);
            // 布団、マットレス、木枠と足元の床を同じ位置でくり抜く。
            // 共有マテリアルは変更せず、下の段が穴越しに見えるようにする。
            var block = new MaterialPropertyBlock();
            foreach (var bed in Beds)
            {
                Vector3 center = Opening(bed);
                foreach (var part in bed.GetComponentsInChildren<Renderer>(true))
                {
                    part.GetPropertyBlock(block);
                    block.SetVector("_BedOpening", new Vector4(center.x, center.y, center.z, HoleRadius));
                    part.SetPropertyBlock(block);
                }
            }
            if (Entrance) m_entrySize = Entrance.localScale;
        }

        public float LookAngle(int stop) =>
            StopYaw != null && stop > 0 && stop <= StopYaw.Length ? StopYaw[stop - 1] : 0;

        public void ResetStage()
        {
            Line = null;
            Cavern.SetActive(true);
            if (Entrance) Entrance.gameObject.SetActive(false);
            Prologue.SetActive(false);
            Sleep.SetActive(false);
            foreach (var bed in Beds) bed.gameObject.SetActive(false);
        }

        public IEnumerator Play(PracticeRoom room)
        {
            var path = room.Rail.Spline;
            float At(int i) => path.ConvertIndexUnit(i, PathIndexUnit.Knot, PathIndexUnit.Normalized);
            if (Entrance) Entrance.gameObject.SetActive(true);
            float start = At(5), gate = At(6), end = At(path.Count - 2);
            // 最後の的からアーチまで。停止時の注視角を徐々に進行方向へ戻す。
            for (float t = 0; t < 1 && !room.Cancelled; t += Time.deltaTime / 3f)
            {
                if (Entrance) Entrance.localScale = m_entrySize * Mathf.SmoothStep(.01f, 1, Mathf.Clamp01(t * 3));
                room.Ride.StoryPose(Mathf.Lerp(start, gate, t * t), LookAngle(5) * (1 - Mathf.SmoothStep(0,1,t)));
                yield return null;
            }

            Prologue.SetActive(true);
            ExitArch.gameObject.SetActive(true);
            Cavern.SetActive(false);
            if (room.Cancelled) yield break;
            foreach (var bed in Beds) bed.gameObject.SetActive(true);
            // 7→8 で下を向き、8→9 は穴を一直線に通り、9→10 で水平へ戻る。
            // 各区間で速度を共有し、絵本の切り替わりで急停止しないようにする。
            float length = room.Rail.CalculateLength();
            // 時間も距離も0～1で評価するため、15秒を基準にした速度を正規化する。
            Keyframe Point(float time, float distance, float speed)
            {
                float slope = speed * 15f / length;
                return new Keyframe(time, distance, slope, slope);
            }
            var travel = new AnimationCurve(
                Point(0, gate, 6.5f),
                Point(.208f, At(7), 4.6f),
                Point(.34f, At(8), 3.13f),
                Point(.748f, At(9), 3.93f),
                Point(.88f, At(10), 4.93f),
                Point(1, end, 5.67f));
            var words = room.Lesson.StoryLines;
            // 絵本用カメラの近クリップ面を寄せ、手前の字幕まで描画する。
            float near = room.View.nearClipPlane;
            room.View.nearClipPlane = Mathf.Min(near, .05f);
            var eye = room.View.transform;
            var caption = room.GetComponentInChildren<PracticeCaption>(true);
            var heading = caption ? caption.Heading.transform : null;
            var home = heading ? heading.localPosition : Vector3.zero;
            for (float t = 0; t < 1 && !room.Cancelled; t += Time.deltaTime / Mathf.Max(5, room.Lesson.StorySeconds))
            {
                float Ease(float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
                int k = t < .14f ? 0 : t < .30f ? 1 : t < .44f ? 2 : t < .64f ? 3 :
                    t < .72f ? 4 : t < .815f ? 5 : 6;
                Line = words != null && k < words.Length ? words[k] : null;
                // ２回目の「泣いて、泣いて……」は、３段目で全文を見せる。
                if (k == 3 && t < .575f && Line != null && Line.Contains('、'))
                    Line = Line.Substring(0, Line.IndexOf('、') + 1);

                room.Ride.StoryPose(travel.Evaluate(t), 0);
                if (t < .208f)
                {
                    // カーブに入る前に花瓶からレールへ視線を戻す。以降は乗車姿勢を保つ。
                    var look = Quaternion.LookRotation(Vase.position - eye.position);
                    eye.rotation = Quaternion.Slerp(eye.rotation, look, Ease(0,.06f) * (1 - Ease(.095f,.208f)));
                }
                Sleep.SetActive(t >= .618f && t < .68f);
                Sleep.transform.position = Beds[Beds.Length - 1].TransformPoint(new Vector3(-1.1f, 1.35f + .1f * Mathf.Sin(Time.time * 3), 1.28f));
                Sleep.transform.localRotation = Quaternion.Inverse(Sleep.transform.parent.rotation) * eye.rotation;
                // 本編の文字はワールド空間にあるため、最後の停車位置に置き去りにしない。
                // 視点の回転が確定してから、教材の親ごとカメラの正面へ合わせる。
                room.Ride.FollowNarration();
                // 顔が中央を通る前に左の余白へ移し、最下段の通過後に戻す。
                // 親の縮尺とカメラ姿勢が確定してから、字幕の奥行きと高さを保って横だけ動かす。
                if (heading)
                {
                    heading.localPosition = home;
                    float shift = Ease(.205f, .295f) * (1 - Ease(.76f, .82f));
                    if (shift > 0)
                    {
                        Vector3 point = room.View.WorldToViewportPoint(heading.position);
                        point.x = Mathf.Lerp(point.x, FallCaptionX, shift);
                        heading.position = room.View.ViewportToWorldPoint(point);
                    }
                }
                if (t > .96f) ExitArch.gameObject.SetActive(false);
                yield return null;
            }
            room.View.nearClipPlane = near;
            if (heading) heading.localPosition = home;
            Line = null;
        }
    }
}
