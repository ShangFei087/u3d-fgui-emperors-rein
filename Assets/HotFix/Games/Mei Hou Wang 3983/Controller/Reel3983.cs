using FairyGUI;
using SlotMaker;
using System.Collections.Generic;
using UnityEngine;

namespace MeiHouWang_3983
{
    /// <summary>
    /// 美猴王单列滚轮。符号节点是 symbol0、symbol01…，按纵坐标从上到下绑定。
    /// 可见 3 行是下标 2、3、4。
    /// </summary>
    public class Reel3983 : Reel
    {
        protected override int deckUpStartIndex => 2;
        protected override int deckUpEndIndex => customModel.row + 2;
        protected override int deckDownStartIndex => customModel.row + 1;
        protected override int deckDownEndIndex => customModel.row + customModel.row;

        public override void Init(ICustomModel model, GComponent gReel, GComponent gExpectation)
        {
            if (goOwnerReel == gReel)
                return;

            customModel = model;
            goExpectation = gExpectation;
            goOwnerReel = gReel;
            goSymbols = goOwnerReel.GetChild("symbols").asCom;

            List<GComponent> symbolNodes = new List<GComponent>(goSymbols.numChildren);
            for (int i = 0; i < goSymbols.numChildren; i++)
                symbolNodes.Add(goSymbols.GetChildAt(i).asCom);
            symbolNodes.Sort((a, b) => a.y.CompareTo(b.y));

            symbolList = new List<SymbolBase>(symbolNodes.Count);
            for (int i = 0; i < symbolNodes.Count; i++)
            {
                Symbol symbol = new Symbol();
                symbol.Init(customModel, symbolNodes[i]);
                symbolList.Add(symbol);
                symbol.SetSymbolImage(customModel.symbolNumber[Random.Range(0, customModel.symbolCount)]);
            }

            goSymbols.y = 0;
            goOwnerReel.onRollOver.Clear();
            goOwnerReel.onRollOver.Add(OnSymbolPointerEnter);
            goOwnerReel.onRollOut.Clear();
            goOwnerReel.onRollOut.Add(OnSymbolPointerExit);
            isReelPointering = false;
        }
    }
}
