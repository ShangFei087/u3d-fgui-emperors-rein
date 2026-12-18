using System;
using System.Collections.Generic;
using FairyGUI;
using UnityEngine;

namespace MeiHouWang_3983
{
    public class BonusMultiplierFly3983
    {
        public const string EffectRoot = "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/PageGameMain/Reward/";
        public const string BoomPath = EffectRoot + "Eff_ng_boom.prefab";
        public const string TailPath = EffectRoot + "Eff_Tailing.prefab";
        public const string PeachPath = EffectRoot + "Eff_ic_Peach.prefab";

        /// <summary>爆炸点飞到倍数图标的时间（秒）。</summary>
        const float TailToMultiplierTime = 1.0f;
        /// <summary>爆炸点飞到倍数图标的侧向弯曲。0 为直线。</summary>
        const float TailToMultiplierArc = 0f;
        /// <summary>倍数图标飞到奖金图标的时间（秒）。</summary>
        const float TailToCreditTime =0.6f;
        /// <summary>倍数图标飞到奖金图标的侧向弯曲。0 为直线。</summary>
        const float TailToCreditArc = 90;
        const float BoomFallback = 0.7f;
        const float PeachFallback = 1.5f;

        /// <summary>爆炸和出发拖尾在 anchorRewardFrame 上的坐标。</summary>
        static readonly Vector2 BoomFramePos = new Vector2(-273, -583);

        int _token;
        bool _completed;
        GComponent _page;
        GComponent _frame;
        FguiPoolHelper _pool;
        Action _done;
        Action<int> _onArrived;
        Action _onFirstPeach;
        TimerCallback _wait;
        TimerCallback _winPeachWait;
        readonly List<GComponent> _rented = new List<GComponent>();
        readonly List<GTweener> _tweens = new List<GTweener>();

        public void Play(
            GComponent page,
            FguiPoolHelper pool,
            Vector2 multiplier,
            IList<int> creditIndexes,
            IList<Vector2> credits,
            Action<int> onArrived,
            Action onFirstPeach,
            Action done)
        {
            Cancel();
            _completed = false;
            _page = page;
            _pool = pool;
            _done = done;
            _onArrived = onArrived;
            _onFirstPeach = onFirstPeach;
            int token = _token;
            if (page == null || pool == null)
            {
                Finish(token);
                return;
            }

            if (!EnsureFrame())
            {
                Finish(token);
                return;
            }

            Vector2 start = BoomPoint();
            Vector2 multiplierPos = ToFrame(multiplier);
            var creditPos = new List<Vector2>(credits?.Count ?? 0);
            var indexes = new List<int>(creditIndexes?.Count ?? 0);
            int count = Mathf.Min(creditPos.Capacity, indexes.Capacity);
            if (credits != null && creditIndexes != null)
            {
                count = Mathf.Min(credits.Count, creditIndexes.Count);
                for (int i = 0; i < count; i++)
                {
                    creditPos.Add(ToFrame(credits[i]));
                    indexes.Add(creditIndexes[i]);
                }
            }

            GComponent boom = Rent(TagPoolObject.EffectGlow, BoomPath, start);
            GComponent tail = Rent(TagPoolObject.EffectTrail, TailPath, start);
            float boomTime = boom != null ? PlayDefault(boom, BoomFallback) : 0f;
            Wait(boomTime, token, () => FlyToMultiplier(token, tail, multiplierPos, indexes, creditPos));
        }

        /// <summary>数字都改完后，在倍数图标上再播一颗桃子。返回这段时长。</summary>
        public float PlayClosingPeach(Vector2 multiplier)
        {
            if (_page == null || _pool == null || !EnsureFrame())
                return 0f;
            GComponent peach = Rent(TagPoolObject.EffectGlow, PeachPath, ToFrame(multiplier));
            if (peach == null)
                return 0f;
            float duration = PlayDefault(peach, PeachFallback);
            GComponent captured = peach;
            int token = _token;
            _winPeachWait = _ =>
            {
                _winPeachWait = null;
                if (token != _token)
                    return;
                ReturnOne(captured);
            };
            Timers.inst.Add(duration, 1, _winPeachWait);
            return duration;
        }

        public void Cancel()
        {
            _token++;
            _completed = true;
            _done = null;
            _onArrived = null;
            _onFirstPeach = null;
            ClearWait();
            ClearWinPeachWait();
            KillTweens();
            ReturnAll();
        }

        void FlyToMultiplier(int token, GComponent tail, Vector2 multiplier, IList<int> indexes, IList<Vector2> credits)
        {
            if (token != _token)
                return;
            ReturnNamed("Eff_ng_boom");
            if (tail == null || tail.isDisposed)
            {
                ReachMultiplier(token, multiplier, indexes, credits);
                return;
            }

            GTweener tween = FlyAlongCurve(tail, tail.xy, multiplier, TailToMultiplierTime, TailToMultiplierArc,
                () => ReachMultiplier(token, multiplier, indexes, credits));
            _tweens.Add(tween);
        }

        void ReachMultiplier(int token, Vector2 multiplier, IList<int> indexes, IList<Vector2> credits)
        {
            if (token != _token)
                return;
            Release(TagPoolObject.EffectTrail);
            int count = Mathf.Min(indexes?.Count ?? 0, credits?.Count ?? 0);
            if (count == 0)
            {
                Finish(token);
                return;
            }

            _onFirstPeach?.Invoke();
            GComponent peach = Rent(TagPoolObject.EffectGlow, PeachPath, multiplier);
            float peachTime = peach != null ? PlayDefault(peach, PeachFallback) : 0f;
            Wait(peachTime, token, () =>
            {
                ReturnOne(peach);
                FlyToCredits(token, multiplier, indexes, credits, count);
            });
        }

        void FlyToCredits(int token, Vector2 from, IList<int> indexes, IList<Vector2> credits, int count)
        {
            if (token != _token)
                return;
            int[] left = { count };
            for (int i = 0; i < count; i++)
            {
                int creditIndex = indexes[i];
                Vector2 target = credits[i];
                GComponent tail = Rent(TagPoolObject.EffectTrail, TailPath, from);
                if (tail == null)
                {
                    ArriveCredit(token, creditIndex, left);
                    continue;
                }

                GTweener tween = FlyAlongCurve(tail, from, target, TailToCreditTime, TailToCreditArc, () =>
                {
                    ReturnOne(tail);
                    ArriveCredit(token, creditIndex, left);
                });
                _tweens.Add(tween);
            }
        }

        void ArriveCredit(int token, int creditIndex, int[] left)
        {
            if (token != _token)
                return;
            _onArrived?.Invoke(creditIndex);
            left[0]--;
            if (left[0] <= 0)
                Finish(token);
        }

        void Finish(int token)
        {
            if (token != _token || _completed)
                return;
            _completed = true;
            ClearWait();
            ClearWinPeachWait();
            KillTweens();
            ReturnAll();
            Action done = _done;
            _done = null;
            done?.Invoke();
        }

        GComponent Rent(TagPoolObject tag, string path, Vector2 pos)
        {
            GComponent effect = _pool.GetObject(tag, path)?.asCom;
            if (effect == null)
                return null;
            _frame.AddChild(effect);
            effect.touchable = false;
            effect.visible = true;
            effect.alpha = 1f;
            effect.SetXY(pos.x, pos.y);
            _rented.Add(effect);
            return effect;
        }

        float PlayDefault(GComponent effect, float fallback)
        {
            GameObject go = GameCommon.FguiUtils.GetWrapperTarget(effect);
            Animator animator = go != null ? go.GetComponentInChildren<Animator>(true) : null;
            if (animator == null)
                return fallback;

            animator.Rebind();
            animator.Update(0f);
            float duration = animator.GetCurrentAnimatorStateInfo(0).length;
            if (animator.speed > 0.0001f)
                duration /= animator.speed;
            return duration > 0.01f ? duration : fallback;
        }

        void Release(TagPoolObject tag)
        {
            if (_pool == null || _frame == null)
                return;
            string mark = FguiPool.GetTagVal((int)tag);
            for (int i = _rented.Count - 1; i >= 0; i--)
            {
                GComponent effect = _rented[i];
                if (effect == null || effect.isDisposed)
                {
                    _rented.RemoveAt(i);
                    continue;
                }

                string data = effect.data as string;
                if (data == null || data.IndexOf(mark, StringComparison.Ordinal) < 0)
                    continue;
                GTween.Kill(effect);
                _rented.RemoveAt(i);
            }

            _pool.ReturnToPool(tag, _frame);
        }

        void ReturnNamed(string name)
        {
            for (int i = _rented.Count - 1; i >= 0; i--)
            {
                GComponent effect = _rented[i];
                if (effect == null || effect.isDisposed || effect.name != name)
                    continue;
                ReturnOne(effect);
            }
        }

        void ReturnOne(GComponent effect)
        {
            if (effect == null || effect.isDisposed || _pool == null)
                return;
            GTween.Kill(effect);
            _rented.Remove(effect);
            string data = effect.data as string;
            bool trail = data != null && data.IndexOf(FguiPool.GetTagVal((int)TagPoolObject.EffectTrail), StringComparison.Ordinal) >= 0;
            TagPoolObject tag = trail ? TagPoolObject.EffectTrail : TagPoolObject.EffectGlow;
            _pool.ReturnToPool(tag, effect.name, effect);
        }

        void ClearWinPeachWait()
        {
            if (_winPeachWait == null)
                return;
            Timers.inst.Remove(_winPeachWait);
            _winPeachWait = null;
        }

        void ReturnAll()
        {
            KillTweens();
            _rented.Clear();
            if (_pool == null || _frame == null)
                return;
            _pool.ReturnToPool(TagPoolObject.EffectTrail, _frame);
            _pool.ReturnToPool(TagPoolObject.EffectGlow, _frame);
        }

        bool EnsureFrame()
        {
            GComponent frame = _page.GetChild("anchorRewardFrame")?.asCom;
            if (frame == null || frame.isDisposed)
            {
                _frame = null;
                return false;
            }

            _frame = frame;
            return true;
        }

        Vector2 ToFrame(Vector2 pageLocal)
        {
            if (_page == null || _frame == null)
                return pageLocal;
            return _frame.GlobalToLocal(_page.LocalToGlobal(pageLocal));
        }

        /// <summary>二次贝塞尔。arc 为 0 时控制点在中点上，轨迹是直线。</summary>
        public static GTweener FlyAlongCurve(GComponent trail, Vector2 from, Vector2 to, float duration, float arc, Action done)
        {
            Vector2 delta = to - from;
            Vector2 mid = (from + to) * 0.5f;
            Vector2 bend = Vector2.zero;
            if (arc != 0f && delta.sqrMagnitude > 1f)
                bend = new Vector2(-delta.y, delta.x).normalized * arc;
            var path = new GPath();
            path.Create(
                new GPathPoint(from, mid + bend),
                new GPathPoint(to));
            return GTween.To(Vector2.zero, Vector2.one, duration)
                .SetPath(path)
                .SetTarget(trail, TweenPropType.XY)
                .SetEase(EaseType.QuadOut)
                .OnComplete(() => done?.Invoke());
        }

        Vector2 BoomPoint()
        {
            return BoomFramePos;
        }

        void Wait(float seconds, int token, Action then)
        {
            ClearWait();
            if (seconds <= 0f)
            {
                if (token == _token)
                    then?.Invoke();
                return;
            }

            _wait = _ =>
            {
                _wait = null;
                if (token == _token)
                    then?.Invoke();
            };
            Timers.inst.Add(seconds, 1, _wait);
        }

        void ClearWait()
        {
            if (_wait == null)
                return;
            Timers.inst.Remove(_wait);
            _wait = null;
        }

        void KillTweens()
        {
            for (int i = 0; i < _tweens.Count; i++)
                _tweens[i]?.Kill();
            _tweens.Clear();
        }
    }
}
