using MeiZhouHeiBao_3993;
using Newtonsoft.Json;
using SBoxApi;
using System;
using UnityEngine;

namespace HuoYanGongNiu_3995
{
    public static class FreeSpinSessionStoreG3995
    {
        /// <summary>
        /// 当前游戏 ID（朱再金币 1700）。
        /// </summary>
        public const int GameId = 3995;

        /// <summary>
        /// 生成免费局会话存档键，按「会话版本 + 游戏 ID + 玩家 ID」区分。
        /// </summary>
        //static string BuildKey(int playerId) => $"SlotFreeSpinSession_v{FreeSpinSessionSnapshotG3995.CurrentSessionVersion}_{GameId}_{playerId}";

        /// <summary> 免费重连存档：按游戏 ID 区分。 </summary>
        static string BuildKey() => $"SlotFreeSpinSession_v4_{GameId}";



        /// <summary>
        /// 异常 1.未确认触发、2.没有有效档，3.或本地进度超前于 20000 游标时回 -1，算法把赠送退回第一手。
        /// 正常 本地进度没有超前时，回最后一次 20101 的下标。
        /// </summary>
        public static int GetLastAckOrUnconfirmed(int playerId)
        {
            if (IsAlgoTriggerUnacked())
                return -1;
            var snap = TryLoad();
            if (snap == null || !IsSessionStillValid(snap) || snap.FreeSpinPlayTimes <= 0)
                return -1;
            var reset = SBoxIdea.LastResetData;
            if (reset != null && reset.HasFreePersistSnapshot && reset.FreePersistGameId == GameId
                && snap.FreeSpinPlayTimes > reset.FreePersistCurIdx)
                return -1;
            return snap.LastAck > 0 ? snap.LastAck : snap.FreeSpinPlayTimes;
        }



        /// <summary>
        /// 是否需要持久化当前免费局状态。
        /// </summary>
        /// <returns>
        /// true：仍在免费局流程中，或首帧已进入 FS 但尚未开转；
        /// false：无需保存。
        /// </returns>
        public static bool ShouldPersistSession()
        {
            var cm = ContentModel.Instance;
            if (cm.freeSpinTotalTimes <= 0)
                return false;

            if (cm.freeSpinPlayTimes < cm.freeSpinTotalTimes)
                return true;

            if (cm.freeSpinPlayTimes == 0 && cm.nextReelStripsIndex == "FS")
                return true;

            return false;
        }

        /// <summary>
        /// 是否应主动清除会话。
        /// </summary>
        /// <remarks>
        /// 当免费局已打完并且下一盘回到主游戏（BS）时，存档应删除。
        /// </remarks>
        public static bool ShouldClearSession()
        {
            var cm = ContentModel.Instance;
            return cm.freeSpinTotalTimes > 0 && cm.freeSpinPlayTimes >= cm.freeSpinTotalTimes && cm.nextReelStripsIndex == "BS";
        }

        /// <summary>
        /// 根据当前状态尝试保存或清除免费局会话。
        /// </summary>
        public static void TryPersistOrClearSession(Action<bool> onComplete = null)
        {
            if (ApplicationSettings.Instance.isMock)
            {
                DebugUtils.Log("[G3995] 跳过免费重连：Mock");
                onComplete?.Invoke(true);
                return;
            }

            if (!SQLitePlayerPrefs03.Instance.isInit)
            {
                bool mustSave = ShouldPersistSession();
                DebugUtils.LogError("[G3995] 跳过免费重连：SQLite 未初始化");
                onComplete?.Invoke(!mustSave);
                return;
            }

            string key = BuildKey();
            var cm = ContentModel.Instance;

            //判断是否保存免费奖
            if (ShouldClearSession() || !ShouldPersistSession())
            {
                //清除免费数据
                SQLitePlayerPrefs03.Instance.DeleteKey(key);
                DebugUtils.Log($"[G3995] 已清除免费重连 playTimes={cm.freeSpinPlayTimes}/{cm.freeSpinTotalTimes} next={cm.nextReelStripsIndex} pendingSettle={cm.PendingAlgoFreeSettle}");
                onComplete?.Invoke(true);
                return;
            }

            // 赠送下标。触发局 playTimes 仍是 0，不能把 0 当成已确认的赠送。
            int lastAck = cm.freeSpinPlayTimes > 0 ? cm.freeSpinPlayTimes : -1;

            var snap = new FreeSpinSessionSnapshotG3995
            {
                PlayerId = GameId,
                FreeSpinTotalTimes = cm.freeSpinTotalTimes,
                FreeSpinPlayTimes = cm.freeSpinPlayTimes,
                FreeSpinTotalWinCredit = cm.freeSpinTotalWinCredit,
                NewFreeOnceCredit = cm.newFreeOnceCredit,
                CurReelStripsIndex = cm.curReelStripsIndex,
                NextReelStripsIndex = cm.nextReelStripsIndex,
                BetIndex = cm.betIndex,
                BetMultiple = cm.betmultiple,
                TotalBet = cm.totalBet,
                GameNumberFreeSpinTrigger = cm.gameNumberFreeSpinTrigger,
                StrDeckRowCol = cm.strDeckRowCol,
                realCredit = cm.realCredit,


                curFreeCredit = cm.curFreeCredit,

                TotalPantherSymbolCount = cm.TotalPantherSymbolCount,

                SavedUtcMs = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };

            string json = JsonConvert.SerializeObject(snap);
            SQLitePlayerPrefs03.Instance.SetStringDurable(key, json, saved =>
            {
                if (!saved)
                    DebugUtils.LogError($"[G3995] 免费重连写入失败 playTimes={cm.freeSpinPlayTimes}/{cm.freeSpinTotalTimes} lastAck={lastAck} panther={cm.TotalPantherSymbolCount}");
                else
                    DebugUtils.Log($"[G3995] 免费重连已保存 playTimes={cm.freeSpinPlayTimes}/{cm.freeSpinTotalTimes} lastAck={lastAck} remain={cm.freeSpinTotalTimes - cm.freeSpinPlayTimes} panther={cm.TotalPantherSymbolCount}");
                onComplete?.Invoke(saved);
            });
        }

        /// <summary>
        /// 清除指定玩家的免费局本地会话。
        /// </summary>
        public static void Clear()
        {
            if (!SQLitePlayerPrefs03.Instance.isInit)
                return;
            SQLitePlayerPrefs03.Instance.DeleteKey(BuildKey());
        }

        /// <summary> 与算法回包不一致时清空免费相关运行时状态，回到主游戏。 </summary>
        public static void ResetContentModelFreeStateToBaseGame()
        {
            var cm = ContentModel.Instance;
            cm.freeSpinTotalTimes = 0;
            cm.freeSpinPlayTimes = 0;
            cm.freeSpinTotalWinCredit = 0;
            cm.curReelStripsIndex = "BS";
            cm.nextReelStripsIndex = "BS";
            cm.isFreeSpinTrigger = false;
            cm.isFreeSpinResult = false;
            cm.isFreeSpinAdd = false;
            cm.freeSpinAddNum = 0;
            cm.showFreeSpinRemainTime = 0;
            cm.gameNumberFreeSpinTrigger = 0;
            cm.PendingFreeSpinReconnectValidation = false;
            cm.newFreeOnceCredit.Clear();
            cm.realCredit = 0;


            //cm.wildNums = 0;
            //cm.curFreeCredit = 0;
            //cm.tempFreeTotalTimes = 0;
        }


        /// <summary>算法有免费数据，且触发局尚未被确认。 </summary>
        public static bool IsAlgoTriggerUnacked()
        {
            var reset = SBoxIdea.LastResetData;
            return reset != null && reset.FreePersistGameId == GameId && reset.IsTriggerUnacked;
        }

        /// <summary> 算法重启是否带有免费重连数据。 </summary>
        public static bool HasAlgoFreePersistSnapshot()
        {
            var reset = SBoxIdea.LastResetData;
            return reset != null && reset.FreePersistGameId == GameId && reset.HasFreePersistSnapshot;
        }


        /// <summary>
        /// 触发局未确认：丢掉本地「已在免费中」的进度，停在普通局。
        /// 押注沿用 20000，并标记本把不再扣展示分。
        /// </summary>
        public static void PrepareUnackedTriggerReplay()
        {
            var cm = ContentModel.Instance;
            ResetContentModelFreeStateToBaseGame();
            var reset = SBoxIdea.LastResetData;
            if (reset != null)
                ApplyAlgoBet(cm, reset);
            cm.SuppressBetDeduct = true;
            cm.SpinBetDeducted = true;
        }

        static void ApplyAlgoBet(ContentModel cm, SBoxResetData reset)
        {
            if (cm == null || reset == null || reset.FreePersistBet <= 0)
                return;
            int lineNum = MainModel.Instance.lineNum;
            cm.betmultiple = reset.FreePersistBet;
            long totalBet = (long)reset.FreePersistBet * lineNum;
            cm.totalBet = totalBet;
            var betList = SBoxModel.Instance.betList;
            if (betList == null)
                return;
            for (int i = 0; i < betList.Count; i++)
            {
                if (betList[i] == totalBet)
                {
                    cm.betIndex = i;
                    break;
                }
            }
        }

        /// <summary>
        /// 尝试读取指定玩家的免费局快照。
        /// </summary>
        /// <param name="playerId">玩家 ID。</param>
        /// <returns>有效快照返回对象；无数据或校验失败返回 null。</returns>
        public static FreeSpinSessionSnapshotG3995 TryLoad()
        {
            if (ApplicationSettings.Instance.isMock)
                return null;

            if (!SQLitePlayerPrefs03.Instance.isInit)
                return null;

            try
            {
                var snap = TryDeserialize();
                if (snap == null)
                    return null;
                if (snap.GameId != GameId)
                    return null;
                return snap;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[G3993] 免费重连反序列化失败: {e.Message}");
                return null;
            }
        }

        /// <summary> 读取数据库的免费重连数据 </summary>
        static FreeSpinSessionSnapshotG3995 TryDeserialize()
        {
            string json = SQLitePlayerPrefs03.Instance.GetString(BuildKey(), "");
            if (string.IsNullOrEmpty(json))
                return null;
            return JsonConvert.DeserializeObject<FreeSpinSessionSnapshotG3995>(json);
        }

        /// <summary> 本地数据是否带有免费重连数据 </summary>
        public static bool IsSessionStillValid(FreeSpinSessionSnapshotG3995 snap)
        {
            if (snap == null)
                return false;

            if (snap.PendingAlgoFreeSettle)
                return true;

            if (snap.FreeSpinTotalTimes <= 0)
                return false;

            if (snap.FreeSpinPlayTimes < snap.FreeSpinTotalTimes)
                return true;

            return snap.FreeSpinPlayTimes == 0 && snap.NextReelStripsIndex == "FS";
        }


        /// <summary> 正常重连：进度、赢分、押注、百搭和盘面字符串都用本地档。 </summary>
        public static void ApplyLocalSnapshot(FreeSpinSessionSnapshotG3995 snap)
        {
            if (snap == null)
                return;
            var cm = ContentModel.Instance;
            cm.freeSpinTotalTimes = snap.FreeSpinTotalTimes;
            cm.freeSpinPlayTimes = snap.FreeSpinPlayTimes;
            cm.freeSpinTotalWinCredit = snap.FreeSpinTotalWinCredit;
            cm.newFreeOnceCredit = snap.NewFreeOnceCredit;
            cm.triggerWinCredit = snap.TriggerWinCredit;
            cm.curReelStripsIndex = snap.CurReelStripsIndex;
            cm.nextReelStripsIndex = snap.NextReelStripsIndex;
            cm.gameNumberFreeSpinTrigger = snap.GameNumberFreeSpinTrigger;
            cm.TotalPantherSymbolCount = snap.TotalPantherSymbolCount;
            cm.PendingAlgoFreeSettle = snap.PendingAlgoFreeSettle;
            cm.showFreeSpinRemainTime = cm.freeSpinTotalTimes - cm.freeSpinPlayTimes;
            cm.curFreeCredit = snap.curFreeCredit;
            cm.realCredit = snap.realCredit;

            ContentModel.Instance.isSysCredit = true;

            if (snap.BetIndex >= 0 && SBoxModel.Instance.betList != null
                && snap.BetIndex < SBoxModel.Instance.betList.Count)
            {
                cm.betIndex = snap.BetIndex;
                cm.totalBet = SBoxModel.Instance.betList[cm.betIndex];
            }
            else
            {
                cm.totalBet = snap.TotalBet;
            }

            cm.betmultiple = snap.BetMultiple;
            //cm.wildData = snap.WildData != null && snap.WildData.Length > 0
            //    ? (int[])snap.WildData.Clone()
            //    : Array.Empty<int>();
            if (!string.IsNullOrEmpty(snap.StrDeckRowCol))
                cm.strDeckRowCol = snap.StrDeckRowCol;
        }

        /// <summary>
        /// 异常重连：只用 20200 同步后的游标。游标还没回到就直接返回，不用退回前的 20000 下标。
        /// </summary>
        public static void ApplyAlgoProgressToContentModel()
        {
            var cm = ContentModel.Instance;
            var reset = SBoxIdea.LastResetData;
            if (reset == null || reset.FreePersistGameId != GameId || !reset.HasFreePersistSnapshot)
                return;

            int playTimes = SBoxIdea.LastGameSwitchSyncedFreeIdx;
            if (playTimes < 0)
                return;
            if (reset.FreePersistTotalTimes > 0 && playTimes > reset.FreePersistTotalTimes)
                playTimes = reset.FreePersistTotalTimes;

            cm.freeSpinTotalTimes = reset.FreePersistTotalTimes;
            cm.freeSpinPlayTimes = playTimes;
            cm.showFreeSpinRemainTime = reset.FreePersistTotalTimes - playTimes;
            bool inFree = playTimes < reset.FreePersistTotalTimes;
            cm.PendingAlgoFreeSettle = !inFree && playTimes > 0;
            cm.nextReelStripsIndex = inFree ? "FS" : "BS";
            cm.curReelStripsIndex = inFree && playTimes > 0 ? "FS" : "BS";

            ApplyAlgoBet(cm, reset);
            cm.freeSpinTotalWinCredit = 0;
            cm.TotalPantherSymbolCount = 0;
            cm.triggerWinCredit = (long)reset.FreePersistBet * reset.BaseGameWinCredit;

            DebugUtils.Log($"[G3995] 按同步游标从算法恢复 playTimes={cm.freeSpinPlayTimes}/{cm.freeSpinTotalTimes} remain={cm.showFreeSpinRemainTime} pendingSettle={cm.PendingAlgoFreeSettle} triggerLine={cm.triggerWinCredit}");
        }

        /// <summary>
        /// 免费已结束：删本地免费数据、清算法免费数据。
        /// resetRuntime 为 false 时保留 ContentModel（结算弹窗还要读次数和赢分）。
        /// </summary>
        public static void FinishAndClearAll(bool resetRuntime = true)
        {
            Clear();
            SBoxIdea.ClearFreePersistSnapshot();
            if (resetRuntime)
                ResetContentModelFreeStateToBaseGame();
        }
    }
}
