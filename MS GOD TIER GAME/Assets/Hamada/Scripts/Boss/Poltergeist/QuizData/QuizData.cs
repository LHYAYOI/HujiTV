using UnityEngine;

[CreateAssetMenu(fileName = "QuizData", menuName = "Scriptable Objects/QuizData")]
public class QuizData : ScriptableObject
{
    [SerializeField] MagicData m_correctData;
    [SerializeField] Material m_quizMaterial;

    public MagicData GetCorrectData() 
    {
        return m_correctData;
    }

    public Material GetSprite() 
    {
        return m_quizMaterial;
    }
}
