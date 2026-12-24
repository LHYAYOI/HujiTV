using UnityEngine;

public abstract class InstantMagicBase : MonoBehaviour
{
   [SerializeField] MagicData m_magicData;

    public MagicData GetMagicData()
    {
        return m_magicData;
    }

    public abstract void Execute();
}
