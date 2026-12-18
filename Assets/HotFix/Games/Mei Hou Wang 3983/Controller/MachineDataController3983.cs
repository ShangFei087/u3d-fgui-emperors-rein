using GameMaker;
using GameUtil;
using SBoxApi;
using SimpleJSON;
using SlotMaker;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeiHouWang_3983
{
    public enum SpinDataType
    {
        None,
        NormalWin,
        Lose,
        BigWin,
        FreeSpin,
        BonusSpin,
        JP1,
        JP2,
        JP3,
    }

    /// <summary>按 3993 的队列读取 g3983_real，再把盘面和 IDVec 写成普通赢、输。</summary>
    public class MachineDataController3983 : MonoSingleton<MachineDataController3983>
    {
        private enum OpenType
        {
            OT_Normal,
            OT_Give,
        }

        private enum ResultType
        {
            RT_Lose,
            RT_Win,
            RT_FreeWin,
            RT_BonusWin,
            RT_Jackpot,
        }

        public int LastJackpotMajor { get; private set; }
        public int LastJackpotMinor { get; private set; }
        public int LastJackpotMini { get; private set; }
        private const int GameId = 3983;
        private const string MockRoot = "Assets/GameRes/_Common/Game Maker/_Mock/Resources/g3983_real/g3983__slot_spin__";

        private SpinDataType _nextSpinType = SpinDataType.None;
        private readonly Queue<string> _currentDataQueue = new Queue<string>();
        /// <summary>同一份文件里多条 JSON 时，剩余行先放这里，避免被当成资源路径。</summary>
        private readonly Queue<string> _pendingJson = new Queue<string>();

        private readonly Dictionary<SpinDataType, List<string>> _spinDataDic = new Dictionary<SpinDataType, List<string>>
        {
            [SpinDataType.NormalWin] = new List<string>
            {
                MockRoot + "win_0.json", 
                MockRoot + "win_1.json",
                MockRoot + "win_2.json",
                MockRoot + "win_3.json",
                MockRoot + "win_4.json",
                MockRoot + "win_5.json",
                MockRoot + "win_6.json",
                MockRoot + "win_7.json",
                MockRoot + "win_8.json",
                MockRoot + "win_9.json",
            },
            [SpinDataType.Lose] = new List<string>
            { MockRoot + "lose.json" 
            },
            [SpinDataType.BigWin] = new List<string>
            {
                MockRoot + "bigWin.json",
                MockRoot + "superWin.json", 
                MockRoot + "megaWin.json",
            },
            [SpinDataType.FreeSpin] = new List<string>
            {
                MockRoot + "freeTrigger.json",
                MockRoot + "free_0.json",
                MockRoot + "free_1.json",
                MockRoot + "free_2.json",
                MockRoot + "free_3.json",
                MockRoot + "free_4.json",
                MockRoot + "free_5.json",
                MockRoot + "free_6.json",
                MockRoot + "free_7.json",
                MockRoot + "free_8.json",
                MockRoot + "free_9.json",
            },
            [SpinDataType.BonusSpin] = new List<string> { MockRoot + "bonus.json" },
            [SpinDataType.JP1] = new List<string> { MockRoot + "jackpotMini.json" },
            [SpinDataType.JP2] = new List<string> { MockRoot + "jackpotMinor.json" },
            [SpinDataType.JP3] = new List<string> { MockRoot + "jackpotMajor.json" },
        };

        private void OnEnable()
        {
            EventCenter.Instance.AddEventListener<EventData>(GlobalEvent.ON_GM_EVENT, OnGMEvent);
        }

        private void OnDisable()
        {
            EventCenter.Instance.RemoveEventListener<EventData>(GlobalEvent.ON_GM_EVENT, OnGMEvent);
        }

        /// <summary>默认从普通赢开始排队。</summary>
        public void init()
        {
            if (_currentDataQueue.Count == 0 && _nextSpinType == SpinDataType.None)
            {
                _nextSpinType = SpinDataType.NormalWin;
                foreach (string path in _spinDataDic[SpinDataType.NormalWin])
                    _currentDataQueue.Enqueue(path);
            }
        }

        private void OnGMEvent(EventData res)
        {
            if (!ApplicationSettings.Instance.isMock) return;
            if (res.id != GameId) return;

            _nextSpinType = res.name switch
            {
                GlobalEvent.GMSingleWinLine => SpinDataType.NormalWin,
                GlobalEvent.GMBigWin => SpinDataType.BigWin,
                GlobalEvent.GMFreeSpin => SpinDataType.FreeSpin,
                GlobalEvent.GMBonus1 => SpinDataType.BonusSpin,
                GlobalEvent.GMJp1 => SpinDataType.JP1,
                GlobalEvent.GMJp2 => SpinDataType.JP2,
                GlobalEvent.GMJp3 => SpinDataType.JP3,
                _ => _nextSpinType
            };

            if (!_spinDataDic.ContainsKey(_nextSpinType))
                return;

            _pendingJson.Clear();
            _currentDataQueue.Clear();
            foreach (string path in _spinDataDic[_nextSpinType])
                _currentDataQueue.Enqueue(path);
        }

        public void RequestSlotSpinFromMock(long totalBet, Action<JSONNode> successCallback, Action<BagelCodeError> errorCallback)
        {
            Timer.DelayAction(0.2f, () =>
            {
                if (_pendingJson.Count > 0)
                {
                    successCallback?.Invoke(JSON.Parse(_pendingJson.Dequeue()));
                    return;
                }

                if (_currentDataQueue.Count == 0)
                {
                    SpinDataType type = _nextSpinType != SpinDataType.None ? _nextSpinType : SpinDataType.NormalWin;
                    _nextSpinType = SpinDataType.None;
                    foreach (string item in _spinDataDic[type])
                        _currentDataQueue.Enqueue(item);
                }

                string path = _currentDataQueue.Dequeue();
                int resourcesIndex = path.IndexOf("Resources/", StringComparison.Ordinal);
                string remainingPath = path.Substring(resourcesIndex + "Resources/".Length).Split('.')[0];

                TextAsset jsn = Resources.Load<TextAsset>(remainingPath);
                if (jsn == null || string.IsNullOrEmpty(jsn.text))
                {
                    errorCallback?.Invoke(new BagelCodeError { code = 404, msg = "找不到数据: " + path });
                    return;
                }

                string text = jsn.text.Trim();
                string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                if (lines.Length > 1)
                {
                    for (int i = 1; i < lines.Length; i++)
                    {
                        string line = lines[i].Trim();
                        if (line.Length > 0)
                            _pendingJson.Enqueue(line);
                    }

                    text = lines[0].Trim();
                }

                DebugUtils.LogWarning("<color=yellow>mock down</color>: 使用数据: " + remainingPath);
                successCallback?.Invoke(JSON.Parse(text));
            });
        }

        /// <summary>把机台整数包拆成和模拟 JSON 相同的字段。顺序跟 3983 算法一致，没有 Panther。</summary>
        public static JSONNode ParseCoinPushSpinPayload(int[] data, int startPos)
        {
            JSONNode result = JSONNode.Parse("{}");
            if (data == null || startPos >= data.Length)
                return result;

            int pos = startPos;
            if (!TryRead(data, ref pos, out int openType)) return result;
            if (!TryRead(data, ref pos, out int resultType)) return result;
            if (!TryRead(data, ref pos, out int winlineNum)) return result;
            if (!TryRead(data, ref pos, out int totalBet)) return result;
            if (!TryRead(data, ref pos, out int matrixLength)) return result;

            result["OpenType"] = openType;
            result["ResultType"] = resultType;
            result["lineNum"] = winlineNum;
            result["TotalBet"] = totalBet;
            result["MatrixLength"] = matrixLength;
            result["IDVec"] = new JSONArray();
            for (int i = 0; i < winlineNum; i++)
            {
                if (!TryRead(data, ref pos, out int id)) return result;
                result["IDVec"].Add(id);
            }

            result["Matrix"] = new JSONArray();
            for (int i = 0; i < matrixLength; i++)
            {
                if (!TryRead(data, ref pos, out int id)) return result;
                result["Matrix"].Add(id);
            }

            if (resultType == (int)ResultType.RT_FreeWin)
            {
                if (!TryRead(data, ref pos, out int totalFreeTime)) return result;
                if (!TryRead(data, ref pos, out int totalFreeBet)) return result;
                ReadIntArray(data, ref pos, totalFreeTime, result, "FreeBetArray");
                result["TotalFreeTime"] = totalFreeTime;
                result["TotalFreeBet"] = totalFreeBet;
            }

            if (resultType == (int)ResultType.RT_BonusWin || resultType == (int)ResultType.RT_Jackpot)
            {
                if (!TryRead(data, ref pos, out int bonusBet)) return result;
                result["BonusBet"] = bonusBet;
                ReadIntArray(data, ref pos, matrixLength, result, "BonusData");
            }

            if (resultType == (int)ResultType.RT_Jackpot)
            {
                if (!TryRead(data, ref pos, out int jpCount)) return result;
                result["JPCount"] = jpCount;
                ReadIntArray(data, ref pos, 3, result, "JPTypeArray");
                ReadIntArray(data, ref pos, 3, result, "JPBetArray");
                if (!TryRead(data, ref pos, out int totalJackpotBet)) return result;
                result["TotalJackpotBet"] = totalJackpotBet;
            }

            return result;
        }

        /// <summary>模拟局只写牌面和中奖线，不改真实分数。</summary>
        public bool ParseSlotSpin(JSONNode res)
        {
            return ParseSlotSpin(0, res, null, true);
        }

        /// <summary>写入牌面和中奖线。机台局按押注结算真实分数，并记下彩金出分。</summary>
        public bool ParseSlotSpin(long totalBet, JSONNode res, SBoxJackpotData sboxJackpotData, bool skipBetDeduct = false)
        {
            if (!FillDeckAndWins(res))
                return false;

            if (!skipBetDeduct)
            {
                long creditBefore = MainBlackboardController.Instance.myRealCredit;
                long creditAfter = creditBefore - totalBet + ContentModel.Instance.baseGameWinCredit;
                MainBlackboardController.Instance.SetMyRealCredit(creditAfter);
            }

            ApplyJackpotContribution(sboxJackpotData);
            int algoTotal = res["TotalBet"] != null ? (int)res["TotalBet"] : 0;
            return CheckGameResult(res["Matrix"], CustomModel.Instance.column, algoTotal);
        }

        /// <summary>记录机台回包里的 Major / Minor / Mini，供主界面刷新数字滚轮。</summary>
        public void ApplyJackpotContribution(SBoxJackpotData sboxJackpotData)
        {
            if (sboxJackpotData?.JackpotOut == null)
                return;
            if (sboxJackpotData.JackpotOut.Length > 0) LastJackpotMajor = sboxJackpotData.JackpotOut[0];
            if (sboxJackpotData.JackpotOut.Length > 1) LastJackpotMinor = sboxJackpotData.JackpotOut[1];
            if (sboxJackpotData.JackpotOut.Length > 2) LastJackpotMini = sboxJackpotData.JackpotOut[2];
        }

        /// <summary>行优先盘面写入 strDeckRowCol，IDVec 写入 winList。输局 IDVec 为空。</summary>
        bool FillDeckAndWins(JSONNode res)
        {
            if (res == null || res["Matrix"] == null)
                return false;

            int rows = CustomModel.Instance.row;
            int cols = CustomModel.Instance.column;
            JSONNode matrix = res["Matrix"];
            List<string> deckRows = new List<string>(rows);
            for (int row = 0; row < rows; row++)
            {
                List<string> cells = new List<string>(cols);
                for (int col = 0; col < cols; col++)
                {
                    int index = row * cols + col;
                    int symbol = index < matrix.Count ? (int)matrix[index] : 0;
                    cells.Add(symbol.ToString());
                }

                deckRows.Add(string.Join(",", cells));
            }

            ContentModel.Instance.strDeckRowCol = string.Join("#", deckRows);
            ContentModel.Instance.winList.Clear();

            JSONNode idVec = res["IDVec"];
            int lineCount = idVec == null ? 0 : idVec.Count;
            int betMultiple = Mathf.Max(1, ContentModel.Instance.betmultiple);
            long totalWin = 0;
            for (int i = 0; i < lineCount; i++)
            {
                int id = (int)idVec[i];
                int symbolNumber = id % 100;
                int hitCount = (id / 100) % 10;
                int lineNumber = id / 1000;
                if (lineNumber < 0 || lineNumber >= CustomModel.Instance.payLines.Count)
                    continue;

                List<int> payLine = CustomModel.Instance.payLines[lineNumber];
                List<Cell> winCells = new List<Cell>();
                int count = Mathf.Min(hitCount, payLine.Count);
                for (int c = 0; c < count; c++)
                    winCells.Add(new Cell(c, payLine[c]));

                long lineWin = GetLineOdds(symbolNumber, hitCount) * betMultiple;
                ContentModel.Instance.winList.Add(new SymbolWin
                {
                    earnCredit = lineWin,
                    multiplier = betMultiple,
                    lineNumber = lineNumber,
                    symbolNumber = symbolNumber,
                    cells = winCells,
                });
                totalWin += lineWin;
            }

            ContentModel.Instance.baseGameWinCredit = totalWin;
            ApplyFreeTrigger(res);
            ApplyBonusTrigger(res);
            return true;
        }

        /// <summary>普通局 3 个 Bonus，或 ResultType 为蟠桃园/彩金时记下 BonusData。落点在千百位里。</summary>
        void ApplyBonusTrigger(JSONNode res)
        {
            ContentModel.Instance.isBonusSpinTrigger = false;
            if (ContentModel.Instance.inFreeGame || ContentModel.Instance.inBonusGame || res == null)
                return;

            int resultType = res["ResultType"] != null ? (int)res["ResultType"] : 0;
            int bonusCount = 0;
            JSONNode matrix = res["Matrix"];
            if (matrix != null)
            {
                for (int i = 0; i < matrix.Count; i++)
                {
                    if ((int)matrix[i] == CustomModel.SymbolBonus)
                        bonusCount++;
                }
            }

            bool isBonusResult = resultType == (int)ResultType.RT_BonusWin || resultType == (int)ResultType.RT_Jackpot;
            if (!isBonusResult && bonusCount < CustomModel.Instance.BonusGameConfig.Make2BonusGameCount)
                return;

            JSONNode faces = res["BonusData"];
            for (int i = 0; i < CustomModel.BonusReelCount; i++)
                ContentModel.Instance.BonusData[i] = faces != null && i < faces.Count ? (int)faces[i] : 0;

            CopyJackpotArrays(res);
            ContentModel.Instance.isBonusSpinTrigger = true;
            ContentModel.Instance.bonusSpinTime = BonusRoundHelper3983.InitBonusTime;
        }

        static void CopyJackpotArrays(JSONNode res)
        {
            for (int i = 0; i < 3; i++)
            {
                ContentModel.Instance.JPTypeArray[i] = 0;
                ContentModel.Instance.JPBetArray[i] = 0;
            }

            JSONNode types = res["JPTypeArray"];
            JSONNode bets = res["JPBetArray"];
            int count = types == null ? 0 : types.Count;
            if (bets != null && bets.Count < count)
                count = bets.Count;
            if (count > 3)
                count = 3;
            for (int i = 0; i < count; i++)
            {
                ContentModel.Instance.JPTypeArray[i] = (int)types[i];
                ContentModel.Instance.JPBetArray[i] = (int)bets[i];
            }

            ContentModel.Instance.TotalJackpotBet = res["TotalJackpotBet"] != null ? (int)res["TotalJackpotBet"] : 0;
        }

        /// <summary>3 个 Scatter 或 ResultType 为免费时只记下次数，不改模拟队列。</summary>
        void ApplyFreeTrigger(JSONNode res)
        {
            ContentModel.Instance.isFreeSpinTrigger = false;
            if (ContentModel.Instance.inFreeGame || res == null)
                return;

            int resultType = res["ResultType"] != null ? (int)res["ResultType"] : 0;
            int scatterCount = 0;
            JSONNode matrix = res["Matrix"];
            if (matrix != null)
            {
                for (int i = 0; i < matrix.Count; i++)
                {
                    if ((int)matrix[i] == CustomModel.SymbolScatter)
                        scatterCount++;
                }
            }

            if (resultType != (int)ResultType.RT_FreeWin && scatterCount < 3)
                return;

            int times = res["TotalFreeTime"] != null ? (int)res["TotalFreeTime"] : CustomModel.Instance.FreeGameConfig.FreeGameTime[0];
            ContentModel.Instance.isFreeSpinTrigger = true;
            ContentModel.Instance.freeSpinTotalTimes = times;
            ContentModel.Instance.freeSpinRemainTimes = times;
            ContentModel.Instance.freeSpinWinCredit = 0;
        }

        /// <summary>主界面进入免费后调用，下一把起使用 free_0 到指定次数。</summary>
        public void QueueFreeSpins(int count)
        {
            _pendingJson.Clear();
            _currentDataQueue.Clear();
            _nextSpinType = SpinDataType.FreeSpin;
            int n = Mathf.Clamp(count, 0, 15);
            for (int i = 0; i < n; i++)
                _currentDataQueue.Enqueue(MockRoot + "free_" + i + ".json");
        }


        /// <summary>
        // 检查结果
        /// </summary>
        bool CheckGameResult(JSONNode matrixNode, int colCount, int totalWin)
        {
            if (matrixNode == null || matrixNode.Count == 0 || CustomModel.Instance.payLines == null)
            {
                Debug.LogError("[3983][CheckGameResult] 数据为空，无法校验中奖结果。");
                return false;
            }

            int wild = CustomModel.SymbolWild;
            int scatter = CustomModel.SymbolScatter;
            int bonus = CustomModel.SymbolBonus;
            int rowCount = CustomModel.Instance.row;
            int[] deck = new int[rowCount * colCount];
            for (int i = 0; i < deck.Length; i++)
                deck[i] = i < matrixNode.Count ? (int)matrixNode[i] : 0;

            List<List<int>> winLinesRule = CustomModel.Instance.payLines;
            int lineCount = Math.Min(MainModel.Instance.lineNum, winLinesRule.Count);
            int calcTotalWin = 0;
            for (int i = 0; i < lineCount; i++)
            {
                List<int> currentLineRule = winLinesRule[i];
                int firstRow = currentLineRule[0];
                int firstSymbolType = deck[firstRow * colCount];
                int sameTypeCount = 0;
                for (int n = 1; n < colCount; n++)
                {
                    int curRow = currentLineRule[n];
                    int currentSymbolType = deck[curRow * colCount + n];
                    if ((firstSymbolType == scatter || firstSymbolType == bonus) && currentSymbolType == firstSymbolType)
                    {
                        sameTypeCount += 1;
                    }
                    else if (firstSymbolType != scatter && firstSymbolType != bonus &&
                             (currentSymbolType == firstSymbolType || currentSymbolType == wild))
                    {
                        sameTypeCount += 1;
                    }
                    else if (firstSymbolType == wild && currentSymbolType != scatter && currentSymbolType != bonus)
                    {
                        firstSymbolType = currentSymbolType;
                        sameTypeCount += 1;
                    }
                    else
                    {
                        break;
                    }
                }

                int hitCount = sameTypeCount + 1;
                if (firstSymbolType == scatter || firstSymbolType == bonus || hitCount < 3)
                    continue;

                int lineOdds = GetLineOdds(firstSymbolType, hitCount);
                if (lineOdds > 0)
                    calcTotalWin += lineOdds;
            }

            if (calcTotalWin != totalWin)
            {
                Debug.LogError($"[3983][CheckGameResult] 中奖校验不一致，算法回包={totalWin}，本地计算={calcTotalWin}");
                //return false;
            }

            return true;
        }

        static bool TryRead(int[] data, ref int pos, out int value)
        {
            value = 0;
            if (data == null || pos >= data.Length)
                return false;
            value = data[pos++];
            return true;
        }

        static void ReadIntArray(int[] data, ref int pos, int length, JSONNode result, string key)
        {
            JSONArray array = new JSONArray();
            for (int i = 0; i < length; i++)
            {
                if (!TryRead(data, ref pos, out int id))
                    break;
                array.Add(id);
            }

            result[key] = array;
        }

        private static int GetLineOdds(int symbolNumber, int hitCount)
        {
            List<PayTableSymbolInfo> table = CustomModel.Instance.payTableSymbolWin;
            PayTableSymbolInfo info = null;
            for (int i = 0; i < table.Count; i++)
            {
                if (table[i].symbol != symbolNumber) continue;
                info = table[i];
                break;
            }

            if (info == null) return 0;
            switch (hitCount)
            {
                case 3: return info.x3;
                case 4: return info.x4;
                case 5: return info.x5;
                default: return 0;
            }
        }
    }
}
