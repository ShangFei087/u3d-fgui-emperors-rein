using FairyGUI;
using GameMaker;
using HuoYanGongNiu_3995;
using Newtonsoft.Json;
using PusherEmperorsRein;
using SBoxApi;
using SimpleJSON;
using SlotMaker;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using _spinWEMD = SlotMaker.SpinWinEffectSettingModel;

namespace ZhongGuoGuDao_3990
{
    public class GameConfigRoot
    {
        [JsonProperty("game_id")] public int GameId;

        [JsonProperty("game_name")] public string GameName;

        [JsonProperty("display_name")] public string DisplayName;

        [JsonProperty("bet_lst")] public int[] BetList;

        [JsonProperty("Wheel_Data")] public int[] InitalWheel;

        [JsonProperty("win_level_multiple")] public Dictionary<string, long> WinLevelMultiple { get; set; }

        [JsonProperty("symbol_paytable")] public Dictionary<string, PayTableSymbolInfo> SymbolPaytable { get; set; }

        [JsonProperty("pay_lines")] public List<List<int>> pay_lines { get; set; }
    }


    public class PageGameMain : MachinePageBase //: PageBase
    {
        public const string pkgName = "ZhongGuoGuDao_3990";
        public const string resName = "PageGameMain";

        private SlotMachineController3990 slotMachineCtrl;
        private GComponent slotCover, gOwnerPanel, gPlayLines, gFrame;

        //游戏控制
        private GameObject goGameCtrl;
        private MonoHelper mono;
        private FguiPoolHelper fguiPoolHelper;
        private FguiGObjectPoolHelper gObjectPoolHelper;
        private PanelController3990 _panelCtrl;
        PayTableController payTableController = new PayTableController();
        private GameSoundController3990 _gameSoundController = null;
        private Coroutine corGameOnce, corGameIdel, corReelsTurn;

        // 开始游戏
        private bool _tipCoinIn = false;

        long TotalBet => (long)MainModel.Instance.contentMD.totalBet;

        private new bool isInit = false;        //是否初始化
        private bool isInitPool = false;
        private bool tipCoinIn = false; //提示硬币输入
        private bool isStoppedSlotMachine = false;

        bool isAddCreditAnim => !(slotMachineCtrl.isStopImmediately == true || SBoxModel.Instance.isCoinOutImmediately);
        private EventData _data = null;

        const string CACHE_TOTAL_JP_MAJOR_CONTRIBUTION = "CACHE_TOTAL_JP_MAJOR_CONTRIBUTION";
        const string CACHE_TOTAL_JP_GRAND_CONTRIBUTION = "CACHE_TOTAL_JP_GRAND_CONTRIBUTION";

        /// <summary>底部 Panel 是否已就绪（BottomPanelReady）。</summary>
        private bool _isBottomPanelReady;
        /// <summary>对象池 DoTask 是否已全部完成。</summary>
        private bool _isPoolPreloadDone;
        /// <summary>是否已向 PageManager 派发过 preLoadedCallback。</summary>
        private bool _hasNotifiedPagePreloaded;

        private bool _isStopButtonLocked;


        /// <summary>没有本地档时，等 20200 带回同步游标再开转。</summary>
        private Coroutine _corWaitFreeSync;

        //彩金
        MiniReelGroup uiJPMajorCtrl = new MiniReelGroup();
        MiniReelGroup uiJPMinorCtrl = new MiniReelGroup();
        MiniReelGroup uiJPMiniCtrl = new MiniReelGroup();


        #region  普通游戏

        //Npc
        private GComponent anchorNorNpc, anchorFreeNpc;
        private GameObject npcPre, npcObj;
        private Animator norNpcAnim;

        //加速框
        private GameObject reelFramePre, reelFrameObj;
        private Coroutine corEffectSlowMotion;
        private GComponent anchorExpectation, ComReelEffect;


        #endregion



        #region 免费游戏

        /// <summary>  免费游戏次数、小倍率、中倍率和大倍率文本 </summary>
        private GTextField freeTimes, miniMultText, minorMultText, majorMultText;

        /// <summary>  免费游戏外框 </summary>
        private GComponent freeSlotFrame;

        /// <summary>  免费游戏中不同倍率的时候外框特效挂点 </summary>
        private GComponent miniWinEffect, minorWinEffect, majorWinEffect;

        /// <summary>  免费游戏中奖倍率外框特效 </summary>
        private GameObject miniEffectObj, minorEffectObj, majorEffectObj, multEffectPre;

        /// <summary>  免费游戏中不同倍率光效特效挂点 </summary>
        private GComponent miniGlowEffect, minorGlowEffect, majorGlowEffect;

        /// <summary>  免费游戏中不同倍率光效特效 </summary>
        private GameObject miniGlowObj, minorGlowObj, majorGlowObj, glowEffectPre;

        /// <summary>  用数组存储免费游戏中不同倍率的时候外框：
        /// “0”表示小奖框
        /// “1”表示中奖框
        /// “2”表示大奖框
        /// </summary>
        private GameObject[] winEffect = new GameObject[3];

        /// <summary>  免费游戏中Npc </summary>
        private GameObject freeNpcPre, freeNpcObj;

        /// <summary>  免费游戏中Npc的动画控制器 </summary>
        private Animator freeNpcAnim;
        #endregion



        #region  彩金游戏
        /// <summary> 彩金游戏次数 </summary>
        private GTextField jackpotTimes;
        /// <summary> 彩金游戏相关组件 </summary>
        private GComponent rewardSlot, anchorEffectFrame;
        /// <summary> 收集特效 </summary>
        private GameObject _goEffSgGlow;
        /// <summary> 彩金游戏用于存储每一行的格子数据 </summary>
        private GComponent[] fristSlot, secondSlot, thirdSlot, fouthSlot, fifthSlot;
        /// <summary> 彩金游戏用于管理存储格子数据的数组 </summary>
        private List<GComponent[]> jackpoSlots  = new List<GComponent[]>();
        /// <summary> 彩金游戏用于判断每一行是否已经显示 </summary>
        private bool[] isActive;


        /// <summary> 彩金游戏用于管理锁的遮罩组件 </summary>
        private List<GComponent> lockMasks = new List<GComponent>();
        /// <summary> 彩金游戏用于管理锁的特效组件 </summary>
        private List<GComponent> lockMaskEffComs = new List<GComponent>();
        /// <summary> 彩金游戏用于管理锁的特效 </summary>
        private GameObject[] lockMaskEffs = new GameObject[5];
        /// <summary> 彩金游戏解锁的特效动画名称（序列帧用动画控制） </summary>
        private const string unLockName = "eff_fg_Sbsorb_Animation";
        /// <summary> 彩金游戏用于管理锁的遮罩组件上的解锁特效 </summary>
        private GComponent anchorLockEff1, anchorLockEff2, anchorLockEff3, anchorLockEff4, anchorLockEff5;

        /// <summary> 彩金游戏开场特效挂点 </summary>
        private GComponent anchorJackpotEff;
        /// <summary> 彩金游戏开场特效遮罩 </summary>
        private GGraph jackpotMask;
        /// <summary> 彩金游戏开场特效 </summary>
        private GameObject jackpotStartEffPre, jackpotStartEffObj;

        private GameObject lockEffPre;

        /// <summary>  当前锁的状态在第几个（-1 表示一个都没解开） </summary>
        private int lockStage = -1;

        /// <summary>  当前收集了多少彩金</summary>
        private int lockNum;

        /// <summary>大奖 40 轴流程管理。</summary>
        private RewardMgr3990 _rewardMgr;

        #endregion


        private long _allWinCredit = 0;     //当前记录的分数


        protected override void OnInit()
        {
            this.contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
            base.OnInit();

            int count = 9;

            Action callback = () =>
            {
                if (--count == 0)
                {
                    isInit = true;
                    InitParam(null);
                }
            };

            if (UIPackage.GetByName("Common") == null)
            {
                ResourceManager02.Instance.LoadAssetBundleAsync("Assets/GameRes/Games/Common/FGUIs", (bundle) =>
                {
                    count++;
                    callback();
                });
            }

            ResourceManager02.Instance.LoadAsset<GameObject>(
            "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Game Controller/Slot Game Main ControllerClone.prefab",
            (GameObject clone) =>
            {
                if (goGameCtrl != null) //防止重复加载
                {
                    return;
                }
                goGameCtrl = GameObject.Instantiate(clone);
                goGameCtrl.name = "Slot Game Main Controller3990";
                goGameCtrl.transform.SetParent(null);
                //获取组件引用
                slotMachineCtrl = goGameCtrl.transform.Find("Slot Machine").GetComponent<SlotMachineController3990>();
                mono = goGameCtrl.transform.GetComponent<MonoHelper>();

                fguiPoolHelper = goGameCtrl.transform.Find("Pool").GetComponent<FguiPoolHelper>();
                gObjectPoolHelper = goGameCtrl.transform.Find("GObject Pool").GetComponent<FguiGObjectPoolHelper>();
                _panelCtrl = goGameCtrl.transform.Find("Panel").GetComponent<PanelController3990>();
                callback();
            });

            ResourceManager02.Instance.LoadAsset<GameObject>(
                "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PageGameMain/NorNpc",
                (GameObject clone) =>
                {
                    npcPre = clone;
                    callback();
                });

            ResourceManager02.Instance.LoadAsset<GameObject>(
                "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PopupFreeGame/FreeNpc",
                (GameObject clone) =>
                {
                    freeNpcPre = clone;
                    callback();
                });

            ResourceManager02.Instance.LoadAsset<GameObject>(
                "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PopupFreeGame/multEffect",
                (GameObject clone) =>
                {
                    multEffectPre = clone;
                    callback();
                });

            ResourceManager02.Instance.LoadAsset<GameObject>(
                "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PopupFreeGame/multGlow",
                (GameObject clone) =>
                {
                    glowEffectPre = clone;
                    callback();
                });

            ResourceManager02.Instance.LoadAsset<GameObject>(
                "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PageGameMain/ReelFrame",
                (GameObject clone) =>
                {
                    reelFramePre = clone;
                    callback();
                });


            ResourceManager02.Instance.LoadAsset<GameObject>(
                "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PopupJackpot/CollectEffect",
                (GameObject clone) =>
                {
                    _goEffSgGlow = clone;
                    callback();
                });


            ResourceManager02.Instance.LoadAsset<GameObject>(
                "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PopupJackpot/UnLockedEff",
                (GameObject clone) =>
                {
                    lockEffPre = clone;
                    callback();
                });


            ResourceManager02.Instance.LoadAsset<GameObject>(
                "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PopupJackpot/StartJakpotGameEff",
                (GameObject clone) =>
                {
                    jackpotStartEffPre = clone;
                    callback();
                });



            machineBtnClickHelper = new MachineButtonClickHelper()
            {
                shortClickHandler = new Dictionary<MachineButtonKey, Action<MachineButtonInfo>>()
                {
                    [MachineButtonKey.BtnSpin] = (info) =>
                    {
                        if (PanelController02.isOpenIntroduce == true)
                        {
                            return;
                        }

                        Debug.LogError("游戏接受到机台短按的数据：Spin");
                        EventData<bool> res = new EventData<bool>(PanelEvent.SpinButtonClick, false); // isLongClick
                        OnClickSpinButton(res);
                    },
                },

                longClickHandler = new Dictionary<MachineButtonKey, Action<MachineButtonInfo>>()
                {
                    [MachineButtonKey.BtnSpin] = (info) =>
                    {
                        if (PanelBaseController.ShouldBlockPhysicalSpinInput) return;
                        if (!isReady) return;

                        DebugUtils.LogError("游戏接受到机台长按的数据：Spin");
                        EventData<bool> res = new EventData<bool>(PanelEvent.SpinButtonClick, true); // isLongClick
                        CommonPopupHandler.Instance.ClosePopup();
                        OnClickSpinButton(res);
                    }
                }
            };
        }




        public override void OnOpen(PageName name, EventData data)
        {
            if (isOpen) return;
            if (goGameCtrl != null && !goGameCtrl.activeSelf)
            {
                goGameCtrl.SetActive(true);
            }

            SlotGameEffectManager.Instance.SetEffect(SlotGameEffect.Default);
            base.OnOpen(name, data);
            EventCenter.Instance.AddEventListener<CoinPushSpinParseEventArgs>(SBoxEventHandle.SBOX_COIN_PUSH_SPIN_PARSE, OnCoinPushSpinResultParse);
            EventCenter.Instance.AddEventListener<EventData>(PanelEvent.ON_PANEL_INPUT_EVENT, OnClickSpinButton);
            EventCenter.Instance.AddEventListener<EventData>(SlotMachineEvent.ON_SLOT_EVENT, OnStopSlot);
            EventCenter.Instance.AddEventListener<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT, OnSlotDetailEvent);
            EventCenter.Instance.AddEventListener<EventData>("UNLOCK", OnUnLock);

            InitParam(null);

        }


        public override void OnClose(EventData data = null)
        {
            slotMachineCtrl.SkipWinLine(true);
            OnGameReset();

            UnlockStopButton();

            EventCenter.Instance.RemoveEventListener<CoinPushSpinParseEventArgs>(SBoxEventHandle.SBOX_COIN_PUSH_SPIN_PARSE, OnCoinPushSpinResultParse);
            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_INPUT_EVENT, OnClickSpinButton);
            EventCenter.Instance.RemoveEventListener<EventData>(SlotMachineEvent.ON_SLOT_EVENT, OnStopSlot);
            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_EVENT, OnBottomPanelReadyForPreload);
            EventCenter.Instance.RemoveEventListener<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT, OnSlotDetailEvent);
            EventCenter.Instance.RemoveEventListener<EventData>("UNLOCK", OnUnLock);


            if (goGameCtrl != null && goGameCtrl.activeSelf)
            {
                goGameCtrl.SetActive(false);
            }
            mono.updateHandle.RemoveAllListeners();
            if (_corWaitFreeSync != null)
            {
                mono.StopCoroutine(_corWaitFreeSync);
                _corWaitFreeSync = null;
            }

            base.OnClose(data);
        }


        private void OnClickSpinButton(EventData res)
        {
            if (res.name == "SpinButtonClick")
            {
                bool isLongClick = (bool)res.value;
                switch (ContentModel.Instance.btnSpinState)
                {
                    case SpinButtonState.Stop:
                        {
                            if (ContentModel.Instance.isSpin) return; // 已经开始玩直接退出
                            UnlockStopButton();

                            ContentModel.Instance.isSpin = true;

                            if (ContentModel.Instance.isSmallGameSpin)
                            {
                                _rewardMgr.StartRoll();
                                break;
                            }

                            Action successCallback = () =>
                            {
                                UnlockStopButton();
                                DebugUtils.Log("游戏结束");
                                ContentModel.Instance.isSpin = false;
                                ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
                                ContentModel.Instance.gameState = GameState.Idle;
                            };

                            if (isLongClick)
                            {
                                TestManager.Instance.ShowTip("Spin按钮 - 长按");
                                ContentModel.Instance.isAuto = true;
                                ContentModel.Instance.btnSpinState = SpinButtonState.Auto;
                                StartGameAuto(successCallback, StopGameWhenError); //自动玩
                            }
                            else
                            {
                                TestManager.Instance.ShowTip("Spin按钮 - 短按");
                                ContentModel.Instance.btnSpinState = SpinButtonState.Spin;
                                StartGameOnce(successCallback, StopGameWhenError); //开始玩
                            }


                        }
                        break;
                    // 已经在游戏时，去停止游戏
                    case SpinButtonState.Spin:
                        {
                            
                            if (!ContentModel.Instance.isSpin) return; // 已经停止直接退出

                            if (ContentModel.Instance.isSmallGameSpin)
                            {
                                if (_rewardMgr == null || !_rewardMgr.IsRolling)
                                    break;
                                _rewardMgr.StartStop(false);
                                break;
                            }

                            LockStopButton();

                            slotMachineCtrl.isStopImmediately = true; // 去停止游戏  

                            SlotGameEffectManager.Instance.SetEffect(SlotGameEffect.StopImmediately);
                        }
                        break;
                    case SpinButtonState.Auto:
                        {
                            //停止自动玩
                            ContentModel.Instance.isSpin = true;
                            ContentModel.Instance.isAuto = false;
                            ContentModel.Instance.btnSpinState = SpinButtonState.Spin;
                        }
                        break;
                }
            }


            if (res.name == "ColUpButtonClick")
            {
                int col = (int)res.value;
                if (corGameIdel != null) mono.StopCoroutine(corGameIdel);
                mono.StartCoroutine(slotMachineCtrl.NudgeReelOneStep(col, null, false, ReelNudgeDirection.Up));
            }

            if (res.name == "ColDownButtonClick")
            {
                int col = (int)res.value;
                if (corGameIdel != null) mono.StopCoroutine(corGameIdel);
                mono.StartCoroutine(slotMachineCtrl.NudgeReelOneStep(col, null, false, ReelNudgeDirection.Down));
            }
        }




        public void InitParam(EventData data)
        {
            if (data != null) _data = data;
            if (!isInit) return;

            // ---------- 1. MainModel、Paytable、本地 JSON ----------
            MainModel.Instance.lineNum = 50;
            MainModel.Instance.gameID = 3990;
            MainModel.Instance.gameName = "ZhongGuoGuDao3990";
            MainModel.Instance.displayName = "ZhongGuoGuDao_3990";
            MainModel.Instance.contentMD = ContentModel.Instance;
            MainModel.Instance.cutomMD = CustomModel.Instance;
            MainModel.Instance.contentMD.betIndex = 0;
            ContentModel.Instance.totalBet = SBoxModel.Instance.betList[ContentModel.Instance.betIndex];

            //说明书
            List<GComponent> lstPayTable = new List<GComponent>();

            foreach (string url in CustomModel.Instance.payTable)
            {
                GComponent paytable = UIPackage.CreateObjectFromURL(url).asCom;
                paytable.displayObject.gameObject.GetOrAddComponent<GOResidualMark>().InitParam(paytable);

                lstPayTable.Add(paytable);
                paytable.displayObject.gameObject.GetOrAddComponent<GOResidualMark>().referenceCount++;
            }

            ContentModel.Instance.goPayTableLst = lstPayTable.ToArray();
            payTableController.Init(lstPayTable);


            // ---------- 2. FGUI 对象池（须先于滚轮 Init） ----------
            //对象池初始化
            if (fguiPoolHelper != null && isInitPool == false)
            {
                isInitPool = true;

                //中奖动画
                fguiPoolHelper.Add(TagPoolObject.SymbolHit, CustomModel.Instance.symbolHitEffect.Values.ToList(), "symbol_hit#", 5);
                fguiPoolHelper.PreLoad(TagPoolObject.SymbolHit);

                //边框
                fguiPoolHelper.Add(TagPoolObject.SymbolBorder, CustomModel.Instance.borderEffect, "border#", 5);
                fguiPoolHelper.PreLoad(TagPoolObject.SymbolBorder);

                //落下后图标静止动画
                fguiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolAppearEffect.Values.ToList(), "symbol_appear#", 5);

                //彩金图标落下后静止动画
                fguiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolRewardBonusEffect, "symbol_reward_bonus#", 40);
                fguiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolRewardJpMajorEffect, "symbol_reward_jp#", 2);
                fguiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolRewardJpMinorEffect, "symbol_reward_jp#", 2);
                fguiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolRewardJpMiniEffect, "symbol_reward_jp#", 2);
                fguiPoolHelper.PreLoad(TagPoolObject.SymbolAppear);

                //彩金收集光效
                fguiPoolHelper.Add(TagPoolObject.EffectTrail, CustomModel.Instance.trailEffect, "trail_sg#", 3);
                fguiPoolHelper.PreLoad(TagPoolObject.EffectTrail);

                //fguiPoolHelper.Add(TagPoolObject.EffectGlow, CustomModel.Instance.glowSgEffect, "glow_sg#", 4);
                //fguiPoolHelper.PreLoad(TagPoolObject.EffectGlow);

                fguiPoolHelper.WhenIdle(() =>
                {
                    _isPoolPreloadDone = true;
                    TryNotifyPagePreloaded();
                });
            }
            else if (fguiPoolHelper == null)
            {
                _isPoolPreloadDone = true;
            }



            // ---------- 3.滚轮控制器 ----------
            //初始化UI组件
            GComponent gSlotMachine = contentPane.GetChild("slotMachine").asCom;
            GComponent gReels = gSlotMachine.GetChild("reels").asCom;
            slotCover = gSlotMachine.asCom.GetChild("slotCover").asCom;
            gPlayLines = gSlotMachine.asCom.GetChild("playLines").asCom;
            gFrame = contentPane.GetChild("anchorFrame").asCom;
            slotMachineCtrl.Init(slotCover, gPlayLines, gReels, gFrame, fguiPoolHelper, gObjectPoolHelper);


            GComponent gRewardSlotMachine = contentPane.GetChild("rewardSlotMachine")?.asCom;
            if (gRewardSlotMachine != null)
            {
                _rewardMgr ??= new RewardMgr3990();
                _rewardMgr.Init(gRewardSlotMachine, contentPane, mono, fguiPoolHelper, gFrame);
            }

            anchorEffectFrame = contentPane.GetChild("anchorEffectFrame") as GComponent;

            _rewardMgr?.SetCollectContext(anchorEffectFrame, null, _goEffSgGlow, _panelCtrl);


            // ---------- 4. 底部菜单 Panel ----------

            //初始化菜单ui
            gOwnerPanel = this.contentPane.GetChild("panel").asCom;
            ContentModel.Instance.goAnthorPanel = gOwnerPanel;
            MainModel.Instance.contentMD.goAnthorPanel = gOwnerPanel;
            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_EVENT, OnBottomPanelReadyForPreload);
            EventCenter.Instance.AddEventListener<EventData>(PanelEvent.ON_PANEL_EVENT, OnBottomPanelReadyForPreload);
            EventCenter.Instance.EventTrigger<EventData>(PanelEvent.ON_PANEL_EVENT, new EventData<GComponent>(PanelEvent.AnchorPanelChange, gOwnerPanel));

            // ---------- 5.音乐控制 ----------

            if (_gameSoundController == null)
                _gameSoundController = new GameSoundController3990();


            // ---------- 6.初始化FGUI组件 ----------

            NormalInitComponent();
            FreeInitComponent();
            JackpotInitComponent();

            if (!isOpen) return;

            // ---------- 7.预制体挂到 FGUI 锚点 ----------
            NormalInitParam();
            FreeInitParam();
            JackpotInitParam();



            MainBlackboardController.Instance.SyncMyTempCreditToReal(true);
            isReady = true;

            //TryRestoreFreeSpinSession();
            FreeSpinSessionStoreG3990.FinishAndClearAll();
            ReconnectMaskHandler.Close();
        }

        private void NormalInitComponent()
        {
            anchorExpectation = contentPane.GetChild("anchorReelFrame").asCom;


            //彩金
            uiJPMajorCtrl.Init("Major", this.contentPane.GetChild("topJackpot").asCom.GetChild("Major").asCom.GetChild("reels").asList, "N0");
            uiJPMinorCtrl.Init("Minor", this.contentPane.GetChild("topJackpot").asCom.GetChild("Minor").asCom.GetChild("reels").asList, "N0");
            uiJPMiniCtrl.Init("Mini", this.contentPane.GetChild("topJackpot").asCom.GetChild("Mini").asCom.GetChild("reels").asList, "N0");


            uiJPMajorCtrl.SetData(100);
            uiJPMinorCtrl.SetData(50);
            uiJPMiniCtrl.SetData(10);

            ERPushMachineDataManager02.Instance.RequestGetJpContribution((res) =>
            {
                JSONNode data = JSONNode.Parse((string)res);
                Debug.Log(data);
                int code = (int)data["code"];
                if (0 != code)
                {
                    DebugUtils.LogError($"请求贡献值报错。 code: {code}");
                    return;
                }

                uiJPMajorCtrl.SetData((int)data["major"]);
                uiJPMinorCtrl.SetData((int)data["minor"]);
                uiJPMiniCtrl.SetData((int)data["mini"]);

            });

        }


        private void NormalInitParam()
        {

            GComponent loadReelFrame = contentPane.GetChild("anchorReelEffect")?.asCom;
            if(loadReelFrame != null && loadReelFrame != ComReelEffect)
            {
                GameCommon.FguiUtils.DeleteWrapper(ComReelEffect);
                ComReelEffect = loadReelFrame;
                reelFrameObj = GameObject.Instantiate(reelFramePre);
                GameCommon.FguiUtils.AddWrapper(ComReelEffect, reelFrameObj);
                ComReelEffect.visible = false;
                anchorExpectation.AddChild(ComReelEffect);
            }



            GComponent loadNpc = contentPane.GetChild("anchorNorNpc").asCom;
            if(loadNpc != anchorNorNpc)
            {
                GameCommon.FguiUtils.DeleteWrapper(anchorNorNpc);
                anchorNorNpc = loadNpc;
                npcObj = GameObject.Instantiate(npcPre);
                norNpcAnim = npcObj.transform.GetChild(0).GetChild(0).GetComponent<Animator>();
                GameCommon.FguiUtils.AddWrapper(anchorNorNpc, npcObj);
            }


        }

        private void FreeInitComponent()
        {
            freeTimes = contentPane.GetChild("freeTimes").asTextField;

            freeSlotFrame = contentPane.GetChild("freeSlotFrame").asCom;

            miniMultText = freeSlotFrame.GetChild("miniMult").asTextField;
            minorMultText = freeSlotFrame.GetChild("minorMult").asTextField;
            majorMultText = freeSlotFrame.GetChild("majorMult").asTextField;

        }

        private void FreeInitParam()
        {
            GComponent loadFreeNpc = contentPane.GetChild("anchorFreeNpc").asCom;
            if(loadFreeNpc != anchorFreeNpc)
            {
                GameCommon.FguiUtils.DeleteWrapper(anchorFreeNpc);
                anchorFreeNpc = loadFreeNpc;
                freeNpcObj = GameObject.Instantiate(freeNpcPre);
                freeNpcAnim = freeNpcObj.transform.GetChild(0).GetChild(0).GetComponent<Animator>();
                GameCommon.FguiUtils.AddWrapper(anchorFreeNpc, freeNpcObj);
            }

            GComponent loadMiniEffect = freeSlotFrame.GetChild("miniWinEffect").asCom;
            if(loadMiniEffect != miniWinEffect)
            {
                GameCommon.FguiUtils.DeleteWrapper(miniWinEffect);
                miniWinEffect = loadMiniEffect;
                miniEffectObj = GameObject.Instantiate(multEffectPre);
                GameCommon.FguiUtils.AddWrapper(miniWinEffect, miniEffectObj);
                winEffect[0] = miniEffectObj;
            }

            GComponent loadMinorEffect = freeSlotFrame.GetChild("minorWinEffect").asCom;
            if(loadMinorEffect != minorWinEffect)
            {
                GameCommon.FguiUtils.DeleteWrapper(minorWinEffect);
                minorWinEffect = loadMinorEffect;
                minorEffectObj = GameObject.Instantiate(multEffectPre);
                GameCommon.FguiUtils.AddWrapper(minorWinEffect, minorEffectObj);
                winEffect[1] = minorEffectObj;
            }

            GComponent loadMajorEffect = freeSlotFrame.GetChild("majorWinEffect").asCom;
            if(loadMajorEffect != majorWinEffect)
            {
                GameCommon.FguiUtils.DeleteWrapper(majorWinEffect);
                majorWinEffect = loadMajorEffect;
                majorEffectObj = GameObject.Instantiate(multEffectPre);
                GameCommon.FguiUtils.AddWrapper(majorWinEffect, majorEffectObj);
                winEffect[2] = majorEffectObj;
            }

            GComponent loadMiniGlow = freeSlotFrame.GetChild("miniGlowEffect").asCom;
            if (loadMiniGlow != miniGlowEffect)
            {
                GameCommon.FguiUtils.DeleteWrapper(miniGlowEffect);
                miniGlowEffect = loadMiniGlow;
                miniGlowObj = GameObject.Instantiate(glowEffectPre);
                GameCommon.FguiUtils.AddWrapper(miniGlowEffect, miniGlowObj);
            }

            GComponent loadMinorGlow = freeSlotFrame.GetChild("minorGlowEffect").asCom;
            if (loadMinorGlow != minorGlowEffect)
            {
                GameCommon.FguiUtils.DeleteWrapper(minorGlowEffect);
                minorGlowEffect = loadMinorGlow;
                minorGlowObj = GameObject.Instantiate(glowEffectPre);
                GameCommon.FguiUtils.AddWrapper(minorGlowEffect, minorGlowObj);
            }

            GComponent loadMajorGlow = freeSlotFrame.GetChild("majorGlowEffect").asCom;
            if (loadMajorGlow != majorGlowEffect)
            {
                GameCommon.FguiUtils.DeleteWrapper(majorGlowEffect);
                majorGlowEffect = loadMajorGlow;
                majorGlowObj = GameObject.Instantiate(glowEffectPre);
                GameCommon.FguiUtils.AddWrapper(majorGlowEffect, majorGlowObj);
            }
        }


        private void JackpotInitComponent() 
        {
            jackpotTimes = contentPane.GetChild("jackpotTimes").asTextField;
            jackpotMask = contentPane.GetChild("jackpotMask").asGraph;

            if (lockMasks.Count == 0)
            {
                for(int i = 0; i < 5; i++)
                {
                    GComponent locked = contentPane.GetChild("Locked" + i).asCom;
                    lockMasks.Add(locked);
                }
            }

            if (lockMaskEffComs.Count == 0)
            {
                lockMaskEffComs.Add(anchorLockEff1);
                lockMaskEffComs.Add(anchorLockEff2);
                lockMaskEffComs.Add(anchorLockEff3);
                lockMaskEffComs.Add(anchorLockEff4);
                lockMaskEffComs.Add(anchorLockEff5);
            }
        }


        private void JackpotInitParam()
        {
            //彩金游戏配合解锁，先用数组存起来
            GComponent loadRewardSlot = contentPane.GetChild("rewardSlotMachine").asCom;
            if (loadRewardSlot != rewardSlot)
            {
                rewardSlot = loadRewardSlot;

                GComponent reels = rewardSlot.GetChild("reels").asCom;

                fristSlot = new GComponent[5];
                secondSlot = new GComponent[5];
                thirdSlot = new GComponent[5];
                fouthSlot = new GComponent[5];
                fifthSlot = new GComponent[5];

                for (int i = 0; i < 5; i++)
                {
                    fristSlot[i] = reels.GetChild("reel" + (i + 21)).asCom;
                    secondSlot[i] = reels.GetChild("reel" + (i + 16)).asCom;
                    thirdSlot[i] = reels.GetChild("reel" + (i + 11)).asCom;
                    fouthSlot[i] = reels.GetChild("reel" + (i + 6)).asCom;
                    fifthSlot[i] = reels.GetChild("reel" + (i + 1)).asCom;
                }


                jackpoSlots.Add(fristSlot);
                jackpoSlots.Add(secondSlot);
                jackpoSlots.Add(thirdSlot);
                jackpoSlots.Add(fouthSlot);
                jackpoSlots.Add(fifthSlot);

                isActive = new bool[jackpoSlots.Count];
                for (int i = 0; i < isActive.Length; i++)
                {
                    isActive[i] = false;
                }

            }


            for(int i = 0; i < lockMasks.Count; i++)
            {
                GComponent loadAnchorLockEff = lockMasks[i].GetChild("anchorEffect").asCom;
                if (loadAnchorLockEff != lockMaskEffComs[i])
                {
                    GameCommon.FguiUtils.DeleteWrapper(lockMaskEffComs[i]);
                    lockMaskEffComs[i] = loadAnchorLockEff;
                    GameObject lockEff = GameObject.Instantiate(lockEffPre);
                    GameCommon.FguiUtils.AddWrapper(lockMaskEffComs[i], lockEff);
                    lockMaskEffs[i] = lockEff;
                }
            }


            GComponent loadJackpotStart = contentPane.GetChild("anchorJackpotStartEff").asCom;
            if(loadJackpotStart != anchorJackpotEff)
            {
                GameCommon.FguiUtils.DeleteWrapper(anchorJackpotEff);
                anchorJackpotEff = loadJackpotStart;
                jackpotStartEffObj = GameObject.Instantiate(jackpotStartEffPre);
                GameCommon.FguiUtils.AddWrapper(anchorJackpotEff, jackpotStartEffObj);
            }
        }


        /// <summary>3990：底部 Panel 异步就绪后触发 PageManager 的 preLoadedCallback。</summary>
        private void OnBottomPanelReadyForPreload(EventData res)
        {
            if (res == null || res.name != PanelEvent.BottomPanelReady)
                return;

            int gameId = Convert.ToInt32(res.value);
            if (gameId != 3990)
                return;

            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_EVENT, OnBottomPanelReadyForPreload);
            _isBottomPanelReady = true;
            TryNotifyPagePreloaded();
        }

        // <summary>底部 Panel 与对象池均就绪后，才通知 Loading 本页预加载完成。</summary>
        private void TryNotifyPagePreloaded()
        {
            if (!_isBottomPanelReady || !_isPoolPreloadDone) return;
            if (_hasNotifiedPagePreloaded) return;
            _hasNotifiedPagePreloaded = true;
            preLoadedCallback?.Invoke();
        }

        //解析服务器数据
        private void OnCoinPushSpinResultParse(CoinPushSpinParseEventArgs e)
        {
            e.Result = MachineDataG3990Controller.ParseCoinPushSpinPayload(e.Data, e.StartPos);
        }


        void OnStopSlot(EventData res)
        {
            switch (res.name)
            {
                case SlotMachineEvent.StoppedSlotMachine:
                    {
                        isStoppedSlotMachine = true;
                    }
                    break;
            }
        }


        void OnSlotDetailEvent(EventData res)
        {
            switch (res.name)
            {
                case SlotMachineEvent.PrepareStoppedReel:
                    {
                        if (!slotMachineCtrl.isStopImmediately)
                        {
                            int colIndex = (int)res.value;
                            if (colIndex >= 0 && colIndex < slotMachineCtrl.column)
                            {
                                if (corEffectSlowMotion != null) mono.StopCoroutine(corEffectSlowMotion);
                                corEffectSlowMotion = mono.StartCoroutine(ShowEffectReelsSlowMotion(colIndex));
                            }
                        }
                    }
                    break;
            }

        }

        void OnGameReset()
        {
            if (corGameIdel != null) mono.StopCoroutine(corGameIdel);
            if (corEffectSlowMotion != null) mono.StopCoroutine(corEffectSlowMotion);

            slotMachineCtrl.isStopImmediately = false;
            slotMachineCtrl.CloseSlotCover();
            isStoppedSlotMachine = false;

            ComReelEffect.visible = false;
        }



        void StartGameAuto(Action successCallback = null, Action<string> errorCallback = null)
        {
            mono.StartCoroutine(GameAuto(successCallback, errorCallback));
        }


        void StartGameOnce(Action successCallback = null, Action<string> errorCallback = null)
        {
            ContentModel.Instance.totalPlaySpins = 1;
            ContentModel.Instance.remainPlaySpins = 1;
            if (corGameOnce != null) mono.StopCoroutine(corGameOnce);
            corGameOnce = mono.StartCoroutine(GameOnce(successCallback, errorCallback));
        }



        IEnumerator GameAuto(Action successCallback, Action<string> errorCallback)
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

                if (isErr)
                    yield break;

                /*
                float time = Time.time;
                while (Time.time - time < 1f)
                {
                    yield return new WaitForSeconds(0.1f);
                    if (!ContentModel.Instance.isAuto)
                        break;
                }*/

                yield return new WaitForSeconds(0.1f);

                if (!ContentModel.Instance.isAuto)
                    break;
            }

            if (ContentModel.Instance.isRequestToStop)
            {
                ContentModel.Instance.isRequestToStop = false;
                ContentModel.Instance.isAuto = false;
            }

            if (successCallback != null)
                successCallback.Invoke();
        }


        private IEnumerator GameOnce(Action successCallback, Action<string> errorCallback)
        {
            if (!SBoxModel.Instance.isMachineActive)
            {
                errorCallback?.Invoke("<size=24>Machine not activated!</size>");
                yield break;
            }

            if (ContentModel.Instance.freeSpinTotalTimes > 0 && ContentModel.Instance.nextReelStripsIndex == "FS")
            {
                yield return GameFreeSpinFromReconnect(successCallback, errorCallback);
                yield break;
            }

            if (SBoxModel.Instance.myCredit < ContentModel.Instance.totalBet)
            {
                tipCoinIn = true;
                errorCallback?.Invoke("<size=15>Balance is insufficient, please recharge first</size>");
                yield break;
            }

            //test 检查算法积分
            MachineDataManager02.Instance.RequestGetPlayerInfo((res) =>
            {
                SBoxAccount data = (SBoxAccount)res;
                int pid = SBoxModel.Instance.pid;
                List<SBoxPlayerAccount> playerAccountList = data.PlayerAccountList;
                for (int i = 0; i < playerAccountList.Count; i++)
                {
                    if (playerAccountList[i].PlayerId == pid)
                    {
                        DebugUtils.Log("前一局算法卡CoinIn==" + playerAccountList[i].CoinIn);
                        DebugUtils.Log("前一局算法卡Bet==" + playerAccountList[i].Bets);
                        DebugUtils.Log("前一局算法卡Credit==" + playerAccountList[i].Credit);
                        break;
                    }
                }

            }, (BagelCodeError err) =>
            {
                DebugUtils.Log(err.msg);
            });

            // 游戏状态重置和旋转请求
            OnGameReset();
            ContentModel.Instance.gameState = GameState.Spin;
            slotMachineCtrl.BeginTurn();
            bool isNext = false;
            bool isBreak = false;
            string errMsg = "";


            //展会模式
            if (ApplicationSettings.Instance.IsExpoMode() && MainModel.Instance.isExhibitionModeMode)
            {
                string currentDeck = GetCurrentVisibleDeckRowCol();
                if (!string.IsNullOrEmpty(currentDeck))
                {
                    try
                    {
                        int[] deckData = SlotTool.GetDeckRowCol(currentDeck).ToArray();
                        SBoxExhibitionData sBoxExhibitionData = new SBoxExhibitionData
                        {
                            wheelChessNum = deckData.Length,
                            data = deckData
                        };
                        SBoxIdea.SetExhibitionData(sBoxExhibitionData);
                    }
                    catch (Exception e)
                    {
                        DebugUtils.LogError($"[G3990] 设置展会模式结果失败，deck={currentDeck}");
                        DebugUtils.LogException(e);
                    }
                }
            }

            //模拟结果
            if (ApplicationSettings.Instance.isMock)
            {
                yield return RequestSlotSpinFromMock(() =>
                {
                    isNext = true;
                }, (err) =>
                {
                    errMsg = err;
                    isNext = true;
                    isBreak = true;
                });
            }
            else
            {
                yield return RequestSlotSpinFromMachine(() =>
                {
                    isNext = true;
                }, (err) =>
                {
                    errMsg = err;
                    isNext = true;
                    isBreak = true;
                });
            }

            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            //请求结果失败
            if (isBreak)
            {
                if (errorCallback != null)
                    errorCallback.Invoke(errMsg);
                yield break;
            }

            //检查是否启用在线彩金
            //根据运行环境（模拟或实际）请求彩金数据
            if (SBoxModel.Instance.isJackpotOnLine)
            {
                if (ApplicationSettings.Instance.isMock)
                {
                    // 模拟在线彩金中奖数据
                    MachineDataManager.Instance.RequestJackpotOnLine();
                }
                else
                {
                    /*
                    JackpotOnLineManager.Instance.RequestsJackpotOnLineData(
                        new JackBetInfo
                        {
                            seat = 1,  // 固定死
                            bet = (int)_contentBB.Instance.totalBet,  // 总压注
                            betPercent = 100, // 固定死
                            scoreRate =  _consoleBB.Instance.jackpotScoreRate,      //10000,  // 1 除以 币值 乘以 1000 整形   （联网彩金分值比 ：只能该币值）
                            JPPercent =  _consoleBB.Instance.jackpotPercent,    //5  // 千分之几（1 - 100 可调 ；名称： 联网彩金比（千分）  ）
                        },
                        null, null
                    );
                    */
                }
            }

            //开始滚动
            slotMachineCtrl.BeginSpin();
            //是否加速滚动
            if (ContentModel.Instance.isReelsSlowMotion)
            {
                //if (corEffectSlowMotion != null) mono.StopCoroutine(corEffectSlowMotion);
                //corEffectSlowMotion = mono.StartCoroutine(ShowEffectReelsSlowMotion());
                slotMachineCtrl.ShowSymbolAppearEffectAfterReelStop(true);
            }
            else
            {
                slotMachineCtrl.ShowSymbolAppearEffectAfterReelStop(ContentModel.Instance.winList.Count == 0);
            }

            // 立即停止或正常旋转
            if (slotMachineCtrl.isStopImmediately)
            {
                if (corReelsTurn != null) mono.StopCoroutine(corReelsTurn);
                corReelsTurn = mono.StartCoroutine(slotMachineCtrl.TurnReelsOnce(ContentModel.Instance.strDeckRowCol,
                    () =>
                    {
                        isNext = true;
                    }));
                isNext = false;
                yield return new WaitUntil(() => isNext == true);
            }
            else
            {
                // 正常旋转模式
                if (corReelsTurn != null) mono.StopCoroutine(corReelsTurn);
                corReelsTurn = mono.StartCoroutine(slotMachineCtrl.TurnReelsNormal(ContentModel.Instance.strDeckRowCol,
                    () =>
                    {
                        isNext = true;
                    }));

                isNext = false;
                yield return new WaitUntil(() => isNext == true || slotMachineCtrl.isStopImmediately == true);

                if (slotMachineCtrl.isStopImmediately && isNext == false)
                {
                    if (corReelsTurn != null) mono.StopCoroutine(corReelsTurn);
                    corReelsTurn = mono.StartCoroutine(slotMachineCtrl.ReelsToStopOrTurnOnce(() =>
                    {
                        isNext = true;
                    }));
                    isNext = false;
                    yield return new WaitUntil(() => isNext == true);
                }
            }
            //线赢的数据
            List<SymbolWin> winList = ContentModel.Instance.winList;
            long allWinCredit = 0;
            _allWinCredit = 0;



            yield return WaitCoinPushSpinEnd();



            #region Win
            //普通赢
            if (winList.Count > 0)
            {
                //中奖特效
                if (_spinWEMD.Instance.isSingleWin)
                {
                    //mono.StartCoroutine(PlayKing(1f));
                }
                else
                {
                    //mono.StartCoroutine(PlayKing(2f));
                }

                long totalWinLineCredit = 0;
                //totalWinLineCredit = slotMachineCtrl.GetTotalWinCredit(winList);
                totalWinLineCredit = ContentModel.Instance.baseGameWinCredit;
                allWinCredit += totalWinLineCredit;
                if (winList.Count > 0)
                {
                    slotMachineCtrl.SkipWinLine(true);
                    yield return slotMachineCtrl.ShowSymbolWinBySetting(slotMachineCtrl.GetTotalSymbolWin(winList), true, PusherEmperorsRein.SpinWinEvent.TotalWinLine);
                }

                ////检查bigwin类型
                WinLevelType winLevelType = GetBigWinType();

                ////bigwin弹窗
                if (winLevelType != WinLevelType.None)
                {
                    // BigWin 播放期间停掉滚轴上的中奖图标/线，结束后再恢复
                    //yield return BigWinPopup(winLevelType, ContentModel.Instance.baseGameWinCredit);

                    //slotMachineCtrl.ShowSymbolWinDeck(slotMachineCtrl.GetTotalSymbolWin(winList), true);
                }
                else
                {
                    // 普通赢钱处理
                    bool isAddToCredit = totalWinLineCredit > ContentModel.Instance.totalBet * 4;
                    //积分同步和退币处理
                    slotMachineCtrl.SendPrepareTotalWinCreditEvent(totalWinLineCredit, isAddToCredit);
                }

                //积分同步和退币处理
                slotMachineCtrl.SendTotalWinCreditEvent(allWinCredit);
                _allWinCredit += allWinCredit;

                //加钱动画
                //MainBlackboardController.Instance.AddMyTempCredit(allWinCredit, true, isAddCreditAnim);
            }
            #endregion

            // 即中即退
            // yield return CoinOutImmediately(allWinCredit);

            //免费奖
            if (ContentModel.Instance.isFreeSpinTrigger)
            {
                //显示中奖动画
                slotMachineCtrl.SkipWinLine(true);

                yield return FreeSpinTrigger(() => isNext = true, errorCallback);

                yield return new WaitUntil(() => isNext == true);
                isNext = false;
            }

            //中游戏大奖
            if (ContentModel.Instance.isSmallGameTrigger)
            {
                _allWinCredit += allWinCredit;
                slotMachineCtrl.SkipWinLine(true);
                //slotMachineCtrl.ShowSymbolEffect(TagPoolObject.SymbolHit, new List<int>() { 12 }, true, 12, true);
                yield return SmallGameTrigger(null, null);

            }


            // 本剧同步玩家金钱
            MainBlackboardController.Instance.SyncMyTempCreditToReal(true);

            // 进入空闲模式
            ContentModel.Instance.gameState = GameState.Idle;
            slotMachineCtrl.SkipWinLine(true);
            if (winList.Count > 0 && !ContentModel.Instance.isAuto) // && !ContentModel.Instance.isFreeSpinTrigger
            {
                if (corGameIdel != null) mono.StopCoroutine(corGameIdel);
                corGameIdel = mono.StartCoroutine(GameIdle(winList));
            }

            slotMachineCtrl.isStopImmediately = false;

            if (successCallback != null)
                successCallback.Invoke();

        }

        #region 彩金游戏

        //免费游戏开始时需要先初始化的一些参数
        private void FreeInit(Action successCallback = null)
        {
            freeTimes.text = "0";
            SetMultWinEffect();

            miniMultText.text = CustomModel.Instance.freeStageMult[ContentModel.Instance.FreeType][0].ToString() + "X" ;
            minorMultText.text = CustomModel.Instance.freeStageMult[ContentModel.Instance.FreeType][1].ToString() + "X";
            majorMultText.text = CustomModel.Instance.freeStageMult[ContentModel.Instance.FreeType][2].ToString() + "X";

            successCallback?.Invoke();
        }


        //免费触发
        private IEnumerator FreeSpinTrigger(Action successCallback, Action<string> errorCallback)
        {
            bool isNext = false;

            //初始化免费游戏的相关参数
            FreeInit(() => isNext = true);
            slotMachineCtrl.SkipWinLine(false);
            slotMachineCtrl.CloseSlotCover();
            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            PageManager.Instance.OpenPageAsync(PageName.ZhongGuoGuDaoPopupFreeSpinTimes,
                new EventData<Dictionary<string, object>>("",
                    new Dictionary<string, object>()
                    {
                        
                    }),
                (ed) =>
                {
                    DebugUtils.Log("回调执行！isNext = true"); // 加日志
                    isNext = true;

                });

            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            PageManager.Instance.OpenPageAsync(PageName.ZhongGuoGuDaoPopupFreeSpinTrigger,
                new EventData<Dictionary<string, object>>("",
                new Dictionary<string, object>()
                {

                }),
                (ed) =>
                {
                    DebugUtils.Log("回调执行！isNext = true"); // 加日志
                    isNext = true;
                });
            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            ChangeBGPanel(1);
            PlayAnim(freeNpcAnim, "idle");


            yield return GameFreeSpin(successCallback, errorCallback);

            PageManager.Instance.OpenPageAsync(PageName.ZhongGuoGuDaoPopupFreeSpinExit,
                new EventData<Dictionary<string, object>>("",
                    new Dictionary<string, object>()
                    {
                        ["baseGameWinCredit"] = _allWinCredit,
                    }),
                (ed) =>
                {
                    DebugUtils.Log("回调执行！isNext = true"); // 加日志
                    isNext = true;

                    //EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_AUDIO_EVENT, new EventData(Game3995AudioEvent.BgmRegularGame));
                });

            yield return new WaitUntil(() => isNext == true);
            isNext = false;


            ChangeBGPanel(0);
            PlayAnim(norNpcAnim, "idle");
            slotMachineCtrl.EndBonusFreeSpin();

        }


        private IEnumerator GameFreeSpin(Action successCallback, Action<string> errorCallback)
        {
            while (ContentModel.Instance.nextReelStripsIndex == "FS")
            {
                yield return GameFreeSpinOnce(null, errorCallback);
                yield return slotMachineCtrl.SlotWaitForSeconds(1f);
            }

            if (successCallback != null)
                successCallback.Invoke();
        }


        //一局免费游戏
        IEnumerator GameFreeSpinOnce(Action successCallback, Action<string> errorCallback)
        {
            OnGameReset(); 
            SetMultWinEffect();

            ContentModel.Instance.isSpin = true;
            LockStopButton();

            ContentModel.Instance.gameState = GameState.FreeSpin;

            freeTimes.text = ContentModel.Instance.showFreeSpinRemainTime.ToString();

            bool isNext = false;
            bool isBreak = false;
            string errMsg = "";

            //获取结果
            if (ApplicationSettings.Instance.isMock)
            {
                yield return RequestSlotSpinFromMock(() =>
                {
                    isNext = true;
                }, (err) =>
                {
                    errMsg = err;
                    isNext = true;
                    isBreak = true;
                });
            }
            else
            {
                yield return RequestSlotSpinFromMachine(() =>
                {
                    isNext = true;
                }, (err) =>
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
                if (errorCallback != null)
                    errorCallback.Invoke(errMsg);
                yield break;
            }

            //开始转动
            slotMachineCtrl.BeginSpin();
            SetSpinButtonRolling();


            //停止特效显示
            slotMachineCtrl.SkipWinLine(true);
            slotMachineCtrl.CloseSlotCover();

            if (slotMachineCtrl.isStopImmediately)
            {
                //reelsTurnType = ReelsTurnType.Once;

                if (corReelsTurn != null) mono.StopCoroutine(corReelsTurn);
                corReelsTurn = mono.StartCoroutine(slotMachineCtrl.TurnReelsOnce(ContentModel.Instance.strDeckRowCol,
                    () =>
                    {
                        isNext = true;
                    }));

                yield return new WaitUntil(() => isNext == true);
                isNext = false;
            }
            else
            {
                //reelsTurnType = ReelsTurnType.Normal;
                if (corReelsTurn != null) mono.StopCoroutine(corReelsTurn);
                corReelsTurn = mono.StartCoroutine(slotMachineCtrl.TurnReelsNormal(ContentModel.Instance.strDeckRowCol,
                    () =>
                    {
                        isNext = true;
                    }));

                yield return new WaitUntil(() => isNext == true || slotMachineCtrl.isStopImmediately == true);
                isNext = false;

                // 等待移动结束
                if (slotMachineCtrl.isStopImmediately && isNext == false)
                {
                    if (corReelsTurn != null) mono.StopCoroutine(corReelsTurn);
                    corReelsTurn = mono.StartCoroutine(slotMachineCtrl.ReelsToStopOrTurnOnce(() =>
                    {
                        isNext = true;
                    }));

                    yield return new WaitUntil(() => isNext == true);
                    isNext = false;
                }
            }

            List<SymbolWin> winList = ContentModel.Instance.winList;


            yield return WaitCoinPushSpinEnd();


            #region Win
            if (winList.Count > 0)
            {
                long totalWinLineCredit = slotMachineCtrl.GetTotalWinCredit(winList);
                if (ContentModel.Instance.newFreeOnceCredit.Count > ContentModel.Instance.freeSpinPlayTimes - 1)
                {
                    totalWinLineCredit = ContentModel.Instance.newFreeOnceCredit[ContentModel.Instance.freeSpinPlayTimes - 1];
                }

                _allWinCredit += totalWinLineCredit;


                if (winList.Count > 0)
                {
                    slotMachineCtrl.SkipWinLine(true);

                    //播放倍率中奖框
                    if(ContentModel.Instance.wildMul> 0)
                    {
                        int stage = CheckWildMult(ContentModel.Instance.wildMul);
                        SetMultWinEffect(stage);
                    }

                    PlayAnim(freeNpcAnim, "win2");
                    yield return slotMachineCtrl.ShowSymbolWinBySetting(slotMachineCtrl.GetTotalSymbolWin(winList), true, PusherEmperorsRein.SpinWinEvent.TotalWinLine);
                }

                // 播大奖弹窗
                WinLevelType winLevelType = GetBigWinType();
                if (winLevelType != WinLevelType.None)
                {
                    slotMachineCtrl.ShowSymbolWinDeck(slotMachineCtrl.GetTotalSymbolWin(winList), true);

                    // 大奖弹窗
                    //yield return BigWinPopup(winLevelType, ContentModel.Instance.baseGameWinCredit);

                    slotMachineCtrl.CloseSlotCover();

                    slotMachineCtrl.SkipWinLine(false);
                }
                else
                {
                    // 总线赢分（同步？？）
                    bool isAddToCredit = totalWinLineCredit > TotalBet * 4;
                    slotMachineCtrl.SendPrepareTotalWinCreditEvent(totalWinLineCredit, isAddToCredit);
                }

                // 总线赢分事件
                slotMachineCtrl.SendTotalWinCreditEvent(_allWinCredit);

                //加钱动画
                //MainBlackboardController.Instance.AddMyTempCredit(totalWinLineCredit, true, isAddCreditAnim);
                ContentModel.Instance.freeOnceCredit = totalWinLineCredit;

            }

            #endregion

            /* 先结算“免费游戏”或“小游戏”再回主游戏结算主游戏，则每局不能同步玩家真实金钱金额
           MainBlackboardController.Instance.SyncMyCreditToReal(false);*/

            if (successCallback != null)
                successCallback.Invoke();


        }


        /// <summary>  设置免费游戏中不同倍率的时候外框：
        /// “0”表示小奖框
        /// “1”表示中奖框
        /// “2”表示大奖框
        /// </summary>
        private void SetMultWinEffect(int stage = -1)
        {
            for(int i = 0; i < winEffect.Length; i++)
            {
                if (i == stage) winEffect[i].SetActive(true);
                else
                {
                    if (winEffect[i].activeSelf)
                    {
                        winEffect[i].SetActive(false);
                    }
                }
            }
        }


        /// <summary> 服务器拿到的只是2，3，5这种具体的倍率，需要自己判断亮哪个 </summary>
        private int CheckWildMult(int element)
        {
            int[] arr = CustomModel.Instance.freeStageMult[ContentModel.Instance.FreeType];
            return Array.IndexOf(arr, element);
        }

        #endregion

        #region 彩金游戏
        /// <summary>大奖触发：弹窗、切 bonusGame、跑 RewardMgr，结算弹窗后切回普通局。</summary>
        private IEnumerator SmallGameTrigger(Action successCallback, Action<string> errorCallback)
        {
            slotMachineCtrl.BeginBonusFreeSpin();
            ContentModel.Instance.isSmallGameTrigger = false;
            ContentModel.Instance.isSmallGameSpin = true;

            bool isNext = false;
            PageManager.Instance.OpenPageAsync(PageName.ZhongGuoGuDaoPopupJackpotTrigger, null, (ed) =>
            {
                isNext = true;

                SmallGameInit();
            });
            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            ChangeBGPanel(2);
            jackpotMask.visible = true;

            ContentModel.Instance.isSpin = false;
            if (!TestManager.Instance.IsAutoModeRunning)
                ContentModel.Instance.isAuto = false;

            ContentModel.Instance.btnSpinState = SpinButtonState.Stop;

            _panelCtrl.ChangButtonNo(true);
            slotMachineCtrl.SkipWinLine(true);


            jackpotStartEffObj.SetActive(true);
            PlayAnim(jackpotStartEffObj.transform.GetChild(0).GetChild(0).GetComponent<Animator>(), "start");
            yield return new WaitForSeconds(2.3f);
            jackpotStartEffObj.SetActive(false); 
            jackpotMask.visible = false;

            List<int> matrix = SlotTool.GetDeckRowCol(ContentModel.Instance.strDeckRowCol);
            //大奖主逻辑
            _rewardMgr.Enter(matrix, ContentModel.Instance.BonusData);
            UnlockStopButton();
            if (TestManager.Instance.IsAutoModeRunning)
                _rewardMgr.StartRoll();

            yield return new WaitUntil(() => ContentModel.Instance.isSmallGameFinish == true);
            ContentModel.Instance.isSpin = false;

            PageManager.Instance.OpenPageAsync(PageName.ZhongGuoGuDaoPopupJackpotExit, null, (ed) =>
            {
                isNext = true;
            });
            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            ChangeBGPanel(0);
            slotMachineCtrl.CloseSlotCover();
            slotMachineCtrl.SkipWinLine(false);
            slotMachineCtrl.EndBonusFreeSpin();
            _panelCtrl.ChangButtonNo(false);
            ContentModel.Instance.isSmallGameFinish = false;
            ContentModel.Instance.isSmallGameSpin = false;
            ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
            ContentModel.Instance.BonusBet = 0;
            ContentModel.Instance.bonusSpinTime = 3;
            ContentModel.Instance.isJackpotGame = false;
            ContentModel.Instance.TotalJackpotBet = 0;
            ContentModel.Instance.JPTypeArray = Array.Empty<int>();
            ContentModel.Instance.JPBetArray = Array.Empty<int>();
            ContentModel.Instance.BonusRound?.Clear();
            if (ContentModel.Instance.BonusData != null) Array.Clear(ContentModel.Instance.BonusData, 0, ContentModel.Instance.BonusData.Length);
        }


        #endregion


        //读取当前滚轴显示的图标
        private string GetCurrentVisibleDeckRowCol()
        {
            if (slotMachineCtrl == null)
            {
                return string.Empty;
            }
            List<string> rows = new List<string>(slotMachineCtrl.row);
            for (int row = 0; row < slotMachineCtrl.row; row++)
            {
                List<string> cols = new List<string>(slotMachineCtrl.column);
                for (int col = 0; col < slotMachineCtrl.column; col++)
                {
                    SymbolBase symbol = slotMachineCtrl.GetVisibleSymbolFromDeck(col, row);
                    int symbolNumber = symbol != null ? symbol.GetSymbolNumber() : 0;
                    cols.Add(symbolNumber.ToString());
                }
                rows.Add(string.Join(",", cols));
            }
            return string.Join("#", rows);
        }



        ////显示加速框
        public IEnumerator ShowEffectReelsSlowMotion(int colIdx)
        {
            ComReelEffect.visible = false;
            ComReelEffect.xy = slotMachineCtrl.SymbolCenterToNodeLocalPos(colIdx, 1, anchorExpectation);
            ComReelEffect.visible = true;
            // GameSoundHelper.Instance.PlaySoundEff(SoundKey.SlowMotionEffect);

            yield return new WaitUntil(() => isStoppedSlotMachine == true);
            // 关闭Expectation
            ComReelEffect.visible = false;
        }


        /// <summary>用本地彩金值刷新顶部 Major/Minor/Mini 数字滚轮。</summary>
        private void SetUIJackpotGameReel()
        {
            JackpotRes info = ContentModel.Instance.jpGameRes;

            ContentModel.Instance.uiMajorJP.nowCredit = uiJPMajorCtrl.nowData;
            ContentModel.Instance.uiMinorJP.nowCredit = uiJPMinorCtrl.nowData;
            ContentModel.Instance.uiMiniJP.nowCredit = uiJPMiniCtrl.nowData;

            ContentModel.Instance.uiMajorJP.curCredit = info.curJackpotMajor;
            ContentModel.Instance.uiMinorJP.curCredit = info.curJackpotMinior;
            ContentModel.Instance.uiMiniJP.curCredit = info.curJackpotMini;

            uiJPMajorCtrl.SetData(info.curJackpotMajor);
            uiJPMinorCtrl.SetData(info.curJackpotMinior);
            uiJPMiniCtrl.SetData(info.curJackpotMini);
        }


        IEnumerator RequestSlotSpinFromMock(Action successCallback = null, Action<string> errorCallback = null)
        {
            bool isNext = false;
            bool isBreak = false;
            long totalBet = TotalBet;
            JSONNode resNode = null;

            //请求结果
            MachineDataG3990Controller.Instance.RequestSlotSpinFromMock(totalBet, (res) =>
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
            if (isBreak) yield break;

            // 检查余额通过后，立即扣除积分（提前扣分）
            if (ContentModel.Instance.gameState != GameState.FreeSpin)
            {
                MainBlackboardController.Instance.MinusMyTempCredit(TotalBet, true, false);
            }

            SBoxJackpotData sboxJackpotData = null;

            // 解析数据
            MachineDataG3990Controller.Instance.ParseSlotSpin(totalBet, resNode, sboxJackpotData);

            //普通局先保存免费数据
            //yield return WaitFreeReconnectPersist();

            // 数据入库

            // 游戏彩金滚轮
            //SetUIJackpotGameReel();

            if (successCallback != null)
                successCallback.Invoke();
        }


        //游戏状态闲置
        private IEnumerator GameIdle(List<SymbolWin> winList)
        {
            if (winList.Count == 0)
            {
                yield break;
            }

            SlotGameEffectManager.Instance.SetEffect(SlotGameEffect.GameIdle);

            int i = 0;
            while (i < 3 && !slotMachineCtrl.isStopImmediately)
            {
                i++;
                yield return slotMachineCtrl.ShowSymbolWinBySetting(slotMachineCtrl.GetTotalSymbolWin(winList), true, PusherEmperorsRein.SpinWinEvent.TotalWinLine);
            }
            yield return slotMachineCtrl.ShowWinListAwayDuringIdle(winList);
        }


        //检查bigwin类型
        WinLevelType GetBigWinType()
        {
            long baseGameWinCredit = ContentModel.Instance.baseGameWinCredit;
            List<WinMultiple> winMultipleList = CustomModel.Instance.winLevelMultiple;
            long totalBet = ContentModel.Instance.totalBet;
            WinLevelType winLevelType = WinLevelType.None;
            for (int i = 0; i < winMultipleList.Count; i++)
            {
                if (baseGameWinCredit > totalBet * winMultipleList[i].multiple)
                {
                    winLevelType = winMultipleList[i].winLevelType;
                }
            }

            return winLevelType;
        }


        //请求算法结果
        IEnumerator RequestSlotSpinFromMachine(Action successCallback = null, Action<string> errorCallback = null)
        {
            long totalBet = TotalBet;
            bool isBreak = false;
            bool isNext = false;
            bool isGetMyCredit = false;

            JSONNode resNode = null;
            int myCredit = -1;

            if (!ContentModel.Instance.isUsedRes)
            {
                ERPushMachineDataManager02.Instance.RequestCoinPushSpin((res) =>
                {
                    Debug.Log("请求算法结果");
                    resNode = JSONNode.Parse((string)res);
                    isNext = true;
                });
                ContentModel.Instance.isUsedRes = false;
            }


            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            SBoxJackpotData sboxJackpotData = new SBoxJackpotData();
            // 初始化数组
            sboxJackpotData.Lottery = new int[3];
            sboxJackpotData.JackpotOut = new int[3];
            sboxJackpotData.Jackpotlottery = new int[3];
            sboxJackpotData.JackpotOld = new int[3];
            //获取彩金贡献值
            ERPushMachineDataManager02.Instance.RequestGetJpContribution((res) =>
            {
                Debug.Log("请求本地彩金贡献值");
                JSONNode data = JSONNode.Parse((string)res);
                Debug.Log(data);
                int code = (int)data["code"];

                if (0 != code)
                {
                    DebugUtils.LogError($"请求贡献值报错。 code: {code}");
                    isNext = true;
                    return;
                }

                int majorBet = (int)data["major"];
                int minorBet = (int)data["minor"];
                int miniBet = (int)data["mini"];

                Debug.Log("majorBet:" + majorBet);
                Debug.Log("minorBet:" + minorBet);
                Debug.Log("miniBet:" + miniBet);

                sboxJackpotData.Lottery[0] = 0;
                sboxJackpotData.Lottery[1] = 0;
                sboxJackpotData.Lottery[2] = 0;

                sboxJackpotData.JackpotOut[0] = majorBet;
                sboxJackpotData.JackpotOut[1] = minorBet;
                sboxJackpotData.JackpotOut[2] = miniBet;

                isNext = true;
            });
            //SetUIJackpotGameReel();

            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            //赠送局不用扣分
            if (ContentModel.Instance.gameState != GameState.FreeSpin)
            {
                MainBlackboardController.Instance.MinusMyTempCredit(totalBet, true, false);
            }

            Debug.Log("解析数据");
            // 解析数据
            MachineDataG3990Controller.Instance.ParseSlotSpin(totalBet, resNode, sboxJackpotData);

            // 数据入库

            //普通局先保存免费数据
            yield return WaitFreeReconnectPersist();

            // ui 彩金
            //SetUIJackpotGameReel();
            // Debug.Log("获取滚轮成功");

            if (successCallback != null)
                successCallback.Invoke();
        }


        //<summary> Spin按钮锁住 </summary>
        private void LockStopButton()
        {
            _isStopButtonLocked = true;
            if (MainModel.Instance.panel is PanelBaseController panelBaseController)
            {
                panelBaseController.SetSpinButtonLocked(true);
            }
        }

        /// <summary> Spin按钮解锁 </summary>
        private void UnlockStopButton()
        {
            _isStopButtonLocked = false;
            if (MainModel.Instance.panel is PanelBaseController panelBaseController)
                panelBaseController.SetSpinButtonLocked(false);
        }

        /// <summary> 滚轮开始转：解锁并显示 Spin 或 Auto。 </summary>
        private void SetSpinButtonRolling()
        {
            ContentModel.Instance.btnSpinState = ContentModel.Instance.isAuto
                ? SpinButtonState.Auto
                : SpinButtonState.Spin;
            UnlockStopButton();
        }


        /// <summary>
        /// 点击Spin按钮旋转失败的报错
        /// </summary>
        /// <param name="msg"></param>
        private void StopGameWhenError(string msg)
        {
            UnlockStopButton();
            ContentModel.Instance.isSpin = false;
            ContentModel.Instance.isAuto = false;
            ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
            ContentModel.Instance.gameState = GameState.Idle;


            // 有好酷优先用好酷
            if (false && SBoxModel.Instance.isUseIot && _tipCoinIn)
            {
            }
            else
            {
                if (!string.IsNullOrEmpty(msg))
                {
                    string massage = I18nMgr.T(msg);
                    TipPopupHandler.Instance.OpenPopupOnce(massage);
                }
            }
        }

        /// <summary>
        /// 通过控制器切换场景: 
        /// “0”表示正常游戏场景
        /// “1”表示免费游戏场景
        /// “2”表示彩金游戏场景
        /// </summary>
        /// <param name="type"></param>
        private void ChangeBGPanel(int type)
        {
            switch (type)
            {
                case 0:
                    this.contentPane.GetController("c1").selectedPage = "BS";
                    break;
                case 1:
                    this.contentPane.GetController("c1").selectedPage = "FS";
                    break;
                case 2:
                    this.contentPane.GetController("c1").selectedPage = "JS";
                    break;
            }
        }


        private void PlayAnim(Animator animator, string animName)
        {
            animator.Rebind();
            animator.Play(animName, -1, 0);
            animator.Update(0);
        }


        private void OnUnLock(EventData res)
        {
            lockNum = (int)res.value;

            for(int i = 0; i < 5; i++)
            {
                if(i > lockStage)
                {
                    GTextField lockNumTxt = lockMasks[i].GetChild("lockedTimes").asTextField;
                    int times = (ContentModel.Instance.stageNums[i] - lockNum) > 0 ? ContentModel.Instance.stageNums[i] - lockNum : 0;
                    lockNumTxt.text = times.ToString();
                }
            }

            for (int i = lockStage; i < ContentModel.Instance.stageNums.Length; i++)
            {
                if (i < 0) continue;
                if (lockNum < ContentModel.Instance.stageNums[i]) break;

                lockStage = i;
            }

            if(lockStage >= 0)
            {
                if (!isActive[lockStage])
                {
                    lockMaskEffs[lockStage].SetActive(true);
                    PlayAnim(lockMaskEffs[lockStage].transform.GetChild(0).GetChild(0).GetComponent<Animator>(), unLockName);
                    isActive[lockStage] = true;

                    AddTimer(1.4f, (object obj) =>
                    {
                        lockMasks[lockStage].visible = false;
                    });

                    for (int i = 0; i < jackpoSlots[lockStage].Length; i++)
                    {
                        jackpoSlots[lockStage][i].visible = true;
                    }
                }
            }
        }


        private void SmallGameInit()
        {
            lockStage = -1;
            lockNum = 0;

            for (int i = 0; i < jackpoSlots.Count; i++)
            {
                isActive[i] = false;
                lockMasks[i].visible = true;
                for (int j = 0; j < jackpoSlots[i].Length; j++)
                {
                    jackpoSlots[i][j].visible = false;
                }
            }

            for (int i = 0; i < 5; i++)
            {
                GTextField lockNumTxt = lockMasks[i].GetChild("lockedTimes").asTextField;
                lockMaskEffs[i].SetActive(false);
                lockNumTxt.text = ContentModel.Instance.stageNums[i].ToString();
            }

            jackpotTimes.text = ContentModel.Instance.bonusSpinTime.ToString();
            jackpotStartEffObj.SetActive(false);
            jackpotMask.visible = false;
        }


        private List<TimerCallback> _activeTimers = new List<TimerCallback>(); // 活跃定时器列表

        // 添加定时器并记录引用（用于后续清理）
        private void AddTimer(float delaySeconds, TimerCallback onComplete)
        {
            TimerCallback wrapper = null;
            wrapper = (obj) =>
            {
                onComplete?.Invoke(obj);
                _activeTimers.Remove(wrapper);
            };
            _activeTimers.Add(wrapper);
            Timers.inst.Add(delaySeconds, 1, wrapper);
        }




        #region  断电重连
        /// <summary> 从本地恢复未完成的免费重连 </summary>
        private void TryRestoreFreeSpinSession()
        {
            try
            {
                if (ApplicationSettings.Instance.isMock || slotMachineCtrl == null)
                    return;
                if (!isOpen)
                    return;
                if (ContentModel.Instance.isSpin)
                    return;

                if (FreeSpinSessionStoreG3990.IsAlgoTriggerUnacked())
                {
                    FreeSpinSessionStoreG3990.PrepareUnackedTriggerReplay();
                    var replay = ContentModel.Instance;
                    replay.gameState = GameState.Idle;
                    replay.btnSpinState = SpinButtonState.Stop;
                    _panelCtrl?.ReconnectionApplyBet();
                    _panelCtrl?.ChangButtonNo(true);
                    DebugUtils.Log("[G3990] 触发局未确认，停在普通局并自动请求触发盘。");
                    BeginAutoReconnectSpin();
                    return;
                }

                bool algoOk = FreeSpinSessionStoreG3990.HasAlgoFreePersistSnapshot();
                var snap = FreeSpinSessionStoreG3990.TryLoad();
                bool localOk = FreeSpinSessionStoreG3990.IsSessionStillValid(snap);
                if (!localOk && !algoOk)
                {
                    if (snap != null)
                        FreeSpinSessionStoreG3990.Clear();
                    return;
                }

                if (algoOk && SBoxIdea.LastGameSwitchSyncedFreeIdx < 0 && mono != null)
                {
                    DebugUtils.Log("[G3990] 等 20200 同步游标后再决定用本地档还是算法档");
                    if (_corWaitFreeSync != null)
                        mono.StopCoroutine(_corWaitFreeSync);
                    _corWaitFreeSync = mono.StartCoroutine(WaitSyncedFreeIdxThenSpin());
                    return;
                }

                RestoreFreeSpinFromChosenSource();
            }
            finally
            {
                ReconnectMaskHandler.Close();
            }
        }

        /// <summary>20200 没回到就一直等，不用退回前的下标开转。</summary>
        private IEnumerator WaitSyncedFreeIdxThenSpin()
        {
            while (SBoxIdea.LastGameSwitchSyncedFreeIdx < 0)
                yield return null;

            _corWaitFreeSync = null;
            RestoreFreeSpinFromChosenSource();
        }


        /// <summary>断电重连或未确认触发：进台后自动开转，不再等玩家点击。</summary>
        private void BeginAutoReconnectSpin()
        {
            if (ContentModel.Instance.isSpin)
                return;
            ContentModel.Instance.isSpin = true;
            ContentModel.Instance.isAuto = false;
            LockStopButton();

            Action successCallback = () =>
            {
                UnlockStopButton();
                DebugUtils.Log("游戏结束");
                ContentModel.Instance.isSpin = false;
                ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
                ContentModel.Instance.gameState = GameState.Idle;
            };

            StartGameOnce(successCallback, StopGameWhenError);
        }


        /// <summary>
        /// 同步游标已到：本地已玩次数没有超过游标就只用本地档；否则整份本地档不读，按算法从第一手重发。
        /// </summary>
        private void RestoreFreeSpinFromChosenSource()
        {
            bool algoOk = FreeSpinSessionStoreG3990.HasAlgoFreePersistSnapshot();
            var snap = FreeSpinSessionStoreG3990.TryLoad();
            bool localOk = FreeSpinSessionStoreG3990.IsSessionStillValid(snap);
            int synced = SBoxIdea.LastGameSwitchSyncedFreeIdx;
            bool useLocal = localOk && (!algoOk || snap.FreeSpinPlayTimes <= synced);
            long winBox = 0;
            if (!useLocal && !algoOk)
            {
                if (snap != null)
                    FreeSpinSessionStoreG3990.Clear();
                return;
            }

            var cm = ContentModel.Instance;
            if (useLocal)
            {
                FreeSpinSessionStoreG3990.ApplyLocalSnapshot(snap);
                if (!string.IsNullOrEmpty(snap.StrDeckRowCol))
                {
                    slotMachineCtrl.SetReelsDeck(snap.StrDeckRowCol);
                    //slotMachineCtrl.ApplyAllWildStaticIcons();
                }
                winBox = cm.curFreeCredit;
            }
            else
            {
                DebugUtils.Log("[G3990] 本地档不可用或超前于同步游标，改用算法从第一手重发");
                FreeSpinSessionStoreG3990.ApplyAlgoProgressToContentModel();
                winBox = cm.freeSpinTotalWinCredit + cm.triggerWinCredit;
            }

            cm.isFreeSpinTrigger = false;
            cm.freeSpinAddNum = 0;
            cm.gameState = GameState.Idle;
            cm.PendingFreeSpinReconnectValidation = cm.nextReelStripsIndex == "FS";



            _allWinCredit = winBox;
            if (cm.curReelStripsIndex == "FS" || cm.nextReelStripsIndex == "FS" || cm.PendingAlgoFreeSettle)
            {
                slotMachineCtrl.BeginBonusFreeSpin();
                EnterFreeSpit(false);

                //cptBoxFreeCollet?.GetTransition("exitFree")?.Stop();
                //Transition enterFree = cptBoxFreeCollet?.GetTransition("enterFree");
                //enterFree.Play(() => RefreshFreeCollectUi());
            }

            slotMachineCtrl.SendTotalWinCreditEvent(_allWinCredit);
            cm.btnSpinState = SpinButtonState.Stop;
            _panelCtrl.ReconnectionApplyBet();
            _panelCtrl.ChangButtonNo(true);
            DebugUtils.Log($"[G3990] 已恢复免费重连：剩余 {cm.showFreeSpinRemainTime} / 总 {cm.freeSpinTotalTimes}，自动开始剩余赠送。");
            BeginAutoReconnectSpin();
        }


        /// <summary>进入免费：切页、绑定剩余/总次数与收集盒。</summary>
        /// <param name="resetCollect">true 为新触发免费，清收集；false 为断电恢复，保留收集进度。</param>
        private void EnterFreeSpit(bool resetCollect = true)
        {
            FreeInit();
            ChangeBGPanel(1);

            PlayAnim(freeNpcAnim, "idle");

            if (freeTimes != null)
                freeTimes.text = (ContentModel.Instance.freeSpinTotalTimes - ContentModel.Instance.freeSpinPlayTimes).ToString();
        }


        /// <summary>滚轮停止后发 20102。失败或超时则重发，成功前调用方不能发下一把。</summary>
        private IEnumerator WaitCoinPushSpinEnd()
        {
            if (ApplicationSettings.Instance.isMock)
                yield break;

            while (true)
            {
                bool done = false;
                bool ok = false;
                ERPushMachineDataManager02.Instance.RequestCoinPushSpinEnd(res1 =>
                {
                    try
                    {
                        JSONNode data = JSONNode.Parse((string)res1);
                        int code = (int)data["code"];
                        ok = code == 0;
                        if (!ok)
                            DebugUtils.LogError($"[G3990] CoinPushSpinEnd(20102) code={code}");
                    }
                    catch (Exception e)
                    {
                        ok = false;
                        DebugUtils.LogError($"[G3990] CoinPushSpinEnd(20102) 解析失败: {e.Message}");
                    }
                    finally
                    {
                        done = true;
                    }
                });

                float deadline = Time.realtimeSinceStartup + 30f;
                yield return new WaitUntil(() => done || Time.realtimeSinceStartup >= deadline);
                if (done && ok)
                    break;

                DebugUtils.LogError("[G3990] 20102 未成功，重发确认，暂不请求下一把");
            }

            var cm = ContentModel.Instance;
            cm.SpinBetDeducted = false;
            cm.SuppressBetDeduct = false;
            if (cm.PendingAlgoFreeSettle && cm.freeSpinPlayTimes >= cm.freeSpinTotalTimes && cm.freeSpinTotalTimes > 0)
            {
                cm.PendingAlgoFreeSettle = false;
                FreeSpinSessionStoreG3990.FinishAndClearAll(false);
            }
        }


        /// <summary>断电重连恢复免费局：自动跑完整段免费，并统一结算与切回普通游戏。</summary>
        private IEnumerator GameFreeSpinFromReconnect(Action successCallback, Action<string> errorCallback)
        {
            slotMachineCtrl.BeginBonusFreeSpin();
            ContentModel.Instance.isFreeSpinTrigger = false;
            if (this.contentPane.GetController("c1").selectedPage != "FS")
                EnterFreeSpit(false);

            //执行免费剩余次数
            yield return GameFreeSpin(null, errorCallback);

            if (ContentModel.Instance.PendingAlgoFreeSettle)
                yield return WaitCoinPushSpinEnd();


            if (ContentModel.Instance.freeSpinTotalTimes <= 0)
            {
                ApplyPendingAlgoFreeSettleCredit();
                ExitFreeSpin();
                _panelCtrl?.ChangButtonNo(false);
                successCallback?.Invoke();
                yield break;
            }

            bool isNext = false;

            PageManager.Instance.OpenPageAsync(PageName.ZhongGuoGuDaoPopupFreeSpinExit,
                new EventData<Dictionary<string, object>>("",
                    new Dictionary<string, object>()
                    {
                        ["baseGameWinCredit"] = _allWinCredit,
                    }),
                (ed) =>
                {
                    DebugUtils.Log("回调执行！isNext = true"); // 加日志
                    isNext = true;

                });

            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            slotMachineCtrl.EndBonusFreeSpin();

            ChangeBGPanel(0);
            ExitFreeSpin();

            slotMachineCtrl.SkipWinLine(true);
            MainBlackboardController.Instance.SyncMyTempCreditToReal(true);
            ContentModel.Instance.gameState = GameState.Idle;
            successCallback?.Invoke();
        }


        /// <summary> 重连免费结束：屏幕分 = 进免费前的展示分 + 免费累计线奖 + 触发局线奖。 </summary>
        private void ApplyPendingAlgoFreeSettleCredit()
        {
            var cm = ContentModel.Instance;
            long total = MainBlackboardController.Instance.myTempCredit + cm.freeSpinTotalWinCredit + cm.triggerWinCredit;
            MainBlackboardController.Instance.SetMyRealCredit(total);
        }
        
        private void ExitFreeSpin()
        {
            ChangeBGPanel(0);
            ContentModel.Instance.freeSpinTotalTimes = 0;
            ContentModel.Instance.freeSpinPlayTimes = 0;
            ContentModel.Instance.PendingAlgoFreeSettle = false;
            PlayAnim(norNpcAnim, "idle");
            slotMachineCtrl.EndBonusFreeSpin();
            OnGameReset();
            _allWinCredit = 0;
            FreeSpinSessionStoreG3990.FinishAndClearAll();
        }


        /// <summary>Parse 后必须把免费档写进库，成功前不能发 20102，也不能请求下一把。</summary>
        private IEnumerator WaitFreeReconnectPersist()
        {
            if (ApplicationSettings.Instance.isMock)
                yield break;

            while (true)
            {
                bool done = false;
                bool saved = false;
                FreeSpinSessionStoreG3990.TryPersistOrClearSession(ok =>
                {
                    saved = ok;
                    done = true;
                });
                float deadline = Time.realtimeSinceStartup + 30f;
                yield return new WaitUntil(() => done || Time.realtimeSinceStartup >= deadline);
                if (done && saved)
                    yield break;

                DebugUtils.LogError("[G3990] 免费重连保存未成功，暂不发 20102，重试");
                yield return new WaitForSecondsRealtime(1f);
            }
        }

        #endregion
    }
}