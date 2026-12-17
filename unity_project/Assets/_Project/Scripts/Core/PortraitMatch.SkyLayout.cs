using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _miniMap, _topBar, _heroBar, _jumpKey, _poseKey, _talentKey;
        private Vector2Int _windowBeforeCup;
        private FullScreenMode _modeBeforeCup;
        private ScreenOrientation _beforeCup;
        private bool _wideRequested;
        private Vector2 _lastCupSize;
        private UnityEngine.Rect _lastCupSafe;

        private void EnterLandscape()
        {
            _lastCupSize=Vector2.zero;
            if(_wideRequested || Application.isEditor) return;
            _wideRequested=true;
            _beforeCup=Screen.orientation;
            _windowBeforeCup=new Vector2Int(Screen.width,Screen.height);
            _modeBeforeCup=Screen.fullScreenMode;
            if(Application.isMobilePlatform)
                Screen.orientation=ScreenOrientation.LandscapeLeft;
            else if(Screen.width<Screen.height)
            {
                int w=Mathf.Min(1600,Mathf.RoundToInt(Display.main.systemWidth*.88f),
                    Mathf.RoundToInt(Display.main.systemHeight*1.47f));
                Screen.SetResolution(w,Mathf.RoundToInt(w*9f/16),FullScreenMode.Windowed);
            }
        }

        private void LeaveLandscape()
        {
            if(!_wideRequested) return;
            _wideRequested=false;
            if(Application.isMobilePlatform) Screen.orientation=_beforeCup;
            else if(_windowBeforeCup.x<_windowBeforeCup.y)
                Screen.SetResolution(_windowBeforeCup.x,_windowBeforeCup.y,_modeBeforeCup);
        }

        private void LayoutSky()
        {
            Vector2 area=((RectTransform)_cupPanel.parent).rect.size;
            var safe=Screen.safeArea;
            if(area.x<=1 || area.y<=1 || (_lastCupSize==area && safe==_lastCupSafe)) return;
            _lastCupSize=area;
            _lastCupSafe=safe;
            float aspect=Mathf.Max(4f/3,area.x/area.y);
            float half=540*aspect;
            _cupPanel.sizeDelta=new Vector2(half*2,1080);
            _cupPanel.localScale=Vector3.one*Mathf.Min(area.x/(half*2),area.y/1080);
            _cupHud.sizeDelta=_view.rectTransform.sizeDelta=_cupPanel.sizeDelta;
            float left=-half+22, right=half-22, top=518, bottom=-518;
            if(Application.isMobilePlatform && Screen.width>Screen.height && safe.width>0)
            {
                left+=safe.xMin*half*2/Screen.width;
                right-=(Screen.width-safe.xMax)*half*2/Screen.width;
                top-=(Screen.height-safe.yMax)*1080/Screen.height;
                bottom+=safe.yMin*1080/Screen.height;
            }
            bool touch=Application.isMobilePlatform || Input.touchSupported;
            _miniMap.anchoredPosition=new Vector2(left+106,top-106);
            _topBar.anchoredPosition=new Vector2(right-316,top-45);
            _region.rectTransform.anchoredPosition=new Vector2(left+125,top-245);
            _cupNotice.rectTransform.anchoredPosition=new Vector2(0,top-152);
            _heroBar.anchoredPosition=new Vector2(0,bottom+54);
            _walkStick.gameObject.SetActive(touch);
            _castStick.gameObject.SetActive(touch);
            _walkStick.transform.localPosition=new Vector3(left+175,bottom+166);
            _castStick.transform.localPosition=new Vector3(right-173,bottom+187);
            _jumpKey.anchoredPosition=new Vector2(right-83,bottom+(touch?398:58));
            _talentKey.anchoredPosition=new Vector2(right-(touch?371:286),bottom+(touch?270:58));
            _poseKey.anchoredPosition=new Vector2(left+89,bottom+(touch?371:58));
            _focusLabel.rectTransform.anchoredPosition=new Vector2(right-143,top-136);
            _sky.Resize(aspect);
        }
    }
}
