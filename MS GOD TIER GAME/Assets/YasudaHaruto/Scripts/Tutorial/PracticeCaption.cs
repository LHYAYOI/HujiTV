using UnityEngine;

namespace YasudaHaruto.Tutorial
{
    /// <summary>練習中の乗車画面。ワゴン合成の後に、操作と左右それぞれの成否を重ねる。</summary>
    public sealed class PracticeCaption : MonoBehaviour
    {
        public PracticeRoom Room;
        public StoryTextController Heading, LeftText, RightText;
        private string m_heading, m_left, m_right;

        private void OnEnable()
        {
            m_heading = m_left = m_right = null;
        }

        private void Update()
        {
            if (!Room.View) return;
            Present(Heading, Room.Lesson.Caption(Room.Step), ref m_heading);
            Present(LeftText, Prompt(Room.Left, 1), ref m_left);
            Present(RightText, Prompt(Room.Right, 2), ref m_right);
        }

        private static void Present(StoryTextController story, string next, ref string current)
        {
            if (current == next) return;
            current = next;
            if (next == null)
            {
                story.Disappear();
                return;
            }
            story.GetComponentInChildren<TMPro.TMP_Text>().text = next;
            story.Appear();
        }

        private string Prompt(PracticeLane lane, int bit)
        {
            if ((Room.Players & bit) == 0 || Room.Step == PRACTICE_STEP.EXIT) return null;
            string prompt = Room.Step switch
            {
                PRACTICE_STEP.READY => "本を開こう",
                PRACTICE_STEP.GUIDE => "左上の栞をタップ",
                PRACTICE_STEP.DOOR => "上へ　開ける",
                _ => bit == 1 ? "左の的" : "右の的"
            };
            if ((Room.Completed & bit) != 0) prompt = "できた！";
            return $"P{bit}　{lane.Feedback ?? prompt}";
        }

        private void OnGUI()
        {
            if (!Room.View || Room.Step == PRACTICE_STEP.EXIT) return;
            GUI.depth = -9950;
            float unit = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            Seat(Room.Left, 1);
            Seat(Room.Right, 2);

            void Seat(PracticeLane lane, int bit)
            {
                if ((Room.Players & bit) == 0) return;
                if ((Room.Completed & bit) == 0 && Room.Step != PRACTICE_STEP.GUIDE && Room.Step != PRACTICE_STEP.READY)
                {
                    var page = Room.Step == PRACTICE_STEP.DOOR ? Room.Lesson.Open :
                        Room.Step == PRACTICE_STEP.WEAKNESS ? Room.Lesson.Smell : Room.Lesson.Ball;
                    var projected = Room.View.WorldToViewportPoint(lane.Book.position);
                    if (projected.z > 0)
                        DrawTrace(page, new Vector2(projected.x * Screen.width,
                            (1 - projected.y) * Screen.height - 140 * unit), unit, lane.Tint);
                }
            }
        }

        // 本と同じ正規化座標を使い、実際になぞる順路の一例を繰り返し示す。
        private static void DrawTrace(PageData page, Vector2 center, float unit, Color ink)
        {
            if (Event.current.type != EventType.Repaint) return;
            var strokes = page.Interaction.RuneData.AuthoringData.Strokes;
            float progress = Time.time % (strokes.Count + .6f);
            var matrix = GUI.matrix;
            var tint = GUI.color;
            for (int i = 0; i < strokes.Count; i++)
            {
                var points = strokes[i].Points;
                for (int n = 1; n < points.Count; n++)
                {
                    Vector2 a = Project(points[n - 1]), d = Project(points[n]) - a;
                    GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
                    var line = new Rect(a.x - 2 * unit, a.y - 3 * unit, d.magnitude + 4 * unit, 6 * unit);
                    GUI.color = new Color(1, .93f, .75f, .42f);
                    GUI.DrawTexture(line, Texture2D.whiteTexture);
                    line.width *= Mathf.Clamp01((progress - i) * (points.Count - 1) - n + 1);
                    GUI.color = ink;
                    if (line.width > 0) GUI.DrawTexture(line, Texture2D.whiteTexture);
                    GUI.matrix = matrix;
                }
            }
            GUI.color = tint;
            Vector2 Project(Vector2 p) => center + new Vector2(p.x - .5f, .5f - p.y) * (104 * unit);
        }
    }
}
