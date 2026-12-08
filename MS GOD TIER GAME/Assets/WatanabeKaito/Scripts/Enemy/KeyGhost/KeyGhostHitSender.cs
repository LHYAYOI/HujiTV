using UnityEngine;

public class KeyGhostHitSender : HitSenderBase
{
    protected override HitData CreateHitData()
    {
        HitData data = new HitData();
        data.SetHitObject(gameObject);
        return data;
    }
}
