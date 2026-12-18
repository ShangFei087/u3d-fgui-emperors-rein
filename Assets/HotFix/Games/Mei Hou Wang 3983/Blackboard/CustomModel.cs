using GameMaker;
using SlotMaker;
using System.Collections.Generic;

namespace MeiHouWang_3983
{
    /// <summary>美猴王机台配置：5 列 3 行、图标、赔率和 25 条线。来源是说明书，不是 3993 的规则。</summary>
    public class CustomModel : MonoSingleton<CustomModel>, ICustomModel
    {
        public const int SymbolWild = 9;
        public const int SymbolScatter = 10;
        public const int SymbolBonus = 11;
        public const int BonusSymbolEmpty = 12;
        public const int BonusSymbolMini = 13;
        public const int BonusSymbolMinor = 14;
        public const int BonusSymbolMajor = 15;
        public const int BonusSymbolCredit = 16;
        public const int BonusSymbolMultiplier = 17;
        public const int BonusReelCount = 15;
        public const int BonusRespinTimes = 3;

        public float symbolWidth => 200f;
        public float symbolHeight => 200f;
        public int column => 5;
        public int row => 3;
        public float reelMaxOffsetY => symbolHeight * row;

        public string[] payTable => new[]
        {
            "ui://MeiHouWang/PayTable1",
            "ui://MeiHouWang/PayTable2",
            "ui://MeiHouWang/PayTable3",
            "ui://MeiHouWang/PayTable4",
            "ui://MeiHouWang/PayTable5",
        };

        public List<int> symbolNumber => new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
        public int symbolCount => symbolNumber.Count;

        //图标中奖特效
        static readonly Dictionary<string, string> _symbolHitEffect = new Dictionary<string, string>()
        {
            { "0", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolHit/SymbolHit0.prefab" },
            { "1", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolHit/SymbolHit1.prefab" },
            { "2", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolHit/SymbolHit2.prefab" },
            { "3", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolHit/SymbolHit3.prefab" },
            { "4", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolHit/SymbolHit4.prefab" },
            { "5", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolHit/SymbolHit5.prefab" },
            { "6", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolHit/SymbolHit6.prefab" },
            { "7", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolHit/SymbolHit7.prefab" },
            { "8", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolHit/SymbolHit8.prefab" },
            { "9", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolHit/SymbolHit9.prefab" },
            { "10", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolHit/SymbolHit10.prefab" },
            { "11", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolHit/SymbolHit11.prefab" },
        };
        public Dictionary<string, string> symbolHitEffect => _symbolHitEffect;

        public List<int> specialHitSymbols => new List<int>();

        static readonly Dictionary<string, string> _symbolAppearEffect = new Dictionary<string, string>()
        {
            { "10", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolAppear/SymbolAppearScatter.prefab" },
            { "11", "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolAppear/SymbolAppearBonus.prefab" },
        };
        public Dictionary<string, string> symbolAppearEffect => _symbolAppearEffect;
        public Dictionary<string, string> symbolExpectationEffect => new Dictionary<string, string>();
        //中奖框
        public string borderEffect => "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/Border/NormalBorder.prefab";

        public Dictionary<string, string> symbolIcon => new Dictionary<string, string>
        {
            { "0", "ui://MeiHouWang/ng_sym_00_j" },
            { "1", "ui://MeiHouWang/ng_sym_01_q" },
            { "2", "ui://MeiHouWang/ng_sym_02_k" },
            { "3", "ui://MeiHouWang/ng_sym_03_a" },
            { "4", "ui://MeiHouWang/ng_sym_04_jiu" },
            { "5", "ui://MeiHouWang/ng_sym_05_xd" },
            { "6", "ui://MeiHouWang/ng_sym_06_yun" },
            { "7", "ui://MeiHouWang/ng_sym_07_qizi" },
            { "8", "ui://MeiHouWang/ng_sym_08_qtds" },
            { "9", "ui://MeiHouWang/ng_sym_09_wild" },
            { "10", "ui://MeiHouWang/ng_sym_10_scatter" },
            { "11", "ui://MeiHouWang/ng_sym_11_bonus" },
        };

        public List<PayTableSymbolInfo> payTableSymbolWin { get; set; } = new List<PayTableSymbolInfo>
        {
            new PayTableSymbolInfo { symbol = 0, x5 = 20, x4 = 5, x3 = 2 },
            new PayTableSymbolInfo { symbol = 1, x5 = 40, x4 = 10, x3 = 3 },
            new PayTableSymbolInfo { symbol = 2, x5 = 60, x4 = 15, x3 = 5 },
            new PayTableSymbolInfo { symbol = 3, x5 = 100, x4 = 20, x3 = 7 },
            new PayTableSymbolInfo { symbol = 4, x5 = 160, x4 = 30, x3 = 10 },
            new PayTableSymbolInfo { symbol = 5, x5 = 200, x4 = 40, x3 = 15 },
            new PayTableSymbolInfo { symbol = 6, x5 = 400, x4 = 80, x3 = 20 },
            new PayTableSymbolInfo { symbol = 7, x5 = 600, x4 = 100, x3 = 30 },
            new PayTableSymbolInfo { symbol = 8, x5 = 1000, x4 = 200, x3 =50 },
            new PayTableSymbolInfo { symbol = 9, x5 = 0, x4 = 0, x3 = 0 },
            new PayTableSymbolInfo { symbol = 10, x5 = 0, x4 = 0, x3 = 0 },
            new PayTableSymbolInfo { symbol = 11 , x5 = 0, x4 = 0, x3 = 0},
        };

        /// <summary>每条 5 个数是从左到右的行号，0 顶行、1 中行、2 底行。</summary>
        public List<List<int>> payLines { get; set; } = new List<List<int>>
        {
            new List<int> { 1, 1, 1, 1, 1 },
            new List<int> { 0, 0, 0, 0, 0 },
            new List<int> { 2, 2, 2, 2, 2 },
            new List<int> { 0, 1, 2, 1, 0 },
            new List<int> { 2, 1, 0, 1, 2 },

            new List<int> { 0, 0, 1, 2, 2 },
            new List<int> { 2, 2, 1, 1, 0 },
            new List<int> { 1, 0, 1, 2, 1 },
            new List<int> { 1, 2, 1, 0, 1 },
            new List<int> { 0, 1, 1, 1, 0 },

            new List<int> { 2, 1, 1, 1, 2 },
            new List<int> { 1, 0, 0, 1, 2 },
            new List<int> { 1, 2, 2, 1, 0 },
            new List<int> { 1, 1, 0, 1, 2 },
            new List<int> { 1, 1, 2, 1, 0 },

            new List<int> { 0, 0, 1, 2, 1 },
            new List<int> { 2, 2, 1, 0, 1 },
            new List<int> { 1, 0, 1, 2, 2 },
            new List<int> { 1, 2, 1, 0, 0 },
            new List<int> { 0, 0, 0, 1, 2 },

            new List<int> { 2, 2, 2, 1, 0 },
            new List<int> { 0, 1, 2, 2, 2 },
            new List<int> { 2, 1, 0, 0, 0 },
            new List<int> { 0, 1, 0, 1, 0 },
            new List<int> { 2, 1, 2, 1, 2 },
        };

        public List<WinMultiple> winLevelMultiple { get; set; } = new List<WinMultiple>
        {
            new WinMultiple("BIG", 5),//125
            new WinMultiple("HUGE", 10),//250
            new WinMultiple("MASSIVE", 20), //500
        };

        public FreeGameConfig FreeGameConfig { get; } = new FreeGameConfig
        {
            IsHasFreeGame = true,
            FreeGameType = MakeFreeGameType.OnScatter,
            IsScatterInLine = false,
            Make2FreeGameCount = new[] { 3 },
            FreeGameTime = new[] { 10 },
        };

        public BonusGameConfig BonusGameConfig { get; } = new BonusGameConfig
        {
            IsHasBonusGame = true,
            BonusGameType = MakeBonusGameType.OnBonus,
            IsBonusInLine = false,
            Make2BonusGameCount = 3,
        };

        public static string BonusSymbolIcon(int symbolId)
        {
            switch (symbolId)
            {
                case BonusSymbolMini: return "ui://MeiHouWang/sg_sym_mini";
                case BonusSymbolMinor: return "ui://MeiHouWang/sg_sym_minor";
                case BonusSymbolMajor: return "ui://MeiHouWang/sg_sym_major";
                case BonusSymbolCredit: return "ui://MeiHouWang/sg_sym_cj";
                case BonusSymbolMultiplier: return "ui://MeiHouWang/sg_sym_cj";
                default: return null;
            }
        }

        public const string SymbolRewardRoot =
            "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/SymbolReward/";

        public static string BonusRewardPrefab(int encoded, bool asMultiplier = false)
        {
            if (asMultiplier)
                return SymbolRewardRoot + "SymbolMul.prefab";

            int kind = ContentModel.GetBonusKind(encoded);
            int tail = ContentModel.GetBonusTail(encoded);
            if (kind == ContentModel.BonusKindJackpot)
            {
                if (tail == 1) return SymbolRewardRoot + "SymbolMinor.prefab";
                if (tail == 2) return SymbolRewardRoot + "SymbolMini.prefab";
                return SymbolRewardRoot + "SymbolMajor.prefab";
            }

            return SymbolRewardRoot + "SymbolBonus.prefab";
        }

        public static string BonusCollectedIcon(int encoded)
        {
            int kind = ContentModel.GetBonusKind(encoded);
            int tail = ContentModel.GetBonusTail(encoded);
            if (kind == ContentModel.BonusKindJackpot)
            {
                if (tail == 1) return BonusSymbolIcon(BonusSymbolMinor);
                if (tail == 2) return BonusSymbolIcon(BonusSymbolMini);
                return BonusSymbolIcon(BonusSymbolMajor);
            }

            return BonusSymbolIcon(BonusSymbolCredit);
        }

        public static bool IsBonusJackpot(int symbolId)
        {
            return symbolId == BonusSymbolMini || symbolId == BonusSymbolMinor || symbolId == BonusSymbolMajor;
        }

        public static bool IsBonusLockSymbol(int symbolId)
        {
            return IsBonusJackpot(symbolId) || symbolId == BonusSymbolCredit || symbolId == BonusSymbolMultiplier;
        }

        /// <summary>Wild 可替代除 Scatter、Bonus 以外的图标。</summary>
        public static bool CanWildReplace(int symbolId)
        {
            return symbolId != SymbolScatter && symbolId != SymbolBonus;
        }
    }
}
