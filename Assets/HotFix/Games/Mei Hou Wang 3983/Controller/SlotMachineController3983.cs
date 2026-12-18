using FairyGUI;
using GameMaker;
using PusherEmperorsRein;
using SlotMaker;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using _spinWEMD = SlotMaker.SpinWinEffectSettingModel;

namespace MeiHouWang_3983
{
    public class SlotMachineController3983 : SlotMachineBaseController
    {
        static readonly string[] LongWildPrefabs =
        {
            "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/LongWild/FirstRowWild.prefab",
            "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/LongWild/SceondRowWild.prefab",
            "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/Symbols/LongWild/ThirdRowWild.prefab",
        };
        static readonly string[] LongWildStartAnims = { "start2", "start1", "start3" };
        static readonly string[] LongWildWinAnims = { "win2", "win1", "win3" };

        const int ExpectCount = 2;
        const int ExpectExtraTurns = 15;

        readonly Dictionary<int, int> _longWildRowByColumn = new Dictionary<int, int>();
        readonly Dictionary<int, GComponent> _longWildEffectByColumn = new Dictionary<int, GComponent>();
        readonly List<int> _scatterCols = new List<int>();
        readonly List<int> _bonusCols = new List<int>();

        public void Init(GComponent gSlotCover, GComponent gPayLines, GComponent gReels, GComponent gExpectation,
            FguiPoolHelper fGuiPoolHelper, FguiGObjectPoolHelper gObjectPoolHelper)
        {
            base.Init(CustomModel.Instance, gSlotCover, gPayLines, gReels, fGuiPoolHelper, gObjectPoolHelper);
            goExpectation = gExpectation;

            column = CustomModel.Instance.column;
            row = CustomModel.Instance.row;
            bufferTop = 2;

            if (reels == null || reels.Count != column)
            {
                reels = new List<ReelBase>(column);
                for (int i = 0; i < column; i++)
                {
                    GameObject reelObject = new GameObject("Reel" + i);
                    reelObject.transform.SetParent(transform, false);
                    Reel3983 reel = reelObject.AddComponent<Reel3983>();
                    reel.reelIndex = i;
                    reels.Add(reel);
                }
            }

            for (int i = 0; i < column; i++)
            {
                Reel3983 reel = (Reel3983)reels[i];
                reel.reelIndex = i;
                reel.Init(CustomModel.Instance, gReels.GetChildAt(i).asCom, gExpectation);
                reel.fguiPoolHelper = fguiPoolHelper;
            }

            ShowSymbolAppearEffectAfterReelStop(true);
        }

        public void ClearLongWildColumns()
        {
            _longWildRowByColumn.Clear();
            _longWildEffectByColumn.Clear();
        }

        /// <summary>中奖线期间留下长 Wild，落地动画收回。下一局 SkipWinLine(true) 再收长 Wild。</summary>
        public override void SkipWinLine(bool isIncludeTag)
        {
            List<SymbolBase> excludeSymbol = isIncludeTag
                ? new List<SymbolBase>()
                : GetHasEffectSymbols(new string[] { "symbol_longwild#" });

            foreach (ReelBase reel in reels)
            {
                foreach (SymbolBase sb in reel.symbolList)
                {
                    if (excludeSymbol.Contains(sb))
                        continue;

                    sb.StopSymbolEffectBiggerTwinkle();
                    sb.HideBaseSymbolIcon(false);
                }
            }

            if (isIncludeTag)
                FguiSortingOrderManager.Instance.ReturnAllSortingOrder();
            else
                FguiSortingOrderManager.Instance.ReturnAllSortingOrder(false, LongWildSymbols());

            string[] exclude = isIncludeTag ? new string[] { } : new string[] { "symbol_longwild#" };
            foreach (ReelBase reel in reels)
                fguiPoolHelper.ReturnAllToPool(reel.goSymbols, exclude);

            fguiGObjectPoolHelper.ReturnAllToPool(goReels, new string[] { });

            GObject[] payLines = goPayLines.asCom.GetChildren();
            foreach (GObject line in payLines)
                line.visible = false;

            EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_WIN_EVENT,
                new EventData(SlotMachineEvent.SkipWinLine));
        }

        /// <summary>免费局停轮后，按 Wild 所在行播放整列长 Wild。第一列不出现 Wild。返回是否播过。</summary>
        public bool PlayLongWild()
        {
            _longWildRowByColumn.Clear();
            _longWildEffectByColumn.Clear();
            for (int col = 1; col < column; col++)
            {
                int wildRow = -1;
                SymbolBase wild = null;
                for (int rowIndex = 0; rowIndex < row; rowIndex++)
                {
                    SymbolBase symbol = GetVisibleSymbolFromDeck(col, rowIndex);
                    if (symbol != null && symbol.number == CustomModel.SymbolWild)
                    {
                        wildRow = rowIndex;
                        wild = symbol;
                        break;
                    }
                }

                if (wild == null || wildRow < 0 || wildRow >= LongWildPrefabs.Length)
                    continue;

                GObject pooled = fguiPoolHelper.GetObject(TagPoolObject.SymbolTrigger, LongWildPrefabs[wildRow]);
                if (pooled == null)
                    continue;

                wild.AddSymbolEffect(pooled.asCom, true);
                PlayLongWildAnim(pooled.asCom, LongWildStartAnims[wildRow]);
                wild.HideBaseSymbolIcon(true);
                FguiSortingOrderManager.Instance.ChangeSortingOrder(wild.goOwnerSymbol, goExpectation);
                _longWildRowByColumn[col] = wildRow;
                _longWildEffectByColumn[col] = pooled.asCom;

                for (int rowIndex = 0; rowIndex < row; rowIndex++)
                {
                    if (rowIndex == wildRow)
                        continue;
                    GetVisibleSymbolFromDeck(col, rowIndex)?.HideBaseSymbolIcon(true);
                }
            }

            return _longWildRowByColumn.Count > 0;
        }

        void PlayLongWildAnim(GComponent effect, string animName)
        {
            if (effect == null || string.IsNullOrEmpty(animName))
                return;
            GameObject target = GameCommon.FguiUtils.GetWrapperTarget(effect);
            if (target == null)
                return;
            Animator animator = target.GetComponentInChildren<Animator>(true);
            if (animator == null || !animator.HasState(0, Animator.StringToHash(animName)))
                return;
            animator.Play(animName, -1, 0f);
            animator.Update(0f);
        }

        void PlayLongWildWins(SymbolWin symbolWin)
        {
            if (symbolWin?.cells == null)
                return;
            var played = new HashSet<int>();
            foreach (Cell cel in symbolWin.cells)
            {
                if (!played.Add(cel.column))
                    continue;
                PlayLongWildWin(cel.column);
            }
        }

        void PlayLongWildWin(int column)
        {
            if (!_longWildRowByColumn.TryGetValue(column, out int row))
                return;
            if (row < 0 || row >= LongWildWinAnims.Length)
                return;
            if (!_longWildEffectByColumn.TryGetValue(column, out GComponent effect))
                return;
            PlayLongWildAnim(effect, LongWildWinAnims[row]);
        }

        List<GObject> LongWildSymbols()
        {
            var symbols = new List<GObject>();
            foreach (KeyValuePair<int, int> pair in _longWildRowByColumn)
            {
                SymbolBase wild = GetVisibleSymbolFromDeck(pair.Key, pair.Value);
                if (wild?.goOwnerSymbol != null)
                    symbols.Add(wild.goOwnerSymbol);
            }

            return symbols;
        }

        /// <summary>长 Wild 的 start 播完后，把被盖住的格子换成 Wild。预制体留到下一局再收。</summary>
        public void FinishLongWild()
        {
            if (_longWildRowByColumn.Count == 0)
                return;

            foreach (KeyValuePair<int, int> pair in _longWildRowByColumn)
            {
                for (int rowIndex = 0; rowIndex < row; rowIndex++)
                {
                    if (rowIndex == pair.Value)
                        continue;
                    GetVisibleSymbolFromDeck(pair.Key, rowIndex)?.SetSymbolImage(CustomModel.SymbolWild);
                }
            }
        }

        /// <summary>长 Wild 盖住的列不播线奖，其余格子照常播图标中奖。</summary>
        public override IEnumerator ShowSymbolWinBySetting(SymbolWin symbolWin, bool isUseMySelfSymbolNumber, SpinWinEvent eventType)
        {
            SkipWinLine(false);
            if (isStopImmediately && _spinWEMD.Instance.isSkipAtStopImmediately)
                yield break;

            PlayLongWildWins(symbolWin);
            SetSlotCover(_spinWEMD.Instance.isShowCover);

            foreach (Cell cel in symbolWin.cells)
            {
                SymbolBase symbol = GetVisibleSymbolFromDeck(cel.column, cel.row);
                if (symbol == null)
                    continue;

                if (_longWildRowByColumn.ContainsKey(cel.column))
                    continue;

                int symbolNumber = isUseMySelfSymbolNumber ? symbol.number : symbolWin.symbolNumber;
                string symbolName = CustomModel.Instance.symbolHitEffect[$"{symbolNumber}"];
                GObject goSymbolHit = fguiPoolHelper.GetObject(TagPoolObject.SymbolHit, symbolName);
                if (goSymbolHit != null)
                    symbol.AddSymbolEffect(goSymbolHit.asCom, isSymbolAnim);

                FguiSortingOrderManager.Instance.ChangeSortingOrder(symbol.goOwnerSymbol, goExpectation);
                if (_spinWEMD.Instance.isFrame)
                {
                    GObject border = fguiPoolHelper.GetObject(TagPoolObject.SymbolBorder, CustomModel.Instance.borderEffect);
                    if (border != null)
                        symbol.AddBorderEffect(border.asCom);
                }

                if (_spinWEMD.Instance.isTwinkle)
                    symbol.ShowTwinkleEffect();
                else if (_spinWEMD.Instance.isBigger)
                    symbol.ShowBiggerEffect();
            }

            if (_spinWEMD.Instance.isShowLine)
            {
                if (symbolWin is TotalSymbolWin totalSymbolWin)
                {
                    foreach (int payLineNumber in totalSymbolWin.lineNumbers)
                    {
                        int lineIndex = GetPayLineIndex(payLineNumber);
                        if (lineIndex >= 0 && lineIndex < goPayLines.numChildren)
                            goPayLines.GetChildAt(lineIndex).visible = true;
                    }
                }
                else
                {
                    int lineIndex = GetPayLineIndex(symbolWin.lineNumber);
                    if (lineIndex >= 0 && lineIndex < goPayLines.numChildren)
                        goPayLines.GetChildAt(lineIndex).visible = true;
                }
            }

            if (eventType == SpinWinEvent.TotalWinLine)
            {
                EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_WIN_EVENT,
                    new EventData<SymbolWin>(SlotMachineEvent.TotalWinLine, symbolWin));
            }
            else if (eventType == SpinWinEvent.SingleWinLine)
            {
                EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_WIN_EVENT,
                    new EventData<SymbolWin>(SlotMachineEvent.SingleWinLine, symbolWin));
            }

            yield return SlotWaitForSeconds(_spinWEMD.Instance.timeS);
        }

        /// <summary>Scatter / Bonus 中奖时补上普通中奖框。</summary>
        public override void ShowSymbolEffect(TagPoolObject tp, List<SymbolBase> symbols, bool isAmin, int symbolNumber, bool isUseMySelfSymbolNumber)
        {
            base.ShowSymbolEffect(tp, symbols, isAmin, symbolNumber, isUseMySelfSymbolNumber);
            if (tp != TagPoolObject.SymbolHit || fguiPoolHelper == null)
                return;

            foreach (SymbolBase symbol in symbols)
            {
                if (symbol == null)
                    continue;
                int number = isUseMySelfSymbolNumber ? symbol.number : symbolNumber;
                if (number != CustomModel.SymbolScatter && number != CustomModel.SymbolBonus)
                    continue;
                GObject border = fguiPoolHelper.GetObject(TagPoolObject.SymbolBorder, CustomModel.Instance.borderEffect);
                if (border != null)
                    symbol.AddBorderEffect(border.asCom);
            }
        }

        /// <summary>列停下后，给该列的 Scatter / Bonus 播落地动画。</summary>
        public override void ShowReelSymbolAppearEffect(int colIndex)
        {
            if (fguiPoolHelper == null || colIndex < 0 || colIndex >= column)
                return;

            Dictionary<string, string> appear = CustomModel.Instance.symbolAppearEffect;
            for (int rowIndex = 0; rowIndex < row; rowIndex++)
            {
                SymbolBase symbol = GetVisibleSymbolFromDeck(colIndex, rowIndex);
                if (symbol == null)
                    continue;
                if (!appear.TryGetValue(symbol.number.ToString(), out string path))
                    continue;
                GObject effect = fguiPoolHelper.GetObject(TagPoolObject.SymbolAppear, path);
                if (effect == null)
                    continue;
                symbol.AddSymbolEffect(effect.asCom);
                FguiSortingOrderManager.Instance.ChangeSortingOrder(symbol.goOwnerSymbol, goExpectation);
            }
        }

        public override IEnumerator TurnReelsNormal(string strDeckRowCol = "1,1,1,1,1#2,2,6,2,2#3,3,3,3,3", System.Action finishCallback = null)
        {
            CollectExpectColumns(strDeckRowCol);
            yield return base.TurnReelsNormal(strDeckRowCol, finishCallback);
        }

        protected override IEnumerator StartTurnReels()
        {
            int reelsCount = column;
            bool isNext = false;
            for (int reelIdx = 0; reelIdx < column; reelIdx++)
            {
                if (ReelSettingModel.Instance.GetTimeTurnStartDelay(reelIdx) > 0)
                    yield return new WaitForSeconds(ReelSettingModel.Instance.GetTimeTurnStartDelay(reelIdx));

                int index = reelIdx;
                int extraTurns = 0;
                int extraGap = 0;
                bool expect = false;
                bool scatterExpect = _scatterCols.Count >= ExpectCount && reelIdx >= _scatterCols[ExpectCount - 1];
                bool bonusExpect = _bonusCols.Count >= ExpectCount && reelIdx >= _bonusCols[ExpectCount - 1];
                if (scatterExpect || bonusExpect)
                {
                    extraTurns = ExpectExtraTurns;
                    expect = true;
                    extraGap = scatterExpect
                        ? reelIdx - _scatterCols[ExpectCount - 1]
                        : reelIdx - _bonusCols[ExpectCount - 1];
                }

                reels[reelIdx].StartTurn(
                    ReelSettingModel.Instance.GetNumReelTurn(reelIdx)
                    + reelIdx * ReelSettingModel.Instance.GetNumReelTurnGap(reelIdx)
                    + extraTurns * extraGap,
                    () =>
                    {
                        if (expect)
                        {
                            EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT,
                                new EventData<int>(SlotMachineEvent.PrepareStoppedReel, index + 1));
                        }

                        if (isSymbolAppearEffectWhenReelStop)
                            ShowReelSymbolAppearEffect(index);

                        if (--reelsCount <= 0)
                            isNext = true;
                    });
            }

            yield return new WaitUntil(() => isNext);
            foreach (ReelBase reel in reels)
                reel.SetReelState(ReelState.Idle);
            EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_SLOT_EVENT,
                new EventData(SlotMachineEvent.StoppedSlotMachine));
        }

        void CollectExpectColumns(string strDeckRowCol)
        {
            _scatterCols.Clear();
            _bonusCols.Clear();
            int[] deck = SlotTool.GetDeckColRow(strDeckRowCol).ToArray();
            List<List<int>> columns = SlotTool.GetDeckColRow(deck, column, row);
            for (int col = 0; col < columns.Count; col++)
            {
                for (int i = 0; i < columns[col].Count; i++)
                {
                    int symbol = columns[col][i];
                    if (symbol == CustomModel.SymbolScatter)
                        _scatterCols.Add(col);
                    else if (symbol == CustomModel.SymbolBonus)
                        _bonusCols.Add(col);
                }
            }
        }
    }
}
