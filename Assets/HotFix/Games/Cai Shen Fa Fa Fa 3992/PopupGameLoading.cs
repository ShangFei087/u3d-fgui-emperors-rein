using FairyGUI;
using GameMaker;
using UnityEngine;

namespace CaiShenFaFaFa_3992
{
    public class PopupGameLoading : MachinePageBase
    {
        public new const string pkgName = "CaiShenFaFaFa";
        public new const string resName = "PopupGameLoading";

        // ------------------------------------- 资源加载 ----------------------------------------

        /// <summary> 资源加载计数器，判断是否异步加载完成 </summary>
        private int _loadResCount = -1;

        /// <summary> FairyGUI中的锚点 </summary>
        private GComponent _anchorNpc, _anchorLoadingTail, _anchorGameTitle, _anchorNpcEffect;

        private GProgressBar _loadingProgressBar;

        /// <summary> Spine预制体以及场景中Clone的GameObject </summary>
        private GameObject _loadingNpcObj, _loadingTailObj, _gameTitleObj, _npcEffectObj, _cloneLoadingNpcObj, _cloneLoadingTailObj, _cloneGameTitleObj, _cloneNpcEffectObj;

        /// <summary> pag资源加载完成标识 </summary>
        private bool _pagPreloadFinished;

        /// <summary> 资源加载计数 </summary>
        private int _preloadTotal, _preloadCompleted, _pagPreloadTotal, _pagPreloadCompleted;

        /// <summary>从进入并行预加载起算，界面至少展示此时长（秒）；预加载更久则按实际结束。</summary>
        private const float MinLoadingDisplaySeconds = 5f;

        /// <summary>开始并行预加载那一刻的时间戳。</summary>
        private float _preloadStartRealtime;

        /// <summary>FairyGUI 定时器回调，用于最短展示时间内刷新进度条。</summary>
        private TimerCallback _pendingMinDisplayCallback;

        /// <summary>当前实例绑定的语言，切语言时强制重绑。</summary>
        private I18nLang _boundLang;

        /// <summary>Loading 阶段 PAG 预热协程；关页前须全部完成，异常关页时 Stop 清理。</summary>
        private Coroutine _pagPreloadCoroutine;

        /// <summary>Loading 预热： Pag </summary>
        private static readonly string[] PagPreloadFiles =
        {
            // 大奖弹窗 pag

            // 免费游戏 pag

            // 彩金游戏 pag
        };

        /// <summary> Pag加载路径 </summary>
        private const string PagPath = "Games/Cai Shen Fa Fa Fa 3992/ArtRes/Pag";

        /// <summary> 预制体加载路径 </summary>
        private const string PrefabPath = "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/PopupGameLoading/";

        /// <summary> 加载UIPanel，Spine预制体，Effect预制体以及注册机器按钮点击 </summary>
        protected override void OnInit()
        {
            contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
            base.OnInit();

            LoadPrefabs();
        }

        /// <summary> 通过数据加载项目信息，UI界面资源，绑定预制体</summary>
        public override void InitParam()
        {
            if (!isInit) return;
            InitUICom();
            BindPrefabs();
            preLoadedCallback?.Invoke();
            if (PageManager.Instance.IndexOf(PageName.CaiShenFaFaFaPopupGameLoading) == 0) StartPreloadGamePagesThenOpenMain();
        }

        /// <summary> 订阅事件，开启音乐，调用InitParam </summary>
        public override void OnOpen(PageName page, EventData res)
        {
            base.OnOpen(page, res);
            InitParam();
        }

        /// <summary> 移除事件，关闭音乐，清理物体以及控制器 </summary>
        public override void OnClose(EventData res = null)
        {
            if (_pendingMinDisplayCallback != null)
            {
                Timers.inst.Remove(_pendingMinDisplayCallback);
                _pendingMinDisplayCallback = null;
            }

            StopPagPreloadCoroutine();
            DisposeLoadingWrappers();
            base.OnClose(res);
        }

        /// <summary>语言切换时重建 contentPane 并重新初始化。</summary>
        protected override void OnLanguageChange(I18nLang lang)
        {
            FguiI18nTextAssistant.Instance.DisposeAllTranslate(contentPane);
            contentPane.Dispose();
            contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
            InitParam();
        }

        /// <summary> 加载预制体模板 </summary>
        private void LoadPrefabs()
        {
            _loadResCount = 4;

            // 加载Spine
            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Spine_LoadingNpc.prefab", (cloneObj) =>
            {
                _loadingNpcObj = cloneObj;
                OnResLoadedComplete();
            });
            // 加载Effect
            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Effect_LoadingTail.prefab", (cloneObj) =>
            {
                _loadingTailObj = cloneObj;
                OnResLoadedComplete();
            });
            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Effect_GameTitle.prefab", (cloneObj) =>
            {
                _gameTitleObj = cloneObj;
                OnResLoadedComplete();
            });
            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Effect_NpcEffect.prefab", (cloneObj) =>
            {
                _npcEffectObj = cloneObj;
                OnResLoadedComplete();
            });
        }

        /// <summary> 初始化UI组件 </summary>
        private void InitUICom()
        {
            _loadingProgressBar = contentPane.GetChild("loadingProgressBar").asProgress;
        }

        /// <summary> 绑定预制体到UI </summary>
        private void BindPrefabs()
        {
            // 绑定Spine
            GComponent currentCom = contentPane.GetChild("anchorLoadingNpc").asCom;
            if (_anchorNpc != currentCom)
            {
                _cloneLoadingNpcObj = Object.Instantiate(_loadingNpcObj);
                GameCommon.FguiUtils.DeleteWrapper(_anchorNpc);
                _anchorNpc = currentCom;
                GameCommon.FguiUtils.AddWrapper(_anchorNpc, _cloneLoadingNpcObj);
            }

            // 绑定Effect
            currentCom = contentPane.GetChild("anchorGameTitle").asCom;
            if (_anchorGameTitle != currentCom)//  || _boundLang != PopupSpineLang3992.CurrentLang
            {
                _cloneGameTitleObj = Object.Instantiate(_gameTitleObj);
                GameCommon.FguiUtils.DeleteWrapper(_anchorGameTitle);
                _anchorGameTitle = currentCom;
                GameCommon.FguiUtils.AddWrapper(_anchorGameTitle, _cloneGameTitleObj);
            }

            currentCom = contentPane.GetChild("anchorNpcEffect").asCom;
            if (_anchorNpcEffect != currentCom)
            {
                _cloneNpcEffectObj = Object.Instantiate(_npcEffectObj);
                GameCommon.FguiUtils.DeleteWrapper(_anchorNpcEffect);
                _anchorNpcEffect = currentCom;
                GameCommon.FguiUtils.AddWrapper(_anchorNpcEffect, _cloneNpcEffectObj);
            }

            currentCom = contentPane.GetChild("anchorLoadingTail").asCom;
            if (_anchorLoadingTail != currentCom)
            {
                _cloneLoadingTailObj = Object.Instantiate(_loadingTailObj);
                GameCommon.FguiUtils.DeleteWrapper(_anchorLoadingTail);
                _anchorLoadingTail = currentCom;
                GameCommon.FguiUtils.AddWrapper(_anchorLoadingTail, _cloneLoadingTailObj);
            }
        }

        /// <summary>关闭 Loading 时中断 PAG 预热协程，避免 PagCallbackHub 上残留 RunCoroutine。</summary>
        private void StopPagPreloadCoroutine()
        {
            if (_pagPreloadCoroutine == null) return;
            PagCallbackHub.Instance.StopRunCoroutine(_pagPreloadCoroutine);
            _pagPreloadCoroutine = null;
        }

        /// <summary> 关闭时释放 Loading Spine GoWrapper，避免 clone 仍 active 被 SpineStatsCounter 计为在屏渲染。</summary>
        private void DisposeLoadingWrappers()
        {
            GameCommon.FguiUtils.DeleteWrapper(_anchorNpc);
            GameCommon.FguiUtils.DeleteWrapper(_anchorGameTitle);
            GameCommon.FguiUtils.DeleteWrapper(_anchorNpcEffect);
            GameCommon.FguiUtils.DeleteWrapper(_anchorLoadingTail);

            _cloneGameTitleObj = null;
            _cloneNpcEffectObj = null;
            _cloneLoadingNpcObj = null;
            _cloneLoadingTailObj = null;

            _anchorNpc = null;
            _anchorNpcEffect = null;
            _anchorGameTitle = null;
            _anchorLoadingTail = null;
        }

        private void OnResLoadedComplete()
        {
            if (--_loadResCount != 0) return;
            isInit = true;
            InitParam();
        }

        /// <summary> 并行预加载 PageTest、PageGameMain 与 PAG composition；进度条按完成个数增长，全部完成后关页进主界面。</summary>
        private void StartPreloadGamePagesThenOpenMain()
        {
        }

        /// <summary> 将 0~1 的预加载比例映射到 GProgressBar 的 min~max。</summary>
        private void SetProgressByPreloadNormalized(float normalized01)
        {
            if (_loadingProgressBar == null) return;
            normalized01 = Mathf.Clamp01(normalized01);
            double span = _loadingProgressBar.max - _loadingProgressBar.min;
            if (span <= 0) span = 1;
            _loadingProgressBar.value = _loadingProgressBar.min + span * normalized01;
        }

        /// <summary> 进度条取「预加载完成度」与「最短展示时间」的较小值，避免未满最短时间条已 100%。</summary>
        private float GetDisplayNormalizedProgress()
        {
            return Mathf.Min(GetPreloadRatio(), GetTimeCapRatio());
        }

        /// <summary>页面预加载与 PAG 预热各占 50% 权重的综合完成比例。</summary>
        private float GetPreloadRatio()
        {
            int pageTotal = Mathf.Max(1, _preloadTotal);
            int pagTotal = Mathf.Max(1, _pagPreloadTotal);
            float pageRatio = (float)_preloadCompleted / pageTotal;
            float pagRatio = (float)_pagPreloadCompleted / pagTotal;
            return (pageRatio + pagRatio) * 0.5f;
        }

        /// <summary>按最短展示时间折算的进度上限比例（0~1）。</summary>
        private float GetTimeCapRatio()
        {
            return Mathf.Clamp01((Time.realtimeSinceStartup - _preloadStartRealtime) / MinLoadingDisplaySeconds);
        }
    }
}