using System;
using System.Collections;
using UnityEngine;
using YasudaHaruto.BookValidation;

namespace YasudaHaruto.Tutorial
{
    /// <summary>端末ごとの利き手と本の操作を扱う。進行そのものは乗車側で確定する。</summary>
    public sealed class CaveTablet : MonoBehaviour
    {
        private BookGameController m_book;
        private BookGameDragInput m_drag;
        private BookNetworkClient m_client;
        private PracticeLesson m_lesson;
        private RuneTraceController m_rune;
        private PageFactory m_factory;
        private PageData[] m_pages;
        private Action m_finish;
        private Font m_font;
        private PRACTICE_STEP m_step;
        private bool m_pending, m_chosen, m_sent;
        private float m_readTime;

        internal void Bind(BookGameController book, BookGameDragInput drag, RuneTraceController rune,
            BookNetworkClient client, PracticeLesson lesson, PageFactory factory, PageData[] pages, Font font, Action finish)
        {
            m_book = book;
            m_drag = drag;
            m_client = client;
            m_lesson = lesson;
            m_rune = rune;
            m_factory = factory;
            m_pages = pages;
            m_font = font;
            m_finish = finish;
            Sync();
        }

        private void Sync()
        {
            m_step = (PRACTICE_STEP)m_client.LessonStep;
            m_sent = false;
            m_readTime = 0;
            m_book.MenuSelection = null;
            bool finish = !PracticeLesson.IsCave((byte)m_step) || m_step == PRACTICE_STEP.STORY;
            m_drag.enabled = finish || m_step >= PRACTICE_STEP.COVER;
            m_drag.LessonBlocksRune = !finish && m_step != PRACTICE_STEP.TARGET && m_step != PRACTICE_STEP.HIT;
            if (!finish) return;
            enabled = false;
            m_finish();
        }

        private void Update()
        {
            if (!m_client || m_pending) return;
            if (m_client.LessonStep != (byte)m_step) Sync();
            if (!enabled || m_sent || m_client.LessonActionDone || m_book.IsInputBlocked ||
                !m_book.BookView.IsReady || m_book.BookView.IsBusy || m_book.TurningToTab) return;
            var page = m_book.CurrentPage?.Data;
            bool open = !m_book.BookView.IsClosed && page != null;
            bool reading = open && m_step == PRACTICE_STEP.READ && page.PageId == m_lesson.Ghost.PageId;
            m_readTime = reading ? m_readTime + Time.unscaledDeltaTime : 0;
            bool complete = m_step switch
            {
                PRACTICE_STEP.HAND => m_chosen,
                PRACTICE_STEP.COVER => open,
                PRACTICE_STEP.MENU => open && page == m_lesson.Ball && m_book.MenuSelection == page,
                PRACTICE_STEP.READ => m_readTime >= .6f,
                _ => false
            };
            if (complete) m_sent = m_client.ReportLessonAction((byte)m_step);
        }

        // 閉じた表紙の裏で描画用ページを再構築。魔法の判定や順番は共有データを変更しない。
        private IEnumerator Choose(bool right)
        {
            m_pending = true;
            m_factory.RuneOnRight = right;
            m_book.BookView.PlaceRune(right, m_drag.AreaDetector);
            yield return m_book.RestoreCatalogs(m_factory, m_pages, ok => m_chosen = ok);
            m_pending = false;
        }

        private void OnGUI()
        {
            if (!m_client || m_client.ConnectionState != BOOK_CONNECTION_STATE.CONNECTED ||
                m_step == PRACTICE_STEP.CAVE) return;
            GUI.depth = -8000;
            float w = Screen.width, h = Screen.height;
            var style = new GUIStyle(GUI.skin.box) { font = m_font, fontSize = Mathf.RoundToInt(h / 32),
                alignment = TextAnchor.MiddleCenter, wordWrap = true };
            bool done = m_client.LessonActionDone || m_sent;
            string text = done ? m_lesson.Tablet.Done : m_lesson.Caption(m_step);
            if (!done && m_step >= PRACTICE_STEP.COVER && m_book.BookView.IsClosed) text = m_lesson.Cover;
            if (!done && (m_step == PRACTICE_STEP.TARGET || m_step == PRACTICE_STEP.HIT))
            {
                var page = m_book.CurrentPage?.Data;
                if (page == null) text = m_lesson.Cover;
                else if (page.PageType == PAGE_TYPE.GUIDE) text = m_lesson.Tablet.BackToSpells;
                else if (m_rune.IsAwaitingCast)
                    text = m_client.PlayerSlot == PLAYER_SLOT.PLAYER1 ? m_lesson.Tablet.CastLeft : m_lesson.Tablet.CastRight;
                else if (m_step == PRACTICE_STEP.TARGET) text = m_lesson.Tablet.Trace;
            }
            GUI.Box(new Rect(.13f*w, .01f*h, .74f*w, .09f*h), text, style);
            if (done || m_step != PRACTICE_STEP.HAND || m_pending || !m_book.BookView.IsReady) return;
            // 表紙のロゴと重ならない左側の余白に、両方の操作をまとめる。
            var button = new GUIStyle(GUI.skin.button) { font = m_font, fontSize = Mathf.RoundToInt(h / 22) };
            if (GUI.Button(new Rect(w * .10f, h * .30f, w * .31f, h * .16f), m_lesson.RightHand, button))
                StartCoroutine(Choose(true));
            if (GUI.Button(new Rect(w * .10f, h * .53f, w * .31f, h * .16f), m_lesson.LeftHand, button))
                StartCoroutine(Choose(false));
        }
    }
}
