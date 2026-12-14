using FairyGUI;
using GameCommon;
using GameMaker;
using SlotMaker;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace ZhongGuoGuDao_3990
{
    /// <summary>
    /// 大奖小游戏流程：进场、自动停、次数、下一把或结束。
    /// </summary>
    public class RewardMgr3990
    {
        /// <summary>自动停轴前等待秒数。</summary>
        private const float AutoStopDelay = 1.2f;
        /// <summary>一把结束后到下一把开转的间隔。</summary>
        private const float NextRollDelay = 1.8f;
        /// <summary>GameEnd 后开始收集前的短延迟。</summary>
        private const float CollectStartDelay = 0.4f;
        /// <summary>收集拖尾飞行时长。</summary>
        private const float CollectTrailDuration = 0.4f;
        /// <summary>单格收集动画时长，用于拖尾后补齐等待。</summary>
        private const float CollectAnimDuration = 1.0f;
        /// <summary>相邻两格收集之间的间隔。</summary>
        private const float CollectBetweenDelay = 0.15f;


        /// <summary>大奖盘根节点 rewardSlotMachine。</summary>
        private GComponent _root;
        /// <summary>主页面根，用于取 OutFrame 剩余次数文本。</summary>
        private GComponent _pageRoot;
        /// <summary>协程与 Update 托管。</summary>
        private MonoHelper _monoHelper;
        /// <summary>40 轴滚动逻辑。</summary>
        private RewardRoll3990 _rewardRoll;
        /// <summary>剩余次数文本。</summary>
        private GTextField _txtRemainTime;
        /// <summary>挂到 MonoHelper.updateHandle 的滚动更新。</summary>
        private readonly UnityAction _onUpdate;
        /// <summary>Delay / 收集协程列表，Dispose 时统一停。</summary>
        private readonly List<Coroutine> _delayCos = new List<Coroutine>();
        /// <summary>本局待收集的锁定格。</summary>
        private readonly List<RewardElement3990> _collectElements = new List<RewardElement3990>();
        /// <summary>与 _collectElements 对应的分值（含彩金编码）。</summary>
        private readonly List<int> _collectScores = new List<int>();

        /// <summary>拖尾父节点。</summary>
        private GComponent _effectFrame;
        /// <summary>拖尾模板，清理时跳过。</summary>
        private GComponent _templateTrails;
        /// <summary>收集光效预制体。</summary>
        private GameObject _glowPrefab;
        /// <summary>符号/拖尾对象池。</summary>
        private FguiPoolHelper _fguiPoolHelper;
        /// <summary>底部 Panel，用于赢分框与按钮锁定。</summary>
        private PanelController3990 _panelController;
        


        /// <summary>当前是否正在滚动。</summary>
        private bool _isStartRoll;
        /// <summary>是否等待自动停轴计时。</summary>
        private bool _waitingAutoStop;
        /// <summary>开转后累计时间，超过 AutoStopDelay 自动停。</summary>
        private float _timer;
        /// <summary>剩余滚动次数，转出图标会重置为 3。</summary>
        private int _bonusTime = 3;
        /// <summary>Update 监听是否已注册。</summary>
        private bool _updateRegistered;

        /// <summary>大奖是否已进入结束收集。</summary>
        public bool IsGameOver { get; private set; }
        /// <summary>正在滚动且未结束。</summary>
        public bool IsRolling => _isStartRoll && !IsGameOver;
        /// <summary>当前剩余次数。</summary>
        public int BonusTime => _bonusTime;

        /// <summary>缓存 Update 委托。</summary>
        public RewardMgr3990()
        {
            _onUpdate = OnUpdate;
        }

        /// <summary>绑定大奖盘节点并创建/复用 RewardRoll。</summary>
        public void Init(GComponent rewardSlotMachine, GComponent pageRoot, MonoHelper monoHelper, FguiPoolHelper fguiPoolHelper, GComponent goExpectation)
        {
            _pageRoot = pageRoot;
            _monoHelper = monoHelper;
            _fguiPoolHelper = fguiPoolHelper;
            if (_root != rewardSlotMachine || _rewardRoll == null)
            {
                _rewardRoll?.Dispose();
                _root = rewardSlotMachine;
                _rewardRoll = new RewardRoll3990(_root, this, fguiPoolHelper, goExpectation);
                _rewardRoll.Init();
            }

            _rewardRoll?.SetGlowPrefab(_glowPrefab);
        }

        /// <summary>注入收集拖尾父节点、光效与 Panel。</summary>
        public void SetCollectContext(GComponent effectFrame, GComponent templateTrails, GameObject glowPrefab,
            PanelController3990 panelController)
        {
            _effectFrame = effectFrame;
            _templateTrails = templateTrails;
            _glowPrefab = glowPrefab;
            _panelController = panelController;
            _rewardRoll?.SetGlowPrefab(_glowPrefab);
        }


        /// <summary>进大奖：铺盘、重置次数、NPC Idle1、开始 Update。</summary>
        public void Enter(IList<int> matrix, IList<int> bonusData)
        {
            if (_rewardRoll == null)
            {
                DebugUtils.LogError("[3993][RewardMgr] RewardRoll 未初始化");
                ContentModel.Instance.isSmallGameFinish = true;
                return;
            }

            IsGameOver = false;
            _isStartRoll = false;
            _waitingAutoStop = false;
            _timer = 0f;
            BindRemainTime();
            UpdateBonusTime(3);
            _rewardRoll.InitRoll(matrix, bonusData);
            RegisterUpdate(true);
        }

        /// <summary>开转：扣一次剩余次数并滚动未锁定轴。</summary>
        public void StartRoll()
        {
            if (IsGameOver) return;
            if (_isStartRoll) return;

            StopAllDelays();
            _isStartRoll = true;
            _timer = 0f;
            _waitingAutoStop = true;
            UpdateBonusTime(_bonusTime - 1);
            _rewardRoll.StartRoll();

            ContentModel.Instance.isSpin = true;
            ContentModel.Instance.btnSpinState = SpinButtonState.Spin;
            _panelController?.ChangButtonNo(true);
            _panelController?.SetSpinButtonLocked(false);
        }

        /// <summary>本把结束后延迟自动开下一把。</summary>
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

        /// <summary>停轴：自动逐轴或手动全停。</summary>
        public void StartStop(bool isAuto = true)
        {
            _waitingAutoStop = false;
            if (isAuto)
                _rewardRoll.StopRoll();
            else
                _rewardRoll.ManualStop();
        }

        /// <summary>次数用尽且图标出齐：进入收集流程。</summary>
        public void GameEnd()
        {
            if (IsGameOver)
                return;

            IsGameOver = true;
            _isStartRoll = false;
            _waitingAutoStop = false;
            StopAllDelays();
            RegisterUpdate(false);
            SetSpinButtonStop();

            if (_monoHelper == null)
            {
                FinishGame();
                return;
            }

            Delay(CollectStartDelay, () =>
            {
                Coroutine co = _monoHelper.StartCoroutine(CollectBonusSymbols());
                if (co != null)
                    _delayCos.Add(co);
            });
        }

        /// <summary>刷新剩余次数文本。</summary>
        public void UpdateBonusTime(int time)
        {
            _bonusTime = Mathf.Max(0, time);
            ContentModel.Instance.bonusSpinTime = _bonusTime;
            if (_txtRemainTime != null) _txtRemainTime.text = _bonusTime.ToString();
        }

        /// <summary>延迟执行并记入协程列表。</summary>
        public void Delay(float seconds, Action action)
        {
            if (_monoHelper == null || action == null)
                return;
            Coroutine co = _monoHelper.StartCoroutine(DelayCo(seconds, action));
            _delayCos.Add(co);
        }

        /// <summary>停协程、卸 Update、清拖尾与 NPC/Spine 引用。</summary>
        public void Dispose()
        {
            StopAllDelays();
            RegisterUpdate(false);
            ClearBonusTrails();
            _rewardRoll?.Dispose();
            _rewardRoll = null;
            _isStartRoll = false;
            _waitingAutoStop = false;
        }

        /// <summary>滚动中驱动各轴，到时自动停。</summary>
        private void OnUpdate()
        {
            if (!_isStartRoll || IsGameOver)
                return;

            float dt = Time.deltaTime;
            _rewardRoll.Update(dt);
            if (!_waitingAutoStop)
                return;

            _timer += dt;
            if (_timer > AutoStopDelay)
                StartStop();
        }

        /// <summary>从 OutFrame 绑定剩余次数文本。</summary>
        private void BindRemainTime()
        {
            _txtRemainTime = null;
            if (_pageRoot == null) return;

            _txtRemainTime = _pageRoot.GetChild("jackpotTimes").asTextField;

        }

        /// <summary>收集：等 NPC 反应 → 咆哮 → 逐格爪子+拖尾/弹窗 → col4 → 结束。</summary>
        private IEnumerator CollectBonusSymbols()
        {
            _collectElements.Clear();
            _collectScores.Clear();
            _rewardRoll?.CollectLockedBonuses(_collectElements, _collectScores);

            //EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_WIN_EVENT,
            //    new EventData<long>(SlotMachineEvent.TotalWinCredit, 0L));

            //_panelController?.HideWinBorders();

            if (_collectElements.Count == 0 || _effectFrame == null || _fguiPoolHelper == null)
            {
                FinishGame();
                yield break;
            }

            Vector2 to = GetWinBorderLocalPos();
            string trailPath = CustomModel.Instance.trailEffect;
            for (int i = 0; i < _collectElements.Count; i++)
            {
                RewardElement3990 element = _collectElements[i];
                int score = i < _collectScores.Count ? _collectScores[i] : 0;
                bool isJackpot = ContentModel.IsJackpotScore(score);
                element?.PlayCollect();


                if (isJackpot)
                {
                    int jpType = ContentModel.GetJackpotType(score);
                    int jpBet = ContentModel.Instance.GetJackpotBet(jpType);
                    yield return OpenJackpotWinPopup(jpType, jpBet);
                    OnTrailArrived(jpBet);
                    element?.SetCollected(score);
                    yield return new WaitForSeconds(CollectBetweenDelay);
                    continue;
                }

                int displayScore = ContentModel.GetDisplayScore(score);
                GComponent trail = RentTrail(trailPath);
                if (trail == null)
                {
                    OnTrailArrived(displayScore);
                    yield return WaitCollectRemain(0f);
                    element?.SetCollected(score);
                    yield return new WaitForSeconds(CollectBetweenDelay);
                    continue;
                }

                _effectFrame.AddChild(trail);
                trail.SetPivot(0.5f, 0.5f, true);
                Vector2 from = _effectFrame.GlobalToLocal(element != null ? element.GetCenterGlobal() : Vector2.zero);
                trail.xy = from;

                bool arrived = false;
                GComponent captured = trail;
                int capturedScore = displayScore;
                trail.TweenMove(to, CollectTrailDuration).OnComplete(() =>
                {
                    ReturnTrail(trailPath, captured);
                    OnTrailArrived(capturedScore);
                    arrived = true;
                });

                yield return new WaitUntil(() => arrived);
                yield return WaitCollectRemain(CollectTrailDuration);
                element?.SetCollected(score);
                yield return new WaitForSeconds(CollectBetweenDelay);
            }


            yield return new WaitForSeconds(CollectTrailDuration);
            FinishGame();
        }

        /// <summary>关 GoWrapper 根节点并关 MeshRenderer。</summary>
        private static void SetAnchorSpineVisible(GComponent anchor, bool visible)
        {
            if (anchor == null) return;
            anchor.visible = visible;
            GGraph holder = anchor.GetChild("holder") as GGraph;
            if (holder != null)
                holder.visible = visible;

            GameObject target = GameCommon.FguiUtils.GetWrapperTarget(anchor);
            if (target == null) return;
            target.SetActive(visible);
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    renderers[i].enabled = visible;
            }
        }

        /// <summary>打开 Major/Minor/Mini 中奖弹窗，关闭后继续收集。</summary>
        private IEnumerator OpenJackpotWinPopup(int jpType, int jpBet)
        {
            bool closed = false;
            string typeName = ContentModel.GetJackpotTypeName(jpType);
            PageManager.Instance.OpenPageAsync(
                PageName.ZhongGuoGuDaoPopupJackpotResult,
                new EventData<Dictionary<string, object>>("", new Dictionary<string, object>
                {
                    ["jpType"] = typeName,
                    ["winCredit"] = (float)jpBet,
                }),
                ed => closed = true);
            yield return new WaitUntil(() => closed);
        }

        /// <summary>补齐收集动画剩余等待；已超时长则不等。</summary>
        private static WaitForSeconds WaitCollectRemain(float elapsed)
        {
            float remain = CollectAnimDuration - elapsed;
            return remain > 0f ? new WaitForSeconds(remain) : null;
        }

        /// <summary>拖尾到达赢分框：亮大奖框并加分。</summary>
        private void OnTrailArrived(int score)
        {
            //_panelController?.ShowBigWinBorder();
            if (score > 0)
            {
                EventCenter.Instance.EventTrigger<EventData>(SlotMachineEvent.ON_WIN_EVENT,
                    new EventData<long>(SlotMachineEvent.SingleWinBonus, score));
            }

            //GameSoundHelper3993.Instance.PlaySoundEff(SoundKey.BonusSymbolCollect);
        }

        /// <summary>Panel 赢分框中心在拖尾父节点下的本地坐标。</summary>
        private Vector2 GetWinBorderLocalPos()
        {
            if (_effectFrame == null)
                return Vector2.zero;

            GComponent target = _panelController?.AnchorWinBorder;
            if (target == null)
                return Vector2.zero;

            Vector2 global = target.LocalToGlobal(new Vector2(target.width * 0.5f, target.height * 0.5f));
            return _effectFrame.GlobalToLocal(global);
        }

        /// <summary>从对象池取出一条大奖拖尾，并重置粒子/TrailRenderer。</summary>
        private GComponent RentTrail(string prefabPath)
        {
            if (_fguiPoolHelper == null || string.IsNullOrEmpty(prefabPath))
                return null;

            GComponent trail = _fguiPoolHelper.GetObject(TagPoolObject.EffectTrail, prefabPath)?.asCom;
            if (trail == null)
                return null;

            ResetTrailVfx(trail);
            return trail;
        }

        /// <summary>停 Tween 后将拖尾还回对象池。</summary>
        private void ReturnTrail(string prefabPath, GComponent trail)
        {
            if (trail == null)
                return;

            GTween.Kill(trail);
            if (_fguiPoolHelper == null || string.IsNullOrEmpty(prefabPath))
            {
                GameCommon.FguiUtils.DeleteWrapper(trail);
                trail.Dispose();
                return;
            }

            // ReturnToPool 的 name 须与建池 key 一致（文件名，不含路径/后缀）
            string poolName = System.IO.Path.GetFileNameWithoutExtension(prefabPath);
            _fguiPoolHelper.ReturnToPool(TagPoolObject.EffectTrail, poolName, trail);
        }

        /// <summary>复用前清粒子与拖尾残留。</summary>
        private static void ResetTrailVfx(GComponent trail)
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

            TrailRenderer[] trailRenderers = go.GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trailRenderers.Length; i++)
                trailRenderers[i].Clear();

            GameCommon.FguiUtils.RefreshWrapper(trail);
        }

        /// <summary>清除拖尾父节点下已池化的拖尾。</summary>
        private void ClearBonusTrails()
        {
            if (_effectFrame == null)
                return;

            if (_fguiPoolHelper != null)
            {
                for (int i = _effectFrame.numChildren - 1; i >= 0; i--)
                {
                    GObject child = _effectFrame.GetChildAt(i);
                    if (_templateTrails != null && child == _templateTrails)
                        continue;
                    GTween.Kill(child);
                }

                _fguiPoolHelper.ReturnToPool(TagPoolObject.EffectTrail, _effectFrame);
                return;
            }

            for (int i = _effectFrame.numChildren - 1; i >= 0; i--)
            {
                GObject child = _effectFrame.GetChildAt(i);
                if (_templateTrails != null && child == _templateTrails)
                    continue;

                GComponent com = child as GComponent;
                if (com != null)
                    GameCommon.FguiUtils.DeleteWrapper(com);
                child.Dispose();
            }
        }

        /// <summary>收集/结束时锁定 Spin 按钮。</summary>
        private void SetSpinButtonStop()
        {
            ContentModel.Instance.isSpin = false;
            ContentModel.Instance.btnSpinState = SpinButtonState.Spin;
            _panelController?.ChangButtonNo(true);
            _panelController?.SetSpinButtonLocked(true);
        }

        /// <summary>清拖尾并置 isSmallGameFinish，主流程可切结算弹窗。</summary>
        private void FinishGame()
        {
            ClearBonusTrails();
            ContentModel.Instance.isSmallGameFinish = true;
            ContentModel.Instance.isSmallGameSpin = false;
            SetSpinButtonStop();
            DebugUtils.Log("[3993][RewardMgr] GameEnd");
        }

        /// <summary>注册或注销滚动 Update。</summary>
        private void RegisterUpdate(bool on)
        {
            if (_monoHelper == null)
                return;

            if (on && !_updateRegistered)
            {
                _monoHelper.updateHandle.AddListener(_onUpdate);
                _updateRegistered = true;
            }
            else if (!on && _updateRegistered)
            {
                _monoHelper.updateHandle.RemoveListener(_onUpdate);
                _updateRegistered = false;
            }
        }

        /// <summary>等待指定秒后执行。</summary>
        private IEnumerator DelayCo(float seconds, Action action)
        {
            yield return new WaitForSeconds(seconds);
            action?.Invoke();
        }

        /// <summary>停止所有 Delay/收集协程。</summary>
        private void StopAllDelays()
        {
            if (_monoHelper == null)
                return;
            for (int i = 0; i < _delayCos.Count; i++)
            {
                if (_delayCos[i] != null)
                    _monoHelper.StopCoroutine(_delayCos[i]);
            }

            _delayCos.Clear();
        }
    }
}
