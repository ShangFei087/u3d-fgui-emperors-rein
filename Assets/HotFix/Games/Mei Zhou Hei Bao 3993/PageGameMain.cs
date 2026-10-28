using FairyGUI;
using GameMaker;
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
using Object = UnityEngine.Object;

namespace MeiZhouHeiBao_3993
{
    /// <summary>游戏配置 JSON 根节点（赔率表、线数、赢钱倍数等）。</summary>
    public class GameConfigRoot
    {
        /// <summary>游戏 ID。</summary>
        [JsonProperty("game_id")] public int GameId;

        /// <summary>内部游戏名。</summary>
        [JsonProperty("game_name")] public string GameName;

        /// <summary>展示用游戏名。</summary>
        [JsonProperty("display_name")] public string DisplayName;

        /// <summary>赔付线数量。</summary>
        [JsonProperty("line_num")] public int LineNum;

        /// <summary>大奖档位对应的赢钱倍数。</summary>
        [JsonProperty("win_level_multiple")] public Dictionary<string, long> WinLevelMultiple { get; set; }

        /// <summary>符号赔率表。</summary>
        [JsonProperty("symbol_paytable")]
        public Dictionary<string, PayTableSymbolInfo> SymbolPaytable { get; set; }

        /// <summary>支付线坐标配置。</summary>
        [JsonProperty("pay_lines")] public List<List<int>> pay_lines { get; set; }
    }

    /// <summary>3993 主游戏页：普通局、免费局、大奖小游戏流程与 UI 绑定。</summary>
    public class PageGameMain : MachinePageBase
    {
        /// <summary>FairyGUI 包名。</summary>
        public new const string pkgName = "MeiZhouHeiBao";
        /// <summary>主界面组件名。</summary>
        public new const string resName = "PageGameMain";
        /// <summary>预制体根路径。</summary>
        private const string PrefabPath = "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs";

        // --------------------------------------------- 通用变量 -----------------------------------------------
        /// <summary>OnInit 待加载预制体计数，减到 0 后 InitParam。</summary>
        private int _totalCount = -1;
        /// <summary>底部 Panel 根节点。</summary>
        private GComponent _gOwnerPanel;
        /// <summary>对象池是否已初始化，避免重复 Add/PreLoad。</summary>
        private bool _isInitPool = false;
        /// <summary>底部 Panel 是否已就绪（BottomPanelReady）。</summary>
        private bool _isBottomPanelReady;
        /// <summary>对象池 DoTask 是否已全部完成。</summary>
        private bool _isPoolPreloadDone;
        /// <summary>是否已向 PageManager 派发过 preLoadedCallback。</summary>
        private bool _hasNotifiedPagePreloaded;

        /// <summary>Slot Game Main Controller 根物体。</summary>
        private GameObject _goGameCtrl;
        /// <summary>协程与 Update 托管。</summary>
        private MonoHelper _monoHelper;
        /// <summary>FGUI pageControl：normalGame / freeGame / bonusGame。</summary>
        private Controller _pageController;
        /// <summary>符号 Hit/边框/Appear 对象池。</summary>
        private FguiPoolHelper _fGuiPoolHelper;
        /// <summary>底部按钮与赢分框控制器。</summary>
        private PanelController3993 _panelController;
        /// <summary>GObject 对象池。</summary>
        private FguiGObjectPoolHelper _fGuiGObjectPoolHelper;
        /// <summary>本局音效控制器。</summary>
        private GameSoundController3993 _gameSoundController;
        /// <summary>主盘滚轮控制器。</summary>
        private SlotMachineController3993 _slotMachineController;
        /// <summary>上次派发 AnchorPanelChange 的 Panel，避免重复触发。</summary>
        private GComponent _lastAnchorPanelForDispatch;
        /// <summary>顶部 Major 彩金数字滚轮。</summary>
        private readonly MiniReelGroup uiJpMajorCtrl = new MiniReelGroup();
        /// <summary>顶部 Minor 彩金数字滚轮。</summary>
        private readonly MiniReelGroup uiJpMinorCtrl = new MiniReelGroup();
        /// <summary>顶部 Mini 彩金数字滚轮。</summary>
        private readonly MiniReelGroup uiJpMiniCtrl = new MiniReelGroup();

        /// <summary>当前总押注。</summary>
        private long TotalBet => MainModel.Instance.contentMD.totalBet;

        /// <summary>是否播放加分滚动动画（急停或立即吐币时跳过）。</summary>
        private bool IsAddCreditAnim => !(_slotMachineController.isStopImmediately == true || SBoxModel.Instance.isCoinOutImmediately);

        /// <summary>赔付表页面列表（当前未使用）。</summary>
        private List<GComponent> _lstPayTable;
        /// <summary>说明书控制器。</summary>
        private PayTableController3993 _payTableController = new PayTableController3993();
        /// <summary>停轮按钮是否置灰锁定。</summary>
        private bool _isStopButtonLocked;
        /// <summary>积分不足时是否已提示投币。</summary>
        private bool _tipCoinIn;
        /// <summary>已处理的联网彩金订单，避免主机重发重复加分。</summary>
        private readonly HashSet<long> _handledOnlineJackpotOrderIds = new HashSet<long>();
        /// <summary>本把滚轮是否已全部停稳。</summary>
        private bool _isStoppedSlotMachine;

        /// <summary>Idle 循环中奖展示协程。</summary>
        private Coroutine _corGameIdle;
        /// <summary>自动旋转协程。</summary>
        private Coroutine _corGameAuto;
        /// <summary>单次旋转协程。</summary>
        private Coroutine _corGameOnce;
        /// <summary>滚轮转动协程（预留）。</summary>
        private Coroutine _corReelsTurn;
        /// <summary>当前是否在断电重连续跑免费。</summary>
        private bool _isFreeSpinReconnect;
        /// <summary>没有本地档时，等 20200 带回同步游标再开转。</summary>
        private Coroutine _corWaitFreeSync;

        // --------------------------------------------- 普通游戏 -----------------------------------------------
        /// <summary>普通局 NPC 预制体。</summary>
        GameObject goNormalNpc;
        /// <summary>大奖局 NPC 预制体。</summary>
        GameObject goSmallGameNpc;
        /// <summary>NPC 挂点。</summary>
        GComponent anchorNpc;
        /// <summary>当前场景中的普通 NPC 实例。</summary>
        GameObject clonegoNormalNpc;
        /// <summary>当前场景中的大奖 NPC 实例。</summary>
        GameObject clonegoSmallGameNpc;
        /// <summary>当前 NPC AnimPlayer（普通/大奖共用，同时只存在一个）。</summary>
        private AnimPlayer _animNormalNpc;
        /// <summary>连续未中奖局数，满 NpcNoWinIdle2Count 播 Idle2。</summary>
        private int _notHitSpinCount;
        /// <summary>连续未中奖达到该次数后播 NPC Idle2。</summary>
        private const int NpcNoWinIdle2Count = 5;
        /// <summary>黑豹符号 ID。</summary>
        private const int NpcPantherSymbolId = 9;
        /// <summary>Bonus 符号 ID。</summary>
        private const int NpcBonusSymbolId = 12;
        /// <summary>免费加速框预制体。</summary>
        GameObject goFreeSpeedBorder;
        /// <summary>Bonus 加速框预制体。</summary>
        GameObject goBonusSpeedBorder;
        /// <summary>免费加速框挂点。</summary>
        GComponent anchorFreeSpeedBorder;
        /// <summary>Bonus 加速框挂点。</summary>
        GComponent anchorBonusSpeedBorder;
        /// <summary>免费加速框实例。</summary>
        GameObject clonegoFreeSpeedBorder;
        /// <summary>Bonus 加速框实例。</summary>
        GameObject clonegoBonusSpeedBorder;
        /// <summary>即将停轴的目标列（加速框跟随）。</summary>
        private int _speedUpTargetCol = -1;
        /// <summary>加速框跟随协程。</summary>
        private Coroutine _corEffectSlowMotion;
        /// <summary>咆哮 Spine 预制体。</summary>
        private GameObject goRoar;
        /// <summary>咆哮挂点。</summary>
        private GComponent anchorRoar;
        /// <summary>咆哮实例。</summary>
        private GameObject clonegoRoar;
        /// <summary>咆哮播放器。</summary>
        private AnimPlayer _animRoar;
        /// <summary>免费过场 Spine 预制体。</summary>
        private GameObject goFadeFreeGame;
        /// <summary>大奖过场 Spine 预制体。</summary>
        private GameObject goFadeSmallGame;
        /// <summary>免费过场挂点。</summary>
        private GComponent anchorFadeFreeGame;
        /// <summary>大奖过场挂点。</summary>
        private GComponent anchorFadeSmallGame;
        /// <summary>免费过场实例。</summary>
        private GameObject clonegoFadeFreeGame;
        /// <summary>大奖过场实例。</summary>
        private GameObject clonegoFadeSmallGame;
        /// <summary>免费过场播放器。</summary>
        private AnimPlayer _animFadeFreeGame;
        /// <summary>大奖过场播放器。</summary>
        private AnimPlayer _animFadeSmallGame;
        /// <summary>过场播完后隐藏协程。</summary>
        private Coroutine _corHideFade;
        /// <summary>免费过场 Animator 状态名。</summary>
        private const string AnimFadeFreeGame = "Transition_NGTOFG";
        /// <summary>大奖过场入口状态，后续 in→idle→out 由 Controller 跳转。</summary>
        private const string AnimFadeSmallGame = "in";
        /// <summary>免费过场时长，播完隐藏。</summary>
        private const float FadeFreeDuration = 2.7f;
        /// <summary>大奖过场时长，播完隐藏。</summary>
        private const float FadeSmallDuration = 6.2f;

        // --------------------------------------------- 免费游戏 -----------------------------------------------
        /// <summary>免费收集盒根节点。</summary>
        private GComponent cptBoxFreeCollet;
        /// <summary>剩余免费次数文本。</summary>
        private GTextField txtRemainFreeTime;
        /// <summary>总免费次数文本。</summary>
        private GTextField txtTotalFreeTime;
        /// <summary>已收集黑豹数量文本。</summary>
        private GTextField txtFreeCollect;
        /// <summary>免费局累计赢分。</summary>
        private long _allWinCredit = 0;
        /// <summary>本局变豹与收集 UI 用的已见数量。total 为 Parse 后含本局的保存值。</summary>
        private int CurPantherSymbolCount;
        /// <summary>拖尾父节点。</summary>
        private GComponent _anchorEffectFrame;
        /// <summary>拖尾模板节点（池化复制用）。</summary>
        private GComponent _templateAnchorTrails;
        /// <summary>收集盒星光挂点。</summary>
        private GComponent _anchorEffFgStar;
        /// <summary>收集盒星光预制体。</summary>
        private GameObject _goEffFgStar;
        /// <summary>免费黑豹拖尾飞行时长。</summary>
        private const float PantherTrailDuration = 0.4f;
        /// <summary>多只黑豹拖尾错开间隔。</summary>
        private const float PantherTrailStagger = 0.05f;
        /// <summary>免费转豹 Spine 状态名。</summary>
        private const string FreeConvertAnim = "collect";
        /// <summary>读不到 Animator 时长时的转豹等待。</summary>
        private const float FreeConvertFallbackDuration = 1.5f;
        /// <summary>星光展示时长。</summary>
        private const float PantherStarDuration = 0.4f;
        /// <summary>免费收集进度框预制体。</summary>
        GameObject goFreeCollectBorder;
        /// <summary>4 档收集进度框挂点。</summary>
        GComponent[] _anchorFreeCollectBorders = new GComponent[4];
        /// <summary>4 档收集进度框实例。</summary>
        GameObject[] _clonegoFreeCollectBorders = new GameObject[4];
        /// <summary>免费触发局快照栈，用于嵌套免费/重连。</summary>
        private readonly Stack<Dictionary<string, object>> _freeSaveStack = new Stack<Dictionary<string, object>>();

        // --------------------------------------------- 彩金游戏 -----------------------------------------------
        /// <summary>大奖 15 轴流程管理。</summary>
        private RewardMgr3993 _rewardMgr;
        /// <summary>大奖收集光效预制体。</summary>
        private GameObject _goEffSgGlow;
        /// <summary>豹头 Hit 停留时长。</summary>
        private const float PantherWinHitHold = 0.4f;
        /// <summary>普通局豹头拖尾飞行时长。</summary>
        private const float PantherWinTrailDuration = 0.4f;
        /// <summary>普通局豹头拖尾间隔。</summary>
        private const float PantherWinTrailGap = 0.15f;
        /// <summary>大奖爪子 Spine 预制体。</summary>
        private GameObject goZhuazi;
        /// <summary>大奖爪子挂点。</summary>
        private GComponent anchorZhuaZi;
        /// <summary>大奖爪子实例。</summary>
        private GameObject clonegoZhuazi;

        protected override void OnInit()
        {
            contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
            base.OnInit();

            // ---------- 1. 加载common,普通游戏,免费游戏,彩金游戏预制体到内存 ----------
            _totalCount = 15;
            if (UIPackage.GetByName("Common") == null)
            {
                ResourceManager02.Instance.LoadAssetBundleAsync("Assets/GameRes/Games/Common/FGUIs", (bundle) =>
                {
                    UIPackage.AddPackage(bundle);
                });
            }

            ResourceManager02.Instance.LoadAsset<GameObject>("Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Game Controller/Slot Game Main Controller.prefab", (clone) =>
            {
                _goGameCtrl = Object.Instantiate(clone, null);
                _goGameCtrl.name = "Slot Game Main Controller 3993";
                _goGameCtrl.transform.SetParent(null);
                _slotMachineController =
                    _goGameCtrl.transform.Find("Slot Machine").GetComponent<SlotMachineController3993>();
                _monoHelper = _goGameCtrl.transform.GetComponent<MonoHelper>();
                _fGuiPoolHelper = _goGameCtrl.transform.Find("Pool").GetComponent<FguiPoolHelper>();
                _fGuiGObjectPoolHelper =
                    _goGameCtrl.transform.Find("GObject Pool").GetComponent<FguiGObjectPoolHelper>();
                _panelController = _goGameCtrl.transform.Find("Panel").GetComponent<PanelController3993>();
                ResLoadedCallback();
            });

            // 普通预制体
            ResourceManager02.Instance.LoadAsset<GameObject>("Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/PageGameMain/NormalNpc.prefab",
              (GameObject clone) =>
              {
                  goNormalNpc = clone;
                  ResLoadedCallback();
              });
            ResourceManager02.Instance.LoadAsset<GameObject>("Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/Border/ScatterSpeedBorder.prefab",
              (GameObject clone) =>
              {
                  goFreeSpeedBorder = clone;
                  ResLoadedCallback();
              });
            ResourceManager02.Instance.LoadAsset<GameObject>("Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/Border/BonusSpeedBorder.prefab",
              (GameObject clone) =>
              {
                  goBonusSpeedBorder = clone;
                  ResLoadedCallback();
              });

            // 免费预制体

            ResourceManager02.Instance.LoadAsset<GameObject>("Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/Border/FreeCollectBorder.prefab",
              (GameObject clone) =>
              {
                  goFreeCollectBorder = clone;
                  ResLoadedCallback();
              });
            ResourceManager02.Instance.LoadAsset<GameObject>("Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Effect/Eff_fg_tuowei.prefab",
              (GameObject clone) =>
              {
                  ResLoadedCallback();
              });
            ResourceManager02.Instance.LoadAsset<GameObject>("Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Effect/Eff_fg_star.prefab",
              (GameObject clone) =>
              {
                  _goEffFgStar = clone;
                  ResLoadedCallback();
              });

            // 彩金预制体
            ResourceManager02.Instance.LoadAsset<GameObject>("Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/PageGameMain/SmallGameNpc.prefab",
              (GameObject clone) =>
              {
                  goSmallGameNpc = clone;
                  ResLoadedCallback();
              });
            ResourceManager02.Instance.LoadAsset<GameObject>("Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Effect/Effect_sg_glow.prefab",
              (GameObject clone) =>
              {
                  _goEffSgGlow = clone;
                  ResLoadedCallback();
              });
            ResourceManager02.Instance.LoadAsset<GameObject>("Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Effect/Effect_sg_trails.prefab",
              (GameObject clone) =>
              {
                  ResLoadedCallback();
              });
            ResourceManager02.Instance.LoadAsset<GameObject>("Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Effect/Effect_ng_trails.prefab",
              (GameObject clone) =>
              {
                  ResLoadedCallback();
              });
            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "/PageGameMain/Transition_NGTOFG.prefab",
              (GameObject clone) =>
              {
                  goFadeFreeGame = clone;
                  ResLoadedCallback();
              });
            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "/PageGameMain/Transition_JPTONG.prefab",
              (GameObject clone) =>
              {
                  goFadeSmallGame = clone;
                  ResLoadedCallback();
              });
            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "/Effect/Eff_ng_zhuazi.prefab",
              (GameObject clone) =>
              {
                  goZhuazi = clone;
                  ResLoadedCallback();
              });
            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath + "/Effect/Eff_Roar.prefab",
              (GameObject clone) =>
              {
                  goRoar = clone;
                  ResLoadedCallback();
              });

            // ------------------------- 2. 接收硬件按钮点击 ----------------------------
            machineBtnClickHelper = new MachineButtonClickHelper()
            {
                shortClickHandler = new Dictionary<MachineButtonKey, Action<MachineButtonInfo>>()
                {
                    [MachineButtonKey.BtnSpin] = (info) =>
                    {
                        if (PanelBaseController.ShouldBlockPhysicalSpinInput)
                            return;
                        if (!isReady) return;

                        Debug.LogError("游戏接受到机台短按的数据：Spin");
                        // 机台短按不走屏幕 Touch，需单独播短按特效。
                        _panelController.PlaySpinShortPressEffect();
                        EventData<bool> res = new EventData<bool>(PanelEvent.SpinButtonClick, false);
                        OnClickSpinButton(res);
                    },
                },
                longClickHandler = new Dictionary<MachineButtonKey, Action<MachineButtonInfo>>()
                {
                    [MachineButtonKey.BtnSpin] = (info) =>
                    {
                        if (PanelBaseController.ShouldBlockPhysicalSpinInput)
                            return;
                        if (!isReady) return;

                        DebugUtils.LogError("游戏接受到机台长按的数据：Spin");
                        // 长按已成立，关掉按住预览，随后进入 Auto。
                        _panelController.StopSpinLongPressEffect();
                        EventData<bool> res = new EventData<bool>(PanelEvent.SpinButtonClick, true);
                        OnClickSpinButton(res);
                    }
                },
                downClickHandler = new Dictionary<MachineButtonKey, Action<MachineButtonInfo>>()
                {
                    [MachineButtonKey.BtnSpin] = (info) =>
                    {
                        if (PanelBaseController.ShouldBlockPhysicalSpinInput)
                            return;
                        if (!isReady) return;
                        // 按下后 0.4s 预览长按循环特效，与屏幕按钮一致。
                        _panelController.NotifySpinPressBegin();
                    }
                },
                upClickHandler = new Dictionary<MachineButtonKey, Action<MachineButtonInfo>>()
                {
                    [MachineButtonKey.BtnSpin] = (info) =>
                    {
                        // 抬起即关闭长按循环特效，避免特效残留。
                        _panelController.NotifySpinPressEnd();
                    }
                }
            };
        }

        public override void InitParam()
        {
            if (!isInit) return;

            // ---------- 1. MainModel、PayTable、本地 JSON ----------
            MainModel.Instance.lineNum = 25;
            MainModel.Instance.gameID = 3993;
            MainModel.Instance.gameName = "MeiZhouHeiBao3993";
            MainModel.Instance.displayName = "MeiZhouHeiBao_3993";
            MainModel.Instance.contentMD = ContentModel.Instance;
            MainModel.Instance.cutomMD = CustomModel.Instance;
            MainModel.Instance.contentMD.betIndex = 0;
            ContentModel.Instance.totalBet = SBoxModel.Instance.betList[ContentModel.Instance.betIndex];

            List<GComponent> lstPayTable = new List<GComponent>();
            foreach (string url in CustomModel.Instance.payTable)
            {
                GComponent paytable = UIPackage.CreateObjectFromURL(url).asCom;
                lstPayTable.Add(paytable);
            }
            ContentModel.Instance.goPayTableLst = lstPayTable.ToArray();

            // ---------- 2. FairyGUI 对象池（须先于滚轮 Init） ----------
            if (_fGuiPoolHelper != null && !_isInitPool)
            {
                _isInitPool = true;
                _fGuiPoolHelper.Add(TagPoolObject.SymbolHit, CustomModel.Instance.symbolHitEffect.Values.ToList(), "symbol_hit#", 5);
                _fGuiPoolHelper.PreLoad(TagPoolObject.SymbolHit); // 中奖动画
                _fGuiPoolHelper.Add(TagPoolObject.SymbolBorder, CustomModel.Instance.borderEffect, "border#", 15);
                _fGuiPoolHelper.Add(TagPoolObject.SymbolBorder, CustomModel.Instance.pantherNormalBorderEffect, "border#", 5);
                _fGuiPoolHelper.PreLoad(TagPoolObject.SymbolBorder); // 边框
                _fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolAppearEffect.Values.ToList(), "symbol_appear#", 5);
                _fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolRewardBonusEffect, "symbol_reward_bonus#", 15);
                _fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolRewardJpMajorEffect, "symbol_reward_jp#", 1);
                _fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolRewardJpMinorEffect, "symbol_reward_jp#", 1);
                _fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolRewardJpMiniEffect, "symbol_reward_jp#", 1);
                _fGuiPoolHelper.Add(TagPoolObject.SymbolAppear, CustomModel.Instance.symbolFreeConvertEffect.Values.ToList(), "symbol_free#", 5);
                _fGuiPoolHelper.PreLoad(TagPoolObject.SymbolAppear); // 落下后图标静止动画 / 免费转豹
              
                _fGuiPoolHelper.Add(TagPoolObject.EffectTrail, CustomModel.Instance.trailFgEffect, "trail_fg#", 10);
                _fGuiPoolHelper.Add(TagPoolObject.EffectTrail, CustomModel.Instance.trailNgEffect, "trail_ng#", 3);
                _fGuiPoolHelper.Add(TagPoolObject.EffectTrail, CustomModel.Instance.trailSgEffect, "trail_sg#", 3);
                _fGuiPoolHelper.PreLoad(TagPoolObject.EffectTrail);
                _fGuiPoolHelper.Add(TagPoolObject.EffectGlow, CustomModel.Instance.glowSgEffect, "glow_sg#", 4);
                _fGuiPoolHelper.PreLoad(TagPoolObject.EffectGlow);
                PrewarmSmallGameNumPool();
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


            // ---------- 3.滚轮控制器 ----------
            GComponent gSlotMachine = contentPane.GetChild("slotMachine").asCom;
            GComponent gReels = gSlotMachine.GetChild("reels").asCom;
            GComponent gSlotCover = gSlotMachine.asCom.GetChild("slotCover").asCom;
            GComponent gPlayLines = gSlotMachine.asCom.GetChild("playLines").asCom;
            GComponent gFrame = contentPane.GetChild("anchorFrame").asCom;
            MachineDataController3993.Instance.init();
            _slotMachineController.Init(gSlotCover, gPlayLines, gReels, gFrame, _fGuiPoolHelper,_fGuiGObjectPoolHelper);

            GComponent gRewardSlotMachine = contentPane.GetChild("rewardSlotMachine")?.asCom;
            if (gRewardSlotMachine != null)
            {
                _rewardMgr ??= new RewardMgr3993();
                _rewardMgr.Init(gRewardSlotMachine, contentPane, _monoHelper, _fGuiPoolHelper, gFrame);
            }

            _anchorEffectFrame = contentPane.GetChild("anchorEffectFrame") as GComponent;
            _templateAnchorTrails = _anchorEffectFrame?.GetChild("anchorTrails") as GComponent
                                    ?? contentPane.GetChild("anchorTrails") as GComponent;
            if (_templateAnchorTrails != null)
                _templateAnchorTrails.visible = false;
            _rewardMgr?.SetCollectContext(_anchorEffectFrame, _templateAnchorTrails, _goEffSgGlow, _panelController);

            // ---------- 4. 底部菜单 Panel ----------
            _gOwnerPanel = contentPane.GetChild("panel").asCom;
            ContentModel.Instance.goAnthorPanel = _gOwnerPanel;
            MainModel.Instance.contentMD.goAnthorPanel = _gOwnerPanel;
            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_EVENT,OnBottomPanelReadyForPreload);
            EventCenter.Instance.AddEventListener<EventData>(PanelEvent.ON_PANEL_EVENT, OnBottomPanelReadyForPreload);
            TryTriggerAnchorPanelChange();
            if (!isOpen) return;

            // ---------- 5.音乐和界面控制 ----------
            _gameSoundController = new GameSoundController3993();
            _pageController = contentPane.GetController("pageControl");

            // ---------- 6.初始化FairyGUI组件 --------
            uiJpMajorCtrl.Init("Major", contentPane.GetChild("jpMajor").asCom.GetChild("reels").asList, "N0");
            uiJpMinorCtrl.Init("Minor", contentPane.GetChild("jpMinor").asCom.GetChild("reels").asList, "N0");
            uiJpMiniCtrl.Init("Mini", contentPane.GetChild("jpMini").asCom.GetChild("reels").asList, "N0");
            uiJpMajorCtrl.SetReelWidth(40);
            uiJpMinorCtrl.SetReelWidth(35);
            uiJpMiniCtrl.SetReelWidth(35);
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

                uiJpMajorCtrl.SetData((int)jsonNode["major"]);
                uiJpMinorCtrl.SetData((int)jsonNode["minor"]);
                uiJpMiniCtrl.SetData((int)jsonNode["mini"]);
            });

            //---------- 7.Clone预制体到UI锚点上 --------
            GComponent localNpc = contentPane.GetChild("anchorNpc").asCom;
            if (anchorNpc != localNpc)
            {
                GameCommon.FguiUtils.DeleteWrapper(anchorNpc);
                clonegoNormalNpc = GameObject.Instantiate(goNormalNpc);
                anchorNpc = localNpc;
                GameCommon.FguiUtils.AddWrapper(anchorNpc, clonegoNormalNpc);
                BindNormalNpc(clonegoNormalNpc);
            }

            GComponent localScatterSpeedBorder = contentPane.GetChild("anchorScatterSpeedBorder").asCom;
            if (anchorFreeSpeedBorder != localScatterSpeedBorder)
            {
                GameCommon.FguiUtils.DeleteWrapper(anchorFreeSpeedBorder);
                clonegoFreeSpeedBorder = GameObject.Instantiate(goFreeSpeedBorder);
                anchorFreeSpeedBorder = localScatterSpeedBorder;
                GameCommon.FguiUtils.AddWrapper(localScatterSpeedBorder, clonegoFreeSpeedBorder);
                localScatterSpeedBorder.visible = false;
            }

            GComponent localBonusSpeedBorder = contentPane.GetChild("anchorBonusSpeedBorder").asCom;
            if (anchorBonusSpeedBorder != localBonusSpeedBorder)
            {
                GameCommon.FguiUtils.DeleteWrapper(anchorBonusSpeedBorder);
                clonegoBonusSpeedBorder = GameObject.Instantiate(goBonusSpeedBorder);
                anchorBonusSpeedBorder = localBonusSpeedBorder;
                GameCommon.FguiUtils.AddWrapper(localBonusSpeedBorder, clonegoBonusSpeedBorder);
                localBonusSpeedBorder.visible = false;
            }


            GComponent localboxFreeCollect = contentPane.GetChild("boxFreeCollet").asCom;
            for (int i = 0; i < 4; i++)
            {
                GComponent localAnchor = localboxFreeCollect.GetChild("anchorFreeCollectBorder" + (i + 1)).asCom;
                if (_anchorFreeCollectBorders[i] == localAnchor) continue;

                GameCommon.FguiUtils.DeleteWrapper(_anchorFreeCollectBorders[i]);
                _clonegoFreeCollectBorders[i] = GameObject.Instantiate(goFreeCollectBorder);
                _anchorFreeCollectBorders[i] = localAnchor;
                GameCommon.FguiUtils.AddWrapper(localAnchor, _clonegoFreeCollectBorders[i]);
                _anchorFreeCollectBorders[i].visible = false;
            }

            //---------- 8.特效功能制作 -----------------
            GComponent localRoar = contentPane.GetChild("anchorRoar") as GComponent;
            if (localRoar != null && goRoar != null
                && (anchorRoar != localRoar || _animRoar == null))
            {
                _animRoar?.DetachAll();
                GameCommon.FguiUtils.DeleteWrapper(anchorRoar);
                clonegoRoar = Object.Instantiate(goRoar);
                clonegoRoar.SetActive(false);
                anchorRoar = localRoar;
                GameCommon.FguiUtils.AddWrapper(anchorRoar, clonegoRoar);
                _animRoar = new AnimPlayer(clonegoRoar);
                SetAnchorSpineVisible(anchorRoar, false);
            }
            _rewardMgr?.SetRoarSpine(anchorRoar, _animRoar);

            GComponent localFadeFreeGame = contentPane.GetChild("anchorFadeFreeGame") as GComponent;
            if (localFadeFreeGame != null && goFadeFreeGame != null
                && (anchorFadeFreeGame != localFadeFreeGame || _animFadeFreeGame == null))
            {
                _animFadeFreeGame?.DetachAll();
                GameCommon.FguiUtils.DeleteWrapper(anchorFadeFreeGame);
                clonegoFadeFreeGame = Object.Instantiate(goFadeFreeGame);
                clonegoFadeFreeGame.SetActive(false);
                anchorFadeFreeGame = localFadeFreeGame;
                GameCommon.FguiUtils.AddWrapper(anchorFadeFreeGame, clonegoFadeFreeGame);
                _animFadeFreeGame = new AnimPlayer(clonegoFadeFreeGame);
                SetAnchorSpineVisible(anchorFadeFreeGame, false);
            }

            GComponent localFadeSmallGame = contentPane.GetChild("anchorFadeSmallGame") as GComponent;
            if (localFadeSmallGame != null && goFadeSmallGame != null
                && (anchorFadeSmallGame != localFadeSmallGame || _animFadeSmallGame == null))
            {
                _animFadeSmallGame?.DetachAll();
                GameCommon.FguiUtils.DeleteWrapper(anchorFadeSmallGame);
                clonegoFadeSmallGame = Object.Instantiate(goFadeSmallGame);
                clonegoFadeSmallGame.SetActive(false);
                anchorFadeSmallGame = localFadeSmallGame;
                GameCommon.FguiUtils.AddWrapper(anchorFadeSmallGame, clonegoFadeSmallGame);
                _animFadeSmallGame = new AnimPlayer(clonegoFadeSmallGame);
                SetAnchorSpineVisible(anchorFadeSmallGame, false);
            }

            GComponent localZhuaZi = contentPane.GetChild("anchorZhuaZi") as GComponent;
            if (localZhuaZi != null && goZhuazi != null
                && (anchorZhuaZi != localZhuaZi || clonegoZhuazi == null))
            {
                GameCommon.FguiUtils.DeleteWrapper(anchorZhuaZi);
                clonegoZhuazi = Object.Instantiate(goZhuazi);
                anchorZhuaZi = localZhuaZi;
                GameCommon.FguiUtils.AddWrapper(anchorZhuaZi, clonegoZhuazi);
                SetAnchorSpineVisible(anchorZhuaZi, false);
            }
            _rewardMgr?.SetZhuaziSpine(anchorZhuaZi, clonegoZhuazi);
            cptBoxFreeCollet= localboxFreeCollect;
           
            bool willRestoreFree = ShouldRestoreFreeSpinSession();
            if (!willRestoreFree)
                cptBoxFreeCollet.GetTransition("exitFree").Play();
            //txtRemainFreeTime = contentPane.GetChild("freeOutFrame").asCom.GetChild("txtRemainFreeTime").asTextField;
            //txtTotalFreeTime = contentPane.GetChild("freeOutFrame").asCom.GetChild("txtTotalFreeTime").asTextField;
            txtFreeCollect = cptBoxFreeCollet.GetChild("txtFreeCollect").asTextField;

            _anchorEffFgStar = cptBoxFreeCollet.GetChild("anchorEff_fg_star") as GComponent;
            if (_anchorEffFgStar != null && _goEffFgStar != null)
            {
                GameCommon.FguiUtils.DeleteWrapper(_anchorEffFgStar);
                GameCommon.FguiUtils.AddWrapper(_anchorEffFgStar, Object.Instantiate(_goEffFgStar));
                _anchorEffFgStar.visible = false;
            }

            _anchorEffectFrame = contentPane.GetChild("anchorEffectFrame") as GComponent;
            _templateAnchorTrails = _anchorEffectFrame?.GetChild("anchorTrails") as GComponent
                                    ?? contentPane.GetChild("anchorTrails") as GComponent;
            if (_templateAnchorTrails != null)
                _templateAnchorTrails.visible = false;

            _rewardMgr?.SetCollectContext(_anchorEffectFrame, _templateAnchorTrails, _goEffSgGlow, _panelController);

            isReady = true;
            TryRestoreFreeSpinSession();
        }

        public override void OnOpen(PageName currentPageName, EventData eventData)
        {
            if (_goGameCtrl != null && !_goGameCtrl.activeSelf)
                _goGameCtrl.SetActive(true);
            SlotGameEffectManager.Instance.SetEffect(SlotGameEffect.Default);
            base.OnOpen(currentPageName, eventData);
            EventCenter.Instance.AddEventListener<EventData>(PanelEvent.ON_PANEL_INPUT_EVENT, OnClickSpinButton);
            EventCenter.Instance.AddEventListener<CoinPushSpinParseEventArgs>(SBoxEventHandle.SBOX_COIN_PUSH_SPIN_PARSE, OnCoinPushSpinResultParse);
            EventCenter.Instance.AddEventListener<EventData>(SlotMachineEvent.ON_SLOT_EVENT, OnStopSlot);
            EventCenter.Instance.AddEventListener<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT, OnSlotDetailEvent);
            EventCenter.Instance.AddEventListener<WinJackpotInfo>(GlobalEvent.JackpotOnlineWin, OnJackpotOnLine);
            InitParam();
            if (ContentModel.Instance.nextReelStripsIndex == "FS")
                EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_AUDIO_EVENT, new EventData(Game3993AudioEvent.BgmFreeSpinGame));
            else
                EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_AUDIO_EVENT, new EventData(Game3993AudioEvent.BgmRegularGame));
        }

        public override void OnClose(EventData eventData = null)
        {
            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_INPUT_EVENT, OnClickSpinButton);
            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_EVENT,OnBottomPanelReadyForPreload);
            EventCenter.Instance.RemoveEventListener<CoinPushSpinParseEventArgs>(SBoxEventHandle.SBOX_COIN_PUSH_SPIN_PARSE, OnCoinPushSpinResultParse);
            EventCenter.Instance.RemoveEventListener<EventData>(SlotMachineEvent.ON_SLOT_EVENT, OnStopSlot);
            EventCenter.Instance.RemoveEventListener<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT, OnSlotDetailEvent);
            EventCenter.Instance.RemoveEventListener<WinJackpotInfo>(GlobalEvent.JackpotOnlineWin, OnJackpotOnLine);
            StopAllGameCoroutines();
            if (_slotMachineController != null)
            {
                OnGameReset();
                _slotMachineController.ClearBonusScoreBinds();
            }
           
            _speedUpTargetCol = -1;
            //清除拖尾
            ClearPantherTrails();
            HideCollectStar();
            _rewardMgr?.Dispose();
            StopHideFade();
            //删clone
            ReleaseSceneWrappers();
            if (_monoHelper != null)
                _monoHelper.updateHandle.RemoveAllListeners();
            if (_goGameCtrl != null && _goGameCtrl.activeSelf)
                _goGameCtrl.SetActive(false);
            _lastAnchorPanelForDispatch = null;
            base.OnClose(eventData);
        }

        protected override void OnLanguageChange(I18nLang lang)
        {
            StopHideFade();
            HideFadeSpines();
            SetAnchorSpineVisible(anchorZhuaZi, false);
            SetAnchorSpineVisible(anchorRoar, false);
            // PageBase.OnChangeLanguageBase 已 Dispose 并重建 contentPane，这里不要再拆一次。
            // 关着页时不 Init：底部 Panel 当时 inactive，绑不上新 gOwnerPanel。
            if (!isOpen)
                return;
            InitParam();
        }


        #region 退出大厅
        /// <summary>
        /// 退大厅时删除clone（NPC/框/过场/爪子/咆哮/星光）。
        /// </summary>
        private void ReleaseSceneWrappers()
        {
            _animNormalNpc?.DetachAll();
            _animNormalNpc = null;
            _animRoar?.DetachAll();
            _animRoar = null;
            _animFadeFreeGame?.DetachAll();
            _animFadeFreeGame = null;
            _animFadeSmallGame?.DetachAll();
            _animFadeSmallGame = null;

            GameCommon.FguiUtils.DeleteWrapper(anchorNpc);
            anchorNpc = null;
            clonegoNormalNpc = null;
            clonegoSmallGameNpc = null;

            GameCommon.FguiUtils.DeleteWrapper(anchorFreeSpeedBorder);
            anchorFreeSpeedBorder = null;
            clonegoFreeSpeedBorder = null;

            GameCommon.FguiUtils.DeleteWrapper(anchorBonusSpeedBorder);
            anchorBonusSpeedBorder = null;
            clonegoBonusSpeedBorder = null;

            for (int i = 0; i < _anchorFreeCollectBorders.Length; i++)
            {
                GameCommon.FguiUtils.DeleteWrapper(_anchorFreeCollectBorders[i]);
                _anchorFreeCollectBorders[i] = null;
                _clonegoFreeCollectBorders[i] = null;
            }

            GameCommon.FguiUtils.DeleteWrapper(anchorRoar);
            anchorRoar = null;
            clonegoRoar = null;

            GameCommon.FguiUtils.DeleteWrapper(anchorFadeFreeGame);
            anchorFadeFreeGame = null;
            clonegoFadeFreeGame = null;

            GameCommon.FguiUtils.DeleteWrapper(anchorFadeSmallGame);
            anchorFadeSmallGame = null;
            clonegoFadeSmallGame = null;

            GameCommon.FguiUtils.DeleteWrapper(anchorZhuaZi);
            anchorZhuaZi = null;
            clonegoZhuazi = null;

            GameCommon.FguiUtils.DeleteWrapper(_anchorEffFgStar);
            _anchorEffFgStar = null;
        }


        /// <summary>停止 Idle / Auto / Once / 加速框等游戏协程。</summary>
        private void StopAllGameCoroutines()
        {
            if (_monoHelper == null) return;
            if (_corGameIdle != null) { _monoHelper.StopCoroutine(_corGameIdle); _corGameIdle = null; }
            if (_corGameAuto != null) { _monoHelper.StopCoroutine(_corGameAuto); _corGameAuto = null; }
            if (_corGameOnce != null) { _monoHelper.StopCoroutine(_corGameOnce); _corGameOnce = null; }
            if (_corReelsTurn != null) { _monoHelper.StopCoroutine(_corReelsTurn); _corReelsTurn = null; }
            if (_corEffectSlowMotion != null) { _monoHelper.StopCoroutine(_corEffectSlowMotion); _corEffectSlowMotion = null; }
            if (_corWaitFreeSync != null) { _monoHelper.StopCoroutine(_corWaitFreeSync); _corWaitFreeSync = null; }
        }
        #endregion

        #region 资源加载

        /// <summary>单个预制体加载完成；全部完成后标记 isInit 并 InitParam。</summary>
        private void ResLoadedCallback()
        {
            if (--_totalCount != 0) return;
            isInit = true;
            InitParam();
        }

        /// <summary>3993：底部 Panel 异步就绪后，与对象池空闲一起触发 PageManager 的 preLoadedCallback。</summary>
        private void OnBottomPanelReadyForPreload(EventData res)
        {
            if (res == null || res.name != PanelEvent.BottomPanelReady) return;
            int gameId = Convert.ToInt32(res.value);
            if (gameId != 3993) return;

            EventCenter.Instance.RemoveEventListener<EventData>(PanelEvent.ON_PANEL_EVENT,OnBottomPanelReadyForPreload);
            _isBottomPanelReady = true;
            TryNotifyPagePreloaded();
        }

        /// <summary>底部 Panel 与对象池均就绪后，才通知 Loading 本页预加载完成。</summary>
        private void TryNotifyPagePreloaded()
        {
            if (!_isBottomPanelReady || !_isPoolPreloadDone) return;
            if (_hasNotifiedPagePreloaded) return;
            _hasNotifiedPagePreloaded = true;
            preLoadedCallback?.Invoke();
        }

        /// <summary>预热 SmallGameNum FGUI 对象池（对齐大奖 15 格峰值）。</summary>
        private void PrewarmSmallGameNumPool()
        {
            if (_fGuiGObjectPoolHelper == null)
                return;

            const string url = "ui://MeiZhouHeiBao/SmallGameNum";
            const int warmCount = 15;
            List<GObject> warmed = new List<GObject>(warmCount);
            for (int i = 0; i < warmCount; i++)
            {
                try
                {
                    GObject obj = _fGuiGObjectPoolHelper.GetObject(url);
                    if (obj == null)
                        break;
                    obj.visible = false;
                    warmed.Add(obj);
                }
                catch (Exception)
                {
                    break;
                }
            }

            for (int i = 0; i < warmed.Count; i++)
                _fGuiGObjectPoolHelper.ReturnObject(warmed[i]);
        }

        /// <summary>向 PageManager 派发当前底部 Panel 锚点变更（仅变化时）。</summary>
        private void TryTriggerAnchorPanelChange()
        {
            if (_gOwnerPanel == null) return;
            if (ReferenceEquals(_lastAnchorPanelForDispatch, _gOwnerPanel)) return;

            _lastAnchorPanelForDispatch = _gOwnerPanel;
            EventCenter.Instance.EventTrigger<EventData>(PanelEvent.ON_PANEL_EVENT,
                new EventData<GComponent>(PanelEvent.AnchorPanelChange, _gOwnerPanel));
        }

        #endregion

        #region 按钮
        /// <summary>处理屏幕/机台 Spin 点击：开转、急停、自动，以及列点动。</summary>
        private void OnClickSpinButton(EventData eventData)
        {
            switch (eventData.name)
            {
                case PanelEvent.SpinButtonClick:
                    {
                        if (IsSpinButtonLocked()) return;

                        bool isLongClick = (bool)eventData.value;
                        ContentModel.Instance.isAuto = TestManager.Instance.IsAutoModeRunning;
                        switch (ContentModel.Instance.btnSpinState)
                        {
                            case SpinButtonState.Stop:
                                {
                                    if (ContentModel.Instance.isSpin) return;
                                    ContentModel.Instance.isSpin = true;
                                    if (ContentModel.Instance.isSmallGameSpin)
                                    {
                                        _rewardMgr.StartRoll();
                                        break;
                                    }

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
                                }
                                break;
                            case SpinButtonState.Spin:
                                {
                                    if (!ContentModel.Instance.isSpin) return;

                                    if (ContentModel.Instance.isSmallGameSpin)
                                    {
                                        if (_rewardMgr == null || !_rewardMgr.IsRolling)
                                            break;
                                        _rewardMgr.StartStop(false);
                                        break;
                                    }

                                    LockStopButton();
                                    _slotMachineController.isStopImmediately = true;
                                }
                                break;
                            case SpinButtonState.Auto:
                                {
                                    if (TestManager.Instance.IsAutoModeRunning)
                                    {
                                        _slotMachineController.isStopImmediately = true;
                                        break;
                                    }
                                    ContentModel.Instance.isSpin = true;
                                    ContentModel.Instance.isAuto = false;
                                    ContentModel.Instance.btnSpinState = SpinButtonState.Spin;
                                }
                                break;
                        }
                    }
                    break;
                case "ColUpButtonClick":
                    {
                        int reelIndex = (int)eventData.value;
                        if (_corGameIdle != null) _monoHelper.StopCoroutine(_corGameIdle);
                        _monoHelper.StartCoroutine(
                            _slotMachineController.NudgeReelOneStep(reelIndex, null, false, ReelNudgeDirection.Up));
                    }
                    break;
                case "ColDownButtonClick":
                    {
                        int reelIndex = (int)eventData.value;
                        if (_corGameIdle != null) _monoHelper.StopCoroutine(_corGameIdle);
                        _monoHelper.StartCoroutine(_slotMachineController.NudgeReelOneStep(reelIndex));
                    }
                    break;
            }
        }

        /// <summary> 屏幕或机台物理键在置灰期间都应忽略。 </summary>
        private bool IsSpinButtonLocked()
        {
            if (_isStopButtonLocked) return true;
            return MainModel.Instance.panel is PanelBaseController panel && panel.IsSpinStopButtonLocked;
        }

        /// <summary> 点击后 / 停轮后：置灰不可点。 </summary>
        private void LockStopButton()
        {
            _isStopButtonLocked = true;
            if (MainModel.Instance.panel is PanelBaseController panelBaseController)
                panelBaseController.SetSpinButtonLocked(true);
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
            ContentModel.Instance.isSpin = false;
            ContentModel.Instance.isAuto = false;
            ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
            UnlockStopButton();
            ContentModel.Instance.gameState = GameState.Idle;


            // TODO: 未来如果需要启用“有好酷优先用好酷”逻辑，需恢复以下条件判断：
            // if (SBoxModel.Instance.isUseIot && _tipCoinIn) { ... }
            if (string.IsNullOrEmpty(msg)) return;
            string message = I18nMgr.T(msg);
            TipPopupHandler.Instance.OpenPopupOnce(message);
        }
        #endregion

        #region 普通游戏
        /// <summary>启动自动旋转协程。</summary>
        private void StartGameAuto(Action successCallback = null, Action<string> errorCallback = null)
        {
            if (_corGameAuto != null) _monoHelper.StopCoroutine(_corGameAuto);
            _corGameAuto = _monoHelper.StartCoroutine(GameAuto(successCallback, errorCallback));
        }

        /// <summary>启动单次旋转协程。</summary>
        private void StartGameOnce(Action successCallback = null, Action<string> errorCallback = null)
        {
            ContentModel.Instance.totalPlaySpins = 1;
            ContentModel.Instance.remainPlaySpins = 1;
            if (_corGameOnce != null) _monoHelper.StopCoroutine(_corGameOnce);
            _corGameOnce = _monoHelper.StartCoroutine(GameOnce(successCallback, errorCallback));
        }

        /// <summary>自动模式循环调用 GameOnce，直到取消自动或请求停止。</summary>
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

        /// <summary>普通局单次旋转：校验、开转、请求结果、停轮、中奖/免费/大奖分支。</summary>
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

            if (ContentModel.Instance.freeSpinTotalTimes > 0 &&
                (ContentModel.Instance.nextReelStripsIndex == "FS" || ContentModel.Instance.PendingAlgoFreeSettle))
            {
                Debug.LogError("进入断电重连");
                yield return GameFreeSpinFromReconnect(successCallback, errorCallback);
                yield break;
            }
         

            if (SBoxModel.Instance.myCredit < TotalBet && !ContentModel.Instance.SuppressBetDeduct) // 检测玩家积分是否足够
            {
                _tipCoinIn = true;
                errorCallback?.Invoke(I18nMgr.language == I18nLang.cn
                    ? "积分不足，请先充值"
                    : "<size=15>Balance is insufficient, please recharge first</size>");
                yield break;
            }

            // --------------------- 重置游戏状态 --------------------------
            OnGameReset();
            ContentModel.Instance.gameState = GameState.Spin;
            LockStopButton();
            _slotMachineController.BeginTurn();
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
                        SBoxExhibitionData sBoxExhibitionData =
                            new SBoxExhibitionData { wheelChessNum = deckData.Length, data = deckData };
                        SBoxIdea.SetExhibitionData(sBoxExhibitionData);
                    }
                    catch (Exception e)
                    {
                        DebugUtils.LogError($"[G3993] 设置展会模式结果失败，deck={currentDeck}");
                        DebugUtils.LogException(e);
                    }
                }
            }

            // ----------------- 获取本局滚动结果 ---------------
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
                    isBreak = true;
                    isNext = true;
                });
            }

            yield return new WaitUntil(() => isNext == true);
            isNext = false;
            if (isBreak)
            {
                errorCallback?.Invoke(errMsg);
                yield break;
            }

            if (SBoxModel.Instance.isJackpotOnLine
                && ClientWS.Instance != null
                && ClientWS.Instance.CurNetStatus == NET_STATUS.NET_STATUS_CONNECTED)
            {
                RequestOnlineJackpotBetByCurrentBet();
            }

            // ----------------- 卷轴滚动 ---------------
            if (TestManager.Instance.IsAutoModeRunning)
            {
                _slotMachineController.isStopImmediately = true;
                TestManager.Instance.RecordAutoModeSpin();
            }

            _slotMachineController.BeginSpin();
            SetSpinButtonRolling();
            _slotMachineController.ShowSymbolAppearEffectAfterReelStop(true);

            if (_slotMachineController.isStopImmediately)
            {
                if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
                _corReelsTurn = _monoHelper.StartCoroutine(_slotMachineController.TurnFromMatrix(
                    true,
                    () =>
                    {
                        isNext = true;
                    }));
                yield return new WaitUntil(() => isNext == true);
                isNext = false;
            }
            else
            {
                if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
                _corReelsTurn = _monoHelper.StartCoroutine(_slotMachineController.TurnFromMatrix(false, () => { isNext = true; }));
                yield return new WaitUntil(() => isNext == true || _slotMachineController.isStopImmediately == true);
                isNext = false;

                // 等待移动结束
                if (_slotMachineController.isStopImmediately && isNext == false)
                {
                    if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
                    _corReelsTurn =_monoHelper.StartCoroutine(_slotMachineController.ReelsToStopOrTurnOnce(() => { isNext = true; }));
                    yield return new WaitUntil(() => isNext == true);
                    isNext = false;
                }
            }

            UnlockStopButton();
            SetSpinButtonSpinGray();

            yield return WaitCoinPushSpinEnd();

            List<SymbolWin> winList = ContentModel.Instance.winList;
            long pantherWin = ContentModel.Instance.isPantherWin ? ContentModel.Instance.pantherBonusWin : 0;
            long allWinCredit = pantherWin;
            TryPlayNormalNpcAfterSpin(winList);
            // -----------------sPantherWin---------------
            if (ContentModel.Instance.isPantherWin)
            {
                yield return PlayPantherWin();
            } 

            //等待落地动画
            if (winList.Count > 0 && HasLandAppearSymbol()) yield return _slotMachineController.SlotWaitForSeconds(0.7f);
            // ----------------- normal win ---------------
            if (winList.Count > 0 )
            {
                // Todo:中奖特效
                long totalWinLineCredit = _slotMachineController.GetTotalWinCredit(winList);
                allWinCredit += totalWinLineCredit;

                _slotMachineController.SendTotalWinCreditEvent(allWinCredit); // 积分同步和退币处理
                //MainBlackboardController.Instance.AddMyTempCredit(totalWinLineCredit, true); // 加钱动画
                yield return _slotMachineController.ShowSymbolWinBySetting(_slotMachineController.GetTotalSymbolWin(winList), true, PusherEmperorsRein.SpinWinEvent.TotalWinLine);
                yield return _slotMachineController.SlotWaitForSeconds(0.5f);
            }
            else if (pantherWin > 0)
            {
                _slotMachineController.SendTotalWinCreditEvent(allWinCredit);
            }

            // ----------------- big win ---------------
            WinLevelType winLevelType = GetBigWinType();
            if (winLevelType != WinLevelType.None)
            {
                yield return BigWinPopup(winLevelType, ContentModel.Instance.baseGameWinCredit);
                if (winList.Count > 0) _slotMachineController.ShowSymbolWinDeck(_slotMachineController.GetTotalSymbolWin(winList), true);
            }
            // ----------------- free win ---------------
            if (ContentModel.Instance.isFreeSpinTrigger)
            {
                _allWinCredit += allWinCredit;
                _slotMachineController.SkipWinLine(true);
                _slotMachineController.ShowSymbolEffect(TagPoolObject.SymbolHit, new List<int>() { 11 }, true, 11,true);
                yield return _slotMachineController.SlotWaitForSeconds(1.333f);
                yield return FreeSpinTrigger(null, errorCallback);
            }
            // ----------------- small win ---------------
            if (ContentModel.Instance.isSmallGameTrigger)
            {
                _allWinCredit += allWinCredit;
                _slotMachineController.SkipWinLine(true);
                _slotMachineController.ShowSymbolEffect(TagPoolObject.SymbolHit, new List<int>() { 12 }, true, 12,true);
                yield return _slotMachineController.SlotWaitForSeconds(2.533f);
                yield return SmallGameTrigger(null, null);
            }

            yield return ShowOnlineJackpotPopups();

            _panelController.ChangButtonNo(false);
            // 本剧同步玩家金钱
            MainBlackboardController.Instance.SyncMyTempCreditToReal(true);
            ContentModel.Instance.gameState = GameState.Idle;
            if ( !ContentModel.Instance.isAuto && !ContentModel.Instance.isFreeSpinTrigger)
            {

                if (ContentModel.Instance.isPantherWin)
                {
                    _slotMachineController.ShowPantherWinHit();
                }
                if (winList.Count > 0)
                {
                    if (_corGameIdle != null) _monoHelper.StopCoroutine(_corGameIdle);
                    _corGameIdle = _monoHelper.StartCoroutine(GameIdle(winList));
                }
            }

            _slotMachineController.isStopImmediately = false;
            successCallback?.Invoke();
        }
        #endregion

        #region Tool
        /// <summary>向大厅彩金主机上报本局押分。</summary>
        private void RequestOnlineJackpotBetByCurrentBet()
        {
            try
            {
                JackBetInfo betInfo = new JackBetInfo()
                {
                    gameType = 300,
                    seat = 1,
                    bet = (int)TotalBet * 100,
                    betPercent = 1 * 100,
                    scoreRate = 1 * 1000,
                    JPPercent = 5 * 1000,
                };
                NetMessageController.Instance.SendJackBet(new List<JackBetInfo> { betInfo });
            }
            catch (Exception ex)
            {
                DebugUtils.LogError($"请求大厅彩金下注失败: {ex.Message}");
            }
        }

        /// <summary>联网彩金档位名称。0 Grand，1 Major，2 Minor，3 Mini。</summary>
        private static string GetOnlineJackpotName(int jackpotId)
        {
            switch (jackpotId)
            {
                case 0: return "Grand";
                case 1: return "Major";
                case 2: return "Minor";
                case 3: return "Mini";
                default: return "Unknown";
            }
        }

        /// <summary>大厅彩金中奖：去重、入库、通知算法卡。界面弹窗等本局玩法结束后再播。</summary>
        private void OnJackpotOnLine(WinJackpotInfo winInfo)
        {
            try
            {
                if (winInfo == null)
                    return;

                if (_handledOnlineJackpotOrderIds.Contains(winInfo.orderId))
                    return;

                _handledOnlineJackpotOrderIds.Add(winInfo.orderId);
                ContentModel.Instance.jpOnlineWin.Add(winInfo);

                int jpLevel = winInfo.jackpotId + 1;
                string jpName = GetOnlineJackpotName(winInfo.jackpotId);
                long winCredit = winInfo.win;
                long creditBefore = MainBlackboardController.Instance.myRealCredit;
                long creditAfter = creditBefore + winCredit;
                string gameUID = MachineDataController3993.Instance.EnsureGameGuid();
                TableJackpotRecordAsyncManager.Instance.AddJackpotRecord(jpLevel, jpName, winCredit, creditBefore,creditAfter, gameUID, winInfo.time);

                SBoxPlayerAccount account = SBoxModel.Instance.SboxPlayerAccount;
                if (account == null)
                {
                    DebugUtils.LogError("通知算法卡赢得联网彩金失败: 玩家账号为空");
                    return;
                }

                SBoxWinNetJackpotInfo sBoxWinNetJackpotInfo = new SBoxWinNetJackpotInfo()
                {
                    MachineId = int.Parse(SBoxModel.Instance.MachineId),
                    PlayerId = account.PlayerId,
                    JackpotType = jpLevel,
                    JackpotWins = winCredit,
                };
                MachineDataManager02.Instance.RequestJackpotOnline(sBoxWinNetJackpotInfo, (res) =>
                {
                    Debug.Log("通知算法卡赢得联网彩金");
                    JSONNode data = JSONNode.Parse((string)res);
                    long jackpotWins = (long)data["JackpotWins"];
                    long realBefore = MainBlackboardController.Instance.myRealCredit;
                    MainBlackboardController.Instance.SetMyRealCredit(realBefore + jackpotWins);
                }, (BagelCodeError err) =>
                {
                    DebugUtils.Log(err.msg);
                });
            }
            catch (Exception ex)
            {
                DebugUtils.LogError($"处理大厅彩金中奖下发失败: {ex.Message}");
            }
        }

        /// <summary>逐条播放联网彩金弹窗。</summary>
        private IEnumerator ShowOnlineJackpotPopups()
        {
            while (ContentModel.Instance.jpOnlineWin.Count > 0)
            {
                WinJackpotInfo data = ContentModel.Instance.jpOnlineWin[0];
                ContentModel.Instance.jpOnlineWin.RemoveAt(0);

                long winCredit = data.win;
                MainBlackboardController.Instance.AddMyTempCredit(winCredit, true, true);

                bool closed = false;
                PageManager.Instance.OpenPageAsync(PageName.MeiZhouHeiBaoPopupOnlineJackpot,
                    new EventData<Dictionary<string, object>>("", new Dictionary<string, object>
                    {
                        ["winCredit"] = winCredit,
                        ["jackpotType"] = data.jackpotId,
                    }),
                    (res) => { closed = true; });

                yield return new WaitUntil(() => closed);
            }
        }

        /// <summary>用本地彩金值刷新顶部 Major/Minor/Mini 数字滚轮。</summary>
        private void SetUIJackpotGameReel()
        {
            JackpotRes info = ContentModel.Instance.jpGameRes;

            ContentModel.Instance.uiMajorJP.nowCredit = uiJpMajorCtrl.nowData;
            ContentModel.Instance.uiMinorJP.nowCredit = uiJpMinorCtrl.nowData;
            ContentModel.Instance.uiMiniJP.nowCredit = uiJpMiniCtrl.nowData;

            ContentModel.Instance.uiMajorJP.curCredit = info.curJackpotMajor;
            ContentModel.Instance.uiMinorJP.curCredit = info.curJackpotMinior;
            ContentModel.Instance.uiMiniJP.curCredit = info.curJackpotMini;

            uiJpMajorCtrl.SetData(info.curJackpotMajor, null, false);
            uiJpMinorCtrl.SetData(info.curJackpotMinior, null, false);
            uiJpMiniCtrl.SetData(info.curJackpotMini, null, false);
        }

        /// <summary>重置本把滚轮状态：关盖、停 Idle/加速框。</summary>
        private void OnGameReset()
        {
            SlotGameEffectManager.Instance.SetEffect(SlotGameEffect.Default);
            _isStoppedSlotMachine = false;
            _slotMachineController.isStopImmediately = false;
            _slotMachineController.CloseSlotCover();
            _slotMachineController.SkipWinLine(true);
            if (_corGameIdle != null) _monoHelper.StopCoroutine(_corGameIdle);
            if (_corEffectSlowMotion != null)
            {
                _monoHelper.StopCoroutine(_corEffectSlowMotion);
                _corEffectSlowMotion = null;
            }
            _speedUpTargetCol = -1;
            if (anchorFreeSpeedBorder != null) anchorFreeSpeedBorder.visible = false;
            if (anchorBonusSpeedBorder != null) anchorBonusSpeedBorder.visible = false;
        }

        /// <summary>关 GoWrapper 根节点并关 MeshRenderer；只 SetActive clone 关不掉缓存网格。</summary>
        private static void SetAnchorSpineVisible(GComponent anchor, bool visible)
        {
            if (anchor == null) return;
            anchor.visible = visible;
            GGraph holder = anchor.GetChild("holder") as GGraph;
            if (holder != null)
                holder.visible = visible;

            GameObject target = GameCommon.FguiUtils.GetWrapperTarget(anchor);
            if (target == null) return;
            target.SetActive(visible);
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    renderers[i].enabled = visible;
            }
        }

        /// <summary>滚轮停下是否有Appear图标。</summary>
        private bool HasLandAppearSymbol()
        {
            var appear = CustomModel.Instance.symbolAppearEffect;
            for (int col = 0; col < CustomModel.Instance.column; col++)
            {
                for (int row = 0; row < CustomModel.Instance.row; row++)
                {
                    SymbolBase symbol = _slotMachineController.GetVisibleSymbolFromDeck(col, row);
                    if (symbol != null && appear.ContainsKey(symbol.number.ToString()))
                        return true;
                }
            }
            return false;
        }
        #endregion

        #region 过场动画
        /// <summary>停掉过场隐藏协程。</summary>
        private void StopHideFade()
        {
            if (_monoHelper != null && _corHideFade != null)
                _monoHelper.StopCoroutine(_corHideFade);
            _corHideFade = null;
        }

        /// <summary>播过场 Spine：用 holder 显隐，到时隐藏避免停在最后一帧。</summary>
        private void PlayFadeSpine(GComponent anchor, AnimPlayer anim, string animName, float hideAfter)
        {
            StopHideFade();
            HideFadeSpines();
            if (anchor == null || anim == null || string.IsNullOrEmpty(animName))
                return;
            SetAnchorSpineVisible(anchor, true);
            anim.Play(animName);
            if (_monoHelper != null)
                _corHideFade = _monoHelper.StartCoroutine(HideFadeAfter(anchor, hideAfter));
        }

        /// <summary>等过场播完后隐藏spine。</summary>
        private IEnumerator HideFadeAfter(GComponent anchor, float delay)
        {
            yield return new WaitForSeconds(delay);
            SetAnchorSpineVisible(anchor, false);
            _corHideFade = null;
        }

        /// <summary>隐藏免费/大奖过场 Spine。</summary>
        private void HideFadeSpines()
        {
            SetAnchorSpineVisible(anchorFadeFreeGame, false);
            SetAnchorSpineVisible(anchorFadeSmallGame, false);
        }
        #endregion 过场动画

        #region  滚轮状态
        /// <summary>把当前可视区符号拼成 row,col 字符串（# 分行）。</summary>
        private string GetCurrentVisibleDeckRowCol()
        {
            if (_slotMachineController == null) return string.Empty;
            List<string> rows = new List<string>(_slotMachineController.row);
            for (int row = 0; row < _slotMachineController.row; row++)
            {
                List<string> cols = new List<string>(_slotMachineController.column);
                for (int col = 0; col < _slotMachineController.column; col++)
                {
                    SymbolBase symbol = _slotMachineController.GetVisibleSymbolFromDeck(col, row);
                    int symbolNumber = symbol?.GetSymbolNumber() ?? 0;
                    cols.Add(symbolNumber.ToString());
                }

                rows.Add(string.Join(",", cols));
            }

            return string.Join("#", rows);
        }

        /// <summary>停轮后循环播放中奖线（无中奖则直接结束）。</summary>
        private IEnumerator GameIdle(List<SymbolWin> winList)
        {
            if (winList.Count == 0) yield break;
            SlotGameEffectManager.Instance.SetEffect(SlotGameEffect.GameIdle);
            yield return _slotMachineController.ShowWinListAwayDuringIdle(winList);
        }

        /// <summary>滚轮全部停稳回调。</summary>
        private void OnStopSlot(EventData res)
        {
            if (res.name == SlotMachineEvent.StoppedSlotMachine)
                _isStoppedSlotMachine = true;
        }

        /// <summary>即将停轴时启动加速框跟随该列。</summary>
        private void OnSlotDetailEvent(EventData res)
        {
            if (res.name != SlotMachineEvent.PrepareStoppedReel) return;
            if (_slotMachineController.isStopImmediately) return;

            int col = (int)res.value; // 3993 已是下一列
            if (col < 0 || col >= _slotMachineController.column) return;

            _speedUpTargetCol = col;
            if (_corEffectSlowMotion == null)
                _corEffectSlowMotion = _monoHelper.StartCoroutine(ShowEffectReelsSlowMotion());
        }

        /// <summary>Scatter/Bonus 加速框跟随即将停轴的列，全部停稳后隐藏。</summary>
        private IEnumerator ShowEffectReelsSlowMotion()
        {
            yield return new WaitUntil(() => _speedUpTargetCol >= 0 || _isStoppedSlotMachine);
            if (_isStoppedSlotMachine || _speedUpTargetCol < 0)
            {
                _corEffectSlowMotion = null;
                yield break;
            }

            GComponent box = ContentModel.Instance.isFreeSlotTip ? anchorFreeSpeedBorder : anchorBonusSpeedBorder;
            int shownCol = _speedUpTargetCol;

            box.visible = false;
            box.xy = _slotMachineController.SymbolCenterToNodeLocalPos(shownCol, 1, box.parent);
            box.visible = true;
            EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_AUDIO_EVENT,
                new EventData(ContentModel.Instance.isFreeSlotTip
                    ? SlotMachineEvent.FreeRollingBox
                    : SlotMachineEvent.BonusRollingBox));

            while (!_isStoppedSlotMachine)
            {
                int target = _speedUpTargetCol;
                if (target != shownCol && target >= 0)
                {
                    box.TweenMove(_slotMachineController.SymbolCenterToNodeLocalPos(target, 1, box.parent), 0.5f);
                    shownCol = target;
                    EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_AUDIO_EVENT,
                        new EventData(ContentModel.Instance.isFreeSlotTip
                            ? SlotMachineEvent.FreeRollingBox
                            : SlotMachineEvent.BonusRollingBox));
                }
                yield return null;
            }

            box.visible = false;
            _speedUpTargetCol = -1;
            _corEffectSlowMotion = null;
        }
        #endregion

        #region 游戏结果申请

        /// <summary>
        /// 解析 Spin 回包
        /// </summary>
        /// <param name="e"> Spin 解析事件参数</param>
        private void OnCoinPushSpinResultParse(CoinPushSpinParseEventArgs e)
        {
            e.Result = MachineDataController3993.ParseCoinPushSpinPayload(e.Data, e.StartPos);
        }

        /// <summary>Mock 模式请求一次 Spin 结果。</summary>
        private IEnumerator RequestSlotSpinFromMock(Action successCallback = null, Action<string> errorCallback = null)
        {
            bool isNext = false; // 请求是否完成
            bool isBreak = false; // 是否报错
            long totalBet = TotalBet; // 存储当前的总投注额
            JSONNode resNode = null; // 请求结果

            // 请求旋转数据结果
            MachineDataController3993.Instance.RequestSlotSpinFromMock(TotalBet, (res) =>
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
            if (ContentModel.Instance.gameState != GameState.FreeSpin)
                MainBlackboardController.Instance.MinusMyTempCredit(totalBet, true, false);

            bool parsed = MachineDataController3993.Instance.ParseSlotSpin(totalBet, resNode, null);
            if (parsed)
                successCallback?.Invoke();
            else
                errorCallback?.Invoke(null);
               
        }

        /// <summary>Machine模式请求一次 Spin 结果。</summary>
        private IEnumerator RequestSlotSpinFromMachine(Action successCallback = null,Action<string> errorCallback = null)
        {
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
                Lottery = new int[3], JackpotOut = new int[3], Jackpotlottery = new int[3], JackpotOld = new int[3]
            };

            var cmBet = ContentModel.Instance;
            bool skipBetDeduct = cmBet.SpinBetDeducted || cmBet.SuppressBetDeduct;
            // 赠送局不用扣分。同一把只扣一次，重发和未确认重连都跳过。
            if (!skipBetDeduct && cmBet.gameState != GameState.FreeSpin)
            {
                MainBlackboardController.Instance.MinusMyTempCredit(totalBet, true, false);
                cmBet.SpinBetDeducted = true;
            }

            bool parsed = MachineDataController3993.Instance.ParseSlotSpin(totalBet, resNode, sBoxJackpotData, skipBetDeduct);
            //普通局先保存免费数据
           yield return WaitFreeReconnectPersist();
            if (!parsed)
            {
                errorCallback?.Invoke(null);
                yield break;
            }

            ERPushMachineDataManager02.Instance.RequestGetJpContribution((res) =>
            {
                JSONNode data = JSONNode.Parse((string)res);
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

            MachineDataController3993.Instance.ApplyJackpotContribution(sBoxJackpotData);
            SetUIJackpotGameReel();
            successCallback?.Invoke();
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
                FreeSpinSessionStoreG3993.TryPersistOrClearSession(ok =>
                {
                    saved = ok;
                    done = true;
                });
                float deadline = Time.realtimeSinceStartup + 30f;
                yield return new WaitUntil(() => done || Time.realtimeSinceStartup >= deadline);
                if (done && saved)
                    yield break;

                DebugUtils.LogError("[G3993] 免费重连保存未成功，暂不发 20102，重试");
                yield return new WaitForSecondsRealtime(1f);
            }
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
                            DebugUtils.LogError($"[G3993] CoinPushSpinEnd(20102) code={code}");
                    }
                    catch (Exception e)
                    {
                        ok = false;
                        DebugUtils.LogError($"[G3993] CoinPushSpinEnd(20102) 解析失败: {e.Message}");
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

                DebugUtils.LogError("[G3993] 20102 未成功，重发确认，暂不请求下一把");
            }

            var cm = ContentModel.Instance;
            cm.SpinBetDeducted = false;
            cm.SuppressBetDeduct = false;
            if (cm.PendingAlgoFreeSettle && cm.freeSpinPlayTimes >= cm.freeSpinTotalTimes && cm.freeSpinTotalTimes > 0)
            {
                cm.PendingAlgoFreeSettle = false;
                FreeSpinSessionStoreG3993.FinishAndClearAll(false);
            }
        }

        /// <summary> 重连免费结束：屏幕分 = 进免费前的展示分 + 免费累计线奖 + 触发局线奖。 </summary>
        private void ApplyPendingAlgoFreeSettleCredit()
        {
            var cm = ContentModel.Instance;
            long total=MainBlackboardController.Instance.myTempCredit + cm.freeSpinTotalWinCredit + cm.triggerWinCredit;
            MainBlackboardController.Instance.SetMyRealCredit(total);
        }
        #endregion

        #region BigWin弹窗

        /// <summary>按本局赢分与押注倍数计算 Big/Huge/Massive。</summary>
        private WinLevelType GetBigWinType()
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

        /// <summary>打开大奖弹窗，关闭后继续后续流程。</summary>
        private IEnumerator BigWinPopup(WinLevelType winLevelType, long winCredit, Action callback = null)
        {
            bool isNext = false;
            _slotMachineController.CloseSlotCover();
            _slotMachineController.SkipWinLine(true);

            PageManager.Instance.OpenPageAsync(PageName.MeiZhouHeiBaoPopupBigWin,
               new EventData<Dictionary<string, object>>("", new Dictionary<string, object>
               {
                   ["baseGameWinCredit"] = winCredit, //ContentModel.Instance.baseGameWinCredit,
                   ["WinType"] = winLevelType,
               }),
                (res) =>
                {
                    isNext = true;
                });
            yield return new WaitUntil(() => isNext == true);
            isNext = false;
            callback?.Invoke();
        }

        #endregion

        #region Panther游戏
        /// <summary>
        ///  Panther游戏：等 NPC win3 → 串播爪子 → 亮豹头/Bonus + PantherNormalBorder，再逐个飞 Effect_ng_trails 到 anchorWinBorder 加分。
        /// 结束后只清拖尾和 Panel 赢分框；豹头 Hit/框保留，已收集 Bonus 保持 idle。
        /// </summary>
        private IEnumerator PlayPantherWin()
        {
            _notHitSpinCount = 0;
            yield return _slotMachineController.SlotWaitForSeconds(0.7f);
            _slotMachineController.ShowPantherWinHit();
            yield return _rewardMgr.PlayZhuaziZhong();
           

            //创建并且移动拖尾
            List<Cell> bonusCells = _slotMachineController.GetVisibleCellsBySymbol(NpcBonusSymbolId);
            Vector2 to = GetWinBorderLocalPos();
            for (int i = 0; i < bonusCells.Count; i++)
            {
                Cell cel = bonusCells[i];
                int score = GetPantherBonusScore(cel.row, cel.column);
                GComponent trail = RentTrail(CustomModel.Instance.trailNgEffect);
                if (trail == null)
                {
                    OnPantherBonusArrived(score, cel);
                    yield return new WaitForSeconds(PantherWinTrailGap);
                    continue;
                }

                _anchorEffectFrame.AddChild(trail);
                trail.SetPivot(0.5f, 0.5f, true);
                trail.xy = _slotMachineController.SymbolCenterToNodeLocalPos(cel.column, cel.row, _anchorEffectFrame);

                bool arrived = false;
                GComponent captured = trail;
                Cell capturedCell = cel;
                int capturedScore = score;
                trail.TweenMove(to, 0.5f).OnComplete(() =>
                {
                    ReturnTrail(CustomModel.Instance.trailNgEffect, captured);
                    OnPantherBonusArrived(capturedScore, capturedCell);
                    arrived = true;
                });

                yield return new WaitUntil(() => arrived);
                yield return new WaitForSeconds(PantherWinTrailGap);
            }

            yield return _slotMachineController.SlotWaitForSeconds(PantherWinHitHold);
            ClearPantherTrails();
            _panelController.HideWinBorders();
        }

        /// <summary>豹头拖尾到达赢分框：亮框、Bonus idle、加临时分。</summary>
        private void OnPantherBonusArrived(int score, Cell cel)
        {
            //win框特效
            _panelController.ShowNormalWinBorder();
            if (cel != null)
                _slotMachineController.SetPantherBonusCollectedIdle(cel.row, cel.column);

            if (score <= 0)
                return;

            EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_WIN_EVENT, new EventData<long>(SlotMachineEvent.SingleWinBonus, score));
        }

        /// <summary>Panel 赢分框中心在拖尾父节点下的本地坐标。</summary>
        private Vector2 GetWinBorderLocalPos()
        {
            if (_anchorEffectFrame == null)
                return Vector2.zero;

            GComponent target = _panelController?.AnchorWinBorder;
            if (target == null)
                return Vector2.zero;

            Vector2 global = target.LocalToGlobal(new Vector2(target.width * 0.5f, target.height * 0.5f));
            return _anchorEffectFrame.GlobalToLocal(global);
        }

        /// <summary>按行列取 BonusData 上对应格子的豹头分值（赔率 × betmultiple）。</summary>
        private static int GetPantherBonusScore(int row, int col)
        {
            int index = row * CustomModel.Instance.column + col;
            int[] data = ContentModel.Instance.BonusData;
            if (data != null && index >= 0 && index < data.Length)
                return ContentModel.GetDisplayScore(data[index]) * MainModel.Instance.contentMD.betmultiple;
            return 0;
        }
        #endregion

        #region 免费游戏

        /// <summary>记录免费触发局信息</summary>
        private void InputStackContextFreeSpin(Action<Dictionary<string, object>> inputStackCallBack)
        {
            Dictionary<string, object> context = new Dictionary<string, object>()
            {
                ["name"] = "FreeSpinTrigger",
                ["modifyTime"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ["./gameState"] = ContentModel.Instance.gameState,
                ["./winList"] = new List<SymbolWin>(ContentModel.Instance.winList),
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
                ["./curGameGuid"] = MachineDataController3993.Instance.EnsureGameGuid(),
            };
            _freeSaveStack.Push(context);
            inputStackCallBack?.Invoke(context);
        }

        /// <summary>恢复免费触发局信息</summary>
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

        /// <summary> 是否有可恢复的未完成免费局，最终以算法为准 </summary>
        private static bool ShouldRestoreFreeSpinSession()
        {
            if (ApplicationSettings.Instance.isMock)
                return false;
            if (!SQLitePlayerPrefs03.Instance.isInit && !FreeSpinSessionStoreG3993.HasAlgoFreePersistSnapshot())
                return false;

            // 触发未确认：停在普通局，不切免费界面。
            if (FreeSpinSessionStoreG3993.IsAlgoTriggerUnacked())
                return false;

            //算法带有重连,需要恢复重连
            return FreeSpinSessionStoreG3993.HasAlgoFreePersistSnapshot();
        }

        /// <summary> 从本地恢复未完成的免费重连 </summary>
        private void TryRestoreFreeSpinSession()
        {
            try
            {
                if (ApplicationSettings.Instance.isMock || _slotMachineController == null)
                    return;
                if (!isOpen)
                    return;
                if (ContentModel.Instance.isSpin)
                    return;

                if (FreeSpinSessionStoreG3993.IsAlgoTriggerUnacked())
                {
                    FreeSpinSessionStoreG3993.PrepareUnackedTriggerReplay();
                    var replay = ContentModel.Instance;
                    replay.gameState = GameState.Idle;
                    replay.btnSpinState = SpinButtonState.Stop;
                    _panelController?.ReconnectionApplyBet();
                    _panelController?.ChangButtonNo(true);
                    DebugUtils.Log("[G3993] 触发局未确认，停在普通局并自动请求触发盘。");
                    BeginAutoReconnectSpin();
                    return;
                }

                bool algoOk = FreeSpinSessionStoreG3993.HasAlgoFreePersistSnapshot();
                var snap = FreeSpinSessionStoreG3993.TryLoad();
                bool localOk = FreeSpinSessionStoreG3993.IsSessionStillValid(snap);
                if (!localOk && !algoOk)
                {
                    if (snap != null)
                        FreeSpinSessionStoreG3993.Clear();
                    return;
                }

                if (algoOk && SBoxIdea.LastGameSwitchSyncedFreeIdx < 0 && _monoHelper != null)
                {
                    DebugUtils.Log("[G3993] 等 20200 同步游标后再决定用本地档还是算法档");
                    if (_corWaitFreeSync != null)
                        _monoHelper.StopCoroutine(_corWaitFreeSync);
                    _corWaitFreeSync = _monoHelper.StartCoroutine(WaitSyncedFreeIdxThenSpin());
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

        /// <summary>
        /// 同步游标已到：本地已玩次数没有超过游标就只用本地档；否则整份本地档不读，按算法从第一手重发。
        /// </summary>
        private void RestoreFreeSpinFromChosenSource()
        {
            bool algoOk = FreeSpinSessionStoreG3993.HasAlgoFreePersistSnapshot();
            var snap = FreeSpinSessionStoreG3993.TryLoad();
            bool localOk = FreeSpinSessionStoreG3993.IsSessionStillValid(snap);
            int synced = SBoxIdea.LastGameSwitchSyncedFreeIdx;
            bool useLocal = localOk && (!algoOk || snap.FreeSpinPlayTimes <= synced);
            if (!useLocal && !algoOk)
            {
                if (snap != null)
                    FreeSpinSessionStoreG3993.Clear();
                return;
            }

            var cm = ContentModel.Instance;
            if (useLocal)
            {
                FreeSpinSessionStoreG3993.ApplyLocalSnapshot(snap);
                if (!string.IsNullOrEmpty(snap.StrDeckRowCol))
                {
                    _slotMachineController.SetReelsDeck(snap.StrDeckRowCol);
                    _slotMachineController.ApplyAllWildStaticIcons();
                }
            }
            else
            {
                DebugUtils.Log("[G3993] 本地档不可用或超前于同步游标，改用算法从第一手重发");
                FreeSpinSessionStoreG3993.ApplyAlgoProgressToContentModel();
            }

            cm.isFreeSpinTrigger = false;
            cm.isFreeSpinFinish = false;
            cm.isFreeGameAdd = false;
            cm.freeSpinAddNum = 0;
            cm.gameState = GameState.Idle;
            cm.PendingFreeSpinReconnectValidation = cm.nextReelStripsIndex == "FS";

            long winBox = cm.freeSpinTotalWinCredit + cm.triggerWinCredit;
            _allWinCredit = winBox;
            if (cm.curReelStripsIndex == "FS" || cm.nextReelStripsIndex == "FS" || cm.PendingAlgoFreeSettle)
            {
                _slotMachineController.BeginBonusFreeSpin();
                EnterFreeSpit(false);
                cptBoxFreeCollet?.GetTransition("exitFree")?.Stop();
                Transition enterFree = cptBoxFreeCollet?.GetTransition("enterFree");
                enterFree.Play(() => RefreshFreeCollectUi());
            }

            _slotMachineController.SendTotalWinCreditEvent(winBox);
            cm.btnSpinState = SpinButtonState.Stop;
            _panelController.ReconnectionApplyBet();
            _panelController.ChangButtonNo(true);
            DebugUtils.Log($"[G3993] 已恢复免费重连：剩余 {cm.ShowFreeSpinRemainTime} / 总 {cm.freeSpinTotalTimes}，自动开始剩余赠送。");
            BeginAutoReconnectSpin();
        }

        /// <summary>断电重连或未确认触发：进台后自动开转，不再等玩家点击。</summary>
        private void BeginAutoReconnectSpin()
        {
            if (ContentModel.Instance.isSpin)
                return;
            ContentModel.Instance.isSpin = true;
            ContentModel.Instance.isAuto = false;
            LockStopButton();
            StartGameOnce(ContinueGameWhenCompleted, StopGameWhenError);
        }

        /// <summary>断电重连恢复免费局：自动跑完整段免费，并统一结算与切回普通游戏。</summary>
        private IEnumerator GameFreeSpinFromReconnect(Action successCallback, Action<string> errorCallback)
        {
            _isFreeSpinReconnect = true;
            _slotMachineController.BeginBonusFreeSpin();
            ContentModel.Instance.isFreeSpinTrigger = false;
            if (_pageController != null && _pageController.selectedPage != "freeGame")
                EnterFreeSpit(false);

            //执行免费剩余次数
            yield return FreeGameSpin(null, errorCallback);

            if (ContentModel.Instance.PendingAlgoFreeSettle)
                yield return WaitCoinPushSpinEnd();

        
            if (ContentModel.Instance.freeSpinTotalTimes <= 0)
            {
                ApplyPendingAlgoFreeSettleCredit();
                ExitFreeSpin();
                _panelController?.ChangButtonNo(false);
                _isFreeSpinReconnect = false;
                successCallback?.Invoke();
                yield break;
            }

            bool isNext = false;
            PageManager.Instance.OpenPageAsync(PageName.MeiZhouHeiBaoPopupFreeSpinResult, null,
                (ed) =>
                {
                    PlayFadeSpine(anchorFadeFreeGame, _animFadeFreeGame, AnimFadeFreeGame, FadeFreeDuration);
                    isNext = true;
                });
            yield return new WaitUntil(() => isNext == true);
            yield return _slotMachineController.SlotWaitForSeconds(0.5f);
            ApplyPendingAlgoFreeSettleCredit();
            ExitFreeSpin();
            yield return _slotMachineController.SlotWaitForSeconds(3.0f);
            _panelController?.ChangButtonNo(false);
            _isFreeSpinReconnect = false;
            MainBlackboardController.Instance.SyncMyTempCreditToReal(true);
            ContentModel.Instance.gameState = GameState.Idle;
            successCallback?.Invoke();
        }

        /// <summary>免费触发：弹窗、切免费 UI、跑完整段免费、结算弹窗后回到普通局。</summary>
        private IEnumerator FreeSpinTrigger(Action successCallback, Action<string> errorCallback)
        {
            _slotMachineController.BeginBonusFreeSpin(); // 关闭展会模式
            ContentModel.Instance.isFreeSpinTrigger = false;

            bool isNext = false;
            InputStackContextFreeSpin((context) => { });
            PageManager.Instance.OpenPageAsync(PageName.MeiZhouHeiBaoPopupFreeSpinTrigger,
                new EventData<Dictionary<string, object>>("", new Dictionary<string, object>()),
                (ed) =>
                {
                    PlayFadeSpine(anchorFadeFreeGame, _animFadeFreeGame, AnimFadeFreeGame, FadeFreeDuration);
                    isNext = true;
                });
            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            yield return _slotMachineController.SlotWaitForSeconds(0.5f);
            //进入免费奖前准备
            EnterFreeSpit();
            yield return _slotMachineController.SlotWaitForSeconds(2.5f );
            cptBoxFreeCollet.GetTransition("enterFree").Play();
            yield return _slotMachineController.SlotWaitForSeconds(0.5f);
            //开始免费
            yield return FreeGameSpin(successCallback, errorCallback);

            OutputStackContextFreeSpin((context) =>
            {
                SlotGameEffectManager.Instance.SetEffect(SlotGameEffect.Default);
                _slotMachineController.SetReelsDeck((string)context["./strDeckRowCol"]);
                _slotMachineController.ApplyAllWildStaticIcons();
                _spinWEMD.Instance.SelectData(_spinWEMD.SPIN_WIN_EFFECT_FREE_SPIN_TRIGGER);
                SymbolWin sw = (SymbolWin)context["./winFreeSpinTriggerOrAddCopy"];
                if (sw != null && sw.cells.Count > 0) _slotMachineController.ShowSymbolWinDeck(sw, true);
            });

            PageManager.Instance.OpenPageAsync(PageName.MeiZhouHeiBaoPopupFreeSpinResult, null,
                (ed) =>
                {
                    PlayFadeSpine(anchorFadeFreeGame, _animFadeFreeGame, AnimFadeFreeGame, FadeFreeDuration);
                    isNext = true;
                });

            yield return new WaitUntil(() => isNext == true);
            isNext = false;
            yield return _slotMachineController.SlotWaitForSeconds(0.5f);
            //离开免费重置
            ExitFreeSpin();
            yield return _slotMachineController.SlotWaitForSeconds(3.0f);
        }

        /// <summary>免费局单次旋转：开转、请求、停轮、收集黑豹、可能变豹与加次数。</summary>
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
                    isBreak = true;
                    isNext = true;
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

            RefreshFreeProgressFromModel();

            if (TestManager.Instance.IsAutoModeRunning)
                _slotMachineController.isStopImmediately = true;

            _slotMachineController.BeginSpin();
            SetSpinButtonRolling();
            _slotMachineController.ShowSymbolAppearEffectAfterReelStop(true);
            if (_slotMachineController.isStopImmediately)
            {
                if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
                _corReelsTurn = _monoHelper.StartCoroutine(
                    _slotMachineController.TurnFromMatrix(true,
                        () => { isNext = true; }));
                yield return new WaitUntil(() => isNext == true);
                isNext = false;
            }
            else
            {
                if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
                _corReelsTurn = _monoHelper.StartCoroutine(
                    _slotMachineController.TurnFromMatrix(false,
                        () => { isNext = true; }));
                yield return new WaitUntil(() => isNext == true || _slotMachineController.isStopImmediately == true);
                isNext = false;

                // 等待移动结束
                if (_slotMachineController.isStopImmediately && isNext == false)
                {
                    if (_corReelsTurn != null) _monoHelper.StopCoroutine(_corReelsTurn);
                    _corReelsTurn =
                        _monoHelper.StartCoroutine(
                            _slotMachineController.ReelsToStopOrTurnOnce(() => { isNext = true; }));
                    yield return new WaitUntil(() => isNext == true);
                    isNext = false;
                }
            }

            SetSpinButtonSpinGray();
            yield return WaitCoinPushSpinEnd();
            List<SymbolWin> winList = ContentModel.Instance.winList;
            if (winList.Count > 0 && HasLandAppearSymbol())
                yield return _slotMachineController.SlotWaitForSeconds(0.7f);

            //转换黑豹
            yield return ConvertEligibleSymbolsToPanther();
            yield return CollectPantherSymbols();
            SyncCurPantherToSaved();
            // ----------------- normal win ----------------
           
            if (winList.Count > 0 || ContentModel.Instance.bonusResult != null)
            {
                long totalWinLineCredit = _slotMachineController.GetTotalWinCredit(winList);
                _allWinCredit += totalWinLineCredit;
                _slotMachineController.SendTotalWinCreditEvent(_allWinCredit); // 总线赢分事件
            }

            isNext = false;

            if (winList.Count > 0 || false)
            {
                yield return ShowWinListCoinCountDown(winList, _allWinCredit, false);
            }

            // ----------------- big win ----------------
            WinLevelType winLevelType = GetBigWinType();
            if (winLevelType != WinLevelType.None)
            {
                yield return BigWinPopup(winLevelType, ContentModel.Instance.baseGameWinCredit);

                _slotMachineController.ShowSymbolWinDeck(_slotMachineController.GetTotalSymbolWin(winList), true);
            }

            //保存免费数据
            FreeSpinSessionStoreG3993.TryPersistOrClearSession();

            ContentModel.Instance.gameState = GameState.Idle;
            SetSpinButtonSpinGray();
            successCallback?.Invoke();
        }

        /// <summary>循环执行剩余免费次数。是否继续由 Parse 根据 OpenType 写入 nextReelStripsIndex。</summary>
        private IEnumerator FreeGameSpin(Action successCallback, Action<string> errorCallback)
        {
            EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_AUDIO_EVENT,new EventData(Game3993AudioEvent.BgmFreeSpinGame));
            while (ContentModel.Instance.nextReelStripsIndex == "FS")
            {
                yield return FreeSpinOnce(null, errorCallback);
                RefreshFreeProgressFromModel();
                yield return _slotMachineController.SlotWaitForSeconds(1);
            }

            successCallback?.Invoke();
        }

        /// <summary>展示中奖线。</summary>
        private IEnumerator ShowWinListCoinCountDown(List<SymbolWin> winList, long totalWinLineCredit,bool isHitJackpot)
        {
            if (!isHitJackpot) _slotMachineController.ShowSymbolWinDeck(_slotMachineController.GetTotalSymbolWin(winList), true);
            yield return new WaitForSeconds(1.5f);
            _slotMachineController.SkipWinLine(true);
            _slotMachineController.CloseSlotCover();
        }

        /// <summary>退出免费：切回普通页、清收集、恢复 NPC Idle1。</summary>
        private void ExitFreeSpin()
        {
            _pageController.selectedPage = "normalGame";
            PlayNormalNpc("Idle1", true);
            ContentModel.Instance.freeSpinTotalTimes = 0;
            ContentModel.Instance.freeSpinPlayTimes = 0;
            ContentModel.Instance.PendingAlgoFreeSettle = false;
            cptBoxFreeCollet.GetTransition("exitFree").Play();
            _slotMachineController.EndBonusFreeSpin();
            OnGameReset();
            ClearPantherTrails();
            HideCollectStar();
            _allWinCredit = 0;
            CurPantherSymbolCount = 0;
            SetSpinButtonSpinGray();
            FreeSpinSessionStoreG3993.FinishAndClearAll();
        }

        /// <summary>进入免费：切页、绑定剩余/总次数与收集盒。</summary>
        /// <param name="resetCollect">true 为新触发免费，清收集；false 为断电恢复，保留收集进度。</param>
        private void EnterFreeSpit(bool resetCollect = true)
        {
            _pageController.selectedPage = "freeGame";
            ClearPantherTrails();
            HideCollectStar();
            BindFreeTimeTexts();
            if (txtTotalFreeTime != null)
                txtTotalFreeTime.text = ContentModel.Instance.freeSpinTotalTimes.ToString();

            if (resetCollect)
            {
                ContentModel.Instance.totalPantherSymbolCount = 0;
                CurPantherSymbolCount = 0;
                if (txtRemainFreeTime != null)
                    txtRemainFreeTime.text = ContentModel.Instance.freeSpinTotalTimes.ToString();
                RefreshFreeCollectUi();
                
                FreeSpinSessionStoreG3993.TryPersistOrClearSession();
            }
            else
            {
                CurPantherSymbolCount = ContentModel.Instance.totalPantherSymbolCount;
                if (txtRemainFreeTime != null)
                    txtRemainFreeTime.text = (ContentModel.Instance.freeSpinTotalTimes - ContentModel.Instance.freeSpinPlayTimes).ToString();
                RefreshFreeCollectUi();
            }
        }

        /// <summary>绑定免费次数文本控件。</summary>
        private void BindFreeTimeTexts()
        {
            GObject outFrameObj = contentPane.GetChild("OutFrame");
            GLoader loader = outFrameObj as GLoader;
            GComponent frame = loader != null ? loader.component : outFrameObj as GComponent;
            if (frame != null)
            {
                txtRemainFreeTime = frame.asCom.GetChild("txtRemainFreeTime").asTextField;
                txtTotalFreeTime = frame.asCom.GetChild("txtTotalFreeTime").asTextField;
            }
        }

        /// <summary>按已见收集数量刷新文本与进度框。displayCount 为空则用 Cur。</summary>
        private void RefreshFreeCollectUi(int? displayCount = null)
        {
            int count = displayCount ?? CurPantherSymbolCount;
            if (txtFreeCollect != null)
                txtFreeCollect.text = count.ToString();

            int[] thresholds = { 4, 10, 18, 28 };
            for (int i = 0; i < _anchorFreeCollectBorders.Length; i++)
            {
                if (_anchorFreeCollectBorders[i] != null)
                    _anchorFreeCollectBorders[i].visible = i < thresholds.Length && count >= thresholds[i];
            }
        }

        /// <summary>Parse 后立刻刷新剩余次数。收集数字等拖尾到点再涨，避免先跳数字再播特效。</summary>
        private void RefreshFreeProgressFromModel()
        {
            if (txtRemainFreeTime != null)
                txtRemainFreeTime.text = (ContentModel.Instance.freeSpinTotalTimes - ContentModel.Instance.freeSpinPlayTimes).ToString();
        }

        /// <summary>收集表现结束后，把已见数量对齐到已保存的 total。</summary>
        private void SyncCurPantherToSaved()
        {
            CurPantherSymbolCount = ContentModel.Instance.totalPantherSymbolCount;
            RefreshFreeCollectUi();
        }

        /// <summary>
        /// 本局可视区黑豹飞向收集盒：每只一个 anchorTrails（父节点 anchorEffectFrame）。
        /// 到点后显示 boxFreeCollet.anchorEff_fg_star 上那一份 Eff_fg_star，并刷新个数。
        /// </summary>
        private IEnumerator CollectPantherSymbols()
        {
            List<Cell> cells = GetVisiblePantherCells();
            if (cells.Count == 0)
                yield break;

            if (_anchorEffectFrame == null || _slotMachineController == null)
            {
                CurPantherSymbolCount = ContentModel.Instance.totalPantherSymbolCount;
                RefreshFreeCollectUi();
                yield break;
            }

            RefreshFreeCollectUi();
            ClearPantherTrails();
            HideCollectStar();
            Vector2 to = GetCollectTargetLocalPos();
            int pending = cells.Count;

            for (int i = 0; i < cells.Count; i++)
            {
                Cell cel = cells[i];
                GComponent trail = RentTrail(CustomModel.Instance.trailFgEffect);
                if (trail == null)
                {
                    CurPantherSymbolCount++;
                    RefreshFreeCollectUi();
                    pending--;
                    continue;
                }

                _anchorEffectFrame.AddChild(trail);
                trail.SetPivot(0.5f, 0.5f, true);
                trail.xy = _slotMachineController.SymbolCenterToNodeLocalPos(cel.column, cel.row, _anchorEffectFrame);

                //GameSoundHelper3993.Instance.PlaySoundEff(SoundKey.WildTail);

                GComponent captured = trail;
                float delay = i * PantherTrailStagger;
                trail.TweenMove(to, PantherTrailDuration).SetDelay(delay).OnComplete(() =>
                {
                    ReturnTrail(CustomModel.Instance.trailFgEffect, captured);
                    ShowCollectStar();
                    CurPantherSymbolCount++;
                    RefreshFreeCollectUi();
                    pending--;
                });
            }

            yield return new WaitUntil(() => pending <= 0);
            yield return _slotMachineController.SlotWaitForSeconds(PantherStarDuration);
            ClearPantherTrails();
            HideCollectStar();
            CurPantherSymbolCount = ContentModel.Instance.totalPantherSymbolCount;
            RefreshFreeCollectUi();
        }

        /// <summary>收集可视区内所有黑豹符号坐标。</summary>
        private List<Cell> GetVisiblePantherCells()
        {
            List<Cell> cells = new List<Cell>();
            int pantherId = CustomModel.Instance.symbolNumber[9];
            int rows = _slotMachineController.row;
            int cols = _slotMachineController.column;
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    SymbolBase symbol = _slotMachineController.GetVisibleSymbolFromDeck(col, row);
                    if (symbol != null && symbol.number == pantherId)
                        cells.Add(new Cell(col, row));
                }
            }
            return cells;
        }

        /// <summary>收集盒星光中心在拖尾父节点下的本地坐标。</summary>
        private Vector2 GetCollectTargetLocalPos()
        {
            if (_anchorEffectFrame == null)
                return Vector2.zero;

            GComponent target = _anchorEffFgStar != null ? _anchorEffFgStar : cptBoxFreeCollet;
            if (target == null)
                return Vector2.zero;

            Vector2 global = target.LocalToGlobal(new Vector2(target.width * 0.5f, target.height * 0.5f));
            return _anchorEffectFrame.GlobalToLocal(global);
        }

        /// <summary>从对象池取出一条拖尾，并重置粒子/TrailRenderer。</summary>
        private GComponent RentTrail(string prefabPath)
        {
            if (_fGuiPoolHelper == null || string.IsNullOrEmpty(prefabPath))
                return null;

            GComponent trail = _fGuiPoolHelper.GetObject(TagPoolObject.EffectTrail, prefabPath)?.asCom;
            if (trail == null)
                return null;

            ResetTrailVfx(trail);
            return trail;
        }

        /// <summary>停 Tween 后将拖尾还回对象池。</summary>
        private void ReturnTrail(string prefabPath, GComponent trail)
        {
            if (trail == null)
                return;

            GTween.Kill(trail);
            if (_fGuiPoolHelper == null || string.IsNullOrEmpty(prefabPath))
            {
                GameCommon.FguiUtils.DeleteWrapper(trail);
                trail.Dispose();
                return;
            }

            // ReturnToPool 的 name 须与建池 key 一致（文件名，不含路径/后缀）
            string poolName = System.IO.Path.GetFileNameWithoutExtension(prefabPath);
            _fGuiPoolHelper.ReturnToPool(TagPoolObject.EffectTrail, poolName, trail);
        }

        /// <summary>复用前清粒子与拖尾残留。</summary>
        private static void ResetTrailVfx(GComponent trail)
        {
            GameObject go = GameCommon.FguiUtils.GetWrapperTarget(trail);
            if (go == null)
                return;

            ParticleSystem[] particles = go.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particles.Length; i++)
            {
                particles[i].Clear(true);
                particles[i].Play(true);
            }

            TrailRenderer[] trailRenderers = go.GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trailRenderers.Length; i++)
                trailRenderers[i].Clear();

            GameCommon.FguiUtils.RefreshWrapper(trail);
        }

        /// <summary>显示并重播收集盒星光粒子。</summary>
        private void ShowCollectStar()
        {
            if (_anchorEffFgStar == null)
                return;

            _anchorEffFgStar.visible = false;
            _anchorEffFgStar.visible = true;
            GameCommon.FguiUtils.RefreshWrapper(_anchorEffFgStar);
            GameObject go = GameCommon.FguiUtils.GetWrapperTarget(_anchorEffFgStar);
            if (go == null)
                return;
            ParticleSystem[] particles = go.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particles.Length; i++)
                particles[i].Play(true);
        }

        /// <summary>隐藏收集盒星光。</summary>
        private void HideCollectStar()
        {
            if (_anchorEffFgStar != null)
                _anchorEffFgStar.visible = false;
        }

        /// <summary>清除拖尾父节点下已池化的拖尾（模板保留）。</summary>
        private void ClearPantherTrails()
        {
            if (_anchorEffectFrame == null)
                return;

            if (_fGuiPoolHelper != null)
            {
                // 先停掉还在飞的 Tween，避免还池后回调再操作
                for (int i = _anchorEffectFrame.numChildren - 1; i >= 0; i--)
                {
                    GObject child = _anchorEffectFrame.GetChildAt(i);
                    if (_templateAnchorTrails != null && child == _templateAnchorTrails)
                        continue;
                    GTween.Kill(child);
                }

                _fGuiPoolHelper.ReturnToPool(TagPoolObject.EffectTrail, _anchorEffectFrame);
                return;
            }

            for (int i = _anchorEffectFrame.numChildren - 1; i >= 0; i--)
            {
                GObject child = _anchorEffectFrame.GetChildAt(i);
                if (_templateAnchorTrails != null && child == _templateAnchorTrails)
                    continue;

                GComponent com = child as GComponent;
                if (com != null)
                    GameCommon.FguiUtils.DeleteWrapper(com);
                child.Dispose();
            }
        }

        /// <summary>按已见数量取可变成黑豹的符号 ID，不用 Parse 后已含本局的 total。</summary>
        private HashSet<int> GetReplaceableSymbolIds()
        {
            return CustomModel.Instance.GetFreePantherReplaceIds(CurPantherSymbolCount);
        }

        /// <summary>符合档位的动物播 SymbolFree 转换，同时静态图切黑豹，播完再收集。</summary>
        private IEnumerator ConvertEligibleSymbolsToPanther()
        {
            HashSet<int> replaceIds = GetReplaceableSymbolIds();
            if (replaceIds.Count == 0)
                yield break;

            int pantherId = CustomModel.Instance.symbolNumber[9];
            GComponent anchorFrame = contentPane.GetChild("anchorFrame")?.asCom;
            var played = new List<(SymbolBase symbol, string poolKey)>();
            float wait = 0f;
            bool any = false;

            for (int row = 0; row < _slotMachineController.row; row++)
            {
                for (int col = 0; col < _slotMachineController.column; col++)
                {
                    SymbolBase symbol = _slotMachineController.GetVisibleSymbolFromDeck(col, row);
                    if (symbol == null)
                        continue;
                    int fromId = symbol.GetSymbolNumber();
                    if (!replaceIds.Contains(fromId))
                        continue;

                    string prefabPath = CustomModel.Instance.GetFreeConvertPrefab(fromId);
                    symbol.SetSymbolImage(pantherId);
                    any = true;

                    float duration = PlayFreeConvertEffect(symbol, prefabPath, anchorFrame);
                    if (duration > wait)
                        wait = duration;
                    if (duration > 0f)
                        played.Add((symbol, PoolKeyFromPath(prefabPath)));
                }
            }

            if (!any)
                yield break;

            ContentModel.Instance.strDeckRowCol = GetCurrentVisibleDeckRowCol();
            if (wait <= 0.01f)
                wait = 0.4f;
            yield return _slotMachineController.SlotWaitForSeconds(wait);

            for (int i = 0; i < played.Count; i++)
            {
                RecycleFreeConvertEffect(played[i].symbol, played[i].poolKey);
                played[i].symbol?.HideBaseSymbolIcon(false);
                if (played[i].symbol?.goOwnerSymbol != null)
                    FguiSortingOrderManager.Instance.ReturnSortingOrder(played[i].symbol.goOwnerSymbol);
            }
        }

        /// <summary>挂 SymbolFree 并播 collect，返回动画时长。</summary>
        private float PlayFreeConvertEffect(SymbolBase symbol, string prefabPath, GComponent anchorFrame)
        {
            if (symbol == null || string.IsNullOrEmpty(prefabPath) || _fGuiPoolHelper == null)
                return 0f;

            GComponent effectCom = _fGuiPoolHelper.GetObject(TagPoolObject.SymbolAppear, prefabPath)?.asCom;
            if (effectCom == null)
                return 0f;

            symbol.AddSymbolEffect(effectCom, isAmin: false);
            symbol.HideBaseSymbolIcon(true);
            if (anchorFrame != null && symbol.goOwnerSymbol != null)
                FguiSortingOrderManager.Instance.ChangeSortingOrder(symbol.goOwnerSymbol, anchorFrame);

            GameObject goRoot = GameCommon.FguiUtils.GetWrapperTarget(effectCom);
            if (goRoot == null)
                return FreeConvertFallbackDuration;

            GameCommon.FguiUtils.RefreshWrapper(effectCom);
            AnimPlayer player = new AnimPlayer(goRoot);
            player.Play(FreeConvertAnim);
            Animator animator = player.Animator;
            if (animator == null)
                return FreeConvertFallbackDuration;

            animator.Update(0f);
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            return info.length > 0.01f ? info.length : FreeConvertFallbackDuration;
        }

        /// <summary>还掉本次挂上的免费转豹 Spine。</summary>
        private void RecycleFreeConvertEffect(SymbolBase symbol, string poolKey)
        {
            if (symbol?.goOwnerSymbol == null || _fGuiPoolHelper == null || string.IsNullOrEmpty(poolKey))
                return;
            GComponent animator = symbol.goOwnerSymbol.GetChild("animator")?.asCom;
            if (animator == null)
                return;
            _fGuiPoolHelper.ReturnToPool(TagPoolObject.SymbolAppear, poolKey, animator);
        }

        private static string PoolKeyFromPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return path;
            string[] parts = path.Replace('\\', '/').Split('/');
            string file = parts[parts.Length - 1];
            int dot = file.LastIndexOf('.');
            return dot > 0 ? file.Substring(0, dot) : file;
        }
        #endregion

        #region NPC
        /// <summary>在普通 NPC 与大奖 NPC 预制体之间切换并重新挂到 anchorNpc。</summary>
        private void SwitchNpc(bool isSmallGame)
        {
            if (anchorNpc == null) return;

            _rewardMgr?.SetSmallGameNpc(null);
            _animNormalNpc?.DetachAll();
            _animNormalNpc = null;
            GameCommon.FguiUtils.DeleteWrapper(anchorNpc);
            clonegoNormalNpc = null;
            clonegoSmallGameNpc = null;

            GameObject prefab = isSmallGame ? goSmallGameNpc : goNormalNpc;
            if (prefab == null) return;

            GameObject clone = GameObject.Instantiate(prefab);
            if (isSmallGame)
            {
                clonegoSmallGameNpc = clone;
                BindSmallGameNpc(clone);
            }
            else
            {
                clonegoNormalNpc = clone;
                BindNormalNpc(clone);
            }

            GameCommon.FguiUtils.AddWrapper(anchorNpc, clone);
        }

        /// <summary>绑定普通局 NPC 并循环播 Idle1。</summary>
        private void BindNormalNpc(GameObject clone)
        {
            _animNormalNpc = clone != null ? new AnimPlayer(clone) : null;
            PlayNormalNpc("Idle1", true);
        }

        /// <summary>绑定大奖 NPC、播 Idle1，并交给 RewardMgr 驱动。</summary>
        private void BindSmallGameNpc(GameObject clone)
        {
            _animNormalNpc = clone != null ? new AnimPlayer(clone) : null;
            PlayNormalNpc("Idle1", true);
            _rewardMgr?.SetSmallGameNpc(_animNormalNpc);
        }

        /// <summary>按状态名播放当前 NPC 动画。</summary>
        private void PlayNormalNpc(string animName, bool loop = false)
        {
            if (_animNormalNpc == null || string.IsNullOrEmpty(animName)) return;
            _animNormalNpc.Play(animName, loop);
        }

        /// <summary>
        /// 普通局停轮后播 NPC。
        /// Controller 播完会回到 Idle1。
        /// </summary>
        private void TryPlayNormalNpcAfterSpin(List<SymbolWin> winList)
        {
            //优先级：trig（免费 / Bonus）&gt; win3（黑豹奖）&gt; win2（动物线赢）&gt; win1（扑克牌线赢）&gt; Idle2（连续 5 局未中奖）。
            if (_animNormalNpc == null) return;

            bool isFeatureTrigger = ContentModel.Instance.isFreeSpinTrigger || ContentModel.Instance.isSmallGameTrigger;
            bool hasLineWin = winList != null && winList.Count > 0;
            if (isFeatureTrigger || hasLineWin)
                _notHitSpinCount = 0;
            else
                _notHitSpinCount++;

            if (isFeatureTrigger)
            {
                PlayNormalNpc("trig");
                return;
            }

            if (ContentModel.Instance.isPantherWin)
            {
                PlayNormalNpc("win3");
                return;
            }

            if (HasWinSymbolInRange(winList, 5, 9))
            {
                PlayNormalNpc("win2");
                return;
            }

            if (HasWinSymbolInRange(winList, 0, 4))
            {
                PlayNormalNpc("win1");
                return;
            }

            if (_notHitSpinCount >= NpcNoWinIdle2Count)
            {
                PlayNormalNpc("Idle2");
                _notHitSpinCount = 0;
            }
        }

        /// <summary>中奖列表是否包含指定符号 ID 区间。</summary>
        private static bool HasWinSymbolInRange(List<SymbolWin> winList, int minInclusive, int maxInclusive)
        {
            if (winList == null) return false;
            for (int i = 0; i < winList.Count; i++)
            {
                int symbolNumber = winList[i].symbolNumber;
                if (symbolNumber >= minInclusive && symbolNumber <= maxInclusive)
                    return true;
            }
            return false;
        }
        #endregion

        #region 彩金游戏
        /// <summary>大奖触发：弹窗、切 bonusGame、跑 RewardMgr，结算弹窗后切回普通局。</summary>
        private IEnumerator SmallGameTrigger(Action successCallback, Action<string> errorCallback)
        {
            _slotMachineController.BeginBonusFreeSpin();
            ContentModel.Instance.isSmallGameTrigger = false;
            ContentModel.Instance.isSmallGameSpin = true;

            bool isNext = false;
            PageManager.Instance.OpenPageAsync(PageName.MeiZhouHeiBaoPopupSmallGameTrigger, null, (ed) =>
            {
                PlayFadeSpine(anchorFadeSmallGame, _animFadeSmallGame, AnimFadeSmallGame, FadeSmallDuration);
                isNext = true;
            });
            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            yield return _slotMachineController.SlotWaitForSeconds(1.5f );
            _pageController.selectedPage = "bonusGame";
            SwitchNpc(true);
            _panelController.ChangButtonNo(true);
            _panelController.HideWinBorders();
            ContentModel.Instance.isSpin = false;
            if (!TestManager.Instance.IsAutoModeRunning)
                ContentModel.Instance.isAuto = false;
            ContentModel.Instance.btnSpinState = SpinButtonState.Stop;
            _panelController.ChangButtonNo(true);  // 放在 btnSpinState 之后，避免 Stop 分支里的 ChangButtonNo(false) 把押注按钮又打开
            _slotMachineController.SkipWinLine(true);

            yield return _slotMachineController.SlotWaitForSeconds(3.0f );
            EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_AUDIO_EVENT, new EventData(Game3993AudioEvent.BgmBonusGame));
            List<int> matrix = SlotTool.GetDeckRowCol(ContentModel.Instance.strDeckRowCol);
            //大奖主逻辑
            _rewardMgr.Enter(matrix, ContentModel.Instance.BonusData);
            UnlockStopButton();
            if (TestManager.Instance.IsAutoModeRunning)
                _rewardMgr.StartRoll();
   
            yield return new WaitUntil(() => ContentModel.Instance.isSmallGameFinish == true);
            SetSpinButtonSpinGray();
            ContentModel.Instance.isSpin = false;

            PageManager.Instance.OpenPageAsync(PageName.MeiZhouHeiBaoPopupSmallGameResult, null, (ed) =>
            {
                PlayFadeSpine(anchorFadeSmallGame, _animFadeSmallGame, AnimFadeSmallGame, FadeSmallDuration);
                isNext = true;
            });

            yield return new WaitUntil(() => isNext == true);
            yield return _slotMachineController.SlotWaitForSeconds(1.5f );
            _pageController.selectedPage = "normalGame";
            SwitchNpc(false);
            _slotMachineController.CloseSlotCover();
            _slotMachineController.SkipWinLine(false);
            _slotMachineController.ClearBonusScoreBinds();
            _slotMachineController.EndBonusFreeSpin();
            _panelController.ChangButtonNo(false);
            _panelController.HideWinBorders();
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
            yield return _slotMachineController.SlotWaitForSeconds(6.0f);
            EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_AUDIO_EVENT,new EventData(Game3993AudioEvent.BgmRegularGame));
        }

        /// <summary>大奖旋转循环（逻辑已并入 RewardMgr，此处预留）。</summary>
        private IEnumerator SmallGameSpin(Action successCallback, Action<string> errorCallback)
        {
            yield break;
        }

        /// <summary>大奖单次旋转（逻辑已并入 RewardMgr，此处预留）。</summary>
        private IEnumerator SmallSpinOnce(Action successCallback, Action<string> errorCallback)
        {
          
            yield break;
        }

        /// <summary>大奖结算（逻辑已并入 SmallGameTrigger 弹窗，此处预留）。</summary>
        private IEnumerator SmallGameResult(Action successCallback, Action<string> errorCallback)
        {
            yield break;
        }

        #endregion
    }
}