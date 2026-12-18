using FairyGUI;
using GameMaker;
using SlotMaker;
using Spine.Unity;
using System.Collections.Generic;
using UnityEngine;

namespace MeiHouWang_3983
{
    /// <summary>免费触发弹窗。开始按钮挂在 Spine 的 COLLECT 骨骼上。</summary>
    public class PopupFreeSpinTrigger : MachinePageBase
    {
        public const string pkgName = "MeiHouWang";
        public const string resName = "PopupFreeSpinTrigger";

        private const string PrefabPath =
            "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/PopupFreeSpinTrigger/PopupFreeSpinTrigger.prefab";

        private bool _closed;
        private TimerCallback _closeCallback;
        private GameObject _prefab;
        private GameObject _clone;
        private GComponent _anchor;
        private AnimPlayer _anim;
        private GButton _btnStart;

        /// <summary>创建界面并加载 Spine，短按机台 Spin 关闭。</summary>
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

        /// <summary>打开后绑定按钮挂点。</summary>
        public override void OnOpen(PageName currentPageName, EventData eventData)
        {
            base.OnOpen(currentPageName, eventData);
            InitParam();
        }

        /// <summary>挂上 Spine，并把 BtnStart 挂到 COLLECT 骨骼。</summary>
        public override void InitParam()
        {
            if (!isInit) return;
            preLoadedCallback?.Invoke();

            GObject anchorObj = contentPane.GetChild("anchorFreeTrigger");
            if (_clone == null && _prefab != null && anchorObj != null)
            {
                _clone = UnityEngine.Object.Instantiate(_prefab);
                _anchor = anchorObj.asCom;
                GameCommon.FguiUtils.AddWrapper(_anchor, _clone);
                _anim = new AnimPlayer(_clone);
            }

            if (!isOpen || _clone == null || _anim == null)
                return;

            _closed = false;
            ApplyLanguageSkin();
            _anim.Play("start1");

            _btnStart = contentPane.GetChild("BtnStart").asButton;
            _btnStart.touchable = true;
            _btnStart.onClick.Set(ClosePopup);

            const string rootSuffix = "/SkeletonUtility-SkeletonRoot/root";
            string rootPath = "Anchor/" + _clone.transform.GetChild(0).GetChild(0).name + rootSuffix;
            _anim.Attach(
                _btnStart,
                rootPath + "/COLLECT",
                localPos: new Vector3(-2.086f, 0.621f, 0f),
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

        /// <summary>摘掉骨骼挂点后关闭。</summary>
        public override void OnClose(EventData eventData = null)
        {
            ClearCloseTimer();
            _anim?.DetachAll();
            if (_btnStart != null)
                _btnStart.onClick.Clear();
            base.OnClose(eventData);
        }

        /// <summary>点开始或短按 Spin 后播 end2，退场结束再关闭。</summary>
        private void ClosePopup()
        {
            if (_closed) return;
            _closed = true;
            if (_btnStart != null)
                _btnStart.touchable = false;

            float duration = PlayEndAndGetDuration("end2");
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
