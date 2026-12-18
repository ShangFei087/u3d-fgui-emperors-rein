using FairyGUI;
using GameMaker;
using MeiZhouHeiBao_3993;
using PusherEmperorsRein;
using SBoxApi;
using SimpleJSON;
using SlotMaker;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MeiHouWang_3983
{

    public class PageGameMain : MachinePageBase
    {
        public const string pkgName = "MeiHouWang";
        public const string resName = "PageGameMain";

        private const string ControllerPrefab =
            "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Game Controller/Slot Game Main Controller.prefab";

        private GameObject _goGameCtrl;
        private MonoHelper _monoHelper;
        private FguiPoolHelper _fGuiPoolHelper;
        private FguiGObjectPoolHelper _fGuiGObjectPoolHelper;
        private SlotMachineController3983 _slotMachineController;
        private PanelController3983 _panelController;
        private Controller _pageController;
        private GComponent _gOwnerPanel;
        private GComponent _lastAnchorPanelForDispatch;
        private GTextField _freeTimeNum;
        private GTextField _bonusTimeNum;
        private RewardMgr3983 _rewardMgr;
        private int _jackpotMajor;
        private int _jackpotMinor;
        private int _jackpotMini;

        private readonly MiniReelGroup _uiJpMajorCtrl = new MiniReelGroup();
        private readonly MiniReelGroup _uiJpMinorCtrl = new MiniReelGroup();
        private readonly MiniReelGroup _uiJpMiniCtrl = new MiniReelGroup();

        private long TotalBet => MainModel.Instance.contentMD.totalBet;
        private bool _isStopButtonLocked;
        private bool _tipCoinIn;
        private bool _isStoppedSlotMachine;
        private bool _hasNotifiedPagePreloaded;
        private Coroutine _corGameOnce;
        private Coroutine _corGameAuto;
        private Coroutine _corReelsTurn;
        private Coroutine _corGameIdle;
        private Coroutine _corSpeedBorder;

        private const string SpeedBorderPrefab =
            "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/Border/SpeedBorder.prefab";

        private GameObject _speedBorderPrefab;
        private GameObject _speedBorderClone;
        private GComponent _speedBorderAnchor;
        private int _speedBorderColumn = -1;

        private const string GamePagFolder = "Games/Mei Hou Wang 3983/Pag";
        private const float FadeCoverDelay = 0.5f;
        private const float ReturnCoverDelay =1.2f;
        private PagSlotBinding _fadePag;

        private const string NpcPrefabRoot =
            "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/PageGameMain/Npc/";
        private GameObject _npcNormalPrefab;
        private GameObject _npcFreePrefab;
        private GameObject _npcBonusPrefab;
        private GameObject _npcClone;
        private GComponent _npcAnchor;
        private AnimPlayer _npcAnim;
        private string _npcKind;

        /// <summary>对象池是否已初始化，避免重复 Add/PreLoad。</summary>
        private bool _isInitPool = false;
        /// <summary>底部 Panel 是否已就绪（BottomPanelReady）。</summary>
        private bool _isBottomPanelReady;
        /// <summary>对象池 DoTask 是否已全部完成。</summary>
        private bool _isPoolPreloadDone;

        /// <summary>创建主界面，按 3993 的方式实例化控制器预制体，并接上机台 Spin 键。</summary>
        protected override void OnInit()
        {
            contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
            base.OnInit();

            if (UIPackage.GetByName("Common") == null)
            {
                ResourceManager02.Instance.LoadAssetBundleAsync("Assets/GameRes/Games/Common/FGUIs", bundle =>
                {
                    UIPackage.AddPackage(bundle);
                });
            }

            ResourceManager02.Instance.LoadAsset<GameObject>(NpcPrefabRoot + "Normal_Npc.prefab", clone =>
            {
                _npcNormalPrefab = clone;
                if (string.IsNullOrEmpty(_npcKind))
                    ShowNpc("normal");
            });
            ResourceManager02.Instance.LoadAsset<GameObject>(NpcPrefabRoot + "Free_Npc.prefab", clone => _npcFreePrefab = clone);
            ResourceManager02.Instance.LoadAsset<GameObject>(NpcPrefabRoot + "Bonus_Npc.prefab", clone => _npcBonusPrefab = clone);
            ResourceManager02.Instance.LoadAsset<GameObject>(SpeedBorderPrefab, clone =>
            {
                _speedBorderPrefab = clone;
                BindSpeedBorder();
            });
            ResourceManager02.Instance.LoadAsset<GameObject>(ControllerPrefab, clone =>
            {
                if (contentPane == null || contentPane.isDisposed)
                    return;

                _goGameCtrl = UnityEngine.Object.Instantiate(clone);
                _goGameCtrl.name = "Slot Game Main Controller 3983";
                _monoHelper = _goGameCtrl.GetComponent<MonoHelper>();
                _fGuiPoolHelper = _goGameCtrl.transform.Find("Pool").GetComponent<FguiPoolHelper>();
                _fGuiGObjectPoolHelper = _goGameCtrl.transform.Find("GObject Pool").GetComponent<FguiGObjectPoolHelper>();
                _panelController = _goGameCtrl.transform.Find("Panel").GetComponent<PanelController3983>();
                if (_panelController == null)
                    Debug.LogError("[3983] 控制器预制体的 Panel 上没有 PanelController3983");
                _slotMachineController = _goGameCtrl.AddComponent<SlotMachineController3983>();
                isInit = true;
                InitParam();
            });

            machineBtnClickHelper = new MachineButtonClickHelper
            {
                shortClickHandler = new Dictionary<MachineButtonKey, Action<MachineButtonInfo>>
                {
                    [MachineButtonKey.BtnSpin] = _ =>
                    {
                        if (PanelBaseController.ShouldBlockPhysicalSpinInput) return;
                        if (!isReady) return;
                        OnClickSpinButton(new EventData<bool>(PanelEvent.SpinButtonClick, false));
                    },
                },
                longClickHandler = new Dictionary<MachineButtonKey, Action<MachineButtonInfo>>
                {
                    [MachineButtonKey.BtnSpin] = _ =>
                    {
                        if (PanelBaseController.ShouldBlockPhysicalSpinInput) return;
                        if (!isReady) return;
                        OnClickSpinButton(new EventData<bool>(PanelEvent.SpinButtonClick, true));
                    },
                },
            };
        }

        /// <summary>打开主界面，监听屏幕 Spin 和滚轮停稳，再绑定界面。</summary>
        public override void OnOpen(PageName currentPageName, EventData eventData)
        {
            if (_goGameCtrl != null && !_goGameCtrl.activeSelf)
                _goGameCtrl.SetActive(true);

            base.OnOpen(currentPageName, eventData);
            EventCenter.Instance.AddEventListener<EventData>(PanelEvent.ON_PANEL_INPUT_EVENT, OnClickSpinButton);
            EventCenter.Instance.AddEventListener<EventData>(SlotMachineEvent.ON_SLOT_EVENT, OnStopSlot);
            EventCenter.Instance.AddEventListener<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT, OnSlotDetailEvent);
            EventCenter.Instance.AddEventListener<CoinPushSpinParseEventArgs>(SBoxEventHandle.SBOX_COIN_PUSH_SPIN_PARSE, OnCoinPushSpinResultParse);
            InitParam();
        }

        /// <summary>关闭主界面时摘掉监听、停掉协程，并隐藏滚轮控制器。</summary>
        public override void OnClose(EventData eventData = null)
        {
            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_INPUT_EVENT, OnClickSpinButton);
            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_EVENT, OnBottomPanelReadyForPreload);
            EventCenter.Instance.RemoveEventListener<EventData>(SlotMachineEvent.ON_SLOT_EVENT, OnStopSlot);
            EventCenter.Instance.RemoveEventListener<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT, OnSlotDetailEvent);
            HideSpeedBorder();
            EventCenter.Instance.RemoveEventListener<CoinPushSpinParseEventArgs>(SBoxEventHandle.SBOX_COIN_PUSH_SPIN_PARSE, OnCoinPushSpinResultParse);
            StopAllGameCoroutines();
            _fadePag?.Dispose();
            _fadePag = null;
            ClearNpc();
            _rewardMgr?.Dispose();
            _lastAnchorPanelForDispatch = null;
            if (_goGameCtrl != null)
                _goGameCtrl.SetActive(false);
            base.OnClose(eventData);
        }

        /// <summary>绑定押注、滚轮、底部面板、玩法控制器和顶部彩金。未打开时只做预加载绑定。</summary>
        public override void InitParam()
        {
            if (!isInit) return;
            BindSpeedBorder();
            EnsureFadePag();
            if (string.IsNullOrEmpty(_npcKind))
                ShowNpc("normal");

            MainModel.Instance.lineNum = CustomModel.Instance.payLines.Count;
            MainModel.Instance.gameID = 3983;
            MainModel.Instance.gameName = "MeiHouWang3983";
            MainModel.Instance.displayName = "美猴王";
            MainModel.Instance.contentMD = ContentModel.Instance;
            MainModel.Instance.cutomMD = CustomModel.Instance;
            ContentModel.Instance.betIndex = 0;
            ContentModel.Instance.totalBet = SBoxModel.Instance.betList[ContentModel.Instance.betIndex];

            if (ContentModel.Instance.goPayTableLst == null)
            {
                List<GComponent> payTables = new List<GComponent>();
                foreach (string url in CustomModel.Instance.payTable)
                    payTables.Add(UIPackage.CreateObjectFromURL(url).asCom);
                ContentModel.Instance.goPayTableLst = payTables.ToArray();
            }
            // ---------- 2. FairyGUI 对象池（须先于滚轮 Init） ----------
            if (_fGuiPoolHelper != null && !_isInitPool)
            {
                _isInitPool = true;
                _fGuiPoolHelper.Add(TagPoolObject.SymbolHit, CustomModel.Instance.symbolHitEffect.Values.ToList(), "symbol_hit#", 5);
                _fGuiPoolHelper.PreLoad(TagPoolObject.SymbolHit); // 中奖动画
                _fGuiPoolHelper.Add(TagPoolObject.SymbolBorder, CustomModel.Instance.borderEffect, "border#", 15);
                _fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, new List<string>
                {
                    CustomModel.SymbolRewardRoot + "SymbolBonus.prefab",
                    CustomModel.SymbolRewardRoot + "SymbolMul.prefab",
                    CustomModel.SymbolRewardRoot + "SymbolMini.prefab",
                    CustomModel.SymbolRewardRoot + "SymbolMinor.prefab",
                    CustomModel.SymbolRewardRoot + "SymbolMajor.prefab",
                }, "symbol_reward#", 5);
                _fGuiPoolHelper.PreLoad(TagPoolObject.SymbolAppear);
                _fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolAppearEffect.Values.ToList(), "symbol_appear#", 5);
                _fGuiPoolHelper.PreLoad(TagPoolObject.SymbolAppear);
                _fGuiPoolHelper.Add(TagPoolObject.SymbolTrigger, new List<string>
                {
                    "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/LongWild/FirstRowWild.prefab",
                    "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/LongWild/SceondRowWild.prefab",
                    "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/LongWild/ThirdRowWild.prefab",
                }, "symbol_longwild#", 3);
                _fGuiPoolHelper.PreLoad(TagPoolObject.SymbolTrigger);
                _fGuiPoolHelper.Add(TagPoolObject.EffectTrail, BonusMultiplierFly3983.TailPath, "trail_sg#", 15);
                _fGuiPoolHelper.PreLoad(TagPoolObject.EffectTrail);
                _fGuiPoolHelper.Add(TagPoolObject.EffectGlow, BonusMultiplierFly3983.BoomPath, "glow_sg#", 1);
                _fGuiPoolHelper.Add(TagPoolObject.EffectGlow, BonusMultiplierFly3983.PeachPath, "glow_sg#", 2);
                _fGuiPoolHelper.Add(TagPoolObject.EffectGlow, RewardElement3983.ScoreGlowPath, "glow_sg#", 1);
                _fGuiPoolHelper.Add(TagPoolObject.EffectGlow, RewardElement3983.ScoreBurstPath, "glow_sg#", 1);
                _fGuiPoolHelper.PreLoad(TagPoolObject.EffectGlow);
                //_fGuiPoolHelper.Add(TagPoolObject.SymbolBorder, CustomModel.Instance.pantherNormalBorderEffect, "border#", 5);
                //_fGuiPoolHelper.PreLoad(TagPoolObject.SymbolBorder); // 边框
                //_fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolAppearEffect.Values.ToList(), "symbol_appear#", 5);
                //_fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolRewardBonusEffect, "symbol_reward_bonus#", 15);
                //_fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolRewardJpMajorEffect, "symbol_reward_jp#", 1);
                //_fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolRewardJpMinorEffect, "symbol_reward_jp#", 1);
                //_fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolRewardJpMiniEffect, "symbol_reward_jp#", 1);
                //_fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolFreeConvertEffect.Values.ToList(), "symbol_free#", 5);
                //_fGuiPoolHelper.PreLoad(TagPoolObject.SymbolAppear); // 落下后图标静止动画 / 免费转豹

                //_fGuiPoolHelper.Add(TagPoolObject.EffectTrail, CustomModel.Instance.trailFgEffect, "trail_fg#", 10);
                //_fGuiPoolHelper.Add(TagPoolObject.EffectTrail, CustomModel.Instance.trailNgEffect, "trail_ng#", 3);
                //_fGuiPoolHelper.Add(TagPoolObject.EffectTrail, CustomModel.Instance.trailSgEffect, "trail_sg#", 3);
                //_fGuiPoolHelper.PreLoad(TagPoolObject.EffectTrail);
                //_fGuiPoolHelper.Add(TagPoolObject.EffectGlow, CustomModel.Instance.glowSgEffect, "glow_sg#", 4);
                //_fGuiPoolHelper.PreLoad(TagPoolObject.EffectGlow);
                //PrewarmSmallGameNumPool();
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


            MachineDataController3983.Instance.init();
            GComponent gSlotMachine = contentPane.GetChild("slotMachine").asCom;
            GComponent gReels = gSlotMachine.GetChild("reels").asCom;
            GComponent gSlotCover = gSlotMachine.GetChild("slotCover").asCom;
            GComponent gPlayLines = gSlotMachine.GetChild("playLines").asCom;
            GComponent gFrame = contentPane.GetChild("anchorFrame").asCom;
            _slotMachineController.Init(gSlotCover, gPlayLines, gReels, gFrame, _fGuiPoolHelper, _fGuiGObjectPoolHelper);

         

            _gOwnerPanel = contentPane.GetChild("panel").asCom;
            ContentModel.Instance.goAnthorPanel = _gOwnerPanel;
            MainModel.Instance.contentMD.goAnthorPanel = _gOwnerPanel;
            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_EVENT, OnBottomPanelReadyForPreload);
            EventCenter.Instance.AddEventListener<EventData>(PanelEvent.ON_PANEL_EVENT, OnBottomPanelReadyForPreload);
            TryTriggerAnchorPanelChange();
            TryNotifyPagePreloaded();
            if (!isOpen) return;

            _pageController = contentPane.GetController("pageControl");
            _pageController.selectedIndex = 0;
            _freeTimeNum = contentPane.GetChild("freeTimeBox").asCom.GetChild("TimeNum").asTextField;
            _bonusTimeNum = contentPane.GetChild("bonusTimeBox").asCom.GetChild("n1").asTextField;
            _freeTimeNum.text = "0";
            _bonusTimeNum.text = "0";
            GComponent gRewardSlotMachine = contentPane.GetChild("rewardSlotMachine")?.asCom;
            if (gRewardSlotMachine != null)
            {
                gRewardSlotMachine.visible = false;
                _rewardMgr ??= new RewardMgr3983();
                _rewardMgr.Init(gRewardSlotMachine, contentPane, _monoHelper, _fGuiPoolHelper);
                _rewardMgr.SetPanel(_panelController);
                _rewardMgr.SetVisible(false);
            }

            _uiJpMajorCtrl.Init("Major", contentPane.GetChild("jpMajor").asCom.GetChild("reels").asList, "N0");
            _uiJpMinorCtrl.Init("Minor", contentPane.GetChild("jpMinor").asCom.GetChild("reels").asList, "N0");
            _uiJpMiniCtrl.Init("Mini", contentPane.GetChild("jpMini").asCom.GetChild("reels").asList, "N0");
            ERPushMachineDataManager02.Instance.RequestGetJpContribution(res =>
            {
                JSONNode jsonNode = JSONNode.Parse((string)res);
                if ((int)jsonNode["code"] != 0) return;
                RememberJackpot((int)jsonNode["major"], (int)jsonNode["minor"], (int)jsonNode["mini"]);
            });

            isReady = true;
        }

        /// <summary>处理 Spin：空闲时开转，转动中急停，自动中取消自动。</summary>
        private void OnClickSpinButton(EventData eventData)
        {
            if (eventData.name != PanelEvent.SpinButtonClick) return;
            if (_isStopButtonLocked) return;

            bool isLongClick = (bool)eventData.value;
            switch (ContentModel.Instance.btnSpinState)
            {
                case SpinButtonState.Stop:
                    if (ContentModel.Instance.isSpin) return;
                    if (ContentModel.Instance.inBonusGame)
                    {
                        _rewardMgr?.StartRoll();
                        break;
                    }
                    ContentModel.Instance.isSpin = true;
                    LockStopButton();
                    if (isLongClick)
                    {
                        ContentModel.Instance.isAuto = true;
                        StartGameAuto(ContinueGameWhenCompleted, StopGameWhenError);
                    }
                    else
                    {
                        StartGameOnce(ContinueGameWhenCompleted, StopGameWhenError);
                    }
                    break;
                case SpinButtonState.Spin:
                    if (!ContentModel.Instance.isSpin) return;
                    if (ContentModel.Instance.inBonusGame)
                    {
                        if (_rewardMgr != null && _rewardMgr.IsRolling)
                            _rewardMgr.StartStop(false);
                        break;
                    }
                    LockStopButton();
                    _slotMachineController.isStopImmediately = true;
                    break;
                case SpinButtonState.Auto:
                    ContentModel.Instance.isSpin = true;
                    ContentModel.Instance.isAuto = false;
                    ContentModel.Instance.btnSpinState = SpinButtonState.Spin;
                    break;
            }
        }

        /// <summary>启动一局普通旋转。</summary>
        private void StartGameOnce(Action successCallback = null, Action<string> errorCallback = null)
        {
            ContentModel.Instance.totalPlaySpins = 1;
            ContentModel.Instance.remainPlaySpins = 1;
            if (_corGameOnce != null) _monoHelper.StopCoroutine(_corGameOnce);
            _corGameOnce = _monoHelper.StartCoroutine(GameOnce(successCallback, errorCallback));
        }

        /// <summary>启动自动旋转，直到玩家取消或本局报错。</summary>
        private void StartGameAuto(Action successCallback = null, Action<string> errorCallback = null)
        {
            if (_corGameAuto != null) _monoHelper.StopCoroutine(_corGameAuto);
            _corGameAuto = _monoHelper.StartCoroutine(GameAuto(successCallback, errorCallback));
        }

        /// <summary>自动模式下反复调用单局旋转。</summary>
        private IEnumerator GameAuto(Action successCallback, Action<string> errorCallback)
        {
            bool isErr = false;
            while (ContentModel.Instance.isAuto && !ContentModel.Instance.isRequestToStop)
            {
                yield return GameOnce(null, err =>
                {
                    isErr = true;
                    errorCallback?.Invoke(err);
                });
                if (isErr) yield break;
                yield return new WaitForSeconds(0.1f);
            }

            ContentModel.Instance.isRequestToStop = false;
            ContentModel.Instance.isAuto = false;
            successCallback?.Invoke();
        }

        /// <summary>普通局：校验机台和积分，打一局。触发免费后交给 FreeSpinTrigger，不再往下转。</summary>
        private IEnumerator GameOnce(Action successCallback, Action<string> errorCallback)
        {
            if (!SBoxModel.Instance.isMachineActive)
            {
                errorCallback?.Invoke(I18nMgr.language == I18nLang.cn
                    ? "请激活机台"
                    : "<size=24>Machine not activated!</size>");
                yield break;
            }

            if (SBoxModel.Instance.myCredit < TotalBet)
            {
                _tipCoinIn = true;
                errorCallback?.Invoke(I18nMgr.language == I18nLang.cn
                    ? "积分不足，请先充值"
                    : "<size=15>Balance is insufficient, please recharge first</size>");
                yield break;
            }

            bool isBreak = false;
            string errMsg = "";
            yield return PlayResolvedRound(false, err =>
            {
                errMsg = err;
                isBreak = true;
            });
            if (isBreak)
            {
                errorCallback?.Invoke(errMsg);
                yield break;
            }

            if (ContentModel.Instance.isFreeSpinTrigger)
            {
                _slotMachineController.SkipWinLine(true);
                _slotMachineController.ShowSymbolEffect(
                    TagPoolObject.SymbolHit,
                    new List<int> { CustomModel.SymbolScatter },
                    true,
                    CustomModel.SymbolScatter,
                    true);
                yield return _slotMachineController.SlotWaitForSeconds(1.333f);
                yield return FreeSpinTrigger(successCallback, errorCallback);
                yield break;
            }

            if (ContentModel.Instance.isBonusSpinTrigger)
            {
                _slotMachineController.SkipWinLine(true);
                _slotMachineController.ShowSymbolEffect(
                    TagPoolObject.SymbolHit,
                    new List<int> { CustomModel.SymbolBonus },
                    true,
                    CustomModel.SymbolBonus,
                    true);
                yield return _slotMachineController.SlotWaitForSeconds(1.333f);
                _slotMachineController.SkipWinLine(true);
                bool triggerClosed = false;
                PageManager.Instance.OpenPageAsync(PageName.MeiHouWangPopupSmallGameTrigger,
                    null, _ => triggerClosed = true);
                yield return new WaitUntil(() => triggerClosed);
                yield return BonusGame(successCallback, errorCallback);
                yield break;
            }

            if (ContentModel.Instance.winList.Count > 0 && !ContentModel.Instance.isAuto)
            {
                if (_corGameIdle != null) _monoHelper.StopCoroutine(_corGameIdle);
                _corGameIdle = _monoHelper.StartCoroutine(
                    _slotMachineController.ShowWinListAwayDuringIdle(ContentModel.Instance.winList));
            }

            _slotMachineController.isStopImmediately = false;
            ContentModel.Instance.gameState = GameState.Idle;
            successCallback?.Invoke();
        }

        /// <summary>下一把开始前关掉遮罩、收回中奖特效，并停掉待机循环。</summary>
        private void OnGameReset()
        {
            _isStoppedSlotMachine = false;
            _slotMachineController.isStopImmediately = false;
            if (_corGameIdle != null)
            {
                _monoHelper.StopCoroutine(_corGameIdle);
                _corGameIdle = null;
            }

            _slotMachineController.CloseSlotCover();
            _slotMachineController.SkipWinLine(true);
            _slotMachineController.ClearLongWildColumns();
            HideSpeedBorder();
        }

        /// <summary>请求一局、滚动停轮、入账并播放中奖线。免费局按 Wild 所在行播放长 Wild。</summary>
        private IEnumerator PlayResolvedRound(bool expandWild, Action<string> errorCallback)
        {
            ContentModel.Instance.winList.Clear();
            ContentModel.Instance.baseGameWinCredit = 0;
            ContentModel.Instance.gameState = ContentModel.Instance.inFreeGame ? GameState.FreeSpin : GameState.Spin;
            OnGameReset();
            _slotMachineController.BeginTurn();

            bool isNext = false;
            bool isBreak = false;
            string errMsg = "";
            if (ApplicationSettings.Instance.isMock)
            {
                yield return RequestSlotSpinFromMock(() => isNext = true, err =>
                {
                    errMsg = err;
                    isNext = true;
                    isBreak = true;
                });
            }
            else
            {
                yield return RequestSlotSpinFromMachine(() => isNext = true, err =>
                {
                    errMsg = err;
                    isNext = true;
                    isBreak = true;
                });
            }

            if (isBreak)
            {
                errorCallback?.Invoke(errMsg);
                yield break;
            }

            isNext = false;
            _slotMachineController.BeginSpin();
            SetSpinButtonRolling();

            if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
            if (_slotMachineController.isStopImmediately)
            {
                _corReelsTurn = _monoHelper.StartCoroutine(_slotMachineController.TurnReelsOnce(
                    ContentModel.Instance.strDeckRowCol, () => isNext = true));
            }
            else
            {
                _corReelsTurn = _monoHelper.StartCoroutine(_slotMachineController.TurnReelsNormal(
                    ContentModel.Instance.strDeckRowCol, () => isNext = true));
                yield return new WaitUntil(() => isNext || _slotMachineController.isStopImmediately);
                if (_slotMachineController.isStopImmediately && !isNext)
                {
                    _monoHelper.StopCoroutine(_corReelsTurn);
                    _corReelsTurn = _monoHelper.StartCoroutine(
                        _slotMachineController.ReelsToStopOrTurnOnce(() => isNext = true));
                }
            }

            yield return new WaitUntil(() => isNext);
            SetSpinButtonSpinGray();
            bool playedLongWild = false;
            if (expandWild)
                playedLongWild = _slotMachineController.PlayLongWild();

            long winCredit = ContentModel.Instance.baseGameWinCredit;
            if (winCredit > 0)
            {
                MainBlackboardController.Instance.AddMyTempCredit(winCredit, true, true);
                _slotMachineController.SendTotalWinCreditEvent(ContentModel.Instance.winList);
            }

            if (playedLongWild)
            {
                yield return _slotMachineController.SlotWaitForSeconds(1.6f);
                _slotMachineController.FinishLongWild();
            }

            if (ContentModel.Instance.winList.Count > 0 && HasScatterOrBonus())
                yield return _slotMachineController.SlotWaitForSeconds(1.5f);

            if (ContentModel.Instance.winList.Count > 0)
            {
                PlayNpcWin();
                yield return _slotMachineController.ShowSymbolWinBySetting(
                    _slotMachineController.GetTotalSymbolWin(ContentModel.Instance.winList),
                    true,
                    SpinWinEvent.TotalWinLine);
                yield return _slotMachineController.SlotWaitForSeconds(0.5f);
            }

            WinLevelType winLevelType = GetBigWinType();
            if (winLevelType != WinLevelType.None)
                yield return BigWinPopup(winLevelType, ContentModel.Instance.baseGameWinCredit);
        }

        /// <summary>停稳后的牌面是否有 Scatter 或 Bonus。它们的落地动画要先播完再接线奖。</summary>
        bool HasScatterOrBonus()
        {
            if (_slotMachineController == null)
                return false;
            for (int col = 0; col < _slotMachineController.column; col++)
            {
                for (int rowIndex = 0; rowIndex < _slotMachineController.row; rowIndex++)
                {
                    SymbolBase symbol = _slotMachineController.GetVisibleSymbolFromDeck(col, rowIndex);
                    if (symbol == null)
                        continue;
                    if (symbol.number == CustomModel.SymbolScatter || symbol.number == CustomModel.SymbolBonus)
                        return true;
                }
            }

            return false;
        }

        /// <summary>按本局赢分与押注倍数计算 Big / Huge / Massive。</summary>
        private WinLevelType GetBigWinType()
        {
            long win = ContentModel.Instance.baseGameWinCredit;
            long totalBet = ContentModel.Instance.totalBet;
            WinLevelType level = WinLevelType.None;
            List<WinMultiple> list = CustomModel.Instance.winLevelMultiple;
            for (int i = 0; i < list.Count; i++)
            {
                if (win > totalBet * list[i].multiple)
                    level = list[i].winLevelType;
            }

            return level;
        }

        /// <summary>打开大奖弹窗，关闭后再继续后续流程。</summary>
        private IEnumerator BigWinPopup(WinLevelType winLevelType, long winCredit)
        {
            bool isNext = false;
            _slotMachineController.CloseSlotCover();
            _slotMachineController.SkipWinLine(true);
            PageManager.Instance.OpenPageAsync(PageName.MeiHouWangPopupBigWin,
                new EventData<Dictionary<string, object>>("", new Dictionary<string, object>
                {
                    ["baseGameWinCredit"] = winCredit,
                    ["WinType"] = winLevelType,
                }),
                _ => isNext = true);
            yield return new WaitUntil(() => isNext);
        }

        /// <summary>模拟开奖：按 3993 的方式取下一份 JSON，解析牌面和中奖线，再扣掉本局押注。</summary>
        private IEnumerator RequestSlotSpinFromMock(Action successCallback, Action<string> errorCallback)
        {
            bool isNext = false;
            bool isBreak = false;
            JSONNode resNode = null;

            MachineDataController3983.Instance.RequestSlotSpinFromMock(TotalBet, res =>
            {
                resNode = res;
                isNext = true;
            }, err =>
            {
                errorCallback?.Invoke(err.msg);
                isNext = true;
                isBreak = true;
            });

            yield return new WaitUntil(() => isNext);
            if (isBreak) yield break;

            if (!MachineDataController3983.Instance.ParseSlotSpin(resNode))
            {
                errorCallback?.Invoke("模拟数据解析失败");
                yield break;
            }

            if (!ContentModel.Instance.inFreeGame && !ContentModel.Instance.inBonusGame)
                MainBlackboardController.Instance.MinusMyTempCredit(TotalBet, true, false);
            successCallback?.Invoke();
        }

        /// <summary>免费触发：弹窗、切免费界面，再跑完整段免费和结算。</summary>
        private IEnumerator FreeSpinTrigger(Action successCallback, Action<string> errorCallback)
        {
            ContentModel.Instance.isFreeSpinTrigger = false;
            bool opened = false;
            PageManager.Instance.OpenPageAsync(PageName.MeiHouWangPopupFreeSpinTrigger,
                new EventData<int>("", ContentModel.Instance.freeSpinTotalTimes),
                _ => opened = true);
            yield return new WaitUntil(() => opened);
            yield return PlayPageFade("NormalToFree.pag", () =>
            {
                ShowNpc("free");
                ContentModel.Instance.inFreeGame = true;
                if (_pageController != null)
                    _pageController.selectedIndex = 1;
                RefreshFreeTime();
            });
            if (ApplicationSettings.Instance.isMock)
                MachineDataController3983.Instance.QueueFreeSpins(ContentModel.Instance.freeSpinRemainTimes);
            yield return FreeGameSpin(successCallback, errorCallback);
        }

        /// <summary>按剩余次数循环免费单局，结束后打开结算并回到普通游戏。</summary>
        private IEnumerator FreeGameSpin(Action successCallback, Action<string> errorCallback)
        {
            while (ContentModel.Instance.freeSpinRemainTimes > 0 && !ContentModel.Instance.isRequestToStop)
            {
                ContentModel.Instance.freeSpinRemainTimes--;
                RefreshFreeTime();
                bool isBreak = false;
                yield return FreeSpinOnce(err =>
                {
                    errorCallback?.Invoke(err);
                    isBreak = true;
                });
                if (isBreak) yield break;
                ContentModel.Instance.freeSpinWinCredit += ContentModel.Instance.baseGameWinCredit;
            }

            bool opened = false;
            PageManager.Instance.OpenPageAsync(PageName.MeiHouWangPopupFreeSpinExit,
                new EventData<long>("", ContentModel.Instance.freeSpinWinCredit),
                _ => opened = true);
            yield return new WaitUntil(() => opened);
            yield return PlayPageFade("FreeToNormal.pag", () =>
            {
                ShowNpc("normal");
                ContentModel.Instance.inFreeGame = false;
                ContentModel.Instance.freeSpinRemainTimes = 0;
                if (_pageController != null)
                    _pageController.selectedIndex = 0;
                RefreshFreeTime();
            }, ReturnCoverDelay);
            _slotMachineController.isStopImmediately = false;
            ContentModel.Instance.gameState = GameState.Idle;
            successCallback?.Invoke();
        }

        /// <summary>免费单局：不扣押注，停轮后按 Wild 所在行播放长 Wild，再播线奖。</summary>
        private IEnumerator FreeSpinOnce(Action<string> errorCallback)
        {
            bool isBreak = false;
            string errMsg = "";
            yield return PlayResolvedRound(true, err =>
            {
                errMsg = err;
                isBreak = true;
            });
            if (isBreak)
                errorCallback?.Invoke(errMsg);
        }

        /// <summary>彩金重转。转盘是 rewardSlotMachine，落点按 BonusData 的锁定轮次。</summary>
        private IEnumerator BonusGame(Action successCallback, Action<string> errorCallback)
        {
            ContentModel.Instance.isBonusSpinTrigger = false;
            if (_rewardMgr == null)
            {
                errorCallback?.Invoke("找不到 rewardSlotMachine");
                yield break;
            }

            ContentModel.Instance.inBonusGame = true;
            ContentModel.Instance.isBonusFinish = false;
            ContentModel.Instance.bonusWinCredit = 0;
            yield return PlayPageFade("NormalToReward.pag", () =>
            {
                ShowNpc("bonus");
                _rewardMgr.SetVisible(true);
                if (_pageController != null)
                    _pageController.selectedIndex = 2;
            });
            _rewardMgr.SetJackpot(_jackpotMini, _jackpotMinor, _jackpotMajor);
            _rewardMgr.Enter(ContentModel.Instance.BonusData);
            ContentModel.Instance.isSpin = false;
            ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
            _panelController?.ChangButtonNo(true);
            UnlockStopButton();
            if (ContentModel.Instance.isAuto)
                _rewardMgr.StartRoll();

            yield return new WaitUntil(() => ContentModel.Instance.isBonusFinish);
            bool resultClosed = false;
            PageManager.Instance.OpenPageAsync(PageName.MeiHouWangPopupSmallGameResult,
                new EventData<long>("", ContentModel.Instance.bonusWinCredit),
                _ => resultClosed = true);
            yield return new WaitUntil(() => resultClosed);
            yield return PlayPageFade("RewardToNormal.pag", () =>
            {
                ShowNpc("normal");
                if (ContentModel.Instance.bonusWinCredit > 0)
                    MainBlackboardController.Instance.AddMyTempCredit(ContentModel.Instance.bonusWinCredit, true, true);
                ContentModel.Instance.inBonusGame = false;
                ContentModel.Instance.isBonusFinish = false;
                _rewardMgr.ResetBoard();
                _rewardMgr.SetVisible(false);
                if (_pageController != null)
                    _pageController.selectedIndex = 0;
            }, ReturnCoverDelay);
            ContentModel.Instance.gameState = GameState.Idle;
            successCallback?.Invoke();
        }

        void RememberJackpot(int major, int minor, int mini)
        {
            _jackpotMajor = major;
            _jackpotMinor = minor;
            _jackpotMini = mini;
            _uiJpMajorCtrl.SetData(major);
            _uiJpMinorCtrl.SetData(minor);
            _uiJpMiniCtrl.SetData(mini);
        }

        /// <summary>刷新免费剩余次数。普通局显示 0。</summary>
        private void RefreshFreeTime()
        {
            if (_freeTimeNum == null) return;
            _freeTimeNum.text = ContentModel.Instance.inFreeGame
                ? ContentModel.Instance.freeSpinRemainTimes.ToString()
                : "0";
        }

        /// <summary>机台开奖：请求回包，拆成盘面和中奖线，扣押注并刷新彩金数字。</summary>
        private IEnumerator RequestSlotSpinFromMachine(Action successCallback, Action<string> errorCallback)
        {
            long totalBet = TotalBet;
            bool isNext = false;
            JSONNode resNode = null;

            ERPushMachineDataManager02.Instance.RequestCoinPushSpin(res =>
            {
                resNode = JSONNode.Parse((string)res);
                isNext = true;
            });

            yield return new WaitUntil(() => isNext);
            isNext = false;

            if (resNode == null || resNode["Matrix"] == null)
            {
                errorCallback?.Invoke("机台回包没有盘面");
                yield break;
            }

            SBoxJackpotData sBoxJackpotData = new SBoxJackpotData
            {
                Lottery = new int[3],
                JackpotOut = new int[3],
                Jackpotlottery = new int[3],
                JackpotOld = new int[3]
            };

            if (!ContentModel.Instance.inFreeGame && !ContentModel.Instance.inBonusGame)
                MainBlackboardController.Instance.MinusMyTempCredit(totalBet, true, false);
            if (!MachineDataController3983.Instance.ParseSlotSpin(totalBet, resNode, sBoxJackpotData))
            {
                errorCallback?.Invoke("机台数据解析失败");
                yield break;
            }

            ERPushMachineDataManager02.Instance.RequestGetJpContribution(res =>
            {
                JSONNode data = JSONNode.Parse((string)res);
                if ((int)data["code"] != 0)
                {
                    isNext = true;
                    return;
                }

                sBoxJackpotData.JackpotOut[0] = (int)data["major"];
                sBoxJackpotData.JackpotOut[1] = (int)data["minor"];
                sBoxJackpotData.JackpotOut[2] = (int)data["mini"];
                isNext = true;
            });

            yield return new WaitUntil(() => isNext);
            MachineDataController3983.Instance.ApplyJackpotContribution(sBoxJackpotData);
            RememberJackpot(
                MachineDataController3983.Instance.LastJackpotMajor,
                MachineDataController3983.Instance.LastJackpotMinor,
                MachineDataController3983.Instance.LastJackpotMini);
            successCallback?.Invoke();
        }

        /// <summary>整数协议体交给 MachineDataController 拆成 JSON。</summary>
        private void OnCoinPushSpinResultParse(CoinPushSpinParseEventArgs e)
        {
            e.Result = MachineDataController3983.ParseCoinPushSpinPayload(e.Data, e.StartPos);
        }

        /// <summary>一局正常结束后回到可再次 Spin 的状态。</summary>
        private void ContinueGameWhenCompleted()
        {
            ContentModel.Instance.isSpin = false;
            ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
            UnlockStopButton();
            ContentModel.Instance.gameState = GameState.Idle;
        }

        /// <summary>开转失败时恢复空闲，并把错误提示弹出来。</summary>
        private void StopGameWhenError(string msg)
        {
            ContentModel.Instance.isSpin = false;
            ContentModel.Instance.isAuto = false;
            ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
            UnlockStopButton();
            ContentModel.Instance.gameState = GameState.Idle;
            if (string.IsNullOrEmpty(msg)) return;
            TipPopupHandler.Instance.OpenPopupOnce(I18nMgr.T(msg));
        }

        /// <summary>锁定 Spin，避免停轮过程中重复开转。</summary>
        private void LockStopButton()
        {
            _isStopButtonLocked = true;
            if (MainModel.Instance.panel is PanelBaseController panel)
                panel.SetSpinButtonLocked(true);
        }

        /// <summary>解除 Spin 锁定。</summary>
        private void UnlockStopButton()
        {
            _isStopButtonLocked = false;
            if (MainModel.Instance.panel is PanelBaseController panel)
                panel.SetSpinButtonLocked(false);
        }

        /// <summary>滚轮开始转：显示 Spin 或 Auto，并允许急停。</summary>
        private void SetSpinButtonRolling()
        {
            ContentModel.Instance.btnSpinState = ContentModel.Instance.isAuto
                ? SpinButtonState.Auto
                : SpinButtonState.Spin;
            UnlockStopButton();
        }

        /// <summary>滚轮停稳后按钮变灰，押注保持锁住。</summary>
        private void SetSpinButtonSpinGray()
        {
            ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
            LockStopButton();
            _panelController?.ChangButtonNo(true);
        }

        /// <summary>记录主盘是否已经全部停稳。</summary>
        private void OnStopSlot(EventData res)
        {
            if (res.name == SlotMachineEvent.StoppedSlotMachine)
            {
                _isStoppedSlotMachine = true;
                HideSpeedBorder();
            }
        }

        void BindSpeedBorder()
        {
            if (_speedBorderPrefab == null || contentPane == null || contentPane.isDisposed)
                return;
            GComponent anchor = contentPane.GetChild("anchorSpeedBorder")?.asCom;
            if (anchor == null || _speedBorderAnchor == anchor)
                return;
            GameCommon.FguiUtils.DeleteWrapper(_speedBorderAnchor);
            _speedBorderClone = UnityEngine.Object.Instantiate(_speedBorderPrefab);
            _speedBorderAnchor = anchor;
            GameCommon.FguiUtils.AddWrapper(anchor, _speedBorderClone);
            anchor.visible = false;
        }

        void OnSlotDetailEvent(EventData res)
        {
            if (res.name != SlotMachineEvent.PrepareStoppedReel)
                return;
            if (_slotMachineController == null || _slotMachineController.isStopImmediately)
                return;
            int column = (int)res.value;
            if (column < 0 || column >= _slotMachineController.column)
                return;
            _speedBorderColumn = column;
            if (_corSpeedBorder == null)
                _corSpeedBorder = _monoHelper.StartCoroutine(ShowSpeedBorder());
        }

        IEnumerator ShowSpeedBorder()
        {
            BindSpeedBorder();
            if (_speedBorderAnchor == null || _speedBorderColumn < 0 || _isStoppedSlotMachine)
            {
                _corSpeedBorder = null;
                yield break;
            }

            int shown = _speedBorderColumn;
            _speedBorderAnchor.visible = false;
            _speedBorderAnchor.xy = _slotMachineController.SymbolCenterToNodeLocalPos(shown, 1, _speedBorderAnchor.parent);
            _speedBorderAnchor.visible = true;
            while (!_isStoppedSlotMachine)
            {
                int target = _speedBorderColumn;
                if (target != shown && target >= 0 && target < _slotMachineController.column)
                {
                    _speedBorderAnchor.TweenMove(
                        _slotMachineController.SymbolCenterToNodeLocalPos(target, 1, _speedBorderAnchor.parent), 0.5f);
                    shown = target;
                }
                yield return null;
            }

            if (_speedBorderAnchor != null)
                _speedBorderAnchor.visible = false;
            _speedBorderColumn = -1;
            _corSpeedBorder = null;
        }

        void EnsureFadePag()
        {
            if (contentPane == null)
                return;
            GComponent anchor = contentPane.GetChild("anchorPagFade")?.asCom;
            if (anchor == null)
                return;
            _fadePag ??= new PagSlotBinding("3983fade", GamePagFolder);
            _fadePag.EnsureSlot(anchor);
        }

        /// <summary>播过场。画面挡住后再切页；整段结束后协程才返回。</summary>
        IEnumerator PlayPageFade(string pagFile, Action onCovered, float coverDelay = FadeCoverDelay)
        {
            const float startTimeout = 2f;
            const float finishTimeout = 8f;
            EnsureFadePag();
            _fadePag?.StopWithDefaults();
            bool started = false;
            bool finished = false;
            bool failed = false;
            bool played = _fadePag != null && _fadePag.Play(
                pagFile,
                1,
                PagPlayLayout.Center,
                PagPresentationDefaults.DisplayScale,
                new PagPlayCallbacks(
                    onStarted: () => started = true,
                    onFinished: () => finished = true,
                    onFailed: () => failed = true,
                    startedTimeoutSec: startTimeout,
                    finishedTimeoutSec: finishTimeout,
                    stopAfterFinished: true));
            if (!played)
            {
                _fadePag?.StopWithDefaults();
                onCovered?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            while (!started && !finished && !failed && elapsed < startTimeout)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            elapsed = 0f;
            while (!finished && !failed && elapsed < coverDelay)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            onCovered?.Invoke();

            elapsed = 0f;
            while (!finished && !failed && elapsed < finishTimeout)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            _fadePag?.StopWithDefaults();
        }

        void ShowNpc(string kind)
        {
            if (contentPane == null)
                return;
            GameObject prefab = kind == "free" ? _npcFreePrefab : kind == "bonus" ? _npcBonusPrefab : _npcNormalPrefab;
            GComponent anchor = contentPane.GetChild("anchorNpc")?.asCom;
            if (prefab == null || anchor == null)
                return;
            if (_npcKind == kind && _npcAnchor == anchor && _npcClone != null)
                return;

            _npcAnim?.DetachAll();
            GameCommon.FguiUtils.DeleteWrapper(_npcAnchor);
            _npcClone = UnityEngine.Object.Instantiate(prefab);
            _npcAnchor = anchor;
            _npcKind = kind;
            GameCommon.FguiUtils.AddWrapper(anchor, _npcClone);
            _npcAnim = new AnimPlayer(_npcClone);
            _npcAnim.Play("idle", true);
        }

        void PlayNpcWin()
        {
            _npcAnim?.Play("win");
        }

        void ClearNpc()
        {
            _npcAnim?.DetachAll();
            _npcAnim = null;
            GameCommon.FguiUtils.DeleteWrapper(_npcAnchor);
            _npcAnchor = null;
            _npcClone = null;
            _npcKind = null;
        }

        void HideSpeedBorder()
        {
            _speedBorderColumn = -1;
            if (_corSpeedBorder != null && _monoHelper != null)
            {
                _monoHelper.StopCoroutine(_corSpeedBorder);
                _corSpeedBorder = null;
            }
            if (_speedBorderAnchor != null)
                _speedBorderAnchor.visible = false;
        }

        /// <summary>底部面板就绪后通知 Loading，本页预加载可以结束。</summary>
        private void OnBottomPanelReadyForPreload(EventData res)
        {
            if (res == null || res.name != PanelEvent.BottomPanelReady) return;
            int gameId = Convert.ToInt32(res.value);
            if (gameId != 3983) return;

            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_EVENT, OnBottomPanelReadyForPreload);
            _isBottomPanelReady = true;
            TryNotifyPagePreloaded();
        }

        /// <summary>把底部面板锚点交给面板控制器，同一次锚点不重复派发。</summary>
        private void TryTriggerAnchorPanelChange()
        {
            if (_gOwnerPanel == null) return;
            if (ReferenceEquals(_lastAnchorPanelForDispatch, _gOwnerPanel)) return;
            _lastAnchorPanelForDispatch = _gOwnerPanel;
            EventCenter.Instance.EventTrigger<EventData>(PanelEvent.ON_PANEL_EVENT,
                new EventData<GComponent>(PanelEvent.AnchorPanelChange, _gOwnerPanel));
        }

        /// <summary>滚轮绑定完成后通知 Loading，本页可以结束预加载。</summary>
        private void TryNotifyPagePreloaded()
        {
            if (!_isBottomPanelReady || !_isPoolPreloadDone) return;
            if (_hasNotifiedPagePreloaded) return;
            _hasNotifiedPagePreloaded = true;
            preLoadedCallback?.Invoke();
        }
        /// <summary>停掉单局、自动、滚轮和中奖线协程。</summary>
        private void StopAllGameCoroutines()
        {
            if (_monoHelper == null) return;
            if (_corGameOnce != null) _monoHelper.StopCoroutine(_corGameOnce);
            if (_corGameAuto != null) _monoHelper.StopCoroutine(_corGameAuto);
            if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
            if (_corGameIdle != null) _monoHelper.StopCoroutine(_corGameIdle);
            _corGameOnce = null;
            _corGameAuto = null;
            _corReelsTurn = null;
            _corGameIdle = null;
        }
    }
}
