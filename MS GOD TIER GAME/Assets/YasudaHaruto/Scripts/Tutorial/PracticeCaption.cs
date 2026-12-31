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
            bool traveling = Room.Ride.Moving && Room.Step != PRACTICE_STEP.READY;
            Present(Heading, Room.Step == PRACTICE_STEP.STORY ? Room.Story.Line : traveling ? null : Room.Lesson.Caption(Room.Step), ref m_heading);
            Present(LeftText, Prompt(Room.Left, 1), ref m_left);
            Present(RightText, Prompt(Room.Right, 2), ref m_right);
        }

        private static void Present(StoryTextController story, string next, ref string current)
        {
            if (string.IsNullOrWhiteSpace(next)) next = null;
            if (current == next) return;
            current = next;
            if (next == null)
            {
                story.Disappear();
                return;
            }
            var label = story.GetComponentInChildren<TMPro.TMP_Text>();
            // 現行の乗車用フォントに「栞」が未収録でも、操作案内が欠けないようにする。
            if (next.Length > 16 && !next.Contains("\n"))
            {
                int split = next.IndexOf('で') + 1;
                if (split < 5 || split > 15) split = next.IndexOf('」') + 1;
                if (split < 5 || split > 15) split = next.Length / 2;
                next = next.Insert(split, "\n");
            }
            label.text = next.Contains("栞") && !label.font.HasCharacter('栞') ? next.Replace("栞", "しおり") : next;
            story.Appear();
        }

        private string Prompt(PracticeLane lane, int bit)
        {
            if (Room.Ride.Moving || (Room.Players & bit) == 0 || Room.Step == PRACTICE_STEP.EXIT) return null;
            if (Room.Story && !Room.Shooting)
                return (Room.Completed & bit) == 0 ? null :
                    (bit == 1 ? Room.Lesson.Seats.LeftPrefix : Room.Lesson.Seats.RightPrefix) + Room.Lesson.Seats.Done;
            return Room.Lesson.SeatPrompt(Room.Step, bit == 1, (Room.Completed & bit) != 0, lane.Feedback);
        }
    }
}
