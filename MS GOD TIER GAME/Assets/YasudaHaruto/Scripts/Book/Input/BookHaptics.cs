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

        RequestPulse(pulse.Strength, pulse.Duration);
#endif
    }

    public static string TestPulse()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return RequestPulse(100, 300, testManager: true);
#else
        return "Android only";
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static string RequestPulse(int strength, int milliseconds, bool testManager = false)
    {
        try
        {
            var activity = AndroidApplication.currentActivity;
            if (activity == null)
                return "No activity";
            if (!Permission.HasUserAuthorizedPermission("android.permission.VIBRATE"))
                return "No permission";
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            int sdk = version.GetStatic<int>("SDK_INT");
            if (testManager && sdk >= 31)
            {
                using var manager = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager");
                if (manager == null)
                    return "No manager";

                int[] ids = manager.Call<int[]>("getVibratorIds");
                if (ids.Length == 0)
                    return "0 motors";

                using var device = manager.Call<AndroidJavaObject>("getVibrator", ids[0]);
                string result = SendPulse(activity, device, strength, milliseconds, sdk);
                return $"{ids.Length} found\n{result}";
            }

            using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            if (vibrator == null || !vibrator.Call<bool>("hasVibrator"))
                return "No motor";

            return SendPulse(activity, vibrator, strength, milliseconds, sdk);
        }
        catch (AndroidJavaException error)
        {
            Debug.LogWarning("Book haptic feedback unavailable: " + error.Message);
            return "API error";
        }
    }

    private static string SendPulse(AndroidJavaObject activity, AndroidJavaObject vibrator, int strength, int milliseconds, int sdk)
    {
        using var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
        using var systemSettings = new AndroidJavaClass("android.provider.Settings$System");
        if (systemSettings.CallStatic<int>("getInt", resolver, "haptic_feedback_enabled", 1) == 0)
            return "Touch off";

        // Mark the pulse as touch feedback so system vibration policy applies.
        using var builder = new AndroidJavaObject("android.media.AudioAttributes$Builder");
        using var audio = new AndroidJavaClass("android.media.AudioAttributes");
        using var touch = builder.Call<AndroidJavaObject>("setUsage", audio.GetStatic<int>("USAGE_ASSISTANCE_SONIFICATION"));
        using var attributes = touch.Call<AndroidJavaObject>("build");
        long duration = milliseconds;
        if (sdk < 26)
        {
            vibrator.Call("vibrate", duration, attributes);
            return "Pulse sent";
        }

        using var effects = new AndroidJavaClass("android.os.VibrationEffect");
        int amplitude = vibrator.Call<bool>("hasAmplitudeControl")
            ? Mathf.Clamp(Mathf.RoundToInt(strength * 2.55f), 1, 255)
            : effects.GetStatic<int>("DEFAULT_AMPLITUDE");
        using var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", duration, amplitude);
        vibrator.Call("vibrate", effect, attributes);
        return "Pulse sent";
    }
#endif
}
