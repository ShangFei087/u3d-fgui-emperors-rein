using FairyGUI;
using GameMaker;
using PusherEmperorsRein;
using SBoxApi;
using SimpleJSON;
using SlotMaker;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
using _spinWEMD = SlotMaker.SpinWinEffectSettingModel;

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

        /// <summary> 池子是否加载完成的标识 </summary>
        private bool _isInitPool;

        /// <summary>底部 Panel 是否已就绪（BottomPanelReady）。</summary>
        private bool _isBottomPanelReady;

        /// <summary>对象池 DoTask 是否已全部完成。</summary>
        private bool _isPoolPreloadDone;

        /// <summary>是否已向 PageManager 派发过 preLoadedCallback。</summary>
        private bool _hasNotifiedPagePreloaded;

        /// <summary>当前游戏的Panel组件，以及切换游戏时判断当前组件是否有切换的标识组件</summary>
        private GComponent _gOwnerPanel, _lastAnchorPanelForDispatch;

        /// <summary> 玩家押注 </summary>
        private long TotalBet => MainModel.Instance.contentMD.totalBet;

        /// <summary> 存储说明书内容的列表 </summary>
        private List<GComponent> _lstPayTable;

        /// <summary> 说明书管理器 </summary>
        private readonly PayTableController3992 _payTableController = new PayTableController3992();

        /// <summary> 游戏面板控制器，主要控制Panel上的按钮的点击事件与按钮状态 </summary>
        private PanelController3992 _panelController;

        /// <summary> Major彩金奖组件 </summary>
        private readonly MiniReelGroup _uiJpMajorCtrl = new MiniReelGroup();

        /// <summary> Minor彩金奖组件 </summary>
        private readonly MiniReelGroup _uiJpMinorCtrl = new MiniReelGroup();

        /// <summary> Mini彩金奖组件 </summary>
        private readonly MiniReelGroup _uiJpMiniCtrl = new MiniReelGroup();

        /// <summary> UI控制器，切换游戏Bg </summary>
        private Controller _pageController;

        /// <summary> 显示免费游戏剩余次数的Text组件 </summary>
        private GTextField _freeSpinsNumber;

        /// <summary> 显示彩金戏剩余次数的Text组件 </summary>
        private GTextField _bonusSpinsNumber;

        /// <summary> 资源加载路径 </summary>
        private const string PrefabPath = "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/PageGameMain/";

        /// <summary> 按钮是否已经上锁标识 </summary>
        private bool _isStopButtonLocked;

        /// <summary> 是否停止滚动 </summary>
        private bool _isStoppedSlotMachine;

        /// <summary> 加速框特效协程  游戏Idle状态协程  游戏自动协程  开启一次游戏协程  卷轴滚动协程 </summary>
        private Coroutine _corEffectSlowMotion, _corGameIdle, _corGameAuto, _corGameOnce, _corReelsTurn;

        /// <summary> 免费游戏触发局数据记录 </summary>
        private readonly Stack<Dictionary<string, object>> _freeSaveStack = new Stack<Dictionary<string, object>>();

        /// <summary> 免费游戏触发局数据记录 </summary>
        private long _allWinCredit;

        private FreeSpinTimeController3992 _freeSpinTimeController;

        // 加速框功能制作
        private GameObject _boostBoxObj;
        private GComponent _boostBoxCom, _boostBoxParent;

        // 免费游戏wild 拓展制作
        private GameObject _freeWildObj, _freeExpandObj;
        private List<GComponent> _freeWildComponents, _freeExpandComponents;

        private GComponent _anchorNpc;
        private GameObject _normalNpcObj, _freeNpcObj, _bonusNpcObj, _cloneNpcObj;

        // private string _currentPoolKey = "";// 当前池子的key
        private GComponent _bonusSlotMachine;
        private readonly List<BonusGameSlot> _bonusSlotList = new List<BonusGameSlot>();
        private GameObject _coinObj, _miniObj, _minorObj, _majorObj, _resultTailObj, _boomPointObj, _cloneBoomPointObj;
        private GComponent _anchorTailParent, _anchorBoomPoint, _collectTailCom;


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
            if (!isInit) return;

            // ---------- MainModel、PayTable、本地 JSON ----------
            MainModel.Instance.lineNum = 9;
            MainModel.Instance.gameID = 3992;
            MainModel.Instance.gameName = "CaiShenFaFaFa3992";
            MainModel.Instance.displayName = "CaiShenFaFaFa_3992";
            MainModel.Instance.contentMD = ContentModel.Instance;
            MainModel.Instance.cutomMD = CustomModel.Instance;
            MainModel.Instance.contentMD.betIndex = 0;
            ContentModel.Instance.totalBet = SBoxModel.Instance.betList[ContentModel.Instance.betIndex];

            // ---------- 说明书 ----------
            _lstPayTable = new List<GComponent>();
            foreach (string url in CustomModel.Instance.payTable)
            {
                GComponent payTable = UIPackage.CreateObjectFromURL(url).asCom;
                payTable.displayObject.gameObject.GetOrAddComponent<GOResidualMark>().InitParam(payTable);
                _lstPayTable.Add(payTable);
                payTable.displayObject.gameObject.GetOrAddComponent<GOResidualMark>().referenceCount++;
            }

            ContentModel.Instance.goPayTableLst = _lstPayTable.ToArray();
            _payTableController.Init(_lstPayTable);

            // ---------- FairyGUI 对象池（须先于滚轮 Init） ----------
            if (_fGuiPoolHelper != null && _isInitPool == false)
            {
                _isInitPool = true;
                _fGuiPoolHelper.Add(TagPoolObject.SymbolHit, CustomModel.Instance.symbolHitEffect.Values.ToList(), "symbol_hit#", 5);
                _fGuiPoolHelper.PreLoad(TagPoolObject.SymbolHit); // 中奖动画
                _fGuiPoolHelper.Add(TagPoolObject.SymbolBorder, CustomModel.Instance.borderEffect, "border#", 5);
                _fGuiPoolHelper.PreLoad(TagPoolObject.SymbolBorder); // 边框
                _fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolAppearEffect.Values.ToList(), "symbol_appear#", 10);
                _fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.BonusGameCoinSpine, "symbol_reward_bonus#", 15);
                _fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.BonusGameMiniSpine, "symbol_reward_jp#", 1);
                _fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.BonusGameMinorSpine, "symbol_reward_jp#", 1);
                _fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.BonusGameMajorSpine, "symbol_reward_jp#", 1);
                _fGuiPoolHelper.PreLoad(TagPoolObject.SymbolAppear); // 落下后图标静止动画
                _fGuiPoolHelper.WhenIdle(() =>
                {
                    _isPoolPreloadDone = true;
                    TryNotifyPagePreloaded();
                });
            }
            else if (_fGuiPoolHelper == null)
            {
                _isPoolPreloadDone = true;
            }

            // ---------- 滚轮控制器 ----------
            GComponent gSlotMachine = contentPane.GetChild("GameSlotMachine").asCom;
            GComponent gReels = gSlotMachine.GetChild("reels").asCom;
            GComponent gSlotCover = gSlotMachine.GetChild("slotCover").asCom;
            GComponent gPlayLines = gSlotMachine.GetChild("playLines").asCom;
            GComponent gFrame = contentPane.GetChild("EffectPanel").asCom.GetChild("anchorFrame").asCom;
            _slotMachineController.Init(gSlotCover, gPlayLines, gReels, gFrame, _fGuiPoolHelper, _fGuiGObjectPoolHelper);

            // ---------- 底部菜单 Panel ----------
            _gOwnerPanel = contentPane.GetChild("panel").asCom;
            ContentModel.Instance.goAnthorPanel = _gOwnerPanel;
            MainModel.Instance.contentMD.goAnthorPanel = _gOwnerPanel;
            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_EVENT, OnBottomPanelReadyForPreload);
            EventCenter.Instance.AddEventListener<EventData>(PanelEvent.ON_PANEL_EVENT, OnBottomPanelReadyForPreload);
            TryTriggerAnchorPanelChange();

            // ---------- 音乐控制器 ----------
            _gameSoundController = new GameSoundController3992();

            // ---------- Page控制器 ----------
            _pageController = contentPane.GetController("gameController");

            // ---------- 初始化FairyGUI组件 --------
            _uiJpMajorCtrl.Init("Major", contentPane.GetChild("Game_Major").asCom.GetChild("n1").asCom.GetChild("n1").asList, "N0");
            _uiJpMinorCtrl.Init("Minor", contentPane.GetChild("Game_Minor").asCom.GetChild("n3").asCom.GetChild("n1").asList, "N0");
            _uiJpMiniCtrl.Init("Mini", contentPane.GetChild("Game_Mini").asCom.GetChild("n3").asCom.GetChild("n1").asList, "N0");
            _uiJpMajorCtrl.SetReelWidth(30);
            _uiJpMinorCtrl.SetReelWidth(30);
            _uiJpMiniCtrl.SetReelWidth(30);

            ERPushMachineDataManager02.Instance.RequestGetJpContribution((res) =>
            {
                JSONNode jsonNode = JSONNode.Parse((string)res);
                Debug.Log(jsonNode);
                int code = (int)jsonNode["code"];
                if (0 != code)
                {
                    DebugUtils.LogError($"请求贡献值报错。 code: {code}");
                    return;
                }

                _uiJpMajorCtrl.SetData((int)jsonNode["major"]);
                _uiJpMinorCtrl.SetData((int)jsonNode["minor"]);
                _uiJpMiniCtrl.SetData((int)jsonNode["mini"]);
            });

            _freeSpinsNumber = contentPane.GetChild("freeRemainCount").asTextField;
            _freeSpinTimeController = new FreeSpinTimeController3992();
            _freeSpinTimeController.InitParam(_freeSpinsNumber);
            _bonusSpinsNumber = contentPane.GetChild("bonusRemainCount").asTextField;
            _bonusSlotMachine = contentPane.GetChild("BonusSlotMachine").asCom;
            _anchorTailParent = contentPane.GetChild("EffectPanel").asCom.GetChild("anchorBonusCollect").asCom;

            GComponent currentCom = contentPane.GetChild("anchorNpc").asCom;
            if (_anchorNpc != currentCom)
            {
                GameCommon.FguiUtils.DeleteWrapper(_anchorNpc);
                _anchorNpc = currentCom;
                _cloneNpcObj = Object.Instantiate(_normalNpcObj);
                GameCommon.FguiUtils.AddWrapper(_anchorNpc, _cloneNpcObj);
            }

            currentCom = contentPane.GetChild("EffectPanel").asCom.GetChild("anchorBonusBoomPoint").asCom;
            if (_anchorBoomPoint != currentCom)
            {
                GameCommon.FguiUtils.DeleteWrapper(_anchorBoomPoint);
                _anchorBoomPoint = currentCom;
                _cloneBoomPointObj = Object.Instantiate(_boomPointObj);
                _boomParticleSystem = _cloneBoomPointObj.transform.GetChild(0).GetComponent<ParticleSystem>();
                _cloneBoomPointObj.SetActive(false);
                GameCommon.FguiUtils.AddWrapper(_anchorBoomPoint, _cloneBoomPointObj);
            }

            // 普通游戏中使用加速框
            if (_boostBoxCom != null) _boostBoxCom.Dispose();
            _boostBoxCom = UIPackage.CreateObject("Common", "AnchorRootDefault").asCom;
            GameCommon.FguiUtils.DeleteWrapper(_boostBoxCom);
            GameCommon.FguiUtils.AddWrapper(_boostBoxCom, Object.Instantiate(_boostBoxObj));
            _boostBoxCom.visible = false;
            _boostBoxParent = contentPane.GetChild("EffectPanel").asCom.GetChild("anchorBoostBox").asCom;
            _boostBoxParent.AddChild(_boostBoxCom);
            _boostBoxParent.visible = true;

            // 免费游戏拓展功能制作
            GComponent wildEffect = contentPane.GetChild("GameSlotMachine").asCom.GetChild("wildEffect").asCom;
            if (_freeExpandComponents == null)
            {
                _freeExpandComponents = new List<GComponent>();
                for (int i = 0; i < wildEffect.numChildren; i++)
                {
                    GComponent com = wildEffect.GetChildAt(i).asCom;
                    GameCommon.FguiUtils.DeleteWrapper(com);
                    GameCommon.FguiUtils.AddWrapper(com, Object.Instantiate(_freeExpandObj));
                    com.visible = false;
                    _freeExpandComponents.Add(com);
                }
            }

            GComponent reels = contentPane.GetChild("GameSlotMachine").asCom.GetChild("reels").asCom;
            if (_freeWildComponents == null)
            {
                _freeWildComponents = new List<GComponent>();
                for (int i = 0; i < reels.numChildren; i++)
                {
                    GComponent com = reels.GetChildAt(i).asCom.GetChild("anchorWild").asCom;
                    GameCommon.FguiUtils.DeleteWrapper(com);
                    GameCommon.FguiUtils.AddWrapper(com, Object.Instantiate(_freeWildObj));
                    com.visible = false;
                    _freeWildComponents.Add(com);
                }
            }

            // 彩金游戏结算收集特效
            _collectTailCom = UIPackage.CreateObject("Common", "AnchorRootDefault").asCom;
            GameCommon.FguiUtils.DeleteWrapper(_collectTailCom);
            GameCommon.FguiUtils.AddWrapper(_collectTailCom, Object.Instantiate(_resultTailObj));
            _collectTailCom.visible = false;
            _anchorTailParent.AddChild(_collectTailCom);
            _anchorTailParent.visible = true;
            preLoadedCallback?.Invoke();
        }

        /// <summary> 订阅事件，开启音乐，调用InitParam </summary>
        public override void OnOpen(PageName page, EventData res)
        {
            if (_gameControllerObj != null && !_gameControllerObj.activeSelf) _gameControllerObj.SetActive(true); // 激活游戏控制器Object
            // SlotGameEffectManager.Instance.SetEffect(SlotGameEffect.Default); // 设置特效类型

            base.OnOpen(page, res);
            EventCenter.Instance.AddEventListener<EventData>(SlotMachineEvent.ON_SLOT_EVENT, OnStopSlot);
            EventCenter.Instance.AddEventListener<EventData>(PanelEvent.ON_PANEL_INPUT_EVENT, OnClickSpinButton);
            EventCenter.Instance.AddEventListener<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT, OnSlotDetailEvent);

            EventCenter.Instance.AddEventListener<CoinPushSpinParseEventArgs>(SBoxEventHandle.SBOX_COIN_PUSH_SPIN_PARSE, OnCoinPushSpinResultParse);
            // EventCenter.Instance.AddEventListener<WinJackpotInfo>(GlobalEvent.JackpotOnlineWin, OnJackpotOnLine);
            InitParam();
            // EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_AUDIO_EVENT, new EventData(Game3992AudioEvent.BgmRegularGame)); // 播放背景音乐
        }

        /// <summary> 移除事件，关闭音乐，清理物体以及控制器 </summary>
        public override void OnClose(EventData res = null)
        {
            EventCenter.Instance.RemoveEventListener<EventData>(SlotMachineEvent.ON_SLOT_EVENT, OnStopSlot);
            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_INPUT_EVENT, OnClickSpinButton);
            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_EVENT, OnBottomPanelReadyForPreload);
            EventCenter.Instance.RemoveEventListener<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT, OnSlotDetailEvent);
            EventCenter.Instance.RemoveEventListener<CoinPushSpinParseEventArgs>(SBoxEventHandle.SBOX_COIN_PUSH_SPIN_PARSE, OnCoinPushSpinResultParse);
            // EventCenter.Instance.RemoveEventListener<WinJackpotInfo>(GlobalEvent.JackpotOnlineWin, OnJackpotOnLine);
            base.OnClose(res);

            OnGameReset();
            // for (int i = 0; i < _freeWildComponents.Count; i++)
            // {
            //     _freeWildComponents[i].Dispose();
            //     _freeExpandComponents[i].Dispose();
            // }
            _freeWildComponents.Clear();
            _freeExpandComponents.Clear();
            _freeWildComponents = null;
            _freeExpandComponents = null;
            _freeSpinTimeController?.Dispose();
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
            if (--_loadResCount != 0) return;
            isInit = true;
            InitParam();
        }

        /// <summary> 加载预制体模板 </summary>
        private void LoadPrefabs()
        {
            _loadResCount = 13;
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
            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Slot Game Main Controller.prefab", (clone) =>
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

            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Spine_NormalNPC.prefab", (clone) =>
            {
                _normalNpcObj = clone;
                OnResLoadedComplete();
            });

            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Spine_FreeNpc.prefab", (clone) =>
            {
                _freeNpcObj = clone;
                OnResLoadedComplete();
            });

            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Spine_BonusNpc.prefab",
                (clone) =>
                {
                    _bonusNpcObj = clone;
                    OnResLoadedComplete();
                });

            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Effect_BoostBox.prefab", (clone) =>
            {
                _boostBoxObj = clone;
                OnResLoadedComplete();
            });

            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Effect_ExpandWILD.prefab", (clone) =>
            {
                _freeWildObj = clone;
                OnResLoadedComplete();
            });

            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Effect_fg_GoldWaterfall_new.prefab", (clone) =>
            {
                _freeExpandObj = clone;
                OnResLoadedComplete();
            });

            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Effect_BonusResultTail.prefab", (clone) =>
            {
                _resultTailObj = clone;
                OnResLoadedComplete();
            });

            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "Effect_BonusBoomPoint.prefab", (clone) =>
            {
                _boomPointObj = clone;
                OnResLoadedComplete();
            });

            ResourceManager02.Instance.LoadAsset<GameObject>(CustomModel.Instance.BonusGameCoinSpine, (clone) =>
            {
                _coinObj = clone;
                OnResLoadedComplete();
            });

            ResourceManager02.Instance.LoadAsset<GameObject>(CustomModel.Instance.BonusGameMiniSpine, (clone) =>
            {
                _miniObj = clone;
                OnResLoadedComplete();
            });

            ResourceManager02.Instance.LoadAsset<GameObject>(CustomModel.Instance.BonusGameMinorSpine, (clone) =>
            {
                _minorObj = clone;
                OnResLoadedComplete();
            });

            ResourceManager02.Instance.LoadAsset<GameObject>(CustomModel.Instance.BonusGameMajorSpine, (clone) =>
            {
                _majorObj = clone;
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

        /// <summary> 初始化游戏基本信息：游戏数据，说明书，资源对象池，滚轮控制器，底部Panel，彩金数据等  </summary>
        private void InitGameBase()
        {
        }

        /// <summary> 初始化游戏特殊数据：免费游戏资源加载，彩金游戏资源加载，Spine以及特效资源的加载等  </summary>
        private void InitCustomObj()
        {
        }

        // <summary>3992：底部 Panel 异步就绪后触发 PageManager 的 preLoadedCallback。</summary>
        private void OnBottomPanelReadyForPreload(EventData res)
        {
            if (res == null || res.name != PanelEvent.BottomPanelReady) return;
            int gameId = Convert.ToInt32(res.value);
            if (gameId != 3992) return;

            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_EVENT, OnBottomPanelReadyForPreload);
            _isBottomPanelReady = true;
            TryNotifyPagePreloaded();
        }

        /// <summary> 如果Panel进行切换，重新注册Panel </summary>
        private void TryTriggerAnchorPanelChange()
        {
            if (_gOwnerPanel == null) return;
            if (ReferenceEquals(_lastAnchorPanelForDispatch, _gOwnerPanel)) return;

            _lastAnchorPanelForDispatch = _gOwnerPanel;
            EventCenter.Instance.EventTrigger<EventData>(PanelEvent.ON_PANEL_EVENT, new EventData<GComponent>(PanelEvent.AnchorPanelChange, _gOwnerPanel));
        }

        /// <summary>底部 Panel 与对象池均就绪后，才通知 Loading 本页预加载完成。</summary>
        private void TryNotifyPagePreloaded()
        {
            if (!_isBottomPanelReady || !_isPoolPreloadDone) return;
            if (_hasNotifiedPagePreloaded) return;
            _hasNotifiedPagePreloaded = true;
            preLoadedCallback?.Invoke();
        }

        private void OnCoinPushSpinResultParse(CoinPushSpinParseEventArgs e)
        {
            e.Result = MachineDataController3992.ParseCoinPushSpinPayload(e.Data, e.StartPos);
        }

        #endregion

        #region 事件监听

        /// <summary> 按钮点击时触发的函数 </summary>
        private void OnClickSpinButton(EventData eventData)
        {
            switch (eventData.name)
            {
                case PanelEvent.SpinButtonClick:
                    {
                        bool isLongClick = (bool)eventData.value;
                        switch (ContentModel.Instance.btnSpinState)
                        {
                            case SpinButtonState.Stop:
                                {
                                    if (ContentModel.Instance.isSpin) return;
                                    UnlockStopButton();
                                    ContentModel.Instance.isSpin = true;

                                    if (isLongClick)
                                    {
                                        ContentModel.Instance.isAuto = true;
                                        ContentModel.Instance.btnSpinState = SpinButtonState.Auto;
                                        StartGameAuto(ContinueGameWhenCompleted, StopGameWhenError);
                                    }
                                    else
                                    {
                                        ContentModel.Instance.btnSpinState = SpinButtonState.Spin;
                                        StartGameOnce(ContinueGameWhenCompleted, StopGameWhenError);
                                    }
                                }
                                break;
                            case SpinButtonState.Spin:
                                {
                                    if (!ContentModel.Instance.isSpin) return;
                                    LockStopButton();
                                    _slotMachineController.isStopImmediately = true;
                                }
                                break;
                            case SpinButtonState.Auto:
                                {
                                    ContentModel.Instance.isSpin = true;
                                    ContentModel.Instance.isAuto = false;
                                    ContentModel.Instance.btnSpinState = SpinButtonState.Spin;
                                }
                                break;
                        }
                    }
                    break;
            }
        }

        /// <summary> 卷轴进入急停效果时触发的函数 </summary>
        private void OnStopSlot(EventData res)
        {
            if (res.name == SlotMachineEvent.StoppedSlotMachine) _isStoppedSlotMachine = true;
            // switch (res.name)
            // {
            //     case SlotMachineEvent.StoppedSlotMachine:
            //         {
            //             _isStoppedSlotMachine = true;
            //         }
            //         break;
            // }
        }

        /// <summary> 触发加速框时播放的函数 </summary>
        private void OnSlotDetailEvent(EventData res)
        {
            switch (res.name)
            {
                case SlotMachineEvent.PrepareStoppedReel:
                    {
                        if (!_slotMachineController.isStopImmediately)
                        {
                            int colIndex = (int)res.value;
                            if (colIndex >= 0 && colIndex < _slotMachineController.column)
                            {
                                if (_corEffectSlowMotion != null) _monoHelper.StopCoroutine(_corEffectSlowMotion);
                                _corEffectSlowMotion = _monoHelper.StartCoroutine(ShowEffectReelsSlowMotion(colIndex));
                            }
                        }
                    }
                    break;
            }
        }

        #endregion

        #region 通用逻辑

        /// <summary> 点击两次Spin按钮，按钮置灰，上锁无法点击 </summary>
        private void LockStopButton()
        {
            if (_isStopButtonLocked) return;
            _isStopButtonLocked = true;
            if (MainModel.Instance.panel is PanelBaseController panelBaseController)
                panelBaseController.SetSpinButtonLocked(true);
        }

        /// <summary> Spin按钮解锁 </summary>
        private void UnlockStopButton()
        {
            if (!_isStopButtonLocked) return;
            _isStopButtonLocked = false;
            if (MainModel.Instance.panel is PanelBaseController panelBaseController)
                panelBaseController.SetSpinButtonLocked(false);
        }

        /// <summary> 滚轮开始转：解锁并显示 Spin 或 Auto。 </summary>
        private void SetSpinButtonRolling()
        {
            ContentModel.Instance.btnSpinState = ContentModel.Instance.isAuto ? SpinButtonState.Auto : SpinButtonState.Spin;
            UnlockStopButton();
        }

        /// <summary> 滚轮停稳后到 Idle 前：保持 Spin 外观并置灰，押注保持锁定。 </summary>
        private void SetSpinButtonSpinGray()
        {
            ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
            LockStopButton();
            _panelController?.ChangButtonNo(true);
        }

        /// <summary> 旋转成功，重置状态 </summary>
        private void ContinueGameWhenCompleted()
        {
            DebugUtils.Log("游戏结束");
            ContentModel.Instance.isSpin = false;
            ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
            UnlockStopButton();
            ContentModel.Instance.gameState = GameState.Idle;
        }

        /// <summary> 旋转失败，抛出错误 </summary>
        private void StopGameWhenError(string msg)
        {
            UnlockStopButton();
            ContentModel.Instance.isSpin = false;
            ContentModel.Instance.isAuto = false;
            ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
            ContentModel.Instance.gameState = GameState.Idle;


            // // TODO: 未来如果需要启用“有好酷优先用好酷”逻辑，需恢复以下条件判断：
            // if (SBoxModel.Instance.isUseIot && _tipCoinIn) { }

            if (string.IsNullOrEmpty(msg)) return;
            string message = I18nMgr.T(msg);
            TipPopupHandler.Instance.OpenPopupOnce(message);
        }

        /// <summary> 开启自动滚动，调用协程 </summary>
        private void StartGameAuto(Action successCallback = null, Action<string> errorCallback = null)
        {
            if (_corGameAuto != null) _monoHelper.StopCoroutine(_corGameAuto);
            _corGameAuto = _monoHelper.StartCoroutine(GameAuto(successCallback, errorCallback));
        }

        /// <summary> 开启一次滚动，调用协程 </summary>
        private void StartGameOnce(Action successCallback = null, Action<string> errorCallback = null)
        {
            ContentModel.Instance.totalPlaySpins = 1;
            ContentModel.Instance.remainPlaySpins = 1;
            if (_corGameOnce != null) _monoHelper.StopCoroutine(_corGameOnce);
            _corGameOnce = _monoHelper.StartCoroutine(GameOnce(successCallback, errorCallback));
        }

        /// <summary> 设置彩金显示 </summary>
        private void SetUIJackpotGameReel()
        {
            JackpotRes info = ContentModel.Instance.JpGameRes;

            ContentModel.Instance.uiMajorJP.nowCredit = _uiJpMajorCtrl.nowData;
            ContentModel.Instance.uiMinorJP.nowCredit = _uiJpMinorCtrl.nowData;
            ContentModel.Instance.uiMiniJP.nowCredit = _uiJpMiniCtrl.nowData;

            ContentModel.Instance.uiMajorJP.curCredit = info.curJackpotMajor;
            ContentModel.Instance.uiMinorJP.curCredit = info.curJackpotMinior;
            ContentModel.Instance.uiMiniJP.curCredit = info.curJackpotMini;

            _uiJpMajorCtrl.SetData(info.curJackpotMajor);
            _uiJpMinorCtrl.SetData(info.curJackpotMinior);
            _uiJpMiniCtrl.SetData(info.curJackpotMini);
        }

        /// <summary> 游戏状态重置 </summary>
        private void OnGameReset()
        {
            _boostBoxCom.visible = false;
            _isStoppedSlotMachine = false;
            _slotMachineController.CloseSlotCover();
            _slotMachineController.SkipWinLine(true);
            if (_corGameIdle != null) _monoHelper.StopCoroutine(_corGameIdle);
            if (_corEffectSlowMotion != null) _monoHelper.StopCoroutine(_corEffectSlowMotion);
        }

        private void ChangeNpc(GameObject npcObject)
        {
            GameCommon.FguiUtils.DeleteWrapper(_anchorNpc);
            _anchorNpc = contentPane.GetChild("anchorNpc").asCom;
            _cloneNpcObj = Object.Instantiate(npcObject);
            GameCommon.FguiUtils.AddWrapper(_anchorNpc, _cloneNpcObj);
        }

        #endregion

        #region 普通游戏

        /// <summary> 请求模拟算法结果 </summary>
        private IEnumerator RequestSlotSpinFromMock(Action successCallback = null, Action<string> errorCallback = null)
        {
            bool isNext = false; // 请求是否完成
            bool isBreak = false; // 是否报错
            long totalBet = TotalBet; // 存储当前的总投注额
            JSONNode resNode = null; // 请求结果

            // 请求旋转数据结果
            MachineDataController3992.Instance.RequestSlotSpinFromMock((res) =>
            {
                resNode = res;
                isNext = true;
            }, (err) =>
            {
                errorCallback?.Invoke(err.msg);
                isNext = true;
                isBreak = true;
            });

            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            // 检查是否因为错误而中断
            if (isBreak) yield break;
            if (ContentModel.Instance.gameState != GameState.FreeSpin) MainBlackboardController.Instance.MinusMyTempCredit(totalBet, true, false);
            MachineDataController3992.Instance.ParseSlotSpin(totalBet, resNode, null);
            successCallback?.Invoke();
        }

        /// <summary> 请求真实算法结果 </summary>
        private IEnumerator RequestSlotSpinFromMachine(Action successCallback = null, Action<string> errorCallback = null)
        {
            Debug.Log("请求算法结果");
            long totalBet = TotalBet;
            bool isNext = false;
            JSONNode resNode = null;

            ERPushMachineDataManager02.Instance.RequestCoinPushSpin((res) =>
            {
                resNode = JSONNode.Parse((string)res);
                isNext = true;
            });

            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            SBoxJackpotData sBoxJackpotData = new SBoxJackpotData
            {
                // 初始化数组
                Lottery = new int[3], JackpotOut = new int[3], Jackpotlottery = new int[3], JackpotOld = new int[3]
            };

            //获取彩金贡献值
            ERPushMachineDataManager02.Instance.RequestGetJpContribution((res) =>
            {
                Debug.Log("请求本地彩金贡献值");
                JSONNode jsonNode = JSONNode.Parse((string)res);
                Debug.Log(jsonNode);
                int code = (int)jsonNode["code"];

                if (0 != code)
                {
                    DebugUtils.LogError($"请求贡献值报错。 code: {code}");
                    isNext = true;
                    return;
                }

                int majorBet = (int)jsonNode["major"];
                int minorBet = (int)jsonNode["minor"];
                int miniBet = (int)jsonNode["mini"];

                Debug.Log("majorBet:" + majorBet);
                Debug.Log("minorBet:" + minorBet);
                Debug.Log("miniBet:" + miniBet);

                sBoxJackpotData.Lottery[0] = 0;
                sBoxJackpotData.Lottery[1] = 0;
                sBoxJackpotData.Lottery[2] = 0;

                sBoxJackpotData.JackpotOut[0] = majorBet;
                sBoxJackpotData.JackpotOut[1] = minorBet;
                sBoxJackpotData.JackpotOut[2] = miniBet;

                isNext = true;
            });

            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            //赠送局不用扣分
            if (ContentModel.Instance.gameState != GameState.FreeSpin) MainBlackboardController.Instance.MinusMyTempCredit(totalBet);

            Debug.Log("解析数据");
            MachineDataController3992.Instance.ParseSlotSpin(totalBet, resNode, sBoxJackpotData);
            SetUIJackpotGameReel();
            Debug.Log("获取滚轮成功");

            successCallback?.Invoke();
        }

        /// <summary> 自动模式，但是如果触发免费或者彩金游戏不会默认继续，与测试自动模式不同 </summary>
        private IEnumerator GameAuto(Action successCallback, Action<string> errorCallback)
        {
            bool isErr = false;
            Action<string> errFunc = (err) =>
            {
                isErr = true;
                errorCallback?.Invoke(err);
            };

            while (ContentModel.Instance.isAuto && !ContentModel.Instance.isRequestToStop)
            {
                yield return GameOnce(null, errFunc);
                if (isErr) yield break;
                yield return new WaitForSeconds(0.1f);
                if (!ContentModel.Instance.isAuto) break;
            }

            if (ContentModel.Instance.isRequestToStop)
            {
                ContentModel.Instance.isRequestToStop = false;
                ContentModel.Instance.isAuto = false;
            }

            successCallback?.Invoke();
        }

        /// <summary> 游戏正常的一次滚动 </summary>
        private IEnumerator GameOnce(Action successCallback, Action<string> errorCallback)
        {
            // ----------------- 判断游戏运行的基础状态 ---------------
            if (!SBoxModel.Instance.isMachineActive) // 检测机台是否激活
            {
                errorCallback?.Invoke(I18nMgr.language == I18nLang.cn
                    ? "请激活机台"
                    : "<size=24>Machine not activated!</size>");
                yield break;
            }

            // if (ContentModel.Instance.FreeSpinTotalTimes > 0 && ContentModel.Instance.nextReelStripsIndex == "FS") // 断电重连判断
            // {
            //     yield return GameFreeSpinFromReconnect(successCallback, errorCallback);
            //     yield break;
            // }
            //
            // if (SBoxModel.Instance.myCredit < TotalBet) // 检测玩家积分是否足够
            // {
            //     _tipCoinIn = true;
            //     errorCallback?.Invoke(I18nMgr.language == I18nLang.cn ? "积分不足，请先充值" : "<size=15>Balance is insufficient, please recharge first</size>");
            //     yield break;
            // }

            // --------------------- 重置游戏状态 --------------------------
            OnGameReset();
            ContentModel.Instance.gameState = GameState.Spin;
            _slotMachineController.BeginTurn();
            bool isNext = false;
            bool isBreak = false;
            string errMsg = "";

            // //展会模式
            // if (ApplicationSettings.Instance.IsExpoMode() && MainModel.Instance.isExhibitionModeMode)
            // {
            //     string currentDeck = GetCurrentVisibleDeckRowCol();
            //     if (!string.IsNullOrEmpty(currentDeck))
            //     {
            //         try
            //         {
            //             int[] deckData = SlotTool.GetDeckRowCol(currentDeck).ToArray();
            //             SBoxExhibitionData sBoxExhibitionData = new SBoxExhibitionData { wheelChessNum = deckData.Length, data = deckData };
            //             SBoxIdea.SetExhibitionData(sBoxExhibitionData);
            //         }
            //         catch (Exception e)
            //         {
            //             DebugUtils.LogError($"[G3994] 设置展会模式结果失败，deck={currentDeck}");
            //             DebugUtils.LogException(e);
            //         }
            //     }
            // }

            //--------------------- 获取本局滚动结果 --------------------------
            if (ApplicationSettings.Instance.isMock)
            {
                yield return RequestSlotSpinFromMock(() => { isNext = true; }, (err) =>
                {
                    errMsg = err;
                    isNext = true;
                    isBreak = true;
                });
            }
            else
            {
                yield return RequestSlotSpinFromMachine(() => { isNext = true; }, (err) =>
                {
                    errMsg = err;
                    isNext = true;
                    isBreak = true;
                });
            }

            yield return new WaitUntil(() => isNext == true);
            isNext = false;
            if (isBreak)
            {
                errorCallback?.Invoke(errMsg);
                yield break;
            }

            // // 检查是否启用在线彩金,请求彩金数据
            // if (SBoxModel.Instance.isJackpotOnLine)
            //     RequestOnlineJackpotBetByCurrentBet();

            //--------------------- 卷轴开始滚动 --------------------------
            _slotMachineController.BeginSpin();
            if (ContentModel.Instance.isReelsSlowMotion) _slotMachineController.ShowSymbolAppearEffectAfterReelStop();
            else _slotMachineController.ShowSymbolAppearEffectAfterReelStop(ContentModel.Instance.winList.Count == 0);
            if (_slotMachineController.isStopImmediately)
            {
                if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
                _corReelsTurn = _monoHelper.StartCoroutine(_slotMachineController.TurnReelsOnce(ContentModel.Instance.strDeckRowCol, () => { isNext = true; }));
                yield return new WaitUntil(() => isNext == true);
                isNext = false;
            }
            else
            {
                if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
                _corReelsTurn = _monoHelper.StartCoroutine(_slotMachineController.TurnReelsNormal(ContentModel.Instance.strDeckRowCol, () => { isNext = true; }));
                yield return new WaitUntil(() => isNext == true || _slotMachineController.isStopImmediately == true);
                isNext = false;

                // 等待移动结束
                if (_slotMachineController.isStopImmediately && isNext == false)
                {
                    if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
                    _corReelsTurn = _monoHelper.StartCoroutine(_slotMachineController.ReelsToStopOrTurnOnce(() => { isNext = true; }));
                    yield return new WaitUntil(() => isNext == true);
                    isNext = false;
                }
            }

            List<SymbolWin> winList = ContentModel.Instance.winList;
            long totalWinLineCredit = 0;

            // ----------------- free win ---------------
            if (ContentModel.Instance.isFreeSpinTrigger)
            {
                _slotMachineController.SkipWinLine(true);
                _slotMachineController.ShowSymbolEffect(TagPoolObject.SymbolHit, new List<int>() { 10 }, true, 10, true);
                yield return _slotMachineController.SlotWaitForSeconds(1.333f);
                yield return FreeSpinTrigger(null, errorCallback);
            }

            // ----------------- bonus win ---------------
            if (ContentModel.Instance.isSmallGameTrigger)
            {
                InitSmallGameView();
                _slotMachineController.SkipWinLine(true);
                _slotMachineController.ShowSymbolEffect(TagPoolObject.SymbolHit, new List<int>() { 11 }, true, 11, true);
                yield return _slotMachineController.SlotWaitForSeconds(1.333f);
                yield return SmallGameTrigger();
            }

            // ----------------- normal win ---------------
            if (winList.Count > 0)
            {
                Animator ani = _cloneNpcObj.GetComponentInChildren<Animator>();
                PlayAnimationByName(ani, "win");
                totalWinLineCredit = _slotMachineController.GetTotalWinCredit(winList);
                _slotMachineController.SendTotalWinCreditEvent(totalWinLineCredit); // 积分同步和退币处理
                MainBlackboardController.Instance.AddMyTempCredit(totalWinLineCredit, true); // 加钱动画
                MainBlackboardController.Instance.SyncMyTempCreditToReal(true); // 同步玩家真实金币
            }

            // ----------------- big win ---------------
            WinLevelType winLevelType = GetBigWinType(totalWinLineCredit);
            if (winLevelType != WinLevelType.None)
            {
                yield return BigWinPopup(winLevelType, totalWinLineCredit); //ContentModel.Instance.baseGameWinCredit
                _slotMachineController.CloseSlotCover();
                _slotMachineController.SkipWinLine(false);
            }

            _panelController.ChangButtonNo(false);
            DebugUtils.Log("进入空闲模式！！！");
            long score = 0;
            if (ContentModel.Instance.isSmallGameTrigger)
                score = ContentModel.Instance.smallGameWinCredit; // 如果中彩金或者免费的时候，同时中普通奖，同步UI显示分数
            else if (ContentModel.Instance.isFreeSpinTrigger)
                score = _allWinCredit;
            _slotMachineController.SendTotalWinCreditEvent(score + totalWinLineCredit);
            // 本剧同步玩家金钱
            MainBlackboardController.Instance.SyncMyTempCreditToReal(true);

            ContentModel.Instance.isSmallGameTrigger = false;
            ContentModel.Instance.isFreeSpinTrigger = false;
            ContentModel.Instance.gameState = GameState.Idle;
            if (winList.Count > 0 && !ContentModel.Instance.isAuto && !ContentModel.Instance.isFreeSpinTrigger)
            {
                if (_corGameIdle != null) _monoHelper.StopCoroutine(_corGameIdle);
                _corGameIdle = _monoHelper.StartCoroutine(GameIdle(winList));
            }

            _allWinCredit = 0;
            _slotMachineController.isStopImmediately = false;
            
            successCallback?.Invoke();
        }

        /// <summary> 显示加速框 </summary>
        private IEnumerator ShowEffectReelsSlowMotion(int colIdx)
        {
            _boostBoxCom.visible = false;
            _boostBoxCom.xy = _slotMachineController.SymbolCenterToNodeLocalPos(colIdx, 1, _boostBoxParent);
            _boostBoxCom.visible = true;
            // EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_AUDIO_EVENT, ContentModel.Instance.isFreeSlotTip ? new EventData(SlotMachineEvent.FreeRollingBox) : new EventData(SlotMachineEvent.BonusRollingBox));

            yield return new WaitUntil(() => _isStoppedSlotMachine == true);
            // 关闭加速框特效
            _boostBoxCom.visible = false;
        }

        /// <summary> 游戏Idle状态 </summary>
        private IEnumerator GameIdle(List<SymbolWin> winList)
        {
            for (int i = 0; i < 5; i++)
            {
                _freeWildComponents[i].visible = false;
                _freeExpandComponents[i].visible = false;
            }

            if (winList.Count == 0) yield break;
            SlotGameEffectManager.Instance.SetEffect(SlotGameEffect.GameIdle);
            yield return _slotMachineController.ShowWinListAwayDuringIdle(winList);
        }

        #endregion

        #region 大奖弹窗

        /// <summary> 判断大奖弹窗类型 </summary>
        private WinLevelType GetBigWinType(long baseGameWinCredit)
        {
            WinLevelType winLevelType = WinLevelType.None;
            foreach (var winMultiple in CustomModel.Instance.winLevelMultiple.Where(winMultiple => baseGameWinCredit > ContentModel.Instance.totalBet * winMultiple.multiple))
            {
                winLevelType = winMultiple.winLevelType;
            }

            return winLevelType;
        }

        /// <summary> 触发大奖弹窗 </summary>
        private IEnumerator BigWinPopup(WinLevelType winLevelType, long winCredit)
        {
            bool isNext = false;
            PageManager.Instance.OpenPageAsync(PageName.CaiShenFaFaFaPopupBigWin, new EventData<Dictionary<string, object>>("", new Dictionary<string, object> { ["baseGameWinCredit"] = winCredit, ["WinType"] = winLevelType, }), (res) => { isNext = true; });
            yield return new WaitUntil(() => isNext == true);
            isNext = false;
        }

        #endregion

        #region 免费游戏

        /// <summary> 获取第一列数据信息 </summary>
        private List<int> GetFreeMiddleData()
        {
            List<int> currentMiddleData = new List<int>();
            List<int> currentFreeData = SlotTool.GetDeckRowCol(ContentModel.Instance.strDeckRowCol);
            for (int i = 0; i < 5; i++) currentMiddleData.Add(currentFreeData[i]);

            return currentMiddleData;
        }

        /// <summary>记录免费触发局信息，压栈</summary>
        private void InputStackContextFreeSpin(Action<Dictionary<string, object>> inputStackCallBack)
        {
            Dictionary<string, object> context = new Dictionary<string, object>()
            {
                ["name"] = "FreeSpinTrigger",
                ["modifyTime"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ["./gameState"] = ContentModel.Instance.gameState,
                ["./winList"] = ContentModel.Instance.winList,
                ["./response"] = ContentModel.Instance.response,
                ["./winFreeSpinTriggerOrAddCopy"] = ContentModel.Instance.winFreeSpinTriggerOrAddCopy,
                ["./strDeckRowCol"] = ContentModel.Instance.strDeckRowCol,
                ["./curReelStripsIndex"] = ContentModel.Instance.curReelStripsIndex,
                ["./nextReelStripsIndex"] = ContentModel.Instance.nextReelStripsIndex,
                ["./totalEarnCredit"] = ContentModel.Instance.totalEarnCoins,
                ["./isReelsSlowMotion"] = ContentModel.Instance.isReelsSlowMotion,
                ["./isFreeSpinTrigger"] = ContentModel.Instance.isFreeSpinTrigger,
                ["./curGameNumber"] = ContentModel.Instance.curGameNumber,
                ["./curGameCreatTimeMS"] = ContentModel.Instance.curGameCreatTimeMS,
                ["./curGameGuid"] = ContentModel.Instance.curGameGuid,
            };
            _freeSaveStack.Push(context);
            inputStackCallBack?.Invoke(context);
        }

        /// <summary>恢复免费触发局信息，弹栈</summary>
        private void OutputStackContextFreeSpin(Action<Dictionary<string, object>> outputStackCallBack)
        {
            if (_freeSaveStack.Count == 0)
            {
                DebugUtils.LogError("FreeSpin stack underflow!");
                return;
            }

            Dictionary<string, object> context = _freeSaveStack.Pop();
            ContentModel.Instance.winList = (List<SymbolWin>)context["./winList"];
            ContentModel.Instance.response = (string)context["./response"];
            ContentModel.Instance.winFreeSpinTriggerOrAddCopy = (SymbolWin)context["./winFreeSpinTriggerOrAddCopy"];
            ContentModel.Instance.strDeckRowCol = (string)context["./strDeckRowCol"];
            ContentModel.Instance.curReelStripsIndex = (string)context["./curReelStripsIndex"];
            ContentModel.Instance.nextReelStripsIndex = (string)context["./nextReelStripsIndex"];
            ContentModel.Instance.totalEarnCoins = (long)context["./totalEarnCredit"];
            ContentModel.Instance.isReelsSlowMotion = (bool)context["./isReelsSlowMotion"];
            ContentModel.Instance.isFreeSpinTrigger = (bool)context["./isFreeSpinTrigger"];
            ContentModel.Instance.curGameNumber = (long)context["./curGameNumber"];
            ContentModel.Instance.curGameCreatTimeMS = (long)context["./curGameCreatTimeMS"];
            ContentModel.Instance.curGameGuid = (string)context["./curGameGuid"];
            outputStackCallBack?.Invoke(context);
        }

        private IEnumerator FreeSpinTrigger(Action successCallback, Action<string> errorCallback)
        {
            _slotMachineController.BeginBonusFreeSpin(); // 关闭展会模式

            bool isNext = false;
            InputStackContextFreeSpin((context) =>
            {
                _freeSpinsNumber.text = ContentModel.Instance.FreeSpinTotalTimes.ToString();
            });
            PageManager.Instance.OpenPageAsync(PageName.CaiShenFaFaFaPopupFreeSpinTrigger,
                new EventData<Dictionary<string, object>>("",
                    new Dictionary<string, object>()
                    {
                        { "freeSpinCount", ContentModel.Instance.FreeSpinTotalTimes },
                        {
                            "changeFreePage", new Action(() =>
                            {
                                _pageController.selectedPage = "free";
                                ChangeNpc(_freeNpcObj);
                            })
                        },
                    }),
                (ed) =>
                {
                    _slotMachineController.SendTotalWinCreditEvent(0);
                    isNext = true;
                });
            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            yield return FreeGameSpin(successCallback, errorCallback);

            OutputStackContextFreeSpin((context) =>
            {
                SlotGameEffectManager.Instance.SetEffect(SlotGameEffect.Default);
                _slotMachineController.SetReelsDeck((string)context["./strDeckRowCol"]);
                _spinWEMD.Instance.SelectData(_spinWEMD.SPIN_WIN_EFFECT_FREE_SPIN_TRIGGER);
                SymbolWin sw = (SymbolWin)context["./winFreeSpinTriggerOrAddCopy"];
                if (sw != null && sw.cells.Count > 0) _slotMachineController.ShowSymbolWinDeck(sw, true);
            });
            PageManager.Instance.OpenPageAsync(PageName.CaiShenFaFaFaPopupFreeSpinResult,
                new EventData<Dictionary<string, object>>("",
                    new Dictionary<string, object>()
                    {
                        { "freeTotalScore", ContentModel.Instance.freeSpinTotalWinCoins },
                        {
                            "changeNormalPage", new Action(() =>
                            {
                                _pageController.selectedPage = "normal";
                                ChangeNpc(_normalNpcObj);
                            })
                        },
                    }),
                (ed) =>
                {
                    ContentModel.Instance.FreeSpinTotalTimes = 0;
                    _slotMachineController.EndBonusFreeSpin();
                    isNext = true;
                });
            yield return new WaitUntil(() => isNext == true);
            isNext = false;
            // EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_AUDIO_EVENT, new EventData(Game3992AudioEvent.BgmRegularGame));
            yield return _slotMachineController.SlotWaitForSeconds(1.5f);
        }

        private Coroutine _corFreeWild;

        private IEnumerator FreeSpinOnce(Action successCallback, Action<string> errorCallback)
        {
            OnGameReset();
            ContentModel.Instance.isSpin = true;
            LockStopButton();
            ContentModel.Instance.gameState = GameState.FreeSpin;

            bool isNext = false;
            bool isBreak = false;
            string errMsg = "";

            if (ApplicationSettings.Instance.isMock)
            {
                yield return RequestSlotSpinFromMock(() => { isNext = true; }, (err) =>
                {
                    errMsg = err;
                    isNext = true;
                    isBreak = true;
                });
            }
            else
            {
                yield return RequestSlotSpinFromMachine(() => { isNext = true; }, (err) =>
                {
                    errMsg = err;
                    isNext = true;
                    isBreak = true;
                });
            }

            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            if (isBreak)
            {
                UnlockStopButton();
                ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
                errorCallback?.Invoke(errMsg);
                yield break;
            }

            _slotMachineController.BeginSpin();
            SetSpinButtonRolling();

            if (_slotMachineController.isStopImmediately)
            {
                if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
                _corReelsTurn = _monoHelper.StartCoroutine(_slotMachineController.TurnReelsOnce(ContentModel.Instance.strDeckRowCol, () => { isNext = true; }));
                yield return new WaitUntil(() => isNext == true);
                isNext = false;
            }
            else
            {
                if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
                _corReelsTurn = _monoHelper.StartCoroutine(_slotMachineController.TurnReelsNormal(ContentModel.Instance.strDeckRowCol, () => { isNext = true; }));
                yield return new WaitUntil(() => isNext == true || _slotMachineController.isStopImmediately == true);
                isNext = false;

                // 等待移动结束
                if (_slotMachineController.isStopImmediately && isNext == false)
                {
                    if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
                    _corReelsTurn = _monoHelper.StartCoroutine(_slotMachineController.ReelsToStopOrTurnOnce(() => { isNext = true; }));
                    yield return new WaitUntil(() => isNext == true);
                    isNext = false;
                }
            }

            SetSpinButtonSpinGray();

            // ----------------- show wild ----------------
            List<int> tempList = GetFreeMiddleData();
            if (_corFreeWild != null) _monoHelper.StopCoroutine(_corFreeWild);
            _corFreeWild = _monoHelper.StartCoroutine(ShowWildSpine(tempList, () => isNext = true));
            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            // ----------------- normal win ----------------
            List<SymbolWin> winList = ContentModel.Instance.winList;
            long totalWinLineCredit = 0;
            if (winList.Count > 0 /* || ContentModel.Instance.BonusResult != null*/)
            {
                Animator ani = _cloneNpcObj.GetComponentInChildren<Animator>();
                PlayAnimationByName(ani, "win");
                totalWinLineCredit = _slotMachineController.GetTotalWinCredit(winList);
                _allWinCredit += totalWinLineCredit;
                _slotMachineController.SendTotalWinCreditEvent(_allWinCredit); // 总线赢分事件
            }

            if (winList.Count > 0 || false) yield return ShowWinListCoinCountDown(winList, false);

            // ----------------- big win ----------------
            WinLevelType winLevelType = GetBigWinType(totalWinLineCredit);
            if (winLevelType != WinLevelType.None)
            {
                yield return BigWinPopup(winLevelType, totalWinLineCredit); //ContentModel.Instance.baseGameWinCredit
                _slotMachineController.CloseSlotCover();
                _slotMachineController.SkipWinLine(false);
            }

            _slotMachineController.isStopImmediately = false;
            ContentModel.Instance.gameState = GameState.Idle;
            yield return new WaitForSeconds(1);
            ResetWildExpand(tempList);
            successCallback?.Invoke();
        }

        private void ResetWildExpand(List<int> tempList)
        {
            if (tempList.Count > 0)
            {
                for (int i = 0; i < tempList.Count; i++)
                {
                    if (tempList[i] != 9)
                    {
                        continue;
                    }

                    _freeWildComponents[i].visible = false;
                    _freeExpandComponents[i].visible = false;
                }
            }
        }

        private IEnumerator FreeGameSpin(Action successCallback, Action<string> errorCallback)
        {
            // EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_AUDIO_EVENT, new EventData(Game3992AudioEvent.BgmFreeSpinGame));
            while (ContentModel.Instance.nextReelStripsIndex == "FS")
            {
                yield return FreeSpinOnce(null, errorCallback);
                yield return _slotMachineController.SlotWaitForSeconds(0.3f);
            }

            successCallback?.Invoke();
        }

        private IEnumerator ShowWinListCoinCountDown(List<SymbolWin> winList, bool isHitJackpot)
        {
            if (!isHitJackpot) _slotMachineController.ShowSymbolWinDeck(_slotMachineController.GetTotalSymbolWin(winList), true);
            yield return new WaitForSeconds(1.5f);
            _slotMachineController.SkipWinLine(false);
            _slotMachineController.CloseSlotCover();
        }

        ///<summary>第二列之后中间图标是wild的整列覆盖大Wild</summary>
        private IEnumerator ShowWildSpine(List<int> middleData, Action callback)
        {
            for (int i = 0; i < middleData.Count; i++)
            {
                if (middleData[i] != 9) continue;
                _freeWildComponents[i].visible = true;
                _freeExpandComponents[i].visible = true;
            }

            yield return new WaitForSeconds(1f);
            callback?.Invoke();
        }

        #endregion

        #region 彩金游戏

        private ParticleSystem _boomParticleSystem;

        private void InitSmallGameView()
        {
            if (_bonusSlotList.Count != 0)
            {
                RefreshSmallGameView();
                return;
            }

            for (int i = 0; i < _bonusSlotMachine.numChildren; i++)
            {
                GComponent currentCom = _bonusSlotMachine.GetChildAt(i).asCom;
                GTextField hitScore = currentCom.GetChild("hitScore").asTextField;
                GButton bonusClickBtn = currentCom.GetChild("bonusClickBtn").asButton;
                GComponent anchorIdleObj = currentCom.GetChild("anchorIdleObj").asCom;
                GameCommon.FguiUtils.DeleteWrapper(anchorIdleObj);
                GameObject cloneCoinObj = Object.Instantiate(_coinObj);
                Animator animator = cloneCoinObj.GetComponentInChildren<Animator>();
                GameCommon.FguiUtils.AddWrapper(anchorIdleObj, cloneCoinObj);
                BonusGameSlot gameSlot = new BonusGameSlot
                {
                    IsChange = false,
                    AnchorObj = anchorIdleObj,
                    HitScoreTextField = hitScore,
                    SlotBtn = bonusClickBtn,
                    ObjAnimator = animator,
                    Index = i
                };
                _bonusSlotList.Add(gameSlot);
            }
        }

        private void RefreshSmallGameView()
        {
            foreach (BonusGameSlot gameSlot in _bonusSlotList)
            {
                // 重置分数显示
                gameSlot.HitScoreTextField.text = string.Empty;
                // 重置按钮点击状态
                gameSlot.SlotBtn.enabled = true;

                // 恢复金币 Spine（上次中过彩金的格子需要还原）
                if (gameSlot.IsChange)
                {
                    GameCommon.FguiUtils.DeleteWrapper(gameSlot.AnchorObj);
                    GameObject clone = Object.Instantiate(_coinObj);
                    GameCommon.FguiUtils.AddWrapper(gameSlot.AnchorObj, clone);
                    gameSlot.ObjAnimator = clone.GetComponentInChildren<Animator>();
                }

                // 重置格子状态，防止第二次彩金游戏复用上一次的点击/中奖状态
                gameSlot.IsClicked = false;
                gameSlot.IsChange = false;
                gameSlot.BonusType = -1;
                gameSlot.Score = 0;
            }
        }

        private IEnumerator SmallGameTrigger()
        {
            _slotMachineController.CloseSlotCover(); // 关闭特效显示
            _slotMachineController.SkipWinLine(false); // 关闭特效显示
            _slotMachineController.BeginBonusFreeSpin(); // 关闭展会模式

            _bonusSpinsNumber.text = ContentModel.Instance.currentSmallGameTimes.ToString();

            bool isNext = false;
            PageManager.Instance.OpenPageAsync(PageName.CaiShenFaFaFaPopupSmallGameTrigger,
                new EventData<Dictionary<string, object>>("",
                    new Dictionary<string, object>()
                    {
                        {
                            "changeSmallGamePage", new Action(() =>
                            {
                                _pageController.selectedPage = "bonus";
                                ChangeNpc(_bonusNpcObj);
                            })
                        },
                    }), (ed) =>
                {
                    _slotMachineController.SendTotalWinCreditEvent(0);
                    SetSpinButtonRolling();
                    ContentModel.Instance.btnSpinState = SpinButtonState.Stop; // 需要先重置按钮的状态，否则会置灰其他按钮失败
                    _panelController.ChangButtonNo(true);
                    // EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_AUDIO_EVENT, new EventData(Game3992AudioEvent.BgmBonusGame));
                    isNext = true;
                });
            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            yield return SmallGameClick();
            yield return new WaitUntil(() => ContentModel.Instance.isSmallGameFinish == true);
            Animator ani = _cloneNpcObj.GetComponentInChildren<Animator>();
            PlayAnimationByName(ani, "win_end");
            yield return new WaitForSeconds(2.4f);

            // 打开彩金结算界面
            PageManager.Instance.OpenPageAsync(PageName.CaiShenFaFaFaPopupSmallGameResult,
                new EventData<Dictionary<string, object>>("",
                    new Dictionary<string, object>()
                    {
                        {
                            "changeNormalPage", new Action(() =>
                            {
                                _pageController.selectedPage = "normal";
                                ChangeNpc(_normalNpcObj);
                            })
                        },
                        { "smallTotalScore", _currentBonusScore }
                    }), (ed) =>
                {
                    ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
                    // EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_AUDIO_EVENT, new EventData(Game3992AudioEvent.BgmRegularGame));
                    // _isStartSmallGame = false;
                    _slotMachineController.EndBonusFreeSpin();
                    isNext = true;
                });
            yield return new WaitUntil(() => isNext == true);
            _currentBonusScore = 0;
        }

        private IEnumerator SmallGameClick()
        {
            bool isNext = false;
            foreach (BonusGameSlot gameSlot in _bonusSlotList)
            {
                gameSlot.SlotBtn.onClick.Clear();
                gameSlot.SlotBtn.onClick.Add(() => BtnOnclick(gameSlot, () => isNext = true));
            }

            yield return new WaitUntil(() => isNext == true);
            yield return new WaitForSeconds(1.7f);
            yield return SmallGameResult();
        }

        private GameObject GetBonusObj(int type)
        {
            return type switch
            {
                1 => _minorObj,
                2 => _miniObj,
                _ => _majorObj
            };
        }

        private TimerCallback _delayShowScoreCallback;

        private bool _isCanClick = true;

        private void BtnOnclick(BonusGameSlot gameSlot, Action callback)
        {
            if (!_isCanClick) return;
            _isCanClick = false;
            if (ContentModel.Instance.currentSmallGameTimes <= 0) return;
            Debug.LogError("已点击");
            RemoveDesignCallBack(_delayShowScoreCallback);
            gameSlot.IsClicked = true;
            ContentModel.Instance.currentSmallGameTimes--;
            _bonusSpinsNumber.text = ContentModel.Instance.currentSmallGameTimes.ToString();
            gameSlot.SlotBtn.enabled = false;
            int tempScore = ContentModel.Instance.CurrentBonusData.Dequeue();
            switch (tempScore / 10000)
            {
                case 1:
                    PlayAnimationByName(gameSlot.ObjAnimator, "click");
                    _delayShowScoreCallback = CreateDelayCallback(() =>
                    {
                        int multiple = tempScore % 100;
                        gameSlot.Score = MainModel.Instance.contentMD.betmultiple * TotalBet * multiple;
                        gameSlot.HitScoreTextField.text = gameSlot.Score.ToString();
                        _isCanClick = true;
                    }, 1.7f);
                    break;
                case 3:
                    PlayAnimationByName(gameSlot.ObjAnimator, "click");
                    _delayShowScoreCallback = CreateDelayCallback(() =>
                    {
                        gameSlot.BonusType = tempScore % 10;
                        gameSlot.IsChange = true;
                        GameObject obj = GetBonusObj(gameSlot.BonusType);
                        GameCommon.FguiUtils.DeleteWrapper(gameSlot.AnchorObj);
                        GameObject realObj = Object.Instantiate(obj);
                        gameSlot.ObjAnimator = realObj.GetComponentInChildren<Animator>();
                        GameCommon.FguiUtils.AddWrapper(gameSlot.AnchorObj, realObj);
                        _isCanClick = true;
                    }, 1.6f);
                    break;
            }

            if (ContentModel.Instance.currentSmallGameTimes <= 0)
            {
                callback?.Invoke();
            }
        }

        /// <summary> 移除指定的回调 </summary>
        private void RemoveDesignCallBack(TimerCallback designCallback)
        {
            if (designCallback == null) return;
            Timers.inst.Remove(designCallback);
        }

        /// <summary> 创建延迟回调并注册到 Timers，返回 TimerCallback 供调用方存储以便后续 Remove </summary>
        private TimerCallback CreateDelayCallback(Action callBack, float delayTime)
        {
            TimerCallback callback = null;
            callback = obj =>
            {
                callBack?.Invoke();
                callback = null;
            };
            Timers.inst.Add(delayTime, 1, callback);
            return callback;
        }

        private void PlayAnimationByName(Animator animator, string aniName, Action callback = null)
        {
            animator.Rebind();
            animator.Play(aniName);
            animator.Update(0f);
            callback?.Invoke();
        }

        private IEnumerator SmallGameResult()
        {
            foreach (BonusGameSlot gameSlot in _bonusSlotList)
            {
                if (gameSlot.IsClicked)
                {
                    if (!gameSlot.IsChange)
                    {
                        (int row, int col) = GetRowColByIndex(gameSlot.Index);
                        gameSlot.HitScoreTextField.text = "";
                        yield return CollectScore(gameSlot, col, row);
                    }
                    else
                    {
                        (int row, int col) = GetRowColByIndex(gameSlot.Index);
                        gameSlot.HitScoreTextField.text = "";
                        yield return CollectScore(gameSlot, col, row);

                        bool isNext = false;
                        int tempScore = ContentModel.Instance.BonusGameHitDic[gameSlot.BonusType];
                        PageManager.Instance.OpenPageAsync(PageName.CaiShenFaFaFaPopupSmallGameJackpotWin,
                            new EventData<Dictionary<string, object>>("",
                                new Dictionary<string, object>() { { "resultType", gameSlot.BonusType }, { "winScore", tempScore } }), (ed) =>
                            {
                                _currentBonusScore += tempScore;
                                _slotMachineController.SendTotalWinCreditEvent(_currentBonusScore);
                                isNext = true;
                            });
                        yield return new WaitUntil(() => isNext == true);
                    }
                }
            }

            ContentModel.Instance.isSmallGameFinish = true;
        }

        private long _currentBonusScore;

        private IEnumerator CollectScore(BonusGameSlot gameSlot, int row, int col)
        {
            if (_collectTailCom == null)
            {
                yield break;
            }

            _collectTailCom.parent.RemoveChild(_collectTailCom);
            _anchorTailParent.AddChild(_collectTailCom);
            _collectTailCom.visible = false;
            _collectTailCom.xy = _slotMachineController.SymbolCenterToNodeLocalPos(row, col, _anchorTailParent);
            _collectTailCom.visible = true;

            yield return MoveToZeroOverTime(_collectTailCom, _collectTailCom.xy);
            _collectTailCom.visible = false;
            _currentBonusScore += gameSlot.Score;
            _slotMachineController.SendTotalWinCreditEvent(_currentBonusScore);
            _cloneBoomPointObj.SetActive(true);
            _boomParticleSystem.Play();
            gameSlot.Score = 0; // 重置每个格子的得分
        }

        private IEnumerator MoveToZeroOverTime(GComponent effect, Vector2 startPosition, float duration = 1f)
        {
            Vector2 endPos = Vector2.zero; // (0,0) 
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // 应用OutQuad缓动（更自然）
                float easedT = t * (2 - t);

                effect.xy = Vector2.Lerp(startPosition, endPos, easedT);
                yield return null;
            }

            // 确保最终位置准确
            effect.xy = Vector2.zero;
        }

        /// <summary> 通过索引获取其在 3 行 5 列格子中所在的行和列；索引 0-4 为第 0 行，索引 5-9 为第 1 行，索引 10-14 为第 2 行。 </summary>
        private (int Row, int Col) GetRowColByIndex(int index)
        {
            if (index < 0 || index >= 15)
            {
                Debug.LogError($"GetRowColByIndex: index {index} out of range [0, 14]");
                return (-1, -1);
            }

            const int colCount = 5;
            int row = index / colCount;
            int col = index % colCount;
            return (row, col);
        }

        #endregion
    }

    /// <summary> SmallGame中的一个游戏格子 </summary>
    class BonusGameSlot
    {
        /// <summary> 标记该格子是否被点击 </summary>
        public bool IsClicked;

        /// <summary> 标记该格子是否中了彩金奖 </summary>
        public bool IsChange;

        /// <summary> 格子的中奖分数 </summary>
        public GTextField HitScoreTextField;

        /// <summary> 加载中奖格子的Spine的锚点 </summary>
        public GComponent AnchorObj;

        /// <summary> Spine上的动画播放器 </summary>
        public Animator ObjAnimator;

        /// <summary> 格子中的点击按钮 </summary>
        public GButton SlotBtn;

        /// <summary> 彩金中奖类型 </summary>
        public int BonusType = -1;

        /// <summary> 彩金中奖得分 </summary>
        public long Score;

        /// <summary> 格子的索引 </summary>
        public int Index;
    }
}