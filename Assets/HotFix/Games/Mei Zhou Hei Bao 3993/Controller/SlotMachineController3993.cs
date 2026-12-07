using FairyGUI;
using GameMaker;
using SlotMaker;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using _spinWEMD = SlotMaker.SpinWinEffectSettingModel;
using _reelSetMD = SlotMaker.ReelSettingModel;
using PusherEmperorsRein;

namespace MeiZhouHeiBao_3993
{

    public class SlotMachineController3993 : SlotMachineBaseController
    {
        /// <summary>
        /// 初始化UI对象池
        /// </summary>
        /// <param name="gSlotCover"></param>
        /// <param name="gPayLines"></param>
        /// <param name="gReels"></param>
        /// <param name="gExpectation"></param>
        /// <param name="fGuiPoolHelper"></param>
        /// <param name="gObjectPoolHelper"></param>
        public void Init(GComponent gSlotCover, GComponent gPayLines, GComponent gReels, GComponent gExpectation,FguiPoolHelper fGuiPoolHelper, FguiGObjectPoolHelper gObjectPoolHelper)
        {
            base.Init(CustomModel.Instance, gSlotCover, gPayLines, gReels, fGuiPoolHelper, gObjectPoolHelper);
            goExpectation = gExpectation;

            this.column = CustomModel.Instance.column;
            this.row = CustomModel.Instance.row;
            _columnSymbols = new List<int>[this.column];
            for (int i = 0; i < this.column; i++)
                _columnSymbols[i] = new List<int>(this.row);

            Transform tfmReels = transform.Find("Reels");
            reels = new List<ReelBase>();
            for (int i = 0; i < this.column; i++)
            {
                Reel01 reel = tfmReels.GetChild(i).GetComponent<Reel01>();
                reel.reelIndex = i;
                reels.Add(reel);

                reel.Init(CustomModel.Instance, goReels.GetChildAt(i).asCom, gExpectation);
                reel.fguiPoolHelper = this.fguiPoolHelper;
                ReplaceSymbolsWith3993(reel);
            }

            bufferTop = 2; // 滚轴上方有几个图标
        }

        public override IEnumerator ShowWinListAwayDuringIdle(List<SymbolWin> winList)
        {
            isIdleEffect = true;
      
            while (winList.Count > 0 && isIdleEffect) //while (idx < winList.Count)
            {
                yield return ShowWinListBySetting(winList);
            }
        }

        public override IEnumerator ShowWinListBySetting(List<SymbolWin> winList)
        {
            // 立马停止时，不播放赢分环节？
            if (isStopImmediately && _spinWEMD.Instance.isSkipAtStopImmediately)
                yield break;

            if (_spinWEMD.Instance.isTotalWin)
            {
                yield return ShowSymbolWinBySetting(GetTotalSymbolWin(winList), true, SpinWinEvent.TotalWinLine);
            }
            else
            {
                int idx = 0;
                while (idx < winList.Count)
                {
                    if (!isIdleEffect) break;

                    yield return ShowSymbolWinBySetting(winList[idx], true, SpinWinEvent.SingleWinLine);

                    ++idx;
                    if (isStopImmediately && _spinWEMD.Instance.isSkipAtStopImmediately)
                        break;
                }
            }

            //关闭遮罩
            CloseSlotCover();
            //停止特效显示
            SkipWinLine(false);
        }

        public override IEnumerator ShowSymbolWinBySetting(SymbolWin symbolWin, bool isUseMySelfSymbolNumber,SpinWinEvent eventType)
        {
            //停止特效显示
            SkipWinLine(true);

            // 立马停止时，不播放赢分环节？
            if (isStopImmediately && _spinWEMD.Instance.isSkipAtStopImmediately)
                yield break;

            //显示遮罩
            SetSlotCover(_spinWEMD.Instance.isShowCover);

            foreach (Cell cel in symbolWin.cells)
            {
                SymbolBase symbol = GetVisibleSymbolFromDeck(cel.column, cel.row);

                int symbolNumber = isUseMySelfSymbolNumber ? symbol.number : symbolWin.symbolNumber;

                string symbolName = CustomModel.Instance.symbolHitEffect[$"{symbolNumber}"];

                RecycleSymbolAppear(symbol);
                GComponent goSymbolHit = fguiPoolHelper.GetObject(TagPoolObject.SymbolHit, symbolName).asCom;
                symbol.AddSymbolEffect(goSymbolHit, isSymbolAnim);
                PlayEffectAnim(goSymbolHit, ResolveWildAnim(symbol, cel.row, cel.column, isWin: true));
                TryBindBonusScore(symbol, cel.row, cel.column);

                // 设置层级
                FguiSortingOrderManager.Instance.ChangeSortingOrder(symbol.goOwnerSymbol, goExpectation);

                // 边框
                if (_spinWEMD.Instance.isFrame)
                {
                    string borderEffect = CustomModel.Instance.borderEffect;
                    GComponent goBorderEffect =fguiPoolHelper.GetObject(TagPoolObject.SymbolBorder, borderEffect).asCom;
                    symbol.AddBorderEffect(goBorderEffect);
                    if (goBorderEffect.parent != null) goBorderEffect.parent.SetChildIndex(goBorderEffect, goBorderEffect.parent.numChildren - 1);

                }
            }


            // 是否显示线
            if (_spinWEMD.Instance.isShowLine)
            {
                if (symbolWin is TotalSymbolWin)
                {
                    TotalSymbolWin totalSymbolWin = symbolWin as TotalSymbolWin;

                    foreach (int payLineNumber in totalSymbolWin.lineNumbers)
                    {
                        int lineIndex = GetPayLineIndex(payLineNumber);
                        if (lineIndex >= 0 && lineIndex < goPayLines.numChildren)
                        {
                            goPayLines.GetChildAt(lineIndex).visible = true;
                        }
                    }
                }
                else
                {
                    int lineIndex = GetPayLineIndex(symbolWin.lineNumber);
                    if (lineIndex >= 0
                        && lineIndex < goPayLines.numChildren)
                    {
                        goPayLines.GetChildAt(lineIndex).visible = true;
                    }
                }
            }

            // 事件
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

        public override IEnumerator TurnReelsNormal(string strDeckRowCol = "1,1,1,1,1#2,2,6,2,2#3,3,3,3,3", Action finishCallback = null)
        {
            //停止特效显示
            ClearBonusScoreBinds();
            SkipWinLine(false);

            int[] deckColRow = SlotTool.GetDeckColRow(strDeckRowCol).ToArray();
            List<List<int>> colrowLsts = GetDeckColRow(deckColRow, column, row);

            List<int>[] colrow = colrowLsts.ToArray();

            //这个还要判断特殊图标 如果有还需要改变滚轮滚的次数 还有特殊表现效果
            //模拟图标
            for (int i = 0; i < this.column; i++)
            {
                reels[i].SetResult(colrow[i]);
            }

            yield return StartTurnReels();

            finishCallback?.Invoke();
        }

        List<int>[] _columnSymbols;

        /// <summary>用已填好的行优先盘面驱动滚轮，不再把盘面字符串拆三次。</summary>
        public IEnumerator TurnFromMatrix(bool stopImmediately, Action finishCallback = null)
        {
            ClearBonusScoreBinds();
            SkipWinLine(false);
            FillReelsFromMatrix(ContentModel.Instance.matrix);
            if (stopImmediately)
            {
                yield return ReelsToStopOrTurnOnce(null);
                finishCallback?.Invoke();
            }
            else
            {
                yield return StartTurnReels();
                finishCallback?.Invoke();
            }
        }

        void FillReelsFromMatrix(int[] matrix)
        {
            if (_columnSymbols == null || _columnSymbols.Length != this.column)
            {
                _columnSymbols = new List<int>[this.column];
                for (int i = 0; i < this.column; i++)
                    _columnSymbols[i] = new List<int>(this.row);
            }

            if (freeIconCols.Count > 0) freeIconCols.Clear();
            if (jackpotIconCols.Count > 0) jackpotIconCols.Clear();

            for (int col = 0; col < this.column; col++)
            {
                List<int> colLst = _columnSymbols[col];
                colLst.Clear();
                for (int r = 0; r < this.row; r++)
                {
                    int index = r * this.column + col;
                    int syb = matrix != null && index < matrix.Length ? matrix[index] : 0;
                    if (syb == ScatterSymbolId)
                    {
                        if (freeIconCols.Count == 0 || freeIconCols[freeIconCols.Count - 1] != col)
                            freeIconCols.Add(col);
                    }
                    else if (syb == BonusSymbolId)
                    {
                        jackpotIconCols.Add(col);
                    }

                    colLst.Add(syb);
                }

                reels[col].SetResult(colLst);
            }
        }

        private readonly List<int> freeIconCols = new List<int>();
        private readonly List<int> jackpotIconCols = new List<int>();

        private List<List<int>> GetDeckColRow(int[] deckColRow, int colCount, int rowCount) // 修改参数，传入特殊图标数组
        {
            if (freeIconCols.Count > 0) freeIconCols.Clear();
            if (jackpotIconCols.Count > 0) jackpotIconCols.Clear();

            List<List<int>> colrowLsts = new List<List<int>>();
            for (int col = 0; col < colCount; col++)
            {
                List<int> colLst = new List<int>();
                for (int row = 0; row < rowCount; row++)
                {
                    int syb = deckColRow[col * rowCount + row];
                    if (syb == ScatterSymbolId)
                    {
                        if (freeIconCols.Count == 0 || freeIconCols[freeIconCols.Count - 1] != col)
                            freeIconCols.Add(col);
                    }
                    else if (syb == BonusSymbolId)
                    {
                        jackpotIconCols.Add(col);
                    }

                    colLst.Add(syb);
                }

                colrowLsts.Add(colLst);
            }

            return colrowLsts;
        }
        
        //滚轮滚动接口
        protected override IEnumerator StartTurnReels()
        {
            int reelsCount = this.column;
            bool isNext = false;
            ContentModel.Instance.isFreeSlotTip = false;

            for (int reelIdx = 0; reelIdx < this.column; reelIdx++)
            {
                int index = reelIdx;
                int extraReelTimes = 0;
                bool isTrigger = false;
                int extraReelTimesReel = 0;

                bool scatterExpect = freeIconCols.Count >= ScatterExpectCount
                                     && reelIdx >= freeIconCols[ScatterExpectCount - 1];
                bool bonusExpect = jackpotIconCols.Count >= BonusExpectCount
                                   && reelIdx >= jackpotIconCols[BonusExpectCount - 1];

                if (scatterExpect || bonusExpect)
                {
                    extraReelTimes = 15;
                    isTrigger = true;
                    if (scatterExpect)
                        ContentModel.Instance.isFreeSlotTip = true;

                    extraReelTimesReel = scatterExpect
                        ? reelIdx - freeIconCols[ScatterExpectCount - 1]
                        : reelIdx - jackpotIconCols[BonusExpectCount - 1];
                }

                reels[reelIdx].StartTurn(
                    _reelSetMD.Instance.GetNumReelTurn(reelIdx) +
                    reelIdx * _reelSetMD.Instance.GetNumReelTurnGap(reelIdx) + extraReelTimes * extraReelTimesReel,
                    () =>
                    {
                        EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT,new EventData<int>(SlotMachineEvent.ReelColumnStopSound, index));
                        ComputeScatterBonusColumnStopFlags(reels[index], index, out bool scatterCol, out bool bonusCol);
                        EventCenter.Instance.EventTrigger<EventData>(
                            SlotMachineEvent.ON_SLOT_DETAIL_EVENT,
                            new EventData<ScatterBonusColumnStopPayload>(SlotMachineEvent.ScatterBonusColumnStopSound,
                            new ScatterBonusColumnStopPayload { column0Based = index, hasScatter = scatterCol, hasBonus = bonusCol, }));
                        if (isTrigger)
                        {
                            EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT,
                                new EventData<int>(SlotMachineEvent.PrepareStoppedReel, index + 1));
                        }

                        if (isSymbolAppearEffectWhenReelStop)
                            ShowReelSymbolAppearEffect(index);

                        if (--reelsCount <= 0)
                        {
                            isNext = true;
                        }
                    }
                );
            }

            yield return new WaitUntil(() => isNext == true);
            isNext = false;

            foreach (ReelBase reel in reels)
            {
                reel.SetReelState(ReelState.Idle);
            }

            ApplyAllWildStaticIcons();

            EventCenter.Instance.EventTrigger(SlotMachineEvent.ON_SLOT_EVENT,
                new EventData(SlotMachineEvent.StoppedSlotMachine));
        }

        /// <summary>
        /// 已滚动的滚轮立马停止、未滚动的滚轮滚动一次
        /// </summary>
        /// <param name="finishCallback"></param>
        /// <returns></returns>
        public override IEnumerator ReelsToStopOrTurnOnce(Action finishCallback)
        {
            int reelsCount = this.column;

            bool isNext = false;

            for (int reelIdx = 0; reelIdx < this.column; reelIdx++)
            {
                if (reels[reelIdx].state == ReelState.EndStop)
                {
                    reelsCount--;
                    continue;
                }

                // 急停 / TurnReelsOnce：不要按列等启动延迟
                if (!isStopImmediately
                    && reels[reelIdx].state == ReelState.Idle
                    && _reelSetMD.Instance.GetTimeTurnStartDelay(reelIdx) > 0)
                {
                    //if (_reelSetMD.Instance.GetTimeTurnStartDelay(reelIdx) > 0)
                    {
                        yield return new WaitForSeconds(_reelSetMD.Instance.GetTimeTurnStartDelay(reelIdx));
                    }
                }

                int _reelIdx = reelIdx;

                reels[reelIdx].ReelToStopOrTurnOnce(
                    () =>
                    {
                        EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT,
                            new EventData<int>(SlotMachineEvent.ReelColumnStopSound, _reelIdx));
                        ComputeScatterBonusColumnStopFlags(reels[_reelIdx], _reelIdx, out bool scatterCol2, out bool bonusCol2);
                        EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT,
                            new EventData<ScatterBonusColumnStopPayload>(SlotMachineEvent.ScatterBonusColumnStopSound,
                                new ScatterBonusColumnStopPayload { column0Based = _reelIdx, hasScatter = scatterCol2, hasBonus = bonusCol2, }));
                        EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_SLOT_DETAIL_EVENT,
                            new EventData<int>(SlotMachineEvent.PrepareStoppedReel, _reelIdx));

                        if (isSymbolAppearEffectWhenReelStop) ShowReelSymbolAppearEffect(_reelIdx);

                        if (--reelsCount <= 0)
                        {
                            isNext = true;
                        }
                    }
                );
            }

            yield return new WaitUntil(() => isNext == true);
            isNext = false;


            foreach (ReelBase reel in reels)
            {
                reel.SetReelState(ReelState.Idle);
            }


            EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_SLOT_EVENT,
                new EventData(SlotMachineEvent.StoppedSlotMachine));
            ApplyAllWildStaticIcons();

            finishCallback?.Invoke();
        }

        /// <summary> 扫描单列可视区是否含 Scatter/Bonus，供 ScatterBonusColumnStopSound 载荷。 </summary>
        private void ComputeScatterBonusColumnStopFlags(ReelBase reel, int column0Based, out bool hasScatter, out bool hasBonus)
        {
            hasScatter = false;
            hasBonus = false;
            if (reel?.symbolList == null)
                return;

            int row = CustomModel.Instance.row;
            if (column0Based < 0 || column0Based >= CustomModel.Instance.column)
                return;

            int scatterId = ScatterSymbolId;
            int bonusId = BonusSymbolId;
            for (int i = 2; i < 2 + row; i++)
            {
                if (i >= reel.symbolList.Count)
                    break;
                int n = reel.symbolList[i].number;
                if (n == scatterId)
                    hasScatter = true;
                if (n == bonusId)
                    hasBonus = true;
            }
        }

        public  override void ShowSymbolWinDeck(SymbolWin symbolWin, bool isUseMySelfSymbolNumber)
        {
            //停止特效显示
            SkipWinLine(true);
            //设置wild
            ApplyAllWildStaticIcons();

            SetSlotCover(_spinWEMD.Instance.isShowCover);

            foreach (Cell cel in symbolWin.cells)
            {
                SymbolBase symbol = GetVisibleSymbolFromDeck(cel.column, cel.row);
                int symbolNumber = isUseMySelfSymbolNumber ? symbol.number : symbolWin.symbolNumber;
                RecycleSymbolAppear(symbol);
                string symbolName = CustomModel.Instance.symbolHitEffect[$"{symbolNumber}"];
                GComponent goSymbolHit = fguiPoolHelper.GetObject(TagPoolObject.SymbolHit, symbolName).asCom;
                FguiSortingOrderManager.Instance.ChangeSortingOrder(symbol.goOwnerSymbol, goExpectation);

                symbol.AddSymbolEffect(goSymbolHit, isSymbolAnim);
                if (symbolNumber == WildSymbolId)
                {
                    PlayEffectAnim(goSymbolHit, ResolveWildAnim(symbol, cel.row, cel.column, isWin: true));
                }
                if (symbolNumber == BonusSymbolId)
                {
                    TryBindBonusScore(symbol, cel.row, cel.column);
                }

                if (_spinWEMD.Instance.isFrame)
                {
                    string borderEffect = CustomModel.Instance.borderEffect;
                    GComponent goBorderEffect = fguiPoolHelper.GetObject(TagPoolObject.SymbolBorder, borderEffect).asCom;
                    symbol.AddBorderEffect(goBorderEffect);
                }
            }
        }

        public override void ShowReelSymbolAppearEffect(int colIndex)
        {
            ApplyWildStaticIconsOnColumn(colIndex);
            base.ShowReelSymbolAppearEffect(colIndex);
            PlayWildAnimsOnColumn(colIndex, isWin: false);
            BindBonusScoreOnColumn(colIndex);
        }


        public override void SkipWinLine(bool isIncludeTag)
        {

            ClearBonusScoreBinds();
            List<SymbolBase> excludeSymbol = isIncludeTag ? new List<SymbolBase>()
                : GetHasEffectSymbols(new string[] { "symbol_appear#" });

            //DebugUtils.LogError($" SkipWinLine: {isIncludeTag} : {excludeSymbol.Count} ");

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

            // 去除层级功能

            FguiSortingOrderManager.Instance.ReturnAllSortingOrder();

            foreach (ReelBase reel in reels)
            {
                string[] exclude = isIncludeTag ? new string[] { } : new string[] { "symbol_appear#" };// 

                fguiPoolHelper.ReturnAllToPool(reel.goSymbols, exclude);
            }

            fguiGObjectPoolHelper.ReturnAllToPool(goReels, new string[] { });


            GObject[] payLines = goPayLines.asCom.GetChildren();
            // 关掉所有线
            foreach (GObject line in payLines)
            {
                line.visible = false;
            }

            EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_WIN_EVENT,
                new EventData(SlotMachineEvent.SkipWinLine));
        }

        public override void ShowSymbolEffect(TagPoolObject tp, List<SymbolBase> symbols, bool isAmin, int symbolNumber, bool isUseMySelfSymbolNumber)
        {
            bool isHit = tp == TagPoolObject.SymbolHit;
            if (isHit)
            {
                for (int i = 0; i < symbols.Count; i++)
                    RecycleSymbolAppear(symbols[i]);
            }

            base.ShowSymbolEffect(tp, symbols, isAmin, symbolNumber, isUseMySelfSymbolNumber);

            if (tp != TagPoolObject.SymbolHit && tp != TagPoolObject.SymbolAppear)
                return;

            for (int col = 0; col < this.column; col++)
            {
                for (int row = 0; row < this.row; row++)
                {
                    SymbolBase symbol = GetVisibleSymbolFromDeck(col, row);
                    if (symbol == null || !symbols.Contains(symbol))
                        continue;

                    PlayAttachedSymbolAnim(symbol, ResolveWildAnim(symbol, row, col, isHit));
                    if (isHit && symbol.number == BonusSymbolId)
                        TryBindBonusScore(symbol, row, col);
                }
            }
        }

        public override void BeginSpin()
        {
            ClearBonusScoreBinds();
            base.BeginSpin();
        }

        #region Bonus图标
        private const string Bonus12BonePath ="Anchor/Spine Mecanim GameObject (ng_sym14_Bonus)/SkeletonUtility-SkeletonRoot/root/All/coin/number";

        private const int ScatterSymbolId = 11;
        private const int BonusSymbolId = 12;
        private const int PantherSymbolId = 9;
        /// <summary> Scatter 出现满该数量后，后续列进入免费加速听牌。 </summary>
        private const int ScatterExpectCount = 2;
        /// <summary> Bonus 出现满该数量后，后续列进入大奖加速听牌（大奖需 6 个）。 </summary>
        private const int BonusExpectCount = 3;

        private sealed class BonusScoreBind
        {
            public AnimPlayer Anim;
            public GComponent Num;
            public int Row;
            public int Col;
        }

        private readonly List<BonusScoreBind> _bonusScoreBinds = new List<BonusScoreBind>();

        private void BindBonusScoreOnColumn(int colIndex)
        {
            if (colIndex < 0 || colIndex >= reels.Count)
                return;

            for (int row = 0; row < this.row; row++)
                TryBindBonusScore(GetVisibleSymbolFromDeck(colIndex, row), row, colIndex);
        }

        public List<Cell> GetVisibleCellsBySymbol(int symbolId)
        {
            List<Cell> cells = new List<Cell>();
            for (int row = 0; row < this.row; row++)
            {
                for (int col = 0; col < this.column; col++)
                {
                    SymbolBase symbol = GetVisibleSymbolFromDeck(col, row);
                    if (symbol != null && symbol.number == symbolId)
                        cells.Add(new Cell(col, row));
                }
            }
            return cells;
        }

        /// <summary> 豹头收集：豹头与 Bonus 播 Hit，并套 PantherNormalBorder。 </summary>
        public void ShowPantherWinHit()
        {
            List<Cell> cells = GetVisibleCellsBySymbol(PantherSymbolId);
            cells.AddRange(GetVisibleCellsBySymbol(BonusSymbolId));
            if (cells.Count == 0)
                return;

            string borderPath = CustomModel.Instance.pantherNormalBorderEffect;
            for (int i = 0; i < cells.Count; i++)
            {
                Cell cel = cells[i];
                SymbolBase symbol = GetVisibleSymbolFromDeck(cel.column, cel.row);
                if (symbol == null)
                    continue;

                RecycleSymbolAppear(symbol);
                string symbolName = CustomModel.Instance.symbolHitEffect[$"{symbol.number}"];
                GComponent goSymbolHit = fguiPoolHelper.GetObject(TagPoolObject.SymbolHit, symbolName).asCom;
                symbol.AddSymbolEffect(goSymbolHit, isSymbolAnim);
                if (symbol.goOwnerSymbol != null && symbol.goOwnerSymbol.parent != goExpectation)
                    FguiSortingOrderManager.Instance.ChangeSortingOrder(symbol.goOwnerSymbol, goExpectation);

                if (symbol.number == BonusSymbolId) TryBindBonusScore(symbol, cel.row, cel.column);

                GComponent goBorder = fguiPoolHelper.GetObject(TagPoolObject.SymbolBorder, borderPath)?.asCom;
                if (goBorder != null)
                {
                    symbol.AddBorderEffect(goBorder);
                    if (goBorder.parent != null) goBorder.parent.SetChildIndex(goBorder, goBorder.parent.numChildren - 1);
                }
            }
        }

        /// <summary> 单个 Bonus 收集完毕：切 idle。 </summary>
        public void SetPantherBonusCollectedIdle(int row, int col)
        {
            SymbolBase symbol = GetVisibleSymbolFromDeck(col, row);
            if (symbol == null || symbol.number != BonusSymbolId)
                return;

            GComponent hitCom = FindAnimatorChildByName(symbol, "SymbolHit");
            if (hitCom != null)
                PlayEffectAnim(hitCom, "idle", true);

        }

        public void RecyclePantherAndBonusEffects()
        {
            ClearBonusScoreBinds();
            List<Cell> cells = GetVisibleCellsBySymbol(PantherSymbolId);
            cells.AddRange(GetVisibleCellsBySymbol(BonusSymbolId));
            for (int i = 0; i < cells.Count; i++)
            {
                Cell cel = cells[i];
                SymbolBase symbol = GetVisibleSymbolFromDeck(cel.column, cel.row);
                if (symbol?.goOwnerSymbol == null)
                    continue;

                symbol.HideBaseSymbolIcon(false);
                if (fguiPoolHelper != null)
                {
                    fguiPoolHelper.ReturnToPool(TagPoolObject.SymbolHit, symbol.goOwnerSymbol);
                    fguiPoolHelper.ReturnToPool(TagPoolObject.SymbolBorder, symbol.goOwnerSymbol);
                }

                if (symbol.goOwnerSymbol.parent == goExpectation
                    && cel.column >= 0 && cel.column < reels.Count
                    && reels[cel.column].goSymbols != null)
                    reels[cel.column].goSymbols.AddChild(symbol.goOwnerSymbol);
            }
        }


        private static GComponent FindAnimatorChildByName(SymbolBase symbol, string namePart)
        {
            GComponent animator = symbol?.goOwnerSymbol?.GetChild("animator")?.asCom;
            if (animator == null || string.IsNullOrEmpty(namePart))
                return null;

            for (int i = 0; i < animator.numChildren; i++)
            {
                GObject child = animator.GetChildAt(i);
                if (child != null && !string.IsNullOrEmpty(child.name) &&
                    child.name.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) >= 0)
                    return child.asCom;
            }
            return null;
        }

        private void TryBindBonusScore(SymbolBase symbol, int row, int col)
        {
            if (symbol == null || symbol.number != BonusSymbolId)
                return;

            GComponent animator = symbol.goOwnerSymbol.GetChild("animator")?.asCom;
            if (animator == null || animator.numChildren <= 0)
                return;

            GComponent effectCom = animator.GetChildAt(animator.numChildren - 1)?.asCom;
            if (effectCom == null)
                return;

            GameObject goRoot = GameCommon.FguiUtils.GetWrapperTarget(effectCom);
            if (goRoot == null)
                return;

            int score = ResolveBonusScore(row, col);
            if (score <= 0)
                return;

            RemoveBonusScoreBindAt(row, col);

            GComponent numCom = RentSmallGameNum();
            if (numCom == null)
                return;

            effectCom.AddChild(numCom);
            numCom.SetXY(0, 0);
            numCom.visible = true;

            GTextField txt = numCom.GetChild("txtScore")?.asTextField;
            if (txt != null)
                txt.text = score.ToString();

            AnimPlayer anim = new AnimPlayer(goRoot);
            bool ok = anim.Attach(
                numCom,
                Bonus12BonePath,
                localPos: Vector3.zero,
                localScale: new Vector3(0.01f, 0.01f, 0.01f),
                localRot: Quaternion.identity);

            if (ok)
                _bonusScoreBinds.Add(new BonusScoreBind { Anim = anim, Num = numCom, Row = row, Col = col });
            else
                ReturnSmallGameNum(numCom);
        }

        private const string SmallGameNumUrl = "ui://MeiZhouHeiBao/SmallGameNum";

        private GComponent RentSmallGameNum()
        {
            if (fguiGObjectPoolHelper != null)
            {
                try
                {
                    return fguiGObjectPoolHelper.GetObject(SmallGameNumUrl)?.asCom;
                }
                catch (Exception)
                {
                    // pool 未就绪时回退 CreateObject
                }
            }

            return UIPackage.CreateObject("MeiZhouHeiBao", "SmallGameNum")?.asCom;
        }

        private void ReturnSmallGameNum(GComponent numCom)
        {
            if (numCom == null)
                return;

            numCom.RemoveFromParent();
            numCom.visible = false;
            string dataStr = numCom.data as string;
            if (fguiGObjectPoolHelper != null && !string.IsNullOrEmpty(dataStr) && dataStr.Contains("pool_gobj"))
                fguiGObjectPoolHelper.ReturnObject(numCom);
            else
                numCom.Dispose();
        }

        private void RemoveBonusScoreBindAt(int row, int col)
        {
            for (int i = _bonusScoreBinds.Count - 1; i >= 0; i--)
            {
                BonusScoreBind bind = _bonusScoreBinds[i];
                if (bind.Row != row || bind.Col != col)
                    continue;

                bind.Anim?.DetachAll();
                ReturnSmallGameNum(bind.Num);
                _bonusScoreBinds.RemoveAt(i);
            }
        }

        private int ResolveBonusScore(int row, int col)
        {
            int index = row * this.column + col; // row*5 + col
            int[] data = ContentModel.Instance.BonusData;
            if (data != null && index >= 0 && index < data.Length && data[index] > 0)
            {
                // BonusData 为赔率单位，展示分需乘 betmultiple
                return ContentModel.GetDisplayScore(data[index]) * MainModel.Instance.contentMD.betmultiple;
            }

            // 普通局没有 BonusData：随机 10~40 倍
            int multiple = UnityEngine.Random.Range(10, 41);
            return multiple * (int)ContentModel.Instance.totalBet;
        }

        public void ClearBonusScoreBinds()
        {
            for (int i = 0; i < _bonusScoreBinds.Count; i++)
            {
                _bonusScoreBinds[i].Anim?.DetachAll();
                ReturnSmallGameNum(_bonusScoreBinds[i].Num);
            }
            _bonusScoreBinds.Clear();
        }
        #endregion

        #region Wild图标
        private const int WildSymbolId = 10;

        private void RecycleSymbolAppear(SymbolBase symbol)
        {
            if (symbol?.goOwnerSymbol == null || fguiPoolHelper == null)
                return;
            fguiPoolHelper.ReturnToPool(TagPoolObject.SymbolAppear, symbol.goOwnerSymbol);
        }

        private static void ReplaceSymbolsWith3993(ReelBase reel)
        {
            if (reel?.symbolList == null)
                return;

            for (int i = 0; i < reel.symbolList.Count; i++)
            {
                SymbolBase old = reel.symbolList[i];
                if (old?.goOwnerSymbol == null)
                    continue;

                Symbol3993 neu = new Symbol3993();
                neu.Init(CustomModel.Instance, old.goOwnerSymbol);
                neu.SetSymbolImage(old.number);
                reel.symbolList[i] = neu;
            }
        }

        public void ApplyAllWildStaticIcons()
        {
            for (int col = 0; col < this.column; col++)
                ApplyWildStaticIconsOnColumn(col);
        }

        private void ApplyWildStaticIconsOnColumn(int colIndex)
        {
            for (int row = 0; row < this.row; row++)
                ApplyWildStaticIcon(GetVisibleSymbolFromDeck(colIndex, row), colIndex, row);
        }

        private static void ApplyWildStaticIcon(SymbolBase symbol, int col, int row)
        {
            if (symbol == null || symbol.number != WildSymbolId || symbol.imgBase == null)
                return;
            int mul = ContentModel.Instance.GetWildMul(col, row);
            if (mul != 2 && mul != 3 && mul != 5)
                return;
            symbol.imgBase.url = ContentModel.GetWildIconUrl(mul);
        }

        private void PlayWildAnimsOnColumn(int colIndex, bool isWin)
        {
            for (int row = 0; row < this.row; row++)
            {
                SymbolBase symbol = GetVisibleSymbolFromDeck(colIndex, row);
                PlayAttachedSymbolAnim(symbol, ResolveWildAnim(symbol, row, colIndex, isWin));
            }
        }

        private string ResolveWildAnim(SymbolBase symbol, int row, int col, bool isWin)
        {
            if (symbol == null || symbol.number != WildSymbolId)
                return null;
            return ContentModel.GetWildAnimName(ContentModel.Instance.GetWildMul(col, row), isWin);
        }

        private void PlayAttachedSymbolAnim(SymbolBase symbol, string animName)
        {
            if (symbol == null || string.IsNullOrEmpty(animName))
                return;

            GComponent animator = symbol.goOwnerSymbol.GetChild("animator")?.asCom;
            if (animator == null || animator.numChildren <= 0)
                return;

            PlayEffectAnim(animator.GetChildAt(animator.numChildren - 1)?.asCom, animName);
        }

        private void PlayEffectAnim(GComponent effectCom, string animName, bool loop = false)
        {
            if (effectCom == null || string.IsNullOrEmpty(animName))
                return;

            GameObject goRoot = GameCommon.FguiUtils.GetWrapperTarget(effectCom);
            if (goRoot == null)
                return;

            new AnimPlayer(goRoot).Play(animName, loop);
        }

        #endregion
    }
}