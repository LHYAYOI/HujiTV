using UnityEngine;

[CreateAssetMenu(fileName = "DeathTextData", menuName = "Scriptable Objects/DeathTextData")]
public class DeathTextData : ScriptableObject
{
    [SerializeField] string m_Text;

    [SerializeField] float m_scaleRate = 1;

    Vector2 m_scale;

    public string GetDeathText() 
    {
        return m_Text;
    }

    public Vector2 GetScale() 
    {
        return m_scale * m_scaleRate;
    }

    public Vector2 GetScaleReversed()
    {
        return new Vector2(-1, 1) * m_scaleRate;
    }
}
