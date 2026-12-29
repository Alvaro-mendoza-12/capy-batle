using UnityEngine;

namespace CapyMergeDefense.Core
{
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Target Landscape Resolution")]
        public int targetWidth = 1920;
        public int targetHeight = 1080;
        public int targetFrameRate = 60;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (Application.isMobilePlatform)
            {
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
        }
    }
}
