using UnityEngine;

namespace YasudaHaruto.Tutorial
{
    /// <summary>
    /// 見開きの左で実際のルーンデータをなぞり、右で弾を矢印まで運んで離す。
    /// 乗車カメラは別のRenderTextureに合成されるため、紙面上の基準点を画面に投影する。
    /// </summary>
    public sealed class PracticeBookGuide : MonoBehaviour
    {
        public PracticeRoom Room;
        public PracticeLane Lane;
        [Tooltip("ガイド本の中央から左右のページ中央までの距離")]
        public float PageOffset = .47f;
        private PRACTICE_STEP m_step;
        private float m_start;
        private static readonly Color s_ink = new Color(.22f, .12f, .12f);

        private Vector2 m_center, m_left, m_right;

        private void OnGUI()
        {
            GUI.depth = -9950;
            if (Event.current.type != EventType.Repaint || !Room.View || Room.Ride.Moving) return;
            int seat = Lane == Room.Left ? 1 : 2;
            if ((Room.Players & seat) == 0 || (Room.Completed & seat) != 0) return;
            var step = Room.Step;
            if (step != m_step)
            {
                m_step = step;
                m_start = Time.time;
            }
            if (!Lane.Book.gameObject.activeInHierarchy) return;
            if (step == PRACTICE_STEP.EXIT || step == PRACTICE_STEP.READY || step == PRACTICE_STEP.GUIDE) return;

            var book = Lane.Book;
            var center = Project(book.position);
            var right = Project(book.TransformPoint(Vector3.right * PageOffset)) - center;
            if (right.sqrMagnitude < 1) return;

            var page = step == PRACTICE_STEP.DOOR ? Room.Lesson.Open :
                (step == PRACTICE_STEP.WEAKNESS || step == PRACTICE_STEP.HIT) ? Room.Lesson.Smell : Room.Lesson.Ball;
            var strokes = page.Interaction.RuneData.AuthoringData.Strokes;
            float time = (Time.time - m_start) % (strokes.Count + 2.26f);
            var tint = GUI.color;
            m_center = center;
            m_left = center - Project(book.TransformPoint(Vector3.left * PageOffset));
            m_right = right;

            float shoot = time - strokes.Count;
            float gather = Mathf.SmoothStep(0, 1, shoot / .38f);
            Vector2 origin = new Vector2(0, .43f);
            Vector2 Gather(Vector2 point) => Vector2.Lerp(point, origin + (point + Vector2.right) * .52f, gather);
            for (int i = 0; i < strokes.Count && shoot < .65f; i++)
            {
                var points = strokes[i].Points;
                float cursor = Mathf.Clamp01(time - i) * (points.Count - 1);
                for (int n = 1; n < points.Count; n++)
                {
                    Vector2 a = Gather(Paper(points[n - 1])), b = Gather(Paper(points[n]));
                    Line(a, b, .09f, new Color(.4f, .22f, .09f, .32f));
                    if (cursor <= n - 1) continue;
                    Vector2 tip = Vector2.Lerp(a, b, cursor - n + 1);
                    Line(a, tip, .12f, s_ink);
                    if (cursor < n) Marker(tip, .15f);
                }
            }

            // 指を放す地点で一度止め、弾だけが矢印の先に抜ける。
            if (shoot < .38f)
            {
                GUI.color = tint;
                return;
            }
            // 本と同じ左・上・右の三択。担当する方向に重なったときだけ席の色を出す。
            int target = step == PRACTICE_STEP.DOOR ? 0 : seat == 1 ? -1 : 1;
            Vector2 arrow = default;
            for (int i = -1; i <= 1; i++)
            {
                Vector2 tip = new Vector2(i * 1.12f, i == 0 ? -.73f : -.60f);
                if (i == target) arrow = tip;
                Vector2 axis = new Vector2(i * .7f, -1).normalized;
                Vector2 side = new Vector2(-axis.y, axis.x);
                bool selected = i == target && shoot > 1.29f;
                Color ink = selected ? Color.Lerp(s_ink, Lane.Tint, .76f) :
                    i == target ? s_ink : new Color(.32f, .2f, .18f, .47f);
                float size = selected ? 1.12f : .88f;
                Line(tip - axis * (.48f * size), tip, .1f, ink);
                Line(tip, tip + (-axis + side) * (.24f * size), .1f, ink);
                Line(tip, tip + (-axis - side) * (.24f * size), .1f, ink);
            }
            Vector2 dir = (arrow - origin).normalized;
            if (shoot >= .65f && shoot < 1.88f)
            {
                float release = Mathf.Clamp01((shoot - 1.54f) / .34f);
                var position = Vector2.Lerp(origin, arrow, Mathf.SmoothStep(0, 1, (shoot - .74f) / .64f));
                Marker(position + dir * (.21f * release), .235f * (1 - release));
            }
            GUI.color = tint;
        }

        private Vector2 Project(Vector3 point)
        {
            var p = Room.View.WorldToViewportPoint(point);
            return new Vector2(p.x * Screen.width, (1 - p.y) * Screen.height);
        }

        private static Vector2 Paper(Vector2 p) => new Vector2(-1 + (p.x - .5f) * 1.42f, (.5f - p.y) * 1.42f);

        private void Marker(Vector2 center, float radius)
        {
            Vector2 p = ToScreen(center);
            float pixels = radius * m_right.magnitude;
            GUI.color = Color.white;
            Disc(p, pixels, s_ink);
            Disc(p, pixels * .76f, Lane.Tint);
            Disc(p - Vector2.one * (.26f * pixels), pixels * .2f, Color.white);
        }

        private static void Disc(Vector2 point, float size, Color color)
        {
            var rect = new Rect(point.x - size, point.y - size, 2 * size, 2 * size);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, size);
        }

        // 斜めに見る本の手前側と奥側で紙面の投影幅が異なる。左右を別々に測る。
        private Vector2 ToScreen(Vector2 point)
        {
            Vector2 axis = point.x < 0 ? m_left : m_right;
            return m_center + axis * point.x + new Vector2(-axis.y, axis.x) * point.y;
        }

        private void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 start = ToScreen(a);
            Vector2 delta = ToScreen(b) - start;
            float pixels = width * m_right.magnitude;
            var original = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
            GUI.color = color;
            GUI.DrawTexture(new Rect(start.x - pixels * .32f, start.y - pixels * .5f,
                delta.magnitude + pixels * .64f, pixels), Texture2D.whiteTexture);
            GUI.matrix = original;
        }
    }
}
