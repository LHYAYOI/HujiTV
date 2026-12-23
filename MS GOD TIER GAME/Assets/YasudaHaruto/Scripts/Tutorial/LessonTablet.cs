using System;
using UnityEngine;
using YasudaHaruto.BookValidation;

namespace YasudaHaruto.Tutorial
{
    /// <summary>各端末で担当の操作を観測し、達成をPCに知らせる。進行判定はPCが行う。</summary>
    public sealed class LessonTablet : MonoBehaviour
    {
        private BookGameController m_book;
        private BookGameDragInput m_input;
        private RuneTraceController m_rune;
        private BookNetworkClient m_client;
        private RideLesson m_lesson;
        private Action m_reload;
        private LESSON_STEP m_step;
        private int m_previousSpread;
        private float m_stepStarted;
        private bool m_positioned;
        private bool m_observed;
        private bool m_sent;

        public void Bind(BookGameController book, BookGameDragInput input, RuneTraceController rune,
            BookNetworkClient client, RideLesson lesson, Action reload)
        {
            m_book = book;
            m_input = input;
            m_rune = rune;
            m_client = client;
            m_lesson = lesson;
            m_reload = reload;
            client.LessonChanged += StateChanged;
            book.BookView.SpreadShown += SpreadShown;
            StateChanged();
        }

        private void StateChanged()
        {
            var next = (LESSON_STEP)m_client.LessonStep;
            if (PracticeLesson.IsPractice((byte)next) || (next != LESSON_STEP.NONE) != (m_lesson != null))
            {
                m_reload();
                return;
            }
            if (next == m_step)
            {
                // A fresh snapshot after reconnect can request the same action again.
                if (!m_client.LessonActionDone) m_sent = false;
                return;
            }
            m_step = next;
            m_stepStarted = Time.unscaledTime;
            if (next == LESSON_STEP.TURN_RIGHT || next == LESSON_STEP.TURN_LEFT)
                m_positioned = false;
            m_observed = m_sent = false;
            m_previousSpread = m_book.BookView.CurrentSpread;
        }

        // 初期配置をページ操作に数えず、実際に見開きが切り替わった方向を確認する。
        private void SpreadShown(int spread)
        {
            if (m_positioned && !m_book.BookView.IsClosed &&
                ((m_step == LESSON_STEP.TURN_RIGHT && spread < m_previousSpread) ||
                 (m_step == LESSON_STEP.TURN_LEFT && spread > m_previousSpread)))
                m_observed = true;
            m_previousSpread = spread;
        }

        private void Update()
        {
            if (!m_lesson || m_step == LESSON_STEP.NONE || m_client.LessonActionDone ||
                !RideLesson.IsResponsible(m_step, m_client.PlayerSlot)) return;
            var view = m_book.BookView;
            // Both role books have spreads 1 and 2 for the two turn exercises.
            if (!m_positioned)
            {
                if (!view.IsReady || view.IsBusy) return;
                int startSpread = m_step == LESSON_STEP.TURN_LEFT ? 1 : 2;
                if (view.IsClosed) { view.OpenBook(startSpread); return; }
                if (view.CurrentSpread != startSpread) { view.ShowSpread(startSpread); return; }
                m_previousSpread = startSpread;
                m_positioned = true;
            }
            if (!view.IsClosed && !view.IsBusy)
            {
                var page = m_book.CurrentPage?.Data;
                m_observed |= (m_step == LESSON_STEP.BALL_PAGE && page == m_lesson.Ball) ||
                    (m_step == LESSON_STEP.GUIDE_PAGE && page == m_lesson.Guide) ||
                    (m_step == LESSON_STEP.FIRE_PAGE && page == m_lesson.Fire);
            }
            if (m_observed && !m_sent)
                m_sent = m_client.ReportLessonAction((byte)m_step);
        }

        private void OnGUI()
        {
            if (!m_lesson || m_step == LESSON_STEP.NONE) return;
            bool casting = RideLesson.IsCastStep(m_step);
            string text = m_lesson.Caption(m_step);
            if (!m_client.LessonActionDone &&
                (m_step == LESSON_STEP.TURN_RIGHT || m_step == LESSON_STEP.TURN_LEFT))
                DrawTurnHint();
            if (!RideLesson.IsResponsible(m_step, m_client.PlayerSlot)) text = "相手の本で操作する番です。";
            else if (m_client.LessonActionDone) text = "できた！ もう一人を待とう。";
            else if (casting && m_rune.IsAwaitingCast) text = "完成したルーンをつかみ、本の中央で指を離そう。";
            else if (casting && Time.unscaledTime - m_stepStarted >= 1.5f && (m_book.CurrentPage?.Data == m_lesson.Ball || m_book.CurrentPage?.Data == m_lesson.Fire))
            {
                Rect? area = m_input.GetBookScreenRect();
                if (area.HasValue)
                {
                    Rect r = area.Value;
                    GUI.color = new Color(0, 0, 0, 0.40f);
                    GUI.DrawTexture(new Rect(r.center.x, Screen.height - r.yMax, r.width / 2, r.height), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
            }
            if (m_step == LESSON_STEP.GUIDE_PAGE && m_book.CurrentPage?.Data == m_lesson.Guide)
                text = "このお化けの弱点は火！「火をつける」のページを覚えよう。";
            LessonCaption.Draw(text);
        }

        // GUI座標は左上原点。本の表示範囲から開始辺を計算し、指を動かす向きを示す。
        private void DrawTurnHint()
        {
            Rect? area = m_input.GetBookScreenRect();
            if (!area.HasValue) return;
            Rect book = area.Value;
            bool rightward = m_step == LESSON_STEP.TURN_RIGHT;
            float width = book.width * .25f;
            float offset = width * .25f * Mathf.PingPong(Time.unscaledTime, 1f);
            float x = rightward ? book.xMin + offset : book.xMax - width - offset;
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Clamp(Screen.height / 14, 24, 80)
            };
            style.normal.textColor = new Color(1f, .86f, .24f);
            GUI.Label(new Rect(x, Screen.height - book.center.y, width, style.fontSize * 1.6f),
                rightward ? "→" : "←", style);
        }

        private void OnDestroy()
        {
            if (m_client != null) m_client.LessonChanged -= StateChanged;
            if (m_book != null && m_book.BookView != null) m_book.BookView.SpreadShown -= SpreadShown;
        }
    }
}
