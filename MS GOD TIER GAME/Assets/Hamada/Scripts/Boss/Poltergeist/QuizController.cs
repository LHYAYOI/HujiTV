using UnityEngine;

public class QuizController : MonoBehaviour
{
    [SerializeField] QuizData m_quizData;
    [SerializeField] PoltergeistController m_poltergeistController;
    [SerializeField] TargetableObject m_selectCollider;
    [SerializeField] Transform m_shootPoint;

    bool m_isAttacked = false;

    public void SetQuizData(QuizData data)
    {
        m_quizData = data;
    }

    public bool IsAttacked()
    {
        return m_isAttacked;
    }

    public void ResetAttackedState()
    {
        m_isAttacked = false;
    }

    public Vector3 GetShootPosition()
    {
        if (m_shootPoint != null)
        {
            return m_shootPoint.position;
        }

        return transform.position;
    }

    public void HitProcess(HitData data)
    {
        if (m_isAttacked || m_quizData == null || data == null)
        {
            return;
        }

        if (data.GetMagicData != m_quizData.GetCorrectData())
        {
            return;
        }

        m_isAttacked = true;

        if (m_selectCollider != null)
        {
            m_selectCollider.SetTargetable(false);
            m_selectCollider.gameObject.SetActive(false);
        }

        if (m_poltergeistController != null)
        {
            m_poltergeistController.CheckIfIsAllPictureFrameAttacked();
        }
    }
}
