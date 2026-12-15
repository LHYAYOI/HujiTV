using NUnit.Framework;
using UnityEngine;

public class LightUpMagic : InstantMagicBase
{
    public override void Execute()
    {
        // ここに即時魔法の処理を追加する
        Debug.Log("LightUpMagic executed!");
    }   
}
