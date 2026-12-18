using FairyGUI;
using GameMaker;
using SlotMaker;
using System.Collections.Generic;

namespace MeiHouWang_3983
{
    /// <summary>美猴王局内状态。只保留普通滚动要用的字段。</summary>
    public class ContentModel : MonoSingleton<ContentModel>, IContentModel
    {
        public PageName pageName => PageName.MeiHouWangPageGameMain;
        public SlotGameEffect targetSlotGameEffect { get; set; }
        public bool isRequestToStop { get; set; }
        public bool isRequestToRealCreditWhenStop { get; set; }
        public bool isSpin { get; set; }
        public bool isAuto { get; set; }
        public bool inFreeGame;
        public bool isFreeSpinTrigger;
        public bool inBonusGame;
        public bool isBonusSpinTrigger;
        public bool isBonusFinish;
        public int bonusSpinTime;
        public long bonusWinCredit;
        public int[] BonusData = new int[CustomModel.BonusReelCount];
        public int[] JPTypeArray = new int[3];
        public int[] JPBetArray = new int[3];
        public int TotalJackpotBet;

        public const int BonusKindCredit = 1;
        public const int BonusKindMultiplier = 2;
        public const int BonusKindJackpot = 3;
        public const int BonusPayoutUnit = 25;

        public static int GetBonusKind(int encoded)
        {
            if (encoded <= 0)
                return 0;
            return encoded / 10000;
        }

        public static int GetBonusRound(int encoded)
        {
            if (encoded <= 0)
                return 0;
            return (encoded / 100) % 100;
        }

        public static int GetBonusTail(int encoded)
        {
            if (encoded <= 0)
                return 0;
            return encoded % 100;
        }

        public static int GetBonusCredit(int encoded)
        {
            return GetBonusTail(encoded) * BonusPayoutUnit;
        }

        public static bool IsJackpotScore(int encoded) => GetBonusKind(encoded) == BonusKindJackpot;
        public int freeSpinTotalTimes;
        public int freeSpinRemainTimes;
        public long freeSpinWinCredit;
        public bool isFreeSpin => inFreeGame;
        public string gameState { get; set; } = GameState.Idle;

        Observer _observer;
        Observer Observer
        {
            get
            {
                if (_observer != null)
                    return _observer;
                string[] classNamePath = GetType().ToString().Split('.');
                _observer = new Observer(classNamePath[classNamePath.Length - 1]);
                return _observer;
            }
        }

        string _btnSpinState = SpinButtonState.Stop;
        public string btnSpinState
        {
            get => _btnSpinState;
            set => Observer.SetProperty(ref _btnSpinState, value);
        }
        public long totalBet { get; set; }
        public int betIndex { get; set; }
        public int betmultiple { get; set; } = 1;
        public int totalPlaySpins { get; set; } = 1;
        public int remainPlaySpins { get; set; } = 1;
        public GComponent goAnthorPanel { get; set; }
        public GComponent[] goPayTableLst { get; set; }
        public JackpotInfo uiGrandJP { get; } = new JackpotInfo();
        public JackpotInfo uiMajorJP { get; } = new JackpotInfo();
        public JackpotInfo uiMinorJP { get; } = new JackpotInfo();
        public JackpotInfo uiMiniJP { get; } = new JackpotInfo();

        public List<SymbolWin> winList = new List<SymbolWin>();
        public string strDeckRowCol;
        public long baseGameWinCredit;
    }
}
