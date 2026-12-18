using FairyGUI;
using System;
using System.Collections;
using UnityEngine;

namespace MeiHouWang_3983
{
    public enum RewardElementState
    {
        None,
        Roll,
        Stop,
        BackRoll,
    }

    /// <summary>大奖单格。滚动方式和 3993 一样：向下循环，停的时候回弹。</summary>
    public class RewardElement3983
    {
        const float NodeHeight = 300f;
        const float MinSpeed = 2000f;
        const float BackRollTime = 0.1f;

        readonly GComponent _root;
        readonly RewardRoll3983 _rewardRoll;
        readonly GComponent _animator;
        readonly GLoader _loader;
        readonly GLoader _mask;
        readonly GTextField _txtScoreNum;
        readonly GTextField _txtMulNum;
        readonly float[] _nodePosList = new float[5];

        int _id;
        int _iconIndex;
        int _rollIndex;
        float _rollSpeed;
        RewardElementState _state = RewardElementState.None;
        GTweener _tweener;
        AnimPlayer _landAnim;
        GComponent _landEffect;
        GComponent _numCom;
        GComponent _scoreGlow;
        GComponent _scoreBurst;
        bool _scoreUpright;
        Quaternion _scoreRotation;

        const string ScoreBone =
            "Anchor/Spine Mecanim GameObject (sg_sym_cj)/SkeletonUtility-SkeletonRoot/root/bone/bone2/tz/number";
        const string SmallGameNumUrl = "ui://MeiHouWang/SmallGameNum";
        public const string ScoreEffectRoot = "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/PageGameMain/Reward/";
        public const string ScoreGlowPath = ScoreEffectRoot + "Eff_sg_Score_glow.prefab";
        public const string ScoreBurstPath = ScoreEffectRoot + "Eff_ng_Score.prefab";
        const float ScoreGlowLead = 0.45f;
        const float ScoreMergeTime = 0.35f;

        public RewardElement3983(GComponent root, RewardRoll3983 rewardRoll)
        {
            _root = root;
            _rewardRoll = rewardRoll;
            _animator = root.GetChild("animator")?.asCom;
            _loader = root.GetChild("image") as GLoader;
            if (_loader == null && _animator != null)
                _loader = _animator.GetChild("image") as GLoader;
            _mask = root.GetChild("mask") as GLoader;
            _txtScoreNum = root.GetChild("txtScoreNum") as GTextField;
            _txtMulNum = root.GetChild("txtMulNum") as GTextField;
            ClearSymbolNumbers();
            SetMaskVisible(false);
        }

        /// <summary>格子中心的全局坐标。</summary>
        public Vector2 GlobalCenter()
        {
            GObject target = _animator != null ? _animator : _root;
            if (target == null)
                return Vector2.zero;
            return target.LocalToGlobal(new Vector2(target.width * 0.5f, target.height * 0.5f));
        }

        /// <summary>格子中心换算到指定容器的本地坐标。</summary>
        public Vector2 CenterIn(GComponent space)
        {
            GObject target = _animator != null ? _animator : _root;
            if (target == null || space == null)
                return Vector2.zero;
            Vector2 global = target.LocalToGlobal(new Vector2(target.width * 0.5f, target.height * 0.5f));
            return space.GlobalToLocal(global);
        }

        public void Init(int rollIndex, int iconIndex)
        {
            _rollIndex = rollIndex;
            _iconIndex = iconIndex;
            _id = iconIndex + 1;
            _nodePosList[0] = NodeHeight;
            _nodePosList[1] = 0f;
            _nodePosList[2] = -NodeHeight;
            _nodePosList[3] = -NodeHeight * 2f;
            _nodePosList[4] = -NodeHeight * 3f;
            KillTween();
            _root.y = _nodePosList[_id];
            _state = RewardElementState.None;
            SetBlank();
        }

        public void InitData()
        {
            if (_iconIndex == 0)
                return;
            SetRandomSprite();
        }

        public void StartRoll()
        {
            KillTween();
            ClearLandSpine();
            SetRandomSprite();
            _state = RewardElementState.Roll;
            _rollSpeed = MinSpeed;
        }

        public void StartStopRoll()
        {
            KillTween();
            _state = RewardElementState.Stop;
            _rewardRoll.StartBackRoll(_rollIndex);
            float targetY = _nodePosList[_id];
            _root.y = targetY + 24f;
            _state = RewardElementState.BackRoll;
            _tweener = TweenUtils.DOLocalMoveY(_root, targetY, BackRollTime, EaseType.Linear, OnBackRollArrived);
        }

        public void Update(float dt)
        {
            KeepScoreUpright();
            if (_state != RewardElementState.Roll)
                return;

            float nextY = _root.y + _rollSpeed * dt;
            if (Mathf.Abs(_rollSpeed * dt) > NodeHeight)
                nextY = _root.y + NodeHeight;
            _root.y = nextY;
            if (_root.y >= _nodePosList[0])
            {
                _root.y = _nodePosList[4];
                SetRandomSprite();
            }
        }

        public void SetBlank()
        {
            if (_loader != null)
            {
                _loader.visible = false;
                _loader.url = string.Empty;
            }

            if (_txtScoreNum != null || _txtMulNum != null)
                ClearSymbolNumbers();

            SetMaskVisible(false);
            ClearLandSpine();
        }

        public void SetScore(int encoded, int multiplier, bool showAsMultiplier = false)
        {
            if (encoded <= 0)
            {
                SetBlank();
                return;
            }

            int kind = ContentModel.GetBonusKind(encoded);
            int tail = ContentModel.GetBonusTail(encoded);
            string url = null;
            string text = "";
            if (showAsMultiplier)
            {
                url = CustomModel.BonusSymbolIcon(CustomModel.BonusSymbolMultiplier);
            }
            else if (kind == ContentModel.BonusKindJackpot)
            {
                url = tail == 1 ? CustomModel.BonusSymbolIcon(CustomModel.BonusSymbolMinor)
                    : tail == 2 ? CustomModel.BonusSymbolIcon(CustomModel.BonusSymbolMini)
                    : CustomModel.BonusSymbolIcon(CustomModel.BonusSymbolMajor);
            }
            else
            {
                url = CustomModel.BonusSymbolIcon(CustomModel.BonusSymbolCredit);
                int face = ContentModel.GetBonusCredit(encoded);
                text = multiplier > 1 ? face + "x" + multiplier : face.ToString();
            }

            if (_loader != null)
            {
                _loader.url = url;
                _loader.visible = _landAnim == null && !string.IsNullOrEmpty(url);
            }

            if (_numCom == null)
            {
                if (_txtScoreNum != null)
                {
                    _txtScoreNum.text = text;
                    _txtScoreNum.visible = text.Length > 0;
                }

                if (_txtMulNum != null)
                {
                    bool showMultiple = multiplier > 1;
                    _txtMulNum.visible = showMultiple;
                    _txtMulNum.text = showMultiple ? "x" + multiplier : string.Empty;
                }
            }
            else
            {
                ClearSymbolNumbers();
                ApplyScoreText(encoded, multiplier);
            }

            SetMaskVisible(false);
        }

        public void PlayLandSpine(string prefabPath, int encoded, int gameplayMultiplier)
        {
            if (!ShowSpine(prefabPath))
                return;
            _landAnim.PlayThen("start", "idle", true);
            if (prefabPath.EndsWith("SymbolBonus.prefab"))
                BindScore(encoded, gameplayMultiplier);
        }

        public void PlayMultiplierStart(string prefabPath)
        {
            if (!ShowSpine(prefabPath))
                return;
            _landAnim.Play("start");
        }

        public float PlayState(string stateName)
        {
            const float fallback = 0.8f;
            if (_landAnim == null || string.IsNullOrEmpty(stateName))
                return fallback;

            _landAnim.Play(stateName);
            Animator animator = _landAnim.Animator;
            if (animator == null)
                return fallback;

            animator.Update(0f);
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            if (!info.IsName(stateName))
                return fallback;

            float duration = info.length;
            if (animator.speed > 0.0001f)
                duration /= animator.speed;
            return duration > 0.01f ? duration : fallback;
        }

        public void PlayCollect(string prefabPath)
        {
            bool hasCollect = _landAnim?.Animator != null
                && _landAnim.Animator.HasState(0, Animator.StringToHash("win1"));
            if (!hasCollect && !ShowSpine(prefabPath))
                return;
            _landAnim.Play("win1");
        }

        /// <summary>倍数数字正在显示，说明这一格被乘过。</summary>
        public bool HasMultiplierNumber()
        {
            GObject multiple = _numCom?.GetChild("txtMultiple");
            return multiple != null && multiple.visible && !string.IsNullOrEmpty(multiple.text);
        }

        /// <summary>收集时先亮数字光，倍数移到分数上消失，再播分数特效。</summary>
        public IEnumerator MergeCreditScore(bool moveMultiple, int totalCredit)
        {
            if (_numCom == null || !HasMultiplierNumber())
                yield break;

            GComponent anchor = _numCom.GetChild("anchorPeachNumEff")?.asCom;
            _scoreGlow = RentScoreEffect(ScoreGlowPath, anchor, true);
            _scoreBurst = RentScoreEffect(ScoreBurstPath, anchor, false);
            RestartEffect(_scoreGlow, true);
            if (ScoreGlowLead > 0f)
                yield return new WaitForSeconds(ScoreGlowLead);

            GObject multiple = _numCom.GetChild("txtMultiple");
            GObject score = _numCom.GetChild("txtScore");
            if (moveMultiple && multiple != null && multiple.visible && score != null)
            {
                bool arrived = false;
                multiple.TweenMove(score.xy, ScoreMergeTime).OnComplete(() => arrived = true);
                float elapsed = 0f;
                while (!arrived && !multiple.isDisposed && elapsed < ScoreMergeTime + 0.2f)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                GTween.Kill(multiple);
                if (!multiple.isDisposed)
                    multiple.visible = false;
            }

            if (score != null && !score.isDisposed)
                score.text = totalCredit.ToString();

            if (_scoreBurst != null)
            {
                _scoreBurst.visible = true;
                float burst = RestartEffect(_scoreBurst, false);
                if (burst > 0f)
                    yield return new WaitForSeconds(burst);
            }

            ReturnMergeEffects();
        }

        /// <summary>从骨骼上摘下分数，交给拖尾带走。图标随后可以盖遮罩。</summary>
        public GComponent TakeScoreForFly()
        {
            if (_numCom == null)
                return null;

            _scoreUpright = false;
            _landAnim?.DetachAll();
            GComponent num = _numCom;
            _numCom = null;
            num.RemoveFromParent();
            num.SetScale(1f, 1f);
            num.rotation = 0f;
            num.visible = true;
            num.touchable = false;
            return num;
        }

        public void SetCollected(int encoded)
        {
            if (_mask == null || encoded <= 0)
                return;

            ClearLandSpine();
            if (_loader != null)
                _loader.visible = true;
            _mask.url = CustomModel.BonusCollectedIcon(encoded);
            _mask.visible = true;
        }

        bool ShowSpine(string prefabPath)
        {
            FguiPoolHelper pool = _rewardRoll.Pool;
            if (pool == null || _animator == null || string.IsNullOrEmpty(prefabPath))
                return false;

            ClearLandSpine();
            GComponent effect = pool.GetObject(TagPoolObject.SymbolAppear, prefabPath)?.asCom;
            if (effect == null)
                return false;

            _animator.AddChild(effect);
            effect.SetXY(_animator.width * 0.5f, _animator.height * 0.5f);
            _landEffect = effect;
            GameObject target = GameCommon.FguiUtils.GetWrapperTarget(effect);
            if (target == null)
                return false;

            _landAnim = new AnimPlayer(target);
            if (_loader != null)
                _loader.visible = false;
            return true;
        }

        void KeepScoreUpright()
        {
            if (!_scoreUpright || _numCom?.displayObject == null)
                return;
            Transform tran = _numCom.displayObject.gameObject.transform;
            if (tran.parent == null)
                return;
            tran.rotation = _scoreRotation;
        }

        GComponent RentScoreEffect(string path, GComponent anchor, bool visible)
        {
            FguiPoolHelper pool = _rewardRoll?.Pool;
            if (pool == null || anchor == null || string.IsNullOrEmpty(path))
                return null;
            GComponent effect = pool.GetObject(TagPoolObject.EffectGlow, path)?.asCom;
            if (effect == null)
                return null;
            anchor.AddChild(effect);
            effect.touchable = false;
            effect.visible = visible;
            effect.alpha = 1f;
            effect.SetXY(0, 0);
            return effect;
        }

        float RestartEffect(GComponent effect, bool particles)
        {
            const float fallback = 0.5f;
            GameObject go = effect == null ? null : GameCommon.FguiUtils.GetWrapperTarget(effect);
            if (go == null)
                return particles ? ScoreGlowLead : fallback;

            if (particles)
            {
                ParticleSystem[] systems = go.GetComponentsInChildren<ParticleSystem>(true);
                for (int i = 0; i < systems.Length; i++)
                {
                    systems[i].Clear(true);
                    systems[i].Play(true);
                }
            }

            Animator animator = go.GetComponentInChildren<Animator>(true);
            if (animator == null)
                return particles ? ScoreGlowLead : fallback;
            animator.Rebind();
            animator.Update(0f);
            float duration = animator.GetCurrentAnimatorStateInfo(0).length;
            if (animator.speed > 0.0001f)
                duration /= animator.speed;
            return duration > 0.01f ? duration : fallback;
        }

        void ReturnMergeEffects()
        {
            ReturnScoreEffect(ref _scoreGlow);
            ReturnScoreEffect(ref _scoreBurst);
        }

        void ReturnScoreEffect(ref GComponent effect)
        {
            if (effect == null)
                return;
            GTween.Kill(effect);
            FguiPoolHelper pool = _rewardRoll?.Pool;
            if (pool != null && !effect.isDisposed)
                pool.ReturnToPool(TagPoolObject.EffectGlow, effect.name, effect);
            effect = null;
        }

        void ClearLandSpine()
        {
            ReturnMergeEffects();
            _scoreUpright = false;
            _landAnim?.DetachAll();
            ReturnScore();
            _landAnim = null;
            _landEffect = null;
            if (_animator != null && _rewardRoll.Pool != null)
                _rewardRoll.Pool.ReturnToPool(TagPoolObject.SymbolAppear, _animator);
        }

        void BindScore(int encoded, int gameplayMultiplier)
        {
            ReturnScore();
            _numCom = RentSmallGameNum();
            if (_numCom == null || _landAnim == null || _landEffect == null)
                return;

            _landEffect.AddChild(_numCom);
            _numCom.SetXY(0, 0);
            _numCom.visible = true;

            ApplyScoreText(encoded, gameplayMultiplier);
            ClearSymbolNumbers();

            Transform scoreTran = _numCom.displayObject?.gameObject.transform;
            _scoreRotation = scoreTran != null ? scoreTran.rotation : Quaternion.identity;
            bool scoreAttached = _landAnim.Attach(
                _numCom,
                ScoreBone,
                localPos: Vector3.zero,
                localScale: new Vector3(0.01f, 0.01f, 0.01f),
                localRot: Quaternion.identity);
            _scoreUpright = scoreAttached;
            KeepScoreUpright();
            if (!scoreAttached)
            {
                _landAnim.DetachAll();
                ReturnScore();
                _landAnim.PlayThen("start", "idle", true);
            }
        }

        void ApplyScoreText(int encoded, int gameplayMultiplier)
        {
            if (_numCom == null)
                return;
            GTextField score = _numCom.GetChild("txtScore")?.asTextField;
            GTextField multiple = _numCom.GetChild("txtMultiple")?.asTextField;
            if (score != null)
            {
                score.text = ContentModel.GetBonusCredit(encoded).ToString();
                score.visible = true;
            }
            if (multiple == null)
                return;
            bool showMultiple = gameplayMultiplier > 1;
            multiple.visible = showMultiple;
            if (showMultiple)
                multiple.text = "x" + gameplayMultiplier;
        }

        GComponent RentSmallGameNum()
        {
            FguiGObjectPoolHelper pool = FguiGObjectPoolHelper.Instance;
            if (pool != null)
            {
                try
                {
                    return pool.GetObject(SmallGameNumUrl)?.asCom;
                }
                catch (Exception)
                {
                }
            }

            return UIPackage.CreateObject("MeiHouWang", "SmallGameNum")?.asCom;
        }

        void ReturnScore()
        {
            if (_numCom == null)
                return;
            _numCom.RemoveFromParent();
            FguiGObjectPoolHelper pool = FguiGObjectPoolHelper.Instance;
            if (pool != null)
                pool.ReturnObject(_numCom);
            _numCom = null;
        }

        public void Dispose()
        {
            KillTween();
            SetBlank();
            _state = RewardElementState.None;
        }

        void SetRandomSprite()
        {
            if (_loader == null)
                return;

            ClearSymbolNumbers();
            SetMaskVisible(false);
            if (UnityEngine.Random.Range(0, 100) < 60)
            {
                SetBlank();
                return;
            }

            int pick = UnityEngine.Random.Range(0, 5);
            int symbol = pick == 0 ? CustomModel.BonusSymbolMini
                : pick == 1 ? CustomModel.BonusSymbolMinor
                : pick == 2 ? CustomModel.BonusSymbolMajor
                : pick == 3 ? CustomModel.BonusSymbolMultiplier
                : CustomModel.BonusSymbolCredit;
            _loader.url = CustomModel.BonusSymbolIcon(symbol);
            _loader.visible = true;
            if (symbol != CustomModel.BonusSymbolCredit || _txtScoreNum == null)
                return;

            int score = 125 + 25 * UnityEngine.Random.Range(0, 16);
            _txtScoreNum.text = score.ToString();
            _txtScoreNum.visible = true;
        }

        void ClearSymbolNumbers()
        {
            if (_txtScoreNum != null)
            {
                _txtScoreNum.text = string.Empty;
                _txtScoreNum.visible = false;
            }

            if (_txtMulNum != null)
            {
                _txtMulNum.text = string.Empty;
                _txtMulNum.visible = false;
            }
        }

        void SetMaskVisible(bool visible)
        {
            if (_mask != null)
                _mask.visible = visible;
        }

        void OnBackRollArrived()
        {
            _tweener = null;
            _state = RewardElementState.None;
            _rewardRoll.BackRollEnd(_rollIndex);
        }

        void KillTween()
        {
            if (_tweener != null)
            {
                _tweener.Kill();
                _tweener = null;
            }
        }
    }
}
