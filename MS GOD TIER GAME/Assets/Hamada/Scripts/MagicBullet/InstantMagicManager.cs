using System;
using UnityEngine;
using System.Collections.Generic;

public class InstantMagicManager : MonoBehaviour
{
    public static InstantMagicManager Instance { get; private set; }

    // このマネージャー経由で即時魔法が発動したときのイベント。
    public event Action<MagicData> OnInstantMagicExecuted;

   [SerializeField] List<InstantMagicBase> m_InstantMagicsList = new List<InstantMagicBase>();

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void Execute(MagicData magicData)
    {
        Execute(PLAYER_SLOT.PLAYER1, magicData);
    }

    public void Execute(PLAYER_SLOT slot, MagicData magicData)
    {
        if (magicData == null)
        {
            return;
        }

        foreach (InstantMagicBase instantMagic in m_InstantMagicsList)
        {
            if (instantMagic.GetMagicData().DisplayName == magicData.DisplayName)
            {
                InstantMagicBase instance = Instantiate(instantMagic, transform.position, Quaternion.identity);
                instance.Execute();

                OnInstantMagicExecuted?.Invoke(magicData);
                break;
            }
        }
    }
}
