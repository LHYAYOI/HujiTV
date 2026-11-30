using System;
using UnityEngine;

public sealed class BookHapticSettings : ScriptableObject
{
#if UNITY_EDITOR || (UNITY_ANDROID && DEVELOPMENT_BUILD)
    public static readonly Guid TuningMessage = new Guid("b4e0177f-0128-4d8c-b7fc-ed15e34f82e2");
#endif

    [Serializable]
    internal struct Pulse
    {
        [InspectorName("強さ (%)"), Range(0, 100)] public int Strength;
        [InspectorName("長さ (ms)"), Range(0, 1000)] public int Duration;
    }

    [SerializeField, InspectorName("ルーン一画完了")] private Pulse m_stroke;
    [SerializeField, InspectorName("ルーン記入ミス")] private Pulse m_mistake;
    [SerializeField, InspectorName("方向選択")] private Pulse m_direction;
    [SerializeField, InspectorName("魔法発射")] private Pulse m_launch;
    [SerializeField, InspectorName("汚れ付着")] private Pulse m_stain;

    internal Pulse GetPulse(BOOK_HAPTIC feedback) => feedback switch
    {
        BOOK_HAPTIC.STROKE => m_stroke,
        BOOK_HAPTIC.MISTAKE => m_mistake,
        BOOK_HAPTIC.DIRECTION => m_direction,
        BOOK_HAPTIC.LAUNCH => m_launch,
        BOOK_HAPTIC.STAIN => m_stain,
        _ => default
    };
}
