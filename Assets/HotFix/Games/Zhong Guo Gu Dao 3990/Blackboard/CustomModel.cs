using FairyGUI;
using GameMaker;
using SlotMaker;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ZhongGuoGuDao_3990
{

    public class CustomModel : MonoSingleton<CustomModel>, ICustomModel
    {
        /// <summary> 图标宽 </summary>
        public float symbolWidth => 203;

        /// <summary> 图标高 </summary>
        public float symbolHeight => 201;

        /// <summary> 列 </summary>
        public int column => 5;

        /// <summary> 行 </summary>
        public int row => 3;


        public float reelMaxOffsetY
        {
            get => symbolHeight * row;
        }

        /// <summary> 说明页 </summary>
        public string[] payTable => new string[5]
        {
            "ui://ZhongGuoGuDao_3990/One",
            "ui://ZhongGuoGuDao_3990/Second",
            "ui://ZhongGuoGuDao_3990/Third",
            "ui://ZhongGuoGuDao_3990/Fourth",
            "ui://ZhongGuoGuDao_3990/Fivth",
        };


        /// <summary> 通过图标索引，获取图标真实编号 </summary>
        public List<int> symbolNumber => new List<int>() { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 };

        /// <summary> 所有图标个数 </summary>
        public int symbolCount => symbolNumber.Count;

        /// <summary> 资源根目录路径 </summary>
        //public string gameAssetsRootFolder = "Assets/GameRes/Games/PssOn00152 (1080x1920)";

        /// <summary> 预制体名称 - 图标中奖特效</summary>
        public Dictionary<string, string> symbolHitEffect => new Dictionary<string, string>
        {
            { "0", "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolHit/Symbol0.prefab"},
            { "1", "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolHit/Symbol1.prefab"},
            { "2", "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolHit/Symbol2.prefab"},
            { "3", "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolHit/Symbol3.prefab"},
            { "4", "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolHit/Symbol4.prefab"},
            { "5", "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolHit/Symbol5.prefab"},
            { "6", "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolHit/Symbol6.prefab"},
            { "7", "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolHit/Symbol7.prefab"},
            { "8", "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolHit/Symbol8.prefab"},
            { "9", "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolHit/Symbol9.prefab"},
            { "10", "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolHit/Symbol10.prefab"},
            { "11", "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolHit/Symbol11.prefab"},
        };

        /// <summary>
        /// 特殊图标
        /// </summary>
        /// <param name="index"></param>
        /// <remarks>
        /// * 中线时，播放的动画效果和普通的牌不一样。
        /// </remarks>
        /// <returns></returns>
        public List<int> specialHitSymbols => new List<int> { 0, 1, 2, 3, 4, 5, 6 };


        /// <summary> 免费游戏不同档位对应的倍率 </summary>
        public List<int[]> freeStageMult = new List<int[]>
        {
            new int[3] { 2, 3, 5},
            new int[3] { 3, 5, 8},
            new int[3] { 5, 8, 10},
            new int[3] { 8, 10, 15},
            new int[3] { 10, 15, 25},
        };


        /// <summary> 特效图标 - 预制体名称</summary>
        /// <remarks>
        /// * 特效图标，滚轮停止时，会播放动画特效的图标。
        /// </remarks>
        public Dictionary<string, string> symbolAppearEffect => new Dictionary<string, string>
        {
            
        };

        /// <summary> 预制体名称 - 图标中奖特效</summary>
        public Dictionary<string, string> symbolExpectationEffect => new Dictionary<string, string>
        {
            
        };

        /// <summary> 预制体名称 - 边框特效</summary>
        public string borderEffect => "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/Border/AnchorBorder.prefab";

        /// <summary> 图片 - 默认图标</summary>
        public Dictionary<string, string> symbolIcon => new Dictionary<string, string>
        {
            { "0", "ui://ZhongGuoGuDao_3990/ng_sym_j"},
            { "1", "ui://ZhongGuoGuDao_3990/ng_sym_q"},
            { "2", "ui://ZhongGuoGuDao_3990/ng_sym_k"},
            { "3", "ui://ZhongGuoGuDao_3990/ng_sym_a"},
            { "4", "ui://ZhongGuoGuDao_3990/ng_sym_hua"},
            { "5", "ui://ZhongGuoGuDao_3990/ng_sym_yt"},
            { "6", "ui://ZhongGuoGuDao_3990/ng_sym_sz"},
            { "7", "ui://ZhongGuoGuDao_3990/ng_sym_fz"},
            { "8", "ui://ZhongGuoGuDao_3990/ng_sym_nd"},
            { "9", "ui://ZhongGuoGuDao_3990/ng_sym_wild"},
            { "10", "ui://ZhongGuoGuDao_3990/ng_sym_scatter"},
            { "11", "ui://ZhongGuoGuDao_3990/ng_sym_jb"},
            { "12", "ui://ZhongGuoGuDao_3990/ng_sym_mini"},
            { "13", "ui://ZhongGuoGuDao_3990/ng_sym_minor"},
            { "14", "ui://ZhongGuoGuDao_3990/ng_sym_major"},
        };

        #region 赔付线与赔付表
        public List<PayTableSymbolInfo> payTableSymbolWin
        {
            get => m_PayTableSymbolWin;
            set => m_PayTableSymbolWin = value;
        }
        public List<PayTableSymbolInfo> m_PayTableSymbolWin = new List<PayTableSymbolInfo>()
        {
            new PayTableSymbolInfo(){ symbol = 0,x3 = 2,x4 = 5,x5 = 20,},
            new PayTableSymbolInfo(){ symbol = 1,x3 = 3,x4 = 10,x5 = 40,},
            new PayTableSymbolInfo(){ symbol = 2,x3 = 5,x4 = 15,x5 = 60,},
            new PayTableSymbolInfo(){ symbol = 3,x3 = 7,x4 = 20,x5 = 100,},
            new PayTableSymbolInfo(){ symbol = 4,x3 = 10,x4 = 30,x5 = 160,},
            new PayTableSymbolInfo(){ symbol = 5,x3 = 15,x4 = 40,x5 = 200,},
            new PayTableSymbolInfo(){ symbol = 6,x3 = 20,x4 = 80,x5 = 400,},
            new PayTableSymbolInfo(){ symbol = 7,x3 = 30,x4 = 60,x5 = 600,},
            new PayTableSymbolInfo(){ symbol = 8,x3 = 50,x4 = 200,x5 = 1000,},
            new PayTableSymbolInfo(){ symbol = 9,x3 = 0,x4 = 0,x5 = 0,}, //WILD
            new PayTableSymbolInfo(){ symbol = 10,x3 = 0,x4 = 0,x5 = 0,},//SCATTER
            new PayTableSymbolInfo(){ symbol = 11,x3 = 0,x4 = 0,x5 = 0,},//Bonus
            new PayTableSymbolInfo(){ symbol = 12,x3 = 0,x4 = 0,x5 = 0,},//Mini
            new PayTableSymbolInfo(){ symbol = 13,x3 = 0,x4 = 0,x5 = 0,},//Minor
            new PayTableSymbolInfo(){ symbol = 14,x3 = 0,x4 = 0,x5 = 0,},//Major
        };

        public List<List<int>> payLines
        {
            get => m_payLines;
            set => m_payLines = value;
        }
        List<List<int>> m_payLines = new List<List<int>>()
        {
            new List<int> { 0, 0, 0, 0, 0 },
            new List<int> { 1, 1, 1, 1, 1 },
            new List<int> { 2, 2, 2, 2, 2 },
            new List<int> { 0, 1, 2, 1, 0 },
            new List<int> { 2, 1, 0, 1, 2 },
            new List<int> { 1, 0, 1, 2, 1 },
            new List<int> { 1, 2, 1, 0, 1 },
            new List<int> { 0, 1, 1, 1, 2 },
            new List<int> { 2, 1, 1, 1, 0 },
            new List<int> { 1, 0, 2, 0, 1 },
            new List<int> { 0, 1, 0, 1, 2 },
            new List<int> { 1, 1, 1, 1, 2 },
            new List<int> { 1, 1, 1, 2, 2 },
            new List<int> { 0, 0, 1, 1, 1 },
            new List<int> { 2, 2, 1, 1, 1 },
            new List<int> { 0, 0, 0, 1, 1 },
            new List<int> { 1, 1, 0, 0, 0 },
            new List<int> { 2, 2, 2, 1, 1 },
            new List<int> { 1, 1, 2, 2, 2 },
            new List<int> { 0, 1, 1, 1, 2 },
            new List<int> { 0, 0, 1, 0, 0 },
            new List<int> { 1, 0, 0, 0, 0 },
            new List<int> { 2, 0, 0, 0, 0 },
            new List<int> { 0, 0, 0, 0, 1 },
            new List<int> { 0, 0, 0, 0, 2 },
            new List<int> { 2, 2, 0, 0, 0 },
            new List<int> { 0, 0, 2, 2, 2 },
            new List<int> { 1, 1, 0, 1, 1 },
            new List<int> { 1, 1, 2, 1, 1 },
            new List<int> { 2, 2, 1, 2, 2 },
            new List<int> { 1, 0, 1, 0, 1 },
            new List<int> { 1, 2, 1, 2, 1 },
            new List<int> { 0, 1, 0, 2, 0 },
            new List<int> { 2, 1, 2, 0, 2 },
            new List<int> { 1, 0, 2, 2, 1 },
            new List<int> { 0, 0, 1, 2, 2 },
            new List<int> { 1, 1, 0, 0, 2 },
            new List<int> { 2, 2, 1, 0, 0 },
            new List<int> { 1, 0, 0, 2, 2 },
            new List<int> { 2, 2, 0, 0, 1 },
            new List<int> { 0, 1, 1, 1, 0 },
            new List<int> { 1, 0, 1, 1, 2 },
            new List<int> { 1, 1, 0, 1, 2 },
            new List<int> { 1, 1, 2, 1, 0 },
            new List<int> { 1, 1, 2, 0, 1 },
            new List<int> { 0, 0, 1, 2, 1 },
            new List<int> { 1, 2, 1, 0, 0 },
            new List<int> { 2, 2, 1, 0, 1 },
            new List<int> { 1, 0, 1, 2, 2 },
            new List<int> { 2, 1, 0, 1, 1 }
        };

        public List<WinMultiple> winLevelMultiple
        {
            get => _winMultipleList;
            set => _winMultipleList = value;
        }
        List<WinMultiple> _winMultipleList = new List<WinMultiple>()
        {
            new WinMultiple("BIG", 5),
            new WinMultiple("HUGE", 10),
            new WinMultiple("MASSIVE", 20),
        };

        #endregion

        public FreeGameConfig freeGameConfig
        {
            get => _freeGameConfig;
        }

        public FreeGameConfig _freeGameConfig = new FreeGameConfig()
        {
            IsUseCommonFreeTimes = false,                          //是否使用公共的免费次数框
            IsHasFreeGame = true,                                  //是否有免费奖
            FreeGameType = MakeFreeGameType.OnScatter,             //触发免费奖方式
            IsScatterInLine = false,                               //Scatter图标是否依赖中奖线
            Make2FreeGameCount = new int[] { 3, 4, 5 },            //触发免费奖所需数量(Scatter图标/充能)
            FreeGameTime = new int[] { 20, 15, 10, 7, 5 },                  //免费次数
        };

        public BonusGameConfig bonusGameconfig
        {
            get => _bonusGameconfig;

        }

        public BonusGameConfig _bonusGameconfig = new BonusGameConfig()
        {
            IsHasBonusGame = true,                                 //是否有大奖
            BonusGameType = MakeBonusGameType.OnBonus,            // 触发大奖方式
            IsBonusInLine = false,                                  //Bonus图标是否依赖中奖线
            Make2BonusGameCount = 3,                               //触发大奖所需数量(Bonus图标)
        };


        /// <summary> 大奖滚轮 Bonus Spine（FguiPool AnchorRoot + Wrapper） </summary>
        public string symbolRewardBonusEffect =>
            "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolSmallGame/SymbolBonus.prefab";



        /// <summary> 彩金滚轮 GoldCoin Spine（MAJOR / MINOR / MINI 分预制体） </summary>
        public string symbolRewardJpMiniEffect =>
            "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolSmallGame/SymbolMini.prefab";
        public string symbolRewardJpMinorEffect =>
            "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolSmallGame/SymbolMinor.prefab";
        public string symbolRewardJpMajorEffect =>
            "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/Symbols/SymbolSmallGame/SymbolMajor.prefab";



        /// <summary>大奖收集光效。</summary>
        public string glowSgEffect =>
            "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PopupJackpot/Effect_sg_glow.prefab";



        /// <summary>大奖收集拖尾。</summary>
        public string trailEffect =>
            "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PopupJackpot/CollectEffect.prefab";



        public string GetJackpotPrefab(int jpType)
        {
            if (jpType == 1) return symbolRewardJpMinorEffect;
            if (jpType == 2) return symbolRewardJpMiniEffect;
            return symbolRewardJpMajorEffect;
        }

    }
}