using System.Collections;
using System.Collections.Generic;
using FairyGUI;
using UnityEngine;

namespace MeiHouWang_3983
{
    /// <summary>大奖 15 轴。开局为空盘，轮次 00 在第一次重转落下，其余按千百位落下。</summary>
    public class RewardRoll3983
    {
        public const int ReelCount = 15;
        public const int ElementPerReel = 4;
        const float SpecialLandHold = 1.5f;

        readonly RewardMgr3983 _rewardMgr;
        public FguiPoolHelper Pool { get; private set; }
        readonly List<RewardElement3983>[] _elements = new List<RewardElement3983>[ReelCount];
        readonly bool[] _elementBoxRoll = new bool[ReelCount];
        readonly bool[] _elementBoxBonus = new bool[ReelCount];
        readonly bool[] _lockedBeforeSpin = new bool[ReelCount];
        readonly List<List<int>> _plan = new List<List<int>>();
        readonly int[] _bonusScores = new int[ReelCount];
        readonly int[] _gainedMultiplier = new int[ReelCount];
        readonly int[] _startBackRollCount = new int[ReelCount];
        readonly int[] _finishBackRollCount = new int[ReelCount];
        readonly List<int> _singleBonus = new List<int>();
        readonly List<int> _pendingMultipliers = new List<int>();

        bool _ready;
        int _rollEndCount;
        int _bonusRoundSpinIndex;
        int _landedThisSpin;
        bool _didRollThisSpin;
        bool _isAuto = true;

        public RewardRoll3983(GComponent root, RewardMgr3983 rewardMgr)
        {
            _rewardMgr = rewardMgr;
            for (int n = 0; n < ReelCount; n++)
                _elements[n] = new List<RewardElement3983>(ElementPerReel);

            GComponent reels = root.GetChild("reels")?.asCom;
            if (reels == null)
            {
                Debug.LogError("[3983][RewardRoll] 找不到 reels");
                return;
            }

            _ready = true;

            for (int i = 0; i < ReelCount; i++)
            {
                GComponent reel = reels.GetChild("reel" + (i + 1))?.asCom;
                GComponent symbols = reel?.GetChild("symbols")?.asCom;
                if (symbols == null)
                {
                    Debug.LogError($"[3983][RewardRoll] reel{i + 1} 找不到 symbols");
                    continue;
                }

                _elements[i].Clear();
                for (int k = 0; k < ElementPerReel; k++)
                {
                    GComponent el = symbols.GetChild("rollElement" + (k + 1))?.asCom;
                    if (el == null)
                    {
                        Debug.LogError($"[3983][RewardRoll] reel{i + 1} 找不到 rollElement{k + 1}");
                        continue;
                    }

                    _elements[i].Add(new RewardElement3983(el, this));
                }
            }
        }

        public void SetPool(FguiPoolHelper pool)
        {
            Pool = pool;
        }

        public void Init()
        {
            for (int i = 0; i < ReelCount; i++)
            {
                for (int j = 0; j < _elements[i].Count; j++)
                    _elements[i][j].Init(i, j);
            }
        }

        public void InitRoll(IList<int> bonusData)
        {
            _plan.Clear();
            _plan.AddRange(BonusRoundHelper3983.Build(bonusData));
            for (int i = 0; i < ReelCount; i++)
            {
                _bonusScores[i] = bonusData != null && i < bonusData.Count ? bonusData[i] : 0;
                _gainedMultiplier[i] = 0;
                _lockedBeforeSpin[i] = false;
                _elementBoxRoll[i] = false;
                _elementBoxBonus[i] = false;
                for (int j = 0; j < _elements[i].Count; j++)
                {
                    _elements[i][j].Init(i, j);
                    _elements[i][j].SetBlank();
                }
            }

            _bonusRoundSpinIndex = 0;
            _pendingMultipliers.Clear();
            PrepareNextSpin();
        }

        /// <summary>离场清空锁定与落地 Spine，把对象还回池。</summary>
        public void ResetBoard()
        {
            _plan.Clear();
            _singleBonus.Clear();
            _pendingMultipliers.Clear();
            _bonusRoundSpinIndex = 0;
            _rollEndCount = 0;
            _landedThisSpin = 0;
            _didRollThisSpin = false;
            _isAuto = true;
            for (int i = 0; i < ReelCount; i++)
            {
                _bonusScores[i] = 0;
                _gainedMultiplier[i] = 0;
                _lockedBeforeSpin[i] = false;
                _elementBoxRoll[i] = false;
                _elementBoxBonus[i] = false;
                _startBackRollCount[i] = 0;
                _finishBackRollCount[i] = 0;
                for (int j = 0; j < _elements[i].Count; j++)
                {
                    _elements[i][j].Init(i, j);
                    _elements[i][j].SetBlank();
                }
            }
        }

        public void Update(float dt)
        {
            for (int i = 0; i < ReelCount; i++)
            {
                for (int j = 0; j < _elements[i].Count; j++)
                    _elements[i][j].Update(dt);
            }
        }

        public void StartRoll()
        {
            if (!_ready)
            {
                _rewardMgr.GameEnd();
                return;
            }

            InitData();
            bool anyRolling = false;
            for (int i = 0; i < ReelCount; i++)
            {
                if (_elementBoxBonus[i])
                    continue;
                anyRolling = true;
                _elementBoxRoll[i] = true;
                for (int j = 0; j < _elements[i].Count; j++)
                    _elements[i][j].StartRoll();
            }

            _didRollThisSpin = anyRolling;
            if (!anyRolling)
                RollEnd();
        }

        public void StopRoll()
        {
            if (!_isAuto)
                return;
            int index = GetCanStopIndex();
            if (index >= ReelCount)
                return;
            _rewardMgr.Delay(0.2f, () => Stop(index));
        }

        public void ManualStop()
        {
            _isAuto = false;
            for (int i = 0; i < ReelCount; i++)
                Stop(i);
        }

        public void StartBackRoll(int wheelIndex)
        {
            if (wheelIndex < 0 || wheelIndex >= ReelCount)
                return;
            _startBackRollCount[wheelIndex] += 1;
            if (_startBackRollCount[wheelIndex] == ElementPerReel)
                StopRoll();
        }

        public void BackRollEnd(int wheelIndex)
        {
            if (wheelIndex < 0 || wheelIndex >= ReelCount)
                return;

            _finishBackRollCount[wheelIndex] += 1;
            if (_finishBackRollCount[wheelIndex] < ElementPerReel)
                return;

            _rollEndCount += 1;
            if (_elementBoxBonus[wheelIndex])
            {
                bool isMultiplier = ContentModel.GetBonusKind(_bonusScores[wheelIndex]) == ContentModel.BonusKindMultiplier;
                if (isMultiplier)
                {
                    _pendingMultipliers.Add(wheelIndex);
                    PlayMultiplierStart(wheelIndex);
                }
                else
                {
                    Refresh(wheelIndex);
                    PlayStoppedSpine(wheelIndex);
                }

                if (_landedThisSpin > 0)
                    _rewardMgr.UpdateBonusTime(BonusRoundHelper3983.InitBonusTime);
            }

            if (_rollEndCount >= ReelCount)
            {
                _pendingMultipliers.Sort();
                if (HasNewMultiplierOrJackpot())
                    _rewardMgr.Delay(SpecialLandHold, ResolveMultipliersThenEnd);
                else
                    ResolveMultipliersThenEnd();
            }
        }

        public long Settle(int mini, int minor, int major)
        {
            long total = 0;
            for (int i = 0; i < ReelCount; i++)
            {
                if (!_elementBoxBonus[i] || _bonusScores[i] <= 0)
                    continue;
                int kind = ContentModel.GetBonusKind(_bonusScores[i]);
                int tail = ContentModel.GetBonusTail(_bonusScores[i]);
                if (kind == ContentModel.BonusKindJackpot)
                {
                    int jackpot = LookupJackpotBet(tail);
                    if (jackpot <= 0)
                        jackpot = tail == 1 ? minor : tail == 2 ? mini : major;
                    total += jackpot;
                }
                else
                {
                    int mult = _gainedMultiplier[i];
                    total += ContentModel.GetBonusCredit(_bonusScores[i]) * (mult <= 0 ? 1 : mult);
                }
            }

            return total;
        }

        public List<int> LockedCells()
        {
            var cells = new List<int>();
            for (int i = 0; i < ReelCount; i++)
            {
                if (_elementBoxBonus[i] && _bonusScores[i] > 0)
                    cells.Add(i);
            }

            return cells;
        }

        public bool IsCreditCell(int index)
        {
            return index >= 0
                && index < ReelCount
                && _elementBoxBonus[index]
                && ContentModel.GetBonusKind(_bonusScores[index]) == ContentModel.BonusKindCredit;
        }

        /// <summary>没被乘过的奖金不显示倍数数字，结算时跳过合并。</summary>
        public bool NeedsCreditMerge(int index)
        {
            if (!IsCreditCell(index) || _elements[index].Count == 0)
                return false;
            if (_gainedMultiplier[index] <= 1)
                return false;
            return _elements[index][0].HasMultiplierNumber();
        }

        /// <summary>奖金图标收集：倍数并进分数。倍数为 1 时跳过。</summary>
        public IEnumerator PlayCreditMerge(int index)
        {
            if (!NeedsCreditMerge(index) || _elements[index].Count == 0)
                yield break;
            int mult = _gainedMultiplier[index];
            int total = ContentModel.GetBonusCredit(_bonusScores[index]) * mult;
            yield return _elements[index][0].MergeCreditScore(true, total);
        }

        public void PlayCollect(int index)
        {
            if (index < 0 || index >= ReelCount || _elements[index].Count == 0)
                return;
            _elements[index][0].PlayCollect(CustomModel.BonusRewardPrefab(_bonusScores[index]));
        }

        public GComponent TakeScore(int index)
        {
            if (index < 0 || index >= ReelCount || _elements[index].Count == 0)
                return null;
            return _elements[index][0].TakeScoreForFly();
        }

        public void ReturnFlyingScore(GComponent num)
        {
            if (num == null || num.isDisposed)
                return;
            num.RemoveFromParent();
            FguiGObjectPoolHelper pool = FguiGObjectPoolHelper.Instance;
            if (pool != null)
                pool.ReturnObject(num);
        }

        public void MarkCollected(int index)
        {
            if (index < 0 || index >= ReelCount || _elements[index].Count == 0)
                return;
            _elements[index][0].SetCollected(_bonusScores[index]);
        }

        public void Dispose()
        {
            for (int i = 0; i < ReelCount; i++)
            {
                for (int j = 0; j < _elements[i].Count; j++)
                    _elements[i][j].Dispose();
            }
        }

        /// <summary>倍数发完奖励后，卸掉倍数动画，按同一尾数变成奖金图标。</summary>
        void ConvertMultiplierToCredit(int index)
        {
            if (index < 0 || index >= ReelCount || _elements[index].Count == 0)
                return;
            if (ContentModel.GetBonusKind(_bonusScores[index]) != ContentModel.BonusKindMultiplier)
                return;

            _bonusScores[index] -= 10000;
            _gainedMultiplier[index] = 0;
            _elements[index][0].PlayLandSpine(
                CustomModel.BonusRewardPrefab(_bonusScores[index]),
                _bonusScores[index],
                0);
        }

        void ApplyMultiplier(int wheelIndex)
        {
            for (int i = 0; i < ReelCount; i++)
            {
                if (i == wheelIndex || !_elementBoxBonus[i])
                    continue;
                int kind = ContentModel.GetBonusKind(_bonusScores[i]);
                bool sameSpinMultiplier = kind == ContentModel.BonusKindMultiplier && !_lockedBeforeSpin[i];
                if (sameSpinMultiplier)
                    continue;
                if (kind != ContentModel.BonusKindCredit && kind != ContentModel.BonusKindMultiplier)
                    continue;
                _gainedMultiplier[i] = _gainedMultiplier[i] <= 0 ? 2 : _gainedMultiplier[i] + 1;
                if (kind == ContentModel.BonusKindCredit)
                    Refresh(i);
            }

            _gainedMultiplier[wheelIndex] = 0;
        }

        static int LookupJackpotBet(int jpType)
        {
            int[] types = ContentModel.Instance.JPTypeArray;
            int[] bets = ContentModel.Instance.JPBetArray;
            if (types == null || bets == null)
                return 0;
            int count = types.Length < bets.Length ? types.Length : bets.Length;
            for (int i = 0; i < count; i++)
            {
                if (types[i] == jpType)
                    return bets[i];
            }

            return 0;
        }

        void Refresh(int index)
        {
            if (_elements[index].Count == 0)
                return;
            _elements[index][0].SetScore(_bonusScores[index], _gainedMultiplier[index]);
        }

        void PlayStoppedSpine(int index)
        {
            if (index < 0 || index >= ReelCount || _elements[index].Count == 0)
                return;

            _elements[index][0].PlayLandSpine(
                CustomModel.BonusRewardPrefab(_bonusScores[index]),
                _bonusScores[index],
                _gainedMultiplier[index]);
        }

        void PlayMultiplierStart(int index)
        {
            if (index < 0 || index >= ReelCount || _elements[index].Count == 0)
                return;
            _elements[index][0].PlayMultiplierStart(CustomModel.BonusRewardPrefab(_bonusScores[index], true));
        }

        bool HasNewMultiplierOrJackpot()
        {
            for (int i = 0; i < ReelCount; i++)
            {
                if (!_elementBoxBonus[i] || _lockedBeforeSpin[i] || _bonusScores[i] <= 0)
                    continue;
                int kind = ContentModel.GetBonusKind(_bonusScores[i]);
                if (kind == ContentModel.BonusKindMultiplier || kind == ContentModel.BonusKindJackpot)
                    return true;
            }

            return false;
        }

        void ResolveMultipliersThenEnd()
        {
            if (_pendingMultipliers.Count == 0)
            {
                RollEnd();
                return;
            }

            int index = _pendingMultipliers[0];
            _pendingMultipliers.RemoveAt(0);
            var creditIndexes = new List<int>();
            List<Vector2> creditCenters = CreditCenters(index, creditIndexes);
            _rewardMgr.PlayMultiplierFly(CellCenter(index), creditIndexes, creditCenters, ApplyOneCredit,
                () => PlayMultiplierState(index, "win"), () =>
            {
                float win2Length = PlayMultiplierState(index, "win2");
                float peachLength = _rewardMgr.PlayClosingPeach(CellCenter(index));
                float wait = win2Length > peachLength ? win2Length : peachLength;
                _rewardMgr.Delay(wait, () =>
                {
                    ConvertMultiplierToCredit(index);
                    ResolveMultipliersThenEnd();
                });
            });
        }

        public bool IsJackpotCell(int index)
        {
            return index >= 0
                && index < ReelCount
                && _elementBoxBonus[index]
                && ContentModel.GetBonusKind(_bonusScores[index]) == ContentModel.BonusKindJackpot;
        }

        public int JackpotTail(int index)
        {
            if (!IsJackpotCell(index))
                return 0;
            return ContentModel.GetBonusTail(_bonusScores[index]);
        }

        public int CellPayout(int index, int mini, int minor, int major)
        {
            if (index < 0 || index >= ReelCount || !_elementBoxBonus[index] || _bonusScores[index] <= 0)
                return 0;
            int kind = ContentModel.GetBonusKind(_bonusScores[index]);
            int tail = ContentModel.GetBonusTail(_bonusScores[index]);
            if (kind == ContentModel.BonusKindJackpot)
            {
                int jackpot = LookupJackpotBet(tail);
                if (jackpot <= 0)
                    jackpot = tail == 1 ? minor : tail == 2 ? mini : major;
                return jackpot;
            }

            if (kind != ContentModel.BonusKindCredit)
                return 0;
            int mult = _gainedMultiplier[index];
            return ContentModel.GetBonusCredit(_bonusScores[index]) * (mult <= 0 ? 1 : mult);
        }

        public Vector2 CellGlobal(int index)
        {
            if (index < 0 || index >= ReelCount || _elements[index].Count == 0)
                return Vector2.zero;
            return _elements[index][0].GlobalCenter();
        }

        public Vector2 CellCenter(int index)
        {
            GComponent page = _rewardMgr.Page;
            if (page == null || index < 0 || index >= ReelCount || _elements[index].Count == 0)
                return Vector2.zero;
            return _elements[index][0].CenterIn(page);
        }

        List<Vector2> CreditCenters(int multiplierIndex, List<int> indexes)
        {
            var centers = new List<Vector2>();
            GComponent page = _rewardMgr.Page;
            if (page == null)
                return centers;
            for (int i = 0; i < ReelCount; i++)
            {
                if (i == multiplierIndex || !_elementBoxBonus[i] || _elements[i].Count == 0)
                    continue;
                if (ContentModel.GetBonusKind(_bonusScores[i]) != ContentModel.BonusKindCredit)
                    continue;
                indexes?.Add(i);
                centers.Add(_elements[i][0].CenterIn(page));
            }

            return centers;
        }

        void ApplyOneCredit(int creditIndex)
        {
            if (creditIndex < 0 || creditIndex >= ReelCount || !_elementBoxBonus[creditIndex])
                return;
            if (ContentModel.GetBonusKind(_bonusScores[creditIndex]) != ContentModel.BonusKindCredit)
                return;
            _gainedMultiplier[creditIndex] = _gainedMultiplier[creditIndex] <= 0 ? 2 : _gainedMultiplier[creditIndex] + 1;
            Refresh(creditIndex);
        }

        float PlayMultiplierState(int index, string stateName)
        {
            if (index < 0 || index >= ReelCount || _elements[index].Count == 0)
                return 0.8f;
            return _elements[index][0].PlayState(stateName);
        }

        void InitData()
        {
            for (int i = 0; i < ReelCount; i++)
            {
                _elementBoxRoll[i] = false;
                _startBackRollCount[i] = 0;
                _finishBackRollCount[i] = 0;
            }

            _rollEndCount = 0;
            _landedThisSpin = 0;
            _didRollThisSpin = false;
            _pendingMultipliers.Clear();
            for (int i = 0; i < ReelCount; i++)
                _lockedBeforeSpin[i] = _elementBoxBonus[i];
            for (int i = 0; i < ReelCount; i++)
            {
                if (_elementBoxBonus[i])
                    _rollEndCount += 1;
            }

            for (int i = 0; i < ReelCount; i++)
            {
                if (_elementBoxBonus[i])
                    continue;
                for (int j = 0; j < _elements[i].Count; j++)
                    _elements[i][j].InitData();
            }

            _isAuto = true;
        }

        int GetCanStopIndex()
        {
            for (int i = 0; i < ReelCount; i++)
            {
                if (_elementBoxRoll[i])
                    return i;
            }

            return ReelCount;
        }

        void Stop(int wheelIndex)
        {
            if (wheelIndex < 0 || wheelIndex >= ReelCount || !_elementBoxRoll[wheelIndex])
                return;

            _elementBoxRoll[wheelIndex] = false;
            bool landBonus = Contains(_singleBonus, wheelIndex);
            if (landBonus)
            {
                _elementBoxBonus[wheelIndex] = true;
                _singleBonus.Remove(wheelIndex);
                _landedThisSpin++;
            }

            for (int j = 0; j < _elements[wheelIndex].Count; j++)
            {
                RewardElement3983 element = _elements[wheelIndex][j];
                if (j == 0)
                {
                    if (landBonus)
                        element.SetScore(
                            _bonusScores[wheelIndex],
                            0,
                            ContentModel.GetBonusKind(_bonusScores[wheelIndex]) == ContentModel.BonusKindMultiplier);
                    else
                        element.SetBlank();
                }

                element.StartStopRoll();
            }
        }

        bool IsBoardFull()
        {
            for (int i = 0; i < ReelCount; i++)
            {
                if (!_elementBoxBonus[i])
                    return false;
            }

            return true;
        }

        void RollEnd()
        {
            if (_rewardMgr.BonusTime <= 0 || IsBoardFull())
            {
                _rewardMgr.GameEnd();
                return;
            }

            PrepareNextSpin();
            if (!_rewardMgr.IsGameOver)
                _rewardMgr.Ready2Start();
        }

        void PrepareNextSpin()
        {
            _singleBonus.Clear();
            if (_bonusRoundSpinIndex >= _plan.Count)
                return;

            List<int> thisSpin = _plan[_bonusRoundSpinIndex++];
            if (thisSpin == null)
                return;
            for (int i = 0; i < thisSpin.Count; i++)
            {
                int index = thisSpin[i];
                if (index < 0 || index >= ReelCount || _bonusScores[index] <= 0 || _elementBoxBonus[index])
                    continue;
                _singleBonus.Add(index);
            }
        }

        static bool Contains(List<int> list, int value)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == value)
                    return true;
            }

            return false;
        }
    }
}
