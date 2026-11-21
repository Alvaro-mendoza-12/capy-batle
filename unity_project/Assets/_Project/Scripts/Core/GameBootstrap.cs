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
                Screen.orientation = ScreenOrientation.Portrait;
        }
    }
}
