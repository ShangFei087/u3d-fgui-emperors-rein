using System;
using System.Collections;
using System.Collections.Generic;
using FairyGUI;
using GameMaker;
using SlotMaker;
using UnityEngine;
using UnityEngine.Events;

namespace MeiHouWang_3983
{
    public class RewardMgr3983
    {
        const float AutoStopDelay = 1.2f;
        const float NextRollDelay = 1.5f;
        /// <summary>收集时奖金飞到赢分框的时间（秒）。</summary>
        const float CollectFlyTime = 0.4f;
        /// <summary>收集时奖金飞到赢分框的侧向弯曲。0 为直线。</summary>
        const float CollectFlyArc = 180f;
        const float WinBorderShowTime = 0.45f;

        GComponent _root;
        GComponent _pageRoot;
        MonoHelper _monoHelper;
        RewardRoll3983 _rewardRoll;
        GTextField _txtRemainTime;
        readonly UnityAction _onUpdate;
        readonly List<Coroutine> _delayCos = new List<Coroutine>();

        bool _isStartRoll;
        bool _waitingAutoStop;
        float _timer;
        int _bonusTime = 3;
        bool _updateRegistered;
        int _jackpotMini;
        int _jackpotMinor;
        int _jackpotMajor;
        PanelController3983 _panel;

        public bool IsGameOver { get; private set; }
        public bool IsRolling => _isStartRoll && !IsGameOver;
        public int BonusTime => _bonusTime;
        public GComponent Page => _pageRoot;

        BonusMultiplierFly3983 _multiplierFly;

        public RewardMgr3983()
        {
            _onUpdate = OnUpdate;
        }

        public void Init(GComponent rewardSlotMachine, GComponent pageRoot, MonoHelper monoHelper, FguiPoolHelper pool)
        {
            _pageRoot = pageRoot;
            _monoHelper = monoHelper;
            if (_root != rewardSlotMachine || _rewardRoll == null)
            {
                _rewardRoll?.Dispose();
                _root = rewardSlotMachine;
                _rewardRoll = new RewardRoll3983(_root, this);
                _rewardRoll.Init();
            }

            _rewardRoll?.SetPool(pool);
        }

        public void SetPanel(PanelController3983 panel)
        {
            _panel = panel;
        }

        public void SetVisible(bool visible)
        {
            if (_root != null)
                _root.visible = visible;
        }

        /// <summary>大奖结束：停协程、还池、清空盘面。</summary>
        public void ResetBoard()
        {
            _multiplierFly?.Cancel();
            StopAllDelays();
            RegisterUpdate(false);
            IsGameOver = true;
            _isStartRoll = false;
            _waitingAutoStop = false;
            _rewardRoll?.ResetBoard();
        }

        public void SetJackpot(int mini, int minor, int major)
        {
            _jackpotMini = mini;
            _jackpotMinor = minor;
            _jackpotMajor = major;
        }

        public void Enter(IList<int> bonusData)
        {
            if (_rewardRoll == null)
            {
                Debug.LogError("[3983][RewardMgr] RewardRoll 未初始化");
                ContentModel.Instance.isBonusFinish = true;
                return;
            }

            IsGameOver = false;
            _isStartRoll = false;
            _waitingAutoStop = false;
            _timer = 0f;
            BindRemainTime();
            UpdateBonusTime(BonusRoundHelper3983.InitBonusTime);
            _rewardRoll.InitRoll(bonusData);
            RegisterUpdate(true);
        }

        public void StartRoll()
        {
            if (IsGameOver || _isStartRoll)
                return;

            StopAllDelays();
            _isStartRoll = true;
            _timer = 0f;
            _waitingAutoStop = true;
            UpdateBonusTime(_bonusTime - 1);
            _rewardRoll.StartRoll();
            SetSpinButtonRolling();
        }

        public void Ready2Start()
        {
            if (IsGameOver)
                return;

            _isStartRoll = false;
            _waitingAutoStop = false;
            SetSpinButtonStop();
            Delay(NextRollDelay, () =>
            {
                if (!IsGameOver && !_isStartRoll)
                    StartRoll();
            });
        }

        public void StartStop(bool isAuto = true)
        {
            _waitingAutoStop = false;
            if (isAuto)
                _rewardRoll.StopRoll();
            else
                _rewardRoll.ManualStop();
        }

        public void GameEnd()
        {
            if (IsGameOver)
                return;

            IsGameOver = true;
            _isStartRoll = false;
            _waitingAutoStop = false;
            StopAllDelays();
            RegisterUpdate(false);
            ContentModel.Instance.bonusWinCredit = _rewardRoll != null
                ? _rewardRoll.Settle(_jackpotMini, _jackpotMinor, _jackpotMajor)
                : 0;
            SetSpinButtonStop();
            if (_monoHelper == null || _rewardRoll == null)
            {
                ContentModel.Instance.isBonusFinish = true;
                return;
            }

            Coroutine collect = _monoHelper.StartCoroutine(CollectSymbols());
            if (collect != null)
                _delayCos.Add(collect);
        }

        IEnumerator CollectSymbols()
        {
            yield return new WaitForSeconds(0.4f);
            List<int> cells = _rewardRoll.LockedCells();
            for (int i = 0; i < cells.Count; i++)
            {
                int index = cells[i];
                if (!_rewardRoll.NeedsCreditMerge(index))
                    continue;
                yield return _rewardRoll.PlayCreditMerge(index);
                yield return new WaitForSeconds(0.15f);
            }

            for (int i = 0; i < cells.Count; i++)
            {
                int index = cells[i];
                int score = _rewardRoll.CellPayout(index, _jackpotMini, _jackpotMinor, _jackpotMajor);
                if (_rewardRoll.IsCreditCell(index))
                    yield return FlyCreditToWin(index, score);
                else if (_rewardRoll.IsJackpotCell(index))
                    yield return ShowJackpotThenScore(index, score, _rewardRoll.JackpotTail(index));
            }

            _panel?.HideSgWinBorder();
            ContentModel.Instance.isBonusFinish = true;
        }

        IEnumerator FlyCreditToWin(int index, int score)
        {
            GComponent scoreNum = _rewardRoll?.TakeScore(index);
            _rewardRoll?.MarkCollected(index);
            GComponent frame = _pageRoot?.GetChild("anchorRewardFrame")?.asCom;
            GComponent trail = null;
            bool arrived = frame == null || _rewardRoll?.Pool == null;
            if (!arrived)
            {
                trail = _rewardRoll.Pool.GetObject(TagPoolObject.EffectTrail, BonusMultiplierFly3983.TailPath)?.asCom;
                if (trail == null)
                {
                    arrived = true;
                }
                else
                {
                    ResetTrail(trail);
                    Vector2 from = frame.GlobalToLocal(_rewardRoll.CellGlobal(index));
                    Vector2 to = WinBorderInFrame(frame);
                    frame.AddChild(trail);
                    trail.touchable = false;
                    trail.SetPivot(0.5f, 0.5f, true);
                    trail.SetXY(from.x, from.y);
                    if (scoreNum != null)
                    {
                        trail.AddChild(scoreNum);
                        scoreNum.SetPivot(0.5f, 0.5f, true);
                        scoreNum.SetXY(0f, 0f);
                        scoreNum.SetScale(1f, 1f);
                    }
                    BonusMultiplierFly3983.FlyAlongCurve(trail, from, to, CollectFlyTime, CollectFlyArc, () => arrived = true);
                }
            }

            float elapsed = 0f;
            while (!arrived && elapsed < CollectFlyTime + 0.3f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            _rewardRoll?.ReturnFlyingScore(scoreNum);
            if (trail != null && _rewardRoll?.Pool != null)
            {
                GTween.Kill(trail);
                _rewardRoll.Pool.ReturnToPool(TagPoolObject.EffectTrail, trail.name, trail);
            }

            _panel?.ShowSgWinBorder();
            AddWin(score);
            yield return new WaitForSeconds(WinBorderShowTime);
            _panel?.HideSgWinBorder();
        }

        IEnumerator ShowJackpotThenScore(int index, int score, int jackpotTail)
        {
            bool closed = false;
            PageManager.Instance.OpenPageAsync(
                PageName.MeiHouWangPopupSmallGameJackpotWin,
                new EventData<Dictionary<string, object>>("", new Dictionary<string, object>
                {
                    ["winCredit"] = (long)score,
                    ["jpTail"] = jackpotTail,
                }),
                _ => closed = true);
            yield return new WaitUntil(() => closed);
            _rewardRoll?.MarkCollected(index);
            _panel?.ShowSgWinBorder();
            AddWin(score);
            yield return new WaitForSeconds(WinBorderShowTime);
            _panel?.HideSgWinBorder();
        }

        Vector2 WinBorderInFrame(GComponent frame)
        {
            GComponent win = _panel?.AnchorWinBorder;
            if (win == null || frame == null)
                return Vector2.zero;
            Vector2 global = win.LocalToGlobal(new Vector2(win.width * 0.5f, win.height * 0.5f));
            return frame.GlobalToLocal(global);
        }

        static void ResetTrail(GComponent trail)
        {
            GameObject go = GameCommon.FguiUtils.GetWrapperTarget(trail);
            if (go == null)
                return;

            ParticleSystem[] particles = go.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particles.Length; i++)
            {
                particles[i].Clear(true);
                particles[i].Play(true);
            }

            TrailRenderer[] renderers = go.GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].Clear();
            GameCommon.FguiUtils.RefreshWrapper(trail);
        }

        void AddWin(int score)
        {
            if (score <= 0)
                return;
            EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_WIN_EVENT,
                new EventData<long>(SlotMachineEvent.SingleWinBonus, score));
        }

        public void UpdateBonusTime(int time)
        {
            _bonusTime = Mathf.Max(0, time);
            ContentModel.Instance.bonusSpinTime = _bonusTime;
            if (_txtRemainTime != null)
                _txtRemainTime.text = _bonusTime.ToString();
        }

        /// <summary>倍数飞行。每条拖尾到达奖金图标时回调一次，全部到达后再回调。</summary>
        public void PlayMultiplierFly(
            Vector2 multiplier,
            List<int> creditIndexes,
            List<Vector2> credits,
            Action<int> onArrived,
            Action onFirstPeach,
            Action done)
        {
            if (_pageRoot == null || _rewardRoll?.Pool == null)
            {
                onFirstPeach?.Invoke();
                if (creditIndexes != null)
                {
                    for (int i = 0; i < creditIndexes.Count; i++)
                        onArrived?.Invoke(creditIndexes[i]);
                }
                done?.Invoke();
                return;
            }

            _multiplierFly ??= new BonusMultiplierFly3983();
            _multiplierFly.Play(_pageRoot, _rewardRoll.Pool, multiplier, creditIndexes, credits, onArrived, onFirstPeach, done);
        }

        /// <summary>在倍数图标上再播一颗桃子，返回时长。</summary>
        public float PlayClosingPeach(Vector2 multiplier)
        {
            if (_pageRoot == null || _rewardRoll?.Pool == null)
                return 0f;
            _multiplierFly ??= new BonusMultiplierFly3983();
            return _multiplierFly.PlayClosingPeach(multiplier);
        }

        /// <summary>大奖开转：按钮切到 Spin，可以急停。</summary>
        void SetSpinButtonRolling()
        {
            ContentModel.Instance.isSpin = true;
            ContentModel.Instance.btnSpinState = SpinButtonState.Spin;
            _panel?.ChangButtonNo(true);
            _panel?.SetSpinButtonLocked(false);
        }

        /// <summary>两把之间和收集时按钮变灰，押注保持锁住。</summary>
        void SetSpinButtonStop()
        {
            ContentModel.Instance.isSpin = false;
            ContentModel.Instance.btnSpinState = SpinButtonState.Spin;
            _panel?.ChangButtonNo(true);
            _panel?.SetSpinButtonLocked(true);
        }

        public void Delay(float seconds, Action action)
        {
            if (_monoHelper == null || action == null)
                return;
            Coroutine co = _monoHelper.StartCoroutine(DelayCo(seconds, action));
            _delayCos.Add(co);
        }

        public void Dispose()
        {
            _multiplierFly?.Cancel();
            StopAllDelays();
            RegisterUpdate(false);
            _rewardRoll?.Dispose();
            _rewardRoll = null;
            _isStartRoll = false;
            _waitingAutoStop = false;
        }

        void OnUpdate()
        {
            if (IsGameOver || _rewardRoll == null)
                return;

            float dt = Time.deltaTime;
            _rewardRoll.Update(dt);
            if (!_isStartRoll || !_waitingAutoStop)
                return;

            _timer += dt;
            if (_timer > AutoStopDelay)
                StartStop();
        }

        void BindRemainTime()
        {
            _txtRemainTime = null;
            if (_pageRoot == null)
                return;
            GComponent box = _pageRoot.GetChild("bonusTimeBox")?.asCom;
            _txtRemainTime = box?.GetChild("n1") as GTextField;
        }

        void RegisterUpdate(bool add)
        {
            if (_monoHelper == null)
                return;
            if (add && !_updateRegistered)
            {
                _monoHelper.updateHandle.AddListener(_onUpdate);
                _updateRegistered = true;
            }
            else if (!add && _updateRegistered)
            {
                _monoHelper.updateHandle.RemoveListener(_onUpdate);
                _updateRegistered = false;
            }
        }

        IEnumerator DelayCo(float seconds, Action action)
        {
            yield return new WaitForSeconds(seconds);
            action?.Invoke();
        }

        void StopAllDelays()
        {
            if (_monoHelper == null)
            {
                _delayCos.Clear();
                return;
            }

            for (int i = 0; i < _delayCos.Count; i++)
            {
                if (_delayCos[i] != null)
                    _monoHelper.StopCoroutine(_delayCos[i]);
            }

            _delayCos.Clear();
        }
    }
}
