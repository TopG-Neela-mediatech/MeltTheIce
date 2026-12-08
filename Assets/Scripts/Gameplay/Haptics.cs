using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace tmkoc.melttheice
{
    /// <summary>
    /// Short, light vibration taps. Android: a ~25 ms one-shot through the system Vibrator (VibrationEffect on API 26+).
    /// iOS: UIImpactFeedbackGenerator (light) via Plugins/iOS/MeltHaptics.mm. Editor/other platforms: nothing.
    /// Throttled so a burst of hits gives separate taps rather than a buzz.
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled = true;
        public static float MinGap = 0.08f;

        private static float lastTime = -1f;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void _MeltHapticLight();
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject vibrator;
        private static AndroidJavaClass effectClass;
        private static bool androidReady, androidFailed;
        private static int sdk;

        private static bool InitAndroid()
        {
            if (androidReady) return true;
            if (androidFailed) return false;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    sdk = version.GetStatic<int>("SDK_INT");
                if (sdk >= 26) effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                androidReady = vibrator != null && vibrator.Call<bool>("hasVibrator");
                androidFailed = !androidReady;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Haptics unavailable: " + e.Message);
                androidFailed = true;
            }
            return androidReady;
        }
#endif

        /// <summary>A light tap (paddle hits and similar).</summary>
        public static void Light(long androidMs = 25, int androidAmplitude = 90)
        {
            if (!Enabled) return;
            if (lastTime >= 0f && Time.unscaledTime - lastTime < MinGap) return;
            lastTime = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!InitAndroid()) return;
            try
            {
                if (sdk >= 26)
                {
                    using (AndroidJavaObject effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", androidMs, androidAmplitude))
                        vibrator.Call("vibrate", effect);
                }
                else vibrator.Call("vibrate", androidMs);
            }
            catch (System.Exception e) { Debug.LogWarning("Haptics failed: " + e.Message); androidFailed = true; androidReady = false; }
#elif UNITY_IOS && !UNITY_EDITOR
            _MeltHapticLight();
#endif
        }

#if UNITY_ANDROID
        // Never called: referencing Handheld.Vibrate makes Unity add the VIBRATE permission to the Android manifest.
        private static void KeepVibratePermission() => Handheld.Vibrate();
#endif
    }
}
