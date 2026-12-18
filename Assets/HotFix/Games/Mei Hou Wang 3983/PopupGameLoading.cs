using FairyGUI;
using GameMaker;
using UnityEngine;

namespace MeiHouWang_3983
{
    /// <summary>进局 Loading：挂上美猴王 Spine，进度按最短展示时间走满后进主界面。</summary>
    public class PopupGameLoading : MachinePageBase
    {
        public const string pkgName = "MeiHouWang";
        public const string resName = "PopupGameLoading";

        private const string SpinePrefabsPath =
            "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/PopupGameLoading/";

        /// <summary>从进入预加载起至少停留的秒数。预加载更久则按实际结束。</summary>
        private const float MinLoadingDisplaySeconds = 5f;

        /// <summary>Loading 期间预热。主界面要等底部面板和对象池都就绪才会回调。</summary>
        private static readonly PageName[] PagesPreload =
        {
            PageName.MeiHouWangPageGameMain,
            PageName.MeiHouWangPopupBigWin,
            PageName.MeiHouWangPopupFreeSpinTrigger,
            PageName.MeiHouWangPopupFreeSpinExit,
            PageName.MeiHouWangPopupSmallGameTrigger,
            PageName.MeiHouWangPopupSmallGameResult,
            PageName.MeiHouWangPopupSmallGameJackpotWin,
        };

        private GProgressBar _progressBar;
        private GTextField _txtLoading;
        private GComponent _tailAnchor;
        private GameObject _npcObj;
        private GameObject _logoObj;
        private GameObject _tailObj;
        private GameObject _cloneNpcObj;
        private GameObject _cloneLogoObj;
        private GameObject _cloneTailObj;
        private GameObject _logoCn;
        private GameObject _logoEn;
        private GComponent _compareNpc;
        private GComponent _compareLogo;
        private GComponent _compareTail;
        private int _pendingLoads = 3;
        private bool _effectsReady;
        private bool _preloadStarted;
        private int _preloadTotal;
        private int _preloadCompleted;
        private bool _enteringMain;
        private float _preloadStartRealtime;
        private TimerCallback _pendingMinDisplayCallback;

        protected override void OnInit()
        {
            contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
            base.OnInit();
            GProgressBar bar = contentPane.GetChild("progress")?.asProgress;
            if (bar != null)
                bar.value = bar.min;
            GTextField loadingText = contentPane.GetChild("textLoading")?.asTextField;
            if (loadingText != null)
                loadingText.text = "0%";

            LoadEffect("LoadingNpc.prefab", obj => _npcObj = obj);
            LoadEffect("Eff_saoguang_logo.prefab", obj => _logoObj = obj);
            LoadEffect("eff_Hall_Progressbar.prefab", obj => _tailObj = obj);
        }

        void LoadEffect(string fileName, System.Action<GameObject> assign)
        {
            ResourceManager02.Instance.LoadAsset<GameObject>(SpinePrefabsPath + fileName, cloneObj =>
            {
                assign(cloneObj);
                if (--_pendingLoads > 0)
                    return;
                _effectsReady = true;
                InitParam();
            });
        }

        public override void OnOpen(PageName currentPageName, EventData eventData)
        {
            base.OnOpen(currentPageName, eventData);
            InitParam();
        }

        public override void OnClose(EventData eventData = null)
        {
            if (_pendingMinDisplayCallback != null)
            {
                Timers.inst.Remove(_pendingMinDisplayCallback);
                _pendingMinDisplayCallback = null;
            }

            GameCommon.FguiUtils.DeleteWrapper(_compareNpc);
            GameCommon.FguiUtils.DeleteWrapper(_compareLogo);
            GameCommon.FguiUtils.DeleteWrapper(_compareTail);
            _cloneNpcObj = null;
            _cloneLogoObj = null;
            _cloneTailObj = null;
            _logoCn = null;
            _logoEn = null;
            _compareNpc = null;
            _compareLogo = null;
            _compareTail = null;
            _tailAnchor = null;
            base.OnClose(eventData);
        }

        public override void InitParam()
        {
            if (!_effectsReady || contentPane == null)
                return;

            _progressBar = contentPane.GetChild("progress").asProgress;
            _txtLoading = contentPane.GetChild("textLoading").asTextField;
            _tailAnchor = contentPane.GetChild("anchorProgressbarTailingEff")?.asCom;

            BindWrapper(contentPane.GetChild("anchorNpc")?.asCom, _npcObj, ref _compareNpc, ref _cloneNpcObj);
            BindLogo();
            BindWrapper(_tailAnchor, _tailObj, ref _compareTail, ref _cloneTailObj);

            preLoadedCallback?.Invoke();
            if (!isOpen || _preloadStarted)
                return;

            _preloadStarted = true;
            _preloadStartRealtime = Time.realtimeSinceStartup;
            _preloadCompleted = 0;
            _preloadTotal = PagesPreload.Length;
            SetProgressByPreloadNormalized(0f);

            for (int i = 0; i < PagesPreload.Length; i++)
                PageManager.Instance.PreloadPage(PagesPreload[i], OnOnePreloadPageDone);

            _pendingMinDisplayCallback = OnLoadingProgressPadTick;
            Timers.inst.Add(0.05f, 0, _pendingMinDisplayCallback);
        }

        void OnOnePreloadPageDone()
        {
            _preloadCompleted++;
            RefreshLoadingProgress();
            if (CanEnterMain())
                CompleteLoadingTransition();
        }

        private void OnLoadingProgressPadTick(object param)
        {
            RefreshLoadingProgress();
            if (!CanEnterMain())
                return;

            Timers.inst.Remove(_pendingMinDisplayCallback);
            _pendingMinDisplayCallback = null;
            CompleteLoadingTransition();
        }

        bool CanEnterMain()
        {
            return isOpen
                && _preloadTotal > 0
                && _preloadCompleted >= _preloadTotal
                && Time.realtimeSinceStartup - _preloadStartRealtime >= MinLoadingDisplaySeconds;
        }

        void RefreshLoadingProgress()
        {
            float preloadRatio = _preloadTotal <= 0 ? 1f : (float)_preloadCompleted / _preloadTotal;
            float timeRatio = Mathf.Clamp01((Time.realtimeSinceStartup - _preloadStartRealtime) / MinLoadingDisplaySeconds);
            SetProgressByPreloadNormalized(Mathf.Min(preloadRatio, timeRatio));
        }

        private void CompleteLoadingTransition()
        {
            if (_enteringMain)
                return;
            _enteringMain = true;
            if (_pendingMinDisplayCallback != null)
            {
                Timers.inst.Remove(_pendingMinDisplayCallback);
                _pendingMinDisplayCallback = null;
            }

            SetProgressByPreloadNormalized(1f);

            if (PlayerPrefsUtils.isPauseAtPopupGameLoadingOnce)
                PlayerPrefsUtils.isPauseAtPopupGameLoadingOnce = false;
            else
                PageManager.Instance.OpenPage(PageName.MeiHouWangPageGameMain);

            CloseSelf(null);
        }

        private void SetProgressByPreloadNormalized(float normalized01)
        {
            if (_progressBar == null)
                return;

            normalized01 = Mathf.Clamp01(normalized01);
            double span = _progressBar.max - _progressBar.min;
            if (span <= 0)
                span = 1;
            _progressBar.value = _progressBar.min + span * normalized01;

            if (_txtLoading != null)
            {
                int percent = Mathf.RoundToInt(normalized01 * 100f);
                _txtLoading.text = percent + "%";
            }

            if (_tailAnchor != null && _progressBar != null)
                _tailAnchor.x = _progressBar.x + _progressBar.width * normalized01;
        }

        void BindLogo()
        {
            GComponent anchor = contentPane.GetChild("anchorLogoEff")?.asCom;
            if (!BindWrapper(anchor, _logoObj, ref _compareLogo, ref _cloneLogoObj) || _cloneLogoObj == null)
                return;

            Transform root = _cloneLogoObj.transform.childCount > 0 ? _cloneLogoObj.transform.GetChild(0) : null;
            _logoCn = root != null && root.childCount > 0 ? root.GetChild(0).gameObject : null;
            _logoEn = root != null && root.childCount > 1 ? root.GetChild(1).gameObject : null;
            bool english = I18nMgr.language == I18nLang.en;
            if (_logoCn != null)
                _logoCn.SetActive(!english);
            if (_logoEn != null)
                _logoEn.SetActive(english);
        }

        static bool BindWrapper(GComponent anchor, GameObject prefab, ref GComponent bound, ref GameObject clone)
        {
            if (anchor == null || prefab == null || bound == anchor)
                return bound == anchor && clone != null;

            GameCommon.FguiUtils.DeleteWrapper(bound);
            clone = Object.Instantiate(prefab);
            bound = anchor;
            GameCommon.FguiUtils.AddWrapper(bound, clone);
            return true;
        }
    }
}
