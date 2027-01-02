using UnityEngine;

public class LightDownMagic : InstantMagicBase
{
    public override void Execute()
    {
        ScreenEffectManager screenEffectManager = ScreenEffectManager.Instance != null
            ? ScreenEffectManager.Instance
            : FindFirstObjectByType<ScreenEffectManager>();

        if (screenEffectManager != null)
        {
            screenEffectManager.DoDarkMagicScreen();
        }
    }
}
