using FairyGUI;
using GameMaker;
using SlotMaker;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CaiShenFaFaFa_3992
{
    public class PageGameMain : MachinePageBase
    {
        public new const string pkgName = "CaiShenFaFaFa";
        public new const string resName = "PageGameMain";


        // -------------------------------------------- 资源加载 --------------------------------------------
        /// <summary> 资源加载计数器，判断是否异步加载完成 </summary>
        private int _loadResCount = -1;

        /// <summary> 游戏控制器GameObject 主要负责加载缓存池，卷轴控制器，UIPanel </summary>
        private GameObject _gameControllerObj;

        /// <summary> 游戏中生命周期函数启动器 </summary>
        private MonoHelper _monoHelper;
        
        /// <summary> FairyGUI组件缓存池控制器 </summary>
        private FguiPoolHelper _fGuiPoolHelper;

        /// <summary> 游戏卷轴控制器，主要控制普通游戏和免费游戏的卷轴旋转等 </summary>
        private SlotMachineController3992 _slotMachineController;

        /// <summary> FairyGUI中挂载物体的缓存池控制器 </summary>
        private FguiGObjectPoolHelper _fGuiGObjectPoolHelper;

        /// <summary> 游戏音乐控制器，主要控制游戏在界面中的音效和音乐的播放 </summary>
        private GameSoundController3992 _gameSoundController;

        /// <summary> 游戏面板控制器，主要控制Panel上的按钮的点击事件与按钮状态 </summary>
        private PanelController3992 _panelController;

        /// <summary> 资源加载路径 </summary>
        private const string PrefabPath = "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/PageGameMain/";


        /// <summary> 加载UIPanel，Spine预制体，Effect预制体以及注册机器按钮点击 </summary>
        protected override void OnInit()
        {
            contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
            base.OnInit();

            LoadPrefabs();
            BindMachineBtn();
        }

        /// <summary> 通过数据加载项目信息，UI界面资源，绑定预制体，检查断电 </summary>
        public override void InitParam()
        {
        }

        /// <summary> 订阅事件，开启音乐，调用InitParam </summary>
        public override void OnOpen(PageName page, EventData res)
        {
            // 激活游戏控制器Object
            if (_gameControllerObj != null && !_gameControllerObj.activeSelf) _gameControllerObj.SetActive(true);
            // 设置特效类型
            SlotGameEffectManager.Instance.SetEffect(SlotGameEffect.Default);
            base.OnOpen(page, res);
            InitParam();
        }

        /// <summary> 移除事件，关闭音乐，清理物体以及控制器 </summary>
        public override void OnClose(EventData res = null)
        {
            base.OnClose(res);
            
            // 关闭游戏控制器Object，避免串台
            if (_gameControllerObj != null && _gameControllerObj.activeSelf) _gameControllerObj.SetActive(false);
        }

        /// <summary> 语言切换，释放当前语言界面，重新加载 </summary>
        protected override void OnLanguageChange(I18nLang lang)
        {
            FguiI18nTextAssistant.Instance.DisposeAllTranslate(contentPane);
            contentPane.Dispose(); // 释放当前UI
            contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
            InitParam();
        }

        #region 资源加载

        /// <summary> 资源加载完成回调 </summary>
        private void OnResLoadedComplete()
        {
            if (_loadResCount != 0) return;
            isInit = true;
            InitParam();
        }

        /// <summary> 加载预制体模板 </summary>
        private void LoadPrefabs()
        {
            _loadResCount = 1;
            // 公共UI资源包
            if (UIPackage.GetByName("Common") == null)
            {
                ResourceManager02.Instance.LoadAssetBundleAsync("Assets/GameRes/Games/Common/FGUIs", (bundle) =>
                {
                    _loadResCount++;
                    OnResLoadedComplete();
                });
            }

            // 游戏控制器
            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Slot Game Main Controller.prefab",
                (clone) =>
                {
                    _gameControllerObj = Object.Instantiate(clone, null);
                    _gameControllerObj.name = "CaiShenFaFaFa_3992";
                    _gameControllerObj.transform.SetParent(null);

                    _slotMachineController = _gameControllerObj.transform.Find("Slot Machine").GetComponent<SlotMachineController3992>();
                    _monoHelper = _gameControllerObj.transform.GetComponent<MonoHelper>();
                    _fGuiPoolHelper = _gameControllerObj.transform.Find("Pool").GetComponent<FguiPoolHelper>();
                    _fGuiGObjectPoolHelper = _gameControllerObj.transform.Find("GObject Pool").GetComponent<FguiGObjectPoolHelper>();
                    _panelController = _gameControllerObj.transform.Find("Panel").GetComponent<PanelController3992>();
                    OnResLoadedComplete();
                });
        }

        /// <summary> 绑定机器按钮 </summary>
        private void BindMachineBtn()
        {
            machineBtnClickHelper = new MachineButtonClickHelper()
            {
                shortClickHandler = new Dictionary<MachineButtonKey, Action<MachineButtonInfo>>()
                {
                    [MachineButtonKey.BtnSpin] = (info) =>
                    {
                        if (PanelBaseController.ShouldBlockPhysicalSpinInput) return;
                        if (!isReady) return;

                        Debug.LogError("游戏接受到机台短按的数据：Spin");
                        EventData<bool> res = new EventData<bool>(PanelEvent.SpinButtonClick, false);
                        // OnPanelInputEvent(res);
                    },
                },
                longClickHandler = new Dictionary<MachineButtonKey, Action<MachineButtonInfo>>()
                {
                    [MachineButtonKey.BtnSpin] = (info) =>
                    {
                        if (PanelBaseController.ShouldBlockPhysicalSpinInput) return;
                        if (!isReady) return;

                        DebugUtils.LogError("游戏接受到机台长按的数据：Spin");
                        EventData<bool> res = new EventData<bool>(PanelEvent.SpinButtonClick, true);
                        // OnPanelInputEvent(res);
                    }
                }
            };
        }

        #endregion

        #region 通用逻辑

        #endregion

        #region 普通游戏

        #endregion

        #region 大奖弹窗

        private WinLevelType GetBigWinType(long baseGameWinCredit)
        {
            WinLevelType winLevelType = WinLevelType.None;
            foreach (var winMultiple in CustomModel.Instance.winLevelMultiple.Where(winMultiple => baseGameWinCredit > ContentModel.Instance.totalBet * winMultiple.multiple))
            {
                winLevelType = winMultiple.winLevelType;
            }

            return winLevelType;
        }

        private IEnumerator BigWinPopup(WinLevelType winLevelType, long winCredit)
        {
            bool isNext = false;
            PageManager.Instance.OpenPageAsync(PageName.CaiShenFaFaFaPopupBigWin,
                new EventData<Dictionary<string, object>>("",
                    new Dictionary<string, object> { ["baseGameWinCredit"] = winCredit, ["WinType"] = winLevelType, }),
                (res) => { isNext = true; });
            yield return new WaitUntil(() => isNext == true);
            isNext = false;
        }

        #endregion

        #region 免费游戏

        #endregion

        #region 断电重连

        #endregion

        #region 彩金游戏

        #endregion

        #region 联网彩金

        #endregion
    }
}