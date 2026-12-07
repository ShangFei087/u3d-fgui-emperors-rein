using GameMaker;
using SlotMaker;
using System.Collections.Generic;

namespace CaiShenFaFaFa_3992
{
    public class CustomModel : MonoSingleton<CustomModel>, ICustomModel
    {
        public int row => 3;
        public int column => 5;
        public float symbolWidth => 203;
        public float symbolHeight => 203;
        public int symbolCount => symbolNumber.Count;
        public float reelMaxOffsetY => symbolHeight * row;

        public List<int> specialHitSymbols => new List<int>() { };
        public Dictionary<string, string> symbolAppearEffect => new Dictionary<string, string>() { };
        public Dictionary<string, string> symbolExpectationEffect => new Dictionary<string, string>() { };
        public string borderEffect => "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/Border/JackpotFrame.prefab";

        public string BonusGameCoinSpine => "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/BonusGame/CoinSpine.prefab";
        public string BonusGameMiniSpine => "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/BonusGame/MiniSpine.prefab";
        public string BonusGameMinorSpine => "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/BonusGame/MinorSpine.prefab";
        public string BonusGameMajorSpine => "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/BonusGame/MajorSpine.prefab";

        public string GetJackpotPrefab(int jpType)
        {
            return jpType switch
            {
                1 => BonusGameMinorSpine,
                2 => BonusGameMiniSpine,
                _ => BonusGameMajorSpine
            };
        }

        public string[] payTable => new[] { "ui://CaiShenFaFaFa/payTable1", "ui://CaiShenFaFaFa/payTable2", "ui://CaiShenFaFaFa/payTable3", "ui://CaiShenFaFaFa/payTable4", "ui://CaiShenFaFaFa/payTable5" };

        public List<int> symbolNumber => new List<int>() { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, };

        public Dictionary<string, string> symbolHitEffect => new Dictionary<string, string>()
        {
            { "0", "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/SymbolAppear/ng_sym01_bp.prefab" },
            { "1", "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/SymbolAppear/ng_sym02_hb.prefab" },
            { "2", "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/SymbolAppear/ng_sym03_gu.prefab" },
            { "3", "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/SymbolAppear/ng_sym04_yp.prefab" },
            { "4", "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/SymbolAppear/ng_sym05_nan.prefab" },
            { "5", "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/SymbolAppear/ng_sym06_nv.prefab" },
            { "6", "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/SymbolAppear/ng_sym07_lu.prefab" },
            { "7", "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/SymbolAppear/ng_sym08_cs.prefab" },
            { "8", "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/SymbolAppear/ng_sym09_yin.prefab" },
            { "9", "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/SymbolAppear/ng_sym10_jin.prefab" }, // 免费游戏中拓展的Wild图标
            { "10", "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/SymbolAppear/ng_sym11_scatter.prefab" },
            { "11", "Assets/GameRes/Games/Cai Shen Fa Fa Fa 3992/Prefabs/Symbols/SymbolAppear/ng_sym12_bonus.prefab" },
        };

        public Dictionary<string, string> symbolIcon => new Dictionary<string, string>()
        {
            { "0", "ui://CaiShenFaFaFa/ng_sym01_bp" },
            { "1", "ui://CaiShenFaFaFa/ng_sym02_hb" },
            { "2", "ui://CaiShenFaFaFa/ng_sym03_gu" },
            { "3", "ui://CaiShenFaFaFa/ng_sym04_yp" },
            { "4", "ui://CaiShenFaFaFa/ng_sym05_nan" },
            { "5", "ui://CaiShenFaFaFa/ng_sym06_nv" },
            { "6", "ui://CaiShenFaFaFa/ng_sym07_lu" },
            { "7", "ui://CaiShenFaFaFa/ng_sym08_cs" },
            { "8", "ui://CaiShenFaFaFa/ng_sym09_yin" }, // 普通游戏 Wild
            { "9", "ui://CaiShenFaFaFa/ng_sym10_jin" }, // 免费游戏 Wild
            { "10", "ui://CaiShenFaFaFa/ng_sym11_scatter" },
            { "11", "ui://CaiShenFaFaFa/ng_sym12_bonus" },
        };

        public List<List<int>> payLines { get; set; } = new List<List<int>>()
        {
            new List<int>() // 0
            {
                0, 0, 0, 0, 0
            },
            new List<int>() // 1
            {
                1, 1, 1, 1, 1
            },
            new List<int>() // 2
            {
                2, 2, 2, 2, 2
            },
            new List<int>() // 3
            {
                0, 1, 2, 1, 0
            },
            new List<int>() // 4
            {
                2, 1, 0, 1, 2
            },
            new List<int>() // 5
            {
                0, 0, 1, 0, 0
            },
            new List<int>() // 6
            {
                2, 2, 1, 2, 2
            },
            new List<int>() // 7
            {
                1, 0, 0, 0, 1
            },
            new List<int>() // 8
            {
                1, 2, 2, 2, 1
            },
        };

        public List<WinMultiple> winLevelMultiple { get; set; } = new List<WinMultiple>() { new WinMultiple("BIG", 5), new WinMultiple("HUGE", 10), new WinMultiple("MASSIVE", 20), };

        public List<PayTableSymbolInfo> payTableSymbolWin { get; set; } = new List<PayTableSymbolInfo>()
        {
            new PayTableSymbolInfo() // 炮仗
            {
                symbol = 0, x5 = 20, x4 = 5, x3 = 2,
            },
            new PayTableSymbolInfo() // 红包
            {
                symbol = 1, x5 = 40, x4 = 10, x3 = 3,
            },
            new PayTableSymbolInfo() // 鼓
            {
                symbol = 2, x5 = 60, x4 = 15, x3 = 5,
            },
            new PayTableSymbolInfo() // 玉佩
            {
                symbol = 3, x5 = 100, x4 = 20, x3 = 7,
            },
            new PayTableSymbolInfo() // 男孩
            {
                symbol = 4, x5 = 160, x4 = 30, x3 = 10,
            },
            new PayTableSymbolInfo() // 女孩
            {
                symbol = 5, x5 = 200, x4 = 40, x3 = 15,
            },
            new PayTableSymbolInfo() // 禄星
            {
                symbol = 6, x5 = 400, x4 = 80, x3 = 20,
            },
            new PayTableSymbolInfo() // 财神
            {
                symbol = 7, x5 = 1000, x4 = 200, x3 = 50,
            },
            new PayTableSymbolInfo() // wild
            {
                symbol = 8, x5 = 0, x4 = 0, x3 = 0,
            },
            new PayTableSymbolInfo() // wild
            {
                symbol = 9, x5 = 0, x4 = 0, x3 = 0,
            },
            new PayTableSymbolInfo() // Scatter
            {
                symbol = 10, x5 = 0, x4 = 0, x3 = 0,
            },
            // new PayTableSymbolInfo() // Bonus
            // {
            //     symbol = 11, x5 = 0, x4 = 0, x3 = 0,
            // },
        };

        public FreeGameConfig FreeGameConfig { get; } = new FreeGameConfig()
        {
            IsUseCommonFreeTimes = false, //是否使用公共的免费次数框
            IsHasFreeGame = true, //是否有免费奖
            FreeGameType = MakeFreeGameType.OnScatter, //触发免费奖方式
            IsScatterInLine = false, //Scatter图标是否依赖中奖线
            Make2FreeGameCount = new int[] { 3, 4, 5 }, //触发免费奖所需数量(Scatter图标/充能)
            FreeGameTime = new int[] { 5, 10, 20 }, //免费次数
        };

        public CustomBonusGameConfig BonusGameConfig { get; } = new CustomBonusGameConfig()
        {
            IsHasBonusGame = true, //是否有大奖
            BonusGameType = MakeBonusGameType.OnBonus, // 触发大奖方式
            IsBonusInLine = false, //Bonus图标是否依赖中奖线
            BonusGameDic = new Dictionary<int, int>() { { 3, 6 }, { 4, 8 }, { 5, 10 } }, //大奖游戏次数字典
        };
    }

    public class CustomBonusGameConfig : BonusGameConfig
    {
        /// <summary> Bonus游戏次数字典 </summary>
        public Dictionary<int, int> BonusGameDic { get; set; } = new Dictionary<int, int>();
    }
}