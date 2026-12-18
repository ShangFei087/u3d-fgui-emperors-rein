using FairyGUI;
using GameMaker;
using SlotMaker;
using Spine.Unity;
using System.Collections.Generic;
using UnityEngine;

namespace MeiHouWang_3983
{
    /// <summary>大奖结算弹窗。赢分挂在 number，收集按钮挂在 COLLECT。</summary>
    public class PopupSmallGameResult : MachinePageBase
    {
        public const string pkgName = "MeiHouWang";
        public const string resName = "PopupSmallGameResult";

        private const string PrefabPath =
            "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/PopupSmallGameResult/PopupSmallGameResult.prefab";

        private long _winCredit;
        private bool _closed;
        private TimerCallback _closeCallback;
        private GameObject _prefab;
        private GameObject _clone;
        private AnimPlayer _anim;
        private GButton _btnCollect;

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
            if (eventData?.value is long credit)
                _winCredit = credit;
            InitParam();
        }

        public override void InitParam()
        {
            if (!isInit) return;
            preLoadedCallback?.Invoke();

            GObject anchorObj = contentPane.GetChild("anchorSmallResult");
            if (_clone == null && _prefab != null && anchorObj != null)
            {
                _clone = UnityEngine.Object.Instantiate(_prefab);
                GameCommon.FguiUtils.AddWrapper(anchorObj.asCom, _clone);
                _anim = new AnimPlayer(_clone);
            }

            if (!isOpen || _clone == null || _anim == null)
                return;

            _closed = false;
            ApplyLanguageSkin();
            _anim.PlayThen("start1", "idle1", true);
            _btnCollect = contentPane.GetChild("btnCollect").asButton;
            _btnCollect.touchable = true;
            _btnCollect.onClick.Set(ClosePopup);

            GTextField score = contentPane.GetChild("txtScoreWin").asTextField;
            score.text = _winCredit.ToString();

            const string rootSuffix = "/SkeletonUtility-SkeletonRoot/root";
            string rootPath = "Anchor/" + _clone.transform.GetChild(0).GetChild(0).name + rootSuffix;
            _anim.Attach(
                _btnCollect,
                rootPath + "/COLLECT",
                localPos: new Vector3(-2.086f, 0.621f, 0f),
                localScale: new Vector3(0.01f, 0.01f, 0.01f),
                localRot: Quaternion.identity);
            _anim.Attach(
                score,
                rootPath + "/bone/a3/number",
                localPos: Vector3.zero,
                localScale: new Vector3(0.01f, 0.01f, 0.01f),
                localRot: Quaternion.identity);
        }

        /// <summary>英文用 en，其他语言用 cn。</summary>
        void ApplyLanguageSkin()
        {
            if (_clone == null)
                return;
            SkeletonMecanim mecanim = _clone.GetComponentInChildren<SkeletonMecanim>(true);
            if (mecanim == null)
                return;

            string skinName = I18nMgr.language == I18nLang.en ? "en" : "cn";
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

        public override void OnClose(EventData eventData = null)
        {
            ClearCloseTimer();
            _anim?.DetachAll();
            if (_btnCollect != null)
                _btnCollect.onClick.Clear();
            base.OnClose(eventData);
        }

        /// <summary>点收集或短按 Spin 后播 end1，退场结束再关闭。</summary>
        private void ClosePopup()
        {
            if (_closed) return;
            _closed = true;
            if (_btnCollect != null)
                _btnCollect.touchable = false;

            float duration = PlayEndAndGetDuration("end1");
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

        float PlayEndAndGetDuration(string animName)
        {
            Animator animator = _anim?.Animator;
            if (animator == null || !animator.HasState(0, Animator.StringToHash(animName)))
                return 0f;

            _anim.Play(animName);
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
