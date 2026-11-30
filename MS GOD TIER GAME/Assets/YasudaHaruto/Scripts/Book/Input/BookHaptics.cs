using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

internal enum BOOK_HAPTIC { STROKE, MISTAKE, DIRECTION, LAUNCH, STAIN }

internal static class BookHaptics
{
#if UNITY_ANDROID && !UNITY_EDITOR
    private static BookHapticSettings s_settings;
    private static BookHapticSettings Settings => s_settings != null
        ? s_settings : s_settings = Resources.Load<BookHapticSettings>("BookHapticSettings");
#endif

#if UNITY_ANDROID && DEVELOPMENT_BUILD && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ListenForTuning()
    {
        UnityEngine.Networking.PlayerConnection.PlayerConnection.instance.Register(BookHapticSettings.TuningMessage, message =>
        {
            var settings = Settings;
            if (settings != null && message.data != null)
                JsonUtility.FromJsonOverwrite(System.Text.Encoding.UTF8.GetString(message.data), settings);
        });
    }
#endif

    public static void Play(BOOK_HAPTIC feedback)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        var settings = Settings;
        if (settings == null)
            return;

        var pulse = settings.GetPulse(feedback);
        if (pulse.Strength <= 0 || pulse.Duration <= 0)
            return;

        try
        {
            var activity = AndroidApplication.currentActivity;
            if (activity == null)
                return;
            using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            if (vibrator == null || !vibrator.Call<bool>("hasVibrator"))
                return;

            using var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
            using var systemSettings = new AndroidJavaClass("android.provider.Settings$System");
            if (systemSettings.CallStatic<int>("getInt", resolver, "haptic_feedback_enabled", 1) == 0)
                return;

            // Mark the pulse as touch feedback so system vibration policy applies.
            using var builder = new AndroidJavaObject("android.media.AudioAttributes$Builder");
            using var audio = new AndroidJavaClass("android.media.AudioAttributes");
            using var touch = builder.Call<AndroidJavaObject>("setUsage", audio.GetStatic<int>("USAGE_ASSISTANCE_SONIFICATION"));
            using var attributes = touch.Call<AndroidJavaObject>("build");
            long duration = pulse.Duration;
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            if (version.GetStatic<int>("SDK_INT") < 26)
            {
                vibrator.Call("vibrate", duration, attributes);
                return;
            }

            using var effects = new AndroidJavaClass("android.os.VibrationEffect");
            int amplitude = vibrator.Call<bool>("hasAmplitudeControl")
                ? Mathf.Clamp(Mathf.RoundToInt(pulse.Strength * 2.55f), 1, 255)
                : effects.GetStatic<int>("DEFAULT_AMPLITUDE");
            using var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", duration, amplitude);
            vibrator.Call("vibrate", effect, attributes);
        }
        catch (AndroidJavaException error)
        {
            Debug.LogWarning("Book haptic feedback unavailable: " + error.Message);
        }
#endif
    }
}
