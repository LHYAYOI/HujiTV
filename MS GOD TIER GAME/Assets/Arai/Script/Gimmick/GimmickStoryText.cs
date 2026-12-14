using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GimmickStoryText : MonoBehaviour
{
    [Tooltip("下のリストが空の場合に表示する従来のテキスト")]
    [SerializeField] StoryTextController m_textController;
    [Tooltip("前の文章が消えてから次を表示します。最後の文章は範囲を出るまで残ります。")]
    [SerializeField] List<StoryTextController> m_textControllers = new();
    [Tooltip("文章を表示してからフェードアウトを始めるまでの秒数")]
    [SerializeField, Min(0f)] float m_displayInterval = 2f;

    private StoryTextController m_current;
    private bool m_inside;

    public void OnEnter()
    {
        if (m_inside || !isActiveAndEnabled) return;
        m_inside = true;
        if (m_textControllers.Count == 0)
        {
            Show(m_textController);
            return;
        }
        StartCoroutine(ShowInOrder());
    }

    private IEnumerator ShowInOrder()
    {
        for (int i = 0; i < m_textControllers.Count; i++)
        {
            var text = m_textControllers[i];
            if (!text || !text.isActiveAndEnabled) continue;
            if (m_current)
            {
                if (m_displayInterval > 0f)
                    yield return new WaitForSeconds(m_displayInterval);
                if (!text || !text.isActiveAndEnabled) continue;
                if (m_current && m_current.isActiveAndEnabled)
                {
                    m_current.Disappear();
                    while (m_current && m_current.IsDisappearing)
                        yield return null;
                }
                m_current = null;
            }
            Show(text);
        }
    }

    private void Show(StoryTextController text)
    {
        if (!text || !text.isActiveAndEnabled) return;
        text.Appear();
        m_current = text;
    }

    public void OnExit()
    {
        if (!m_inside) return;
        m_inside = false;
        StopAllCoroutines();
        if (m_current && m_current.isActiveAndEnabled) m_current.Disappear();
        m_current = null;
    }

    private void OnDisable() => OnExit();
}
