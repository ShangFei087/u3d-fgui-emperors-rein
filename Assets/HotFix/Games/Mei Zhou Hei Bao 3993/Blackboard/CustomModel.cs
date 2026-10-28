using GameMaker;
using SlotMaker;
using System.Collections.Generic;

namespace MeiZhouHeiBao_3993
{
    public class CustomModel : MonoSingleton<CustomModel>, ICustomModel
    {
        public int row => 3;
        public int column => 5;
        public float symbolWidth => 200;
        public float symbolHeight => 200;
        public int symbolCount => symbolNumber.Count;
        public List<int> specialHitSymbols => _specialHitSymbols;

        static readonly List<int> _specialHitSymbols = new List<int>();

        static readonly Dictionary<string, string> _symbolAppearEffect = new Dictionary<string, string>()
        {
            { "10", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolAppear/SymbolAppear10.prefab" },
            { "11", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolAppear/SymbolAppear11.prefab" },
            { "12", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolAppear/SymbolAppear12.prefab" },
        };

        public Dictionary<string, string> symbolAppearEffect => _symbolAppearEffect;

        /// <summary>免费局动物转黑豹：5 蛇 / 6 鸟 / 7 猴 / 8 鳄。</summary>
        static readonly Dictionary<string, string> _symbolFreeConvertEffect = new Dictionary<string, string>()
        {
            { "5", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolFree/SymbolFree5.prefab" },
            { "6", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolFree/SymbolFree6.prefab" },
            { "7", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolFree/SymbolFree7.prefab" },
            { "8", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolFree/SymbolFree8.prefab" },
        };

        public Dictionary<string, string> symbolFreeConvertEffect => _symbolFreeConvertEffect;

        public string GetFreeConvertPrefab(int symbolId)
        {
            if (symbolFreeConvertEffect.TryGetValue(symbolId.ToString(), out string path))
                return path;
            return null;
        }
        static readonly Dictionary<string, string> _symbolExpectationEffect = new Dictionary<string, string>();

        public Dictionary<string, string> symbolExpectationEffect => _symbolExpectationEffect;
        public float reelMaxOffsetY => symbolHeight * row;

        public string[] payTable => new[]
        {
            "ui://MeiZhouHeiBao/PayTable1",
            "ui://MeiZhouHeiBao/PayTable2",
            "ui://MeiZhouHeiBao/PayTable3",
            "ui://MeiZhouHeiBao/PayTable4",
            "ui://MeiZhouHeiBao/PayTable5",
            "ui://MeiZhouHeiBao/PayTable6",
            "ui://MeiZhouHeiBao/PayTable7"
        };

        static readonly List<int> _symbolNumber = new List<int>()
        {
            0,
            1,
            2,
            3,
            4,
            5,
            6,
            7,
            8,
            9,
            10,
            11,
            12
        };

        public List<int> symbolNumber => _symbolNumber;

        //图标中奖特效
        static readonly Dictionary<string, string> _symbolHitEffect = new Dictionary<string, string>()
        {
            { "0", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolHit/SymbolHit0.prefab" },
            { "1", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolHit/SymbolHit1.prefab" },
            { "2", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolHit/SymbolHit2.prefab" },
            { "3", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolHit/SymbolHit3.prefab" },
            { "4", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolHit/SymbolHit4.prefab" },
            { "5", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolHit/SymbolHit5.prefab" },
            { "6", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolHit/SymbolHit6.prefab" },
            { "7", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolHit/SymbolHit7.prefab" },
            { "8", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolHit/SymbolHit8.prefab" },
            { "9", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolHit/SymbolHit9.prefab" },
            { "10", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolHit/SymbolHit10.prefab" },
            { "11", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolHit/SymbolHit11.prefab" },
            { "12", "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolHit/SymbolHit12.prefab" },
        };

        public Dictionary<string, string> symbolHitEffect => _symbolHitEffect;

        //中奖框
        public string borderEffect =>"Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/Border/NormalBorder1.prefab";

        /// <summary> 普通局豹头收集：豹头 / Bonus 中奖框。 </summary>
        public string pantherNormalBorderEffect =>
            "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/Border/PantherNormalBorder.prefab";

        /// <summary>免费局黑豹收集拖尾。</summary>
        public string trailFgEffect =>
            "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Effect/Eff_fg_tuowei.prefab";

        /// <summary>普通局豹头收集拖尾。</summary>
        public string trailNgEffect =>
            "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Effect/Effect_ng_trails.prefab";

        /// <summary>大奖收集拖尾。</summary>
        public string trailSgEffect =>
            "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Effect/Effect_sg_trails.prefab";

        /// <summary>大奖收集光效。</summary>
        public string glowSgEffect =>
            "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Effect/Effect_sg_glow.prefab";

        /// <summary>彩金弹窗 Major Spine。</summary>
        public string popupJackpotMajor =>
            "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/PopupSmallGameJackpotWin/Pup_MAJOR.prefab";

        /// <summary>彩金弹窗 Minor Spine。</summary>
        public string popupJackpotMinor =>
            "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/PopupSmallGameJackpotWin/Pop_Minor.prefab";

        /// <summary>彩金弹窗 Mini Spine。</summary>
        public string popupJackpotMini =>
            "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/PopupSmallGameJackpotWin/Pop_Mini.prefab";

        /// <summary> 大奖滚轮 Bonus Spine（FguiPool AnchorRoot + Wrapper） </summary>
        public string symbolRewardBonusEffect =>
            "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolSmallGame/SymbolBonus.prefab";

        /// <summary> 彩金滚轮 GoldCoin Spine（MAJOR / MINOR / MINI 分预制体） </summary>
        public string symbolRewardJpMajorEffect =>
            "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolSmallGame/SymbolMajor.prefab";
        public string symbolRewardJpMinorEffect =>
            "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolSmallGame/SymbolMinor.prefab";
        public string symbolRewardJpMiniEffect =>
            "Assets/GameRes/Games/Mei Zhou Hei Bao 3993/Prefabs/Symbols/SymbolSmallGame/SymbolMini.prefab";

        public string GetJackpotPrefab(int jpType)
        {
            if (jpType == 1) return symbolRewardJpMinorEffect;
            if (jpType == 2) return symbolRewardJpMiniEffect;
            return symbolRewardJpMajorEffect;
        }

        //图标UI。滚轮每步换图都会查这张表，只建一次。
        static readonly Dictionary<string, string> _symbolIcon = new Dictionary<string, string>()
        {
            { "0", "ui://MeiZhouHeiBao/ng_sym01_10" },
            { "1", "ui://MeiZhouHeiBao/ng_sym02_J" },
            { "2", "ui://MeiZhouHeiBao/ng_sym03_Q" },
            { "3", "ui://MeiZhouHeiBao/ng_sym04_K" },
            { "4", "ui://MeiZhouHeiBao/ng_sym05_A" },
            { "5", "ui://MeiZhouHeiBao/ng_sym06_Snake" },
            { "6", "ui://MeiZhouHeiBao/ng_sym07_Bird" },
            { "7", "ui://MeiZhouHeiBao/ng_sym08_Monkey" },
            { "8", "ui://MeiZhouHeiBao/ng_sym09_Crocodile" },
            { "9", "ui://MeiZhouHeiBao/ng_sym10_BlackPanther" },
            { "10", "ui://MeiZhouHeiBao/ng_sym11_WILD" },
            { "11", "ui://MeiZhouHeiBao/ng_sym12_SCATTER" },
            { "12", "ui://MeiZhouHeiBao/ng_sym13_Bonus" },
            { "13", "ui://MeiZhouHeiBao/ng_sym14_GoldCoin_MINI" },
            { "14", "ui://MeiZhouHeiBao/ng_sym15_GoldCoin_MAJOR" },
            { "15", "ui://MeiZhouHeiBao/ng_sym16_GoldCoin_MINOR" },
        };

        public Dictionary<string, string> symbolIcon => _symbolIcon;

        static readonly string[] _symbolIconById =
        {
            "ui://MeiZhouHeiBao/ng_sym01_10",
            "ui://MeiZhouHeiBao/ng_sym02_J",
            "ui://MeiZhouHeiBao/ng_sym03_Q",
            "ui://MeiZhouHeiBao/ng_sym04_K",
            "ui://MeiZhouHeiBao/ng_sym05_A",
            "ui://MeiZhouHeiBao/ng_sym06_Snake",
            "ui://MeiZhouHeiBao/ng_sym07_Bird",
            "ui://MeiZhouHeiBao/ng_sym08_Monkey",
            "ui://MeiZhouHeiBao/ng_sym09_Crocodile",
            "ui://MeiZhouHeiBao/ng_sym10_BlackPanther",
            "ui://MeiZhouHeiBao/ng_sym11_WILD",
            "ui://MeiZhouHeiBao/ng_sym12_SCATTER",
            "ui://MeiZhouHeiBao/ng_sym13_Bonus",
            "ui://MeiZhouHeiBao/ng_sym14_GoldCoin_MINI",
            "ui://MeiZhouHeiBao/ng_sym15_GoldCoin_MAJOR",
            "ui://MeiZhouHeiBao/ng_sym16_GoldCoin_MINOR",
        };

        /// <summary>按符号编号取静态图，滚动换图不再拼字符串。</summary>
        public static string GetSymbolIconUrl(int symbolNumber)
        {
            if ((uint)symbolNumber < (uint)_symbolIconById.Length)
                return _symbolIconById[symbolNumber];
            return _symbolIconById[0];
        }

        //中奖线
        public List<List<int>> payLines { get; set; } = new List<List<int>>()
        {
            new List<int>() // 0
            {
                1,1,1,1,1
            },
            new List<int>() // 1
            {
                0,0,0,0,0
            },
            new List<int>() // 2
            {
                2,2,2,2,2
            },
            new List<int>() // 3
            {
                0,1,2,1,0
            },
            new List<int>() // 4
            {
                2,1,0,1,2
            },
            new List<int>() // 5
            {
                1,0,0,0,1
            },
            new List<int>() // 6
            {
                1,2,2,2,1
            },
            new List<int>() // 7
            {
                0,0,1,2,2
            },
            new List<int>() // 8
            {
                2,2,1,0,0
            },
            new List<int>() // 9
            {
                1,2,1,0,1
            },
            new List<int>() // 10
            {
                1,0,1,2,1
            },
            new List<int>() // 11
            {
                0,1,1,1,0
            },
            new List<int>() // 12
            {
                2,1,1,1,2
            },
            new List<int>() // 13
            {
                0,1,0,1,0
            },
            new List<int>() // 14
            {
                2,1,2,1,2
            },
            new List<int>() // 15
            {
                1,1,0,1,1
            },
            new List<int>() // 16
            {
                1,1,2,1,1
            },
            new List<int>() // 17
            {
                0, 0,2,0,0
            },
            new List<int>() // 18
            {
                2,2,0,2,2
            },
            new List<int>() // 19
            {
                0,2,2,2,0
            },
            new List<int>() // 20
            {
                2,0,0,0,2
            },
            new List<int>() // 21
            {
                1,2,0,2,1
            },
            new List<int>() // 22
            {
                1,0,2,0,1
            },
            new List<int>() // 23
            {
                0,2,0,2,0
            },
            new List<int>() // 24
            {
                2,0,2,0,2
            },
        };

        //图标赔率
        public List<PayTableSymbolInfo> payTableSymbolWin { get; set; } = new List<PayTableSymbolInfo>()
        {
            new PayTableSymbolInfo()
            {
                symbol = 0,
                x5 = 25,
                x4 = 10,
                x3 = 3,
                x2 = 0,
            },
            new PayTableSymbolInfo()
            {
                symbol = 1,
                x5 = 30,
                x4 = 15,
                x3 = 4,
                x2 = 0,
            },
            new PayTableSymbolInfo()
            {
                symbol = 2,
                x5 = 40,
                x4 = 15,
                x3 = 5,
                x2 = 0,
            },
            new PayTableSymbolInfo()
            {
                symbol = 3,
                x5 = 50,
                x4 = 15,
                x3 = 5,
                x2 = 0,
            },
            new PayTableSymbolInfo()
            {
                symbol = 4,
                x5 = 70,
                x4 = 20,
                x3 = 5,
                x2 = 0,
            },
            new PayTableSymbolInfo()
            {
                symbol = 5,
                x5 = 100,
                x4 = 25,
                x3 = 7,
                x2 = 0,
            },
            new PayTableSymbolInfo()
            {
                symbol = 6,
                x5 = 100,
                x4 = 25,
                x3 = 7,
                x2 = 0,
            },
            new PayTableSymbolInfo()
            {
                symbol = 7,
                x5 = 150,
                x4 = 30,
                x3 = 7,
                x2 = 0,
            },
            new PayTableSymbolInfo()
            {
                symbol = 8,
                x5 = 150,
                x4 = 30,
                x3 = 7,
                x2 = 0,
            },
            new PayTableSymbolInfo() 
            {
                symbol = 9,
                x5 = 250,
                x4 = 50,
                x3 = 10,
                x2 = 0,
            },
            new PayTableSymbolInfo()
            {
                symbol = 10,
                x5 = 0,
                x4 = 0,
                x3 = 0,
                x2 = 0,
            },
            new PayTableSymbolInfo() 
            {
                symbol = 11,
                x5 = 0,
                x4 = 0,
                x3 = 0,
                x2 = 0,
            },
            new PayTableSymbolInfo()
            {
                symbol = 12,
                x5 = 0,
                x4 = 0,
                x3 = 0,
                x2 = 0,
            },
        };

        //bigwin倍数
        public List<WinMultiple> winLevelMultiple { get; set; } = new List<WinMultiple>()
        {
            new WinMultiple("BIG", 5), new WinMultiple("HUGE", 10), new WinMultiple("MASSIVE", 20),
        };

        public FreeGameConfig FreeGameConfig { get; } = new FreeGameConfig()
        {
            IsUseCommonFreeTimes = false, //是否使用公共的免费次数框
            IsHasFreeGame = true, //是否有免费奖
            FreeGameType = MakeFreeGameType.OnScatter, //触发免费奖方式
            IsScatterInLine = false, //Scatter图标是否依赖中奖线
            Make2FreeGameCount = new int[] { 3, 4, 5 }, //触发免费奖所需数量(Scatter图标/充能)
            FreeGameTime = new int[] { 8, 15, 20 }, //免费次数
        };

        public BonusGameConfig BonusGameConfig { get; } = new BonusGameConfig()
        {
            IsHasBonusGame = true, //是否有大奖
            BonusGameType = MakeBonusGameType.OnBonus, // 触发大奖方式
            IsBonusInLine = false, //Bonus图标是否依赖中奖线
            Make2BonusGameCount = 6, //触发大奖所需数量(Bonus图标)
        };
        //升级黑豹的图标数量
        static readonly Dictionary<int, int> _upPantherLv = new Dictionary<int, int>()
        {
            { 4, 5 },
            { 10, 6 },
            { 18, 7 },
            { 28, 8 }
        };

        /// <summary>免费局已收集豹头达到阈值后，可将这些动物图标替换为黑豹。</summary>
        public HashSet<int> GetFreePantherReplaceIds(int collectedCount)
        {
            var ids = new HashSet<int>();
            foreach (var kv in _upPantherLv)
            {
                if (collectedCount >= kv.Key)
                    ids.Add(kv.Value);
            }
            return ids;
        }

        /// <summary>行优先盘面：把已解锁的 5/6/7/8 原地换成黑豹。</summary>
        public void ApplyFreePantherUpgrade(int[] rowMajor, int colCount, int collectedCount)
        {
            if (rowMajor == null || rowMajor.Length == 0 || colCount <= 0)
                return;

            HashSet<int> replaceIds = GetFreePantherReplaceIds(collectedCount);
            if (replaceIds.Count == 0)
                return;

            int pantherId = symbolNumber[9];
            for (int i = 0; i < rowMajor.Length; i++)
            {
                if (replaceIds.Contains(rowMajor[i]))
                    rowMajor[i] = pantherId;
            }
        }

        /// <summary>列优先盘面：把已解锁的 5/6/7/8 原地换成黑豹（不改原始 Matrix 展示）。</summary>
        public void ApplyFreePantherUpgrade(List<List<int>> deckColRow, int collectedCount)
        {
            if (deckColRow == null || deckColRow.Count == 0)
                return;

            HashSet<int> replaceIds = GetFreePantherReplaceIds(collectedCount);
            if (replaceIds.Count == 0)
                return;

            int pantherId = symbolNumber[9];
            for (int c = 0; c < deckColRow.Count; c++)
            {
                List<int> col = deckColRow[c];
                if (col == null)
                    continue;
                for (int r = 0; r < col.Count; r++)
                {
                    if (replaceIds.Contains(col[r]))
                        col[r] = pantherId;
                }
            }
        }

        /// <summary>按当前收集档位，在行优先盘面上数变豹后的黑豹。不改原盘，也不拆字符串。</summary>
        public int CountPanthersOnMatrix(int[] rowMajor, int collectedCount)
        {
            if (rowMajor == null || rowMajor.Length == 0)
                return 0;

            HashSet<int> replaceIds = GetFreePantherReplaceIds(collectedCount);
            int pantherId = symbolNumber[9];
            int count = 0;
            for (int i = 0; i < rowMajor.Length; i++)
            {
                int id = rowMajor[i];
                if (id == pantherId || replaceIds.Contains(id))
                    count++;
            }

            return count;
        }

        /// <summary>按当前收集档位变豹后，统计盘面上的黑豹个数（本局应收数量）。</summary>
        public int CountPanthersAfterUpgrade(string strDeckRowCol, int collectedCount)
        {
            List<List<int>> deckColRow = SlotTool.GetDeckColRow03(strDeckRowCol);
            if (deckColRow == null || deckColRow.Count == 0)
                return 0;

            ApplyFreePantherUpgrade(deckColRow, collectedCount);
            int pantherId = symbolNumber[9];
            int count = 0;
            for (int c = 0; c < deckColRow.Count; c++)
            {
                List<int> col = deckColRow[c];
                if (col == null)
                    continue;
                for (int r = 0; r < col.Count; r++)
                {
                    if (col[r] == pantherId)
                        count++;
                }
            }

            return count;
        }
    }
}