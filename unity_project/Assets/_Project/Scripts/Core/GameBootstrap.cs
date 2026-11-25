using UnityEngine;

namespace CapyMergeDefense.Core
{
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Target Portrait Resolution")]
        public int targetWidth = 1080;
        public int targetHeight = 1920;
        public int targetFrameRate = 60;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (Application.isMobilePlatform)
                ConfigureAdaptiveScreenOrientation();
        }

        private static void ConfigureAdaptiveScreenOrientation()
        {
            int smallestWidthDp = QuerySmallestScreenWidthDp();
            if (smallestWidthDp >= 600)
            {
                Screen.autorotateToPortrait = true;
                Screen.autorotateToPortraitUpsideDown = true;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
            else
            {
                Screen.autorotateToPortrait = true;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = false;
                Screen.autorotateToLandscapeRight = false;
                Screen.orientation = ScreenOrientation.Portrait;
            }
        }

        private static int QuerySmallestScreenWidthDp()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var bridge = new AndroidJavaClass("com.novvin.capybattle.CapyDeviceDiagnosticsBridge");
                int dp = bridge.CallStatic<int>("getSmallestScreenWidthDp", activity);
                if (dp > 0) return dp;
            }
            catch { }
#endif
            float density = Screen.dpi > 20f ? Screen.dpi / 160f : 2.75f;
            return Mathf.RoundToInt(Mathf.Min(Screen.width, Screen.height) / density);
        }
    }
}
