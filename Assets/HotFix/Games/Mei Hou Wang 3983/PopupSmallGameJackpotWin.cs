using FairyGUI;
using GameMaker;
using SlotMaker;
using Spine.Unity;
using System.Collections.Generic;
using UnityEngine;

namespace MeiHouWang_3983
{
    /// <summary>彩金中奖弹窗。点收集后播 end，退场结束再关闭。</summary>
    public class PopupSmallGameJackpotWin : MachinePageBase
    {
        public const string pkgName = "MeiHouWang";
        public const string resName = "PopupSmallGameJackpotWin";

        private const string PrefabPath =
            "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/PopupSmallGameJackpotWin/PopupSmallGameJackpotWin.prefab";

        private long _winCredit;
        private int _jpTail;
        private bool _closed;
        private GameObject _prefab;
        private GameObject _clone;
        private AnimPlayer _anim;
        private GButton _btnCollect;
        private TimerCallback _closeCallback;
        private bool _skinsWarmed;

        static readonly string[] JackpotSkins =
        {
            "major_cn", "major_en", "minor_cn", "minor_en", "mini_cn", "mini_en",
        };

        protected override void OnInit()
        {
            contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
            base.OnInit();
            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath, clone =>
            {
                _prefab = clone;
                isInit = true;
                InitParam();
            });

            machineBtnClickHelper = new MachineButtonClickHelper
            {
                shortClickHandler = new Dictionary<MachineButtonKey, System.Action<MachineButtonInfo>>
                {
                    [MachineButtonKey.BtnSpin] = _ => ClosePopup(),
                },
            };
        }

        public override void OnOpen(PageName currentPageName, EventData eventData)
        {
            base.OnOpen(currentPageName, eventData);
            if (eventData?.value is Dictionary<string, object> data)
            {
                if (data.TryGetValue("winCredit", out object credit))
                    _winCredit = ConvertToLong(credit);
                if (data.TryGetValue("jpTail", out object tail))
                    _jpTail = ConvertToInt(tail);
            }
            InitParam();
        }

        public override void InitParam()
        {
            if (!isInit) return;

            GObject anchorObj = contentPane.GetChild("anchorSmallGameJackpotWin");
            if (_clone == null && _prefab != null && anchorObj != null)
            {
                _clone = UnityEngine.Object.Instantiate(_prefab);
                GameCommon.FguiUtils.AddWrapper(anchorObj.asCom, _clone);
                _anim = new AnimPlayer(_clone);
            }

            WarmJackpotSkins();
            preLoadedCallback?.Invoke();

            if (!isOpen || _clone == null || _anim == null)
                return;

            _closed = false;
            ApplyJackpotSkin();
            _anim.Play("start");
            _anim.Animator?.Update(0f);
            _btnCollect = contentPane.GetChild("btnCollect")?.asButton;
            if (_btnCollect != null)
            {
                _btnCollect.touchable = true;
                _btnCollect.onClick.Set(ClosePopup);
            }

            GTextField score = contentPane.GetChild("txtScoreWin")?.asTextField;
            if (score != null)
                score.text = _winCredit.ToString();

            const string rootSuffix = "/SkeletonUtility-SkeletonRoot/root";
            string rootPath = "Anchor/" + _clone.transform.GetChild(0).GetChild(0).name + rootSuffix;
            if (_btnCollect != null)
            {
                _anim.Attach(
                    _btnCollect,
                    rootPath + "/bone/collect",
                    localPos: new Vector3(-2.086f, 0.621f, 0f),
                    localScale: new Vector3(0.01f, 0.01f, 0.01f),
                    localRot: Quaternion.identity);
            }

            if (score != null)
            {
                _anim.Attach(
                    score,
                    rootPath + "/bone/a0/number",
                    localPos: new Vector3(-5.33f, 0.64f, 0f),
                    localScale: new Vector3(0.01f, 0.01f, 0.01f),
                    localRot: Quaternion.identity);
            }
        }

        /// <summary>Loading 预热：六套皮肤各建一次网格，并把贴图送进显卡。</summary>
        void WarmJackpotSkins()
        {
            if (_skinsWarmed || _clone == null)
                return;

            SkeletonMecanim mecanim = _clone.GetComponentInChildren<SkeletonMecanim>(true);
            if (mecanim == null)
                return;
            if (mecanim.Skeleton == null)
                mecanim.Initialize(true);
            if (mecanim.Skeleton == null)
                return;

            _skinsWarmed = true;
            for (int i = 0; i < JackpotSkins.Length; i++)
            {
                if (mecanim.Skeleton.Data.FindSkin(JackpotSkins[i]) == null)
                    continue;
                mecanim.Skeleton.SetSkin(JackpotSkins[i]);
                mecanim.Skeleton.SetSlotsToSetupPose();
                mecanim.LateUpdate();
                TouchRendererTextures();
            }
        }

        void TouchRendererTextures()
        {
            Renderer[] renderers = _clone.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] mats = renderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    Texture tex = mats[m] != null ? mats[m].mainTexture : null;
                    if (tex != null)
                        tex.GetNativeTexturePtr();
                }
            }
        }

        /// <summary>尾数 0 Major、1 Minor、2 Mini。英文用 _en，其他语言用 _cn。</summary>
        void ApplyJackpotSkin()
        {
            if (_clone == null)
                return;
            SkeletonMecanim mecanim = _clone.GetComponentInChildren<SkeletonMecanim>(true);
            if (mecanim == null)
                return;

            string tier = _jpTail == 0 ? "major" : _jpTail == 1 ? "minor" : "mini";
            string lang = I18nMgr.language == I18nLang.en ? "en" : "cn";
            string skinName = tier + "_" + lang;
            mecanim.initialSkinName = skinName;
            if (mecanim.Skeleton == null)
            {
                mecanim.Initialize(true);
                return;
            }

            mecanim.Skeleton.SetSkin(skinName);
            mecanim.Skeleton.SetSlotsToSetupPose();
            mecanim.LateUpdate();
        }

        static long ConvertToLong(object value)
        {
            if (value is long number)
                return number;
            if (value is int intNumber)
                return intNumber;
            return 0;
        }

        static int ConvertToInt(object value)
        {
            if (value is int number)
                return number;
            if (value is long longNumber)
                return (int)longNumber;
            return 2;
        }

        public override void OnClose(EventData eventData = null)
        {
            ClearCloseTimer();
            _anim?.DetachAll();
            if (_btnCollect != null)
                _btnCollect.onClick.Clear();
            base.OnClose(eventData);
        }

        void ClosePopup()
        {
            if (_closed) return;
            _closed = true;
            if (_btnCollect != null)
                _btnCollect.touchable = false;

            float duration = PlayEndAndGetDuration();
            if (duration <= 0f)
            {
                CloseSelf(null);
                return;
            }

            _closeCallback = _ =>
            {
                _closeCallback = null;
                if (isOpen)
                    CloseSelf(null);
            };
            Timers.inst.Add(duration, 1, _closeCallback);
        }

        float PlayEndAndGetDuration()
        {
            Animator animator = _anim?.Animator;
            if (animator == null || !animator.HasState(0, Animator.StringToHash("end")))
                return 0f;
            _anim.Play("end");
            animator.Update(0f);
            float duration = animator.GetCurrentAnimatorStateInfo(0).length;
            if (animator.speed > 0.0001f)
                duration /= animator.speed;
            return duration;
        }

        void ClearCloseTimer()
        {
            if (_closeCallback == null)
                return;
            Timers.inst.Remove(_closeCallback);
            _closeCallback = null;
        }
    }
}
