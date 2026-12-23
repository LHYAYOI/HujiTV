using System;
using UnityEngine;
using YasudaHaruto.BookValidation;

namespace YasudaHaruto.Tutorial
{
    /// <summary>受信済みの段階から練習用の本を復元。閲覧はページが静止してから本人分だけ報告する。</summary>
    public sealed class PracticeTablet : MonoBehaviour
    {
        private BookNetworkClient m_client;
        private BookGameController m_book;
        private PageFactory m_factory;
        private PracticeLesson m_lesson;
        private RuneTraceController m_rune;
        private Action m_finish;
        private bool m_finishing;
        private PRACTICE_STEP m_step;
        private bool m_sent;
        private bool m_ready;
        private float m_read;

        public void Bind(BookGameController book, PageFactory factory, RuneTraceController rune,
            BookNetworkClient client, PracticeLesson lesson, Action finish)
        {
            m_client = client;
            m_book = book;
            m_factory = factory;
            m_lesson = lesson;
            m_rune = rune;
            m_finish = finish;
            client.LessonChanged += Sync;
            Sync();
        }

        private void Sync()
        {
            // 扉を通っている間に本を閉じる。EXIT を受け取れなかった端末も通常状態で復帰できる。
            if (m_finishing) return;
            if (m_client.LessonStep == (byte)PRACTICE_STEP.EXIT || !PracticeLesson.IsPractice(m_client.LessonStep))
            {
                m_finishing = true;
                enabled = false;
                m_client.LessonChanged -= Sync;
                m_finish();
                return;
            }
            m_step = (PRACTICE_STEP)m_client.LessonStep;
            m_ready = m_sent = false;
            m_read = 0;
        }

        private void Update()
        {
            var view = m_book.BookView;
            if (!view.IsReady || view.IsBusy || m_book.IsInputBlocked) return;
            if (view.IsClosed)
            {
                if (m_step != PRACTICE_STEP.READY) view.OpenBook(1);
                return;
            }
            if (!m_ready) m_ready = m_book.UnlockPracticePages(m_factory, m_lesson, m_step);
            if (m_step != PRACTICE_STEP.GUIDE || m_sent || m_client.LessonActionDone) return;
            if (m_book.CurrentPage?.Data != m_lesson.Ghost)
            {
                m_read = 0;
                return;
            }
            m_read += Time.unscaledDeltaTime;
            if (m_read > .55f) m_sent = m_client.ReportLessonAction((byte)m_step);
        }

        private void OnGUI()
        {
            // 切断中は同じ位置に出る接続状態バナーを優先する。
            if (!m_client || m_client.ConnectionState != BOOK_CONNECTION_STATE.CONNECTED ||
                m_step == PRACTICE_STEP.READY || m_step == PRACTICE_STEP.EXIT) return;
            var page = m_book.CurrentPage?.Data;
            string text;
            if (m_client.LessonActionDone)
                text = m_step == PRACTICE_STEP.GUIDE ? "青いお化けのヒントを読もう" : "できた！";
            else if (m_step == PRACTICE_STEP.GUIDE)
                text = page == m_lesson.Ghost ? "青いお化けのヒントを読もう" : "左上の紫の栞からオバケ大全を開こう";
            else if (page == m_lesson.Ghost) text = "左上のオレンジの栞からジュモン大全に戻ろう";
            else if (m_step == PRACTICE_STEP.DOOR && page != m_lesson.Open) text = "「開ける」のページにめくろう";
            else if (m_step == PRACTICE_STEP.WEAKNESS && page != m_lesson.Smell) text = "ページをめくって「におい」を探そう";
            else if (m_rune.IsAwaitingCast)
            {
                string arrow = m_step == PRACTICE_STEP.DOOR ? "上" :
                    m_client.PlayerSlot == PLAYER_SLOT.PLAYER1 ? "左" : "右";
                text = $"完成したルーンを{arrow}の矢印まで動かして離そう";
            }
            else text = "ルーンの線を端からなぞろう";
            GUI.depth = -8000;
            var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Clamp(Screen.height / 34, 14, 38) };
            GUI.Box(new Rect(Screen.width * .15f, Screen.height * .01f, Screen.width * .7f, Screen.height * .065f), text, style);
        }

        private void OnDestroy()
        {
            if (m_client) m_client.LessonChanged -= Sync;
        }
    }
}
