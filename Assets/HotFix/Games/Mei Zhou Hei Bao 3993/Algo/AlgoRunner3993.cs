using PusherEmperorsRein;
using SBoxApi;
using SimpleJSON;
using SlotMaker;
using System;
using System.Collections;
using System.Text;
using UnityEngine;

namespace MeiZhouHeiBao_3993
{
    /// <summary>
    /// 3993 无滚轴跑局。只请求、解析、免费落库和 20102，不进滚轴和弹窗。
    /// </summary>
    public static class AlgoRunner3993
    {
        public const int GameId = 3993;

        public const int MaxVisibleRounds = 200;

        static string _error;
        static bool _active;
        static int _roundIndex;
        static Action<AlgoRoundRow> _onRound;
        static readonly StringBuilder _rowBuilder = new StringBuilder(256);

        public sealed class AlgoRoundRow
        {
            public string Summary;
            public string Detail;
        }

        public static void Shutdown()
        {
            if (!_active)
                return;
            _active = false;
            SBoxIdea.QuietCoinPushLog = false;
            EventCenter.Instance.RemoveEventListener<CoinPushSpinParseEventArgs>(SBoxEventHandle.SBOX_COIN_PUSH_SPIN_PARSE, OnParse);
            ContentModel.Instance.gameState = GameState.Idle;
        }

        public static bool TryPrepare(out string error)
        {
            error = null;
            var bets = SBoxModel.Instance.betList;
            if (bets == null || bets.Count == 0)
            {
                error = "没有押注列表";
                return false;
            }

            MainModel.Instance.lineNum = 25;
            MainModel.Instance.gameID = GameId;
            MainModel.Instance.gameName = "MeiZhouHeiBao3993";
            MainModel.Instance.contentMD = ContentModel.Instance;
            MainModel.Instance.cutomMD = CustomModel.Instance;

            ContentModel cm = ContentModel.Instance;
            if (cm.betIndex < 0 || cm.betIndex >= bets.Count)
                cm.betIndex = 0;
            cm.totalBet = bets[cm.betIndex];
            cm.betmultiple = (int)(cm.totalBet / MainModel.Instance.lineNum);
            return true;
        }

        /// <summary>
        /// 付费局打到 targetPaid 为止。触发的免费会在这一把里跑完，赠送局不计数。
        /// </summary>
        public static IEnumerator Run(int targetPaid, Func<bool> stopRequested, Action<int> onPaidCount, Action onRefreshStats, Action<string> onError, Action<AlgoRoundRow> onRound)
        {
            if (targetPaid <= 0)
                targetPaid = 100000;

            _ = ERPushMachineDataManager02.Instance;
            _ = MachineDataController3993.Instance;
            yield return null;

            _roundIndex = 0;
            _onRound = onRound;
            _active = true;
            EventCenter.Instance.AddEventListener<CoinPushSpinParseEventArgs>(SBoxEventHandle.SBOX_COIN_PUSH_SPIN_PARSE, OnParse);
            SBoxIdea.QuietCoinPushLog = true;
            int paid = 0;
            try
            {
                while (!stopRequested() && paid < targetPaid)
                {
                    yield return SpinOnce();
                    if (_error != null)
                    {
                        onError?.Invoke(_error);
                        yield break;
                    }

                    while (IsInFree())
                    {
                        yield return SpinOnce();
                        if (_error != null)
                        {
                            onError?.Invoke(_error);
                            yield break;
                        }
                    }

                    paid++;
                    onPaidCount?.Invoke(paid);
                    if (paid % 100 == 0)
                        onRefreshStats?.Invoke();
                }
            }
            finally
            {
                _onRound = null;
                Shutdown();
                onRefreshStats?.Invoke();
            }
        }

        static void OnParse(CoinPushSpinParseEventArgs e)
        {
            e.Result = MachineDataController3993.ParseCoinPushSpinPayload(e.Data, e.StartPos);
        }

        static bool IsInFree()
        {
            ContentModel cm = ContentModel.Instance;
            return cm.freeSpinTotalTimes > 0 && cm.freeSpinPlayTimes < cm.freeSpinTotalTimes;
        }

        static IEnumerator SpinOnce()
        {
            _error = null;
            ContentModel cm = ContentModel.Instance;
            bool giveRound = IsInFree();
            cm.gameState = giveRound ? GameState.FreeSpin : GameState.Spin;

            long totalBet = cm.totalBet;
            bool skipDeduct = giveRound || cm.SpinBetDeducted || cm.SuppressBetDeduct;
            if (!skipDeduct)
            {
                MainBlackboardController.Instance.MinusMyTempCredit(totalBet, false, false);
                cm.SpinBetDeducted = true;
            }

            bool done = false;
            JSONNode resNode = null;
            ERPushMachineDataManager02.Instance.RequestCoinPushSpin(res =>
            {
                try
                {
                    resNode = JSONNode.Parse((string)res);
                }
                catch (Exception e)
                {
                    _error = e.Message;
                }
                finally
                {
                    done = true;
                }
            });

            float deadline = Time.realtimeSinceStartup + 30f;
            while (!done && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (_error != null)
                yield break;
            if (!done || resNode == null)
            {
                _error = "20101 超时";
                yield break;
            }

            int code = resNode["code"] != null ? (int)resNode["code"] : -1;
            // data[0] 有时是游戏号 3993，不是失败码。正常局不拦这个值，这里同样放行。
            bool spinOk = code == 0 || code == GameId;
            if (!spinOk)
            {
                _error = code == -2 ? "算法卡积分不足" : $"20101 code={code}";
                yield break;
            }

            var jackpot = new SBoxJackpotData
            {
                Lottery = new int[3],
                JackpotOut = new int[3],
                Jackpotlottery = new int[3],
                JackpotOld = new int[3]
            };

            bool parsed;
            try
            {
                parsed = MachineDataController3993.Instance.ParseSlotSpin(totalBet, resNode, jackpot, skipDeduct);
            }
            catch (Exception e)
            {
                _error = e.Message;
                yield break;
            }

            if (!parsed)
            {
                _error = "解析校验失败";
                yield break;
            }

            _roundIndex++;
            _onRound?.Invoke(BuildRound(_roundIndex, resNode));

            yield return WaitPersist();
            if (_error != null)
                yield break;

            yield return WaitSpinEnd();
            if (_error != null)
                yield break;

            cm.SpinBetDeducted = false;
            cm.SuppressBetDeduct = false;
            if (cm.PendingAlgoFreeSettle && cm.freeSpinPlayTimes >= cm.freeSpinTotalTimes && cm.freeSpinTotalTimes > 0)
            {
                cm.PendingAlgoFreeSettle = false;
                FreeSpinSessionStoreG3993.FinishAndClearAll(false);
            }
        }

        static AlgoRoundRow BuildRound(int index, JSONNode res)
        {
            ContentModel cm = ContentModel.Instance;
            int openType = res["OpenType"] != null ? (int)res["OpenType"] : 0;
            int resultType = res["ResultType"] != null ? (int)res["ResultType"] : -1;
            long win = cm.isSmallGameTrigger ? cm.BonusBet + cm.TotalJackpotBet : cm.baseGameWinCredit;

            _rowBuilder.Clear();
            _rowBuilder.Append('#').Append(index).Append(' ');
            _rowBuilder.Append(openType == 1 ? "赠送" : "普通").Append(' ');
            _rowBuilder.Append(ResultName(resultType)).Append(" +").Append(win).Append("  ");
            AppendMatrix(_rowBuilder, cm.matrix);
            string summary = _rowBuilder.ToString();

            _rowBuilder.Clear();
            _rowBuilder.Append(summary);
            _rowBuilder.Append("\n赢线: ");
            AppendWinLines(_rowBuilder, cm.winList);
            if (res["IDVec"] != null)
            {
                _rowBuilder.Append("\nIDVec: ");
                AppendArray(_rowBuilder, res["IDVec"]);
            }
            if (res["BonusData"] != null)
            {
                _rowBuilder.Append("\nBonusData: ");
                AppendArray(_rowBuilder, res["BonusData"]);
            }
            if (res["TotalFreeTime"] != null)
                _rowBuilder.Append("\n免费次数: ").Append((int)res["TotalFreeTime"]).Append("  免费赢赔率: ").Append((int)res["TotalFreeBet"]);
            if (cm.freeSpinTotalTimes > 0)
                _rowBuilder.Append("\n免费进度: ").Append(cm.freeSpinPlayTimes).Append('/').Append(cm.freeSpinTotalTimes);
            if (res["WildData"] != null)
            {
                _rowBuilder.Append("\nWildData: ");
                AppendArray(_rowBuilder, res["WildData"]);
            }
            if (res["JPTypeArray"] != null)
            {
                _rowBuilder.Append("\n彩金档: ");
                AppendArray(_rowBuilder, res["JPTypeArray"]);
                _rowBuilder.Append("  彩金分: ");
                AppendArray(_rowBuilder, res["JPBetArray"]);
                _rowBuilder.Append("  合计: ").Append(cm.TotalJackpotBet);
            }

            return new AlgoRoundRow { Summary = summary, Detail = _rowBuilder.ToString() };
        }

        static void AppendMatrix(StringBuilder builder, int[] matrix)
        {
            if (matrix == null)
                return;
            int cols = 5;
            for (int i = 0; i < matrix.Length; i++)
            {
                if (i > 0)
                    builder.Append(i % cols == 0 ? " / " : ",");
                builder.Append(matrix[i]);
            }
        }

        static void AppendWinLines(StringBuilder builder, System.Collections.Generic.List<SymbolWin> winList)
        {
            if (winList == null || winList.Count == 0)
            {
                builder.Append("无");
                return;
            }

            for (int i = 0; i < winList.Count; i++)
            {
                SymbolWin win = winList[i];
                if (i > 0)
                    builder.Append(" | ");
                builder.Append("线").Append(win.lineNumber).Append(" 图标").Append(win.symbolNumber).Append(" +").Append(win.earnCredit);
            }
        }

        static void AppendArray(StringBuilder builder, JSONNode array)
        {
            if (array == null)
            {
                builder.Append("-");
                return;
            }

            for (int i = 0; i < array.Count; i++)
            {
                if (i > 0)
                    builder.Append(',');
                builder.Append((int)array[i]);
            }
        }

        static string ResultName(int resultType)
        {
            switch (resultType)
            {
                case 0: return "输";
                case 1: return "赢";
                case 2: return "免费";
                case 3: return "Bonus";
                case 4: return "彩金";
                case 5: return "联网彩金";
                default: return resultType.ToString();
            }
        }

        static IEnumerator WaitPersist()
        {
            while (true)
            {
                bool persistDone = false;
                bool persistOk = false;
                FreeSpinSessionStoreG3993.TryPersistOrClearSession(ok =>
                {
                    persistOk = ok;
                    persistDone = true;
                });

                float deadline = Time.realtimeSinceStartup + 30f;
                while (!persistDone && Time.realtimeSinceStartup < deadline)
                    yield return null;

                if (persistDone && persistOk)
                    yield break;

                DebugUtils.LogError("[G3993] 算法跑局：免费重连未写入，暂不发 20102");
                yield return new WaitForSecondsRealtime(1f);
            }
        }

        static IEnumerator WaitSpinEnd()
        {
            while (true)
            {
                bool done = false;
                bool ok = false;
                ERPushMachineDataManager02.Instance.RequestCoinPushSpinEnd(res =>
                {
                    try
                    {
                        JSONNode data = JSONNode.Parse((string)res);
                        ok = (int)data["code"] == 0;
                    }
                    catch (Exception e)
                    {
                        ok = false;
                        DebugUtils.LogError($"[G3993] 算法跑局 20102 解析失败: {e.Message}");
                    }
                    finally
                    {
                        done = true;
                    }
                });

                float deadline = Time.realtimeSinceStartup + 30f;
                while (!done && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (done && ok)
                    yield break;

                DebugUtils.LogError("[G3993] 算法跑局 20102 未成功，重发确认");
            }
        }
    }
}
