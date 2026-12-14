using FairyGUI;
using GameMaker;
using SlotMaker;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace ZhongGuoGuDao_3990
{
    public class PopupJackpotTrigger : MachinePageBase
    {
        public new const string pkgName = "ZhongGuoGuDao_3990";
        public new const string resName = "PopupJackpotTrigger";

        private new bool isInit = false;
        private bool isClose = false;

        private EventData _data;

        private Animator spineAnim;
        private GComponent anchorBg;
        private GameObject goAnchorSpineObj, goAnchorSpine;
        private GButton btnStart;

        private List<TimerCallback> _activeTimers = new List<TimerCallback>(); // 活跃定时器列表

        private const float AutoModeSimulateClickDelaySeconds = 3f;
        private TimerCallback _autoModeSimulatedClick;

        private const string mode = "TSK_";
        private string curLang = "ENG";

        protected override void OnInit()
        {
            this.contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
            base.OnInit();

            int count = 1;

            Action callback = () =>
            {
                if (--count == 0)
                {
                    isInit = true;
                    InitParam(null);
                }
            };

            ResourceManager02.Instance.LoadAsset<GameObject>(
                "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PopupJackpot/PopupJackpot.prefab",
                (GameObject clone) =>
                {
                    goAnchorSpine = clone;
                    callback();
                });

            machineBtnClickHelper = new MachineButtonClickHelper()
            {
                shortClickHandler = new Dictionary<MachineButtonKey, Action<MachineButtonInfo>>()
                {
                    [MachineButtonKey.BtnSpin] = (info) =>
                    {
                        if (PanelBaseController.ShouldBlockPhysicalSpinInput)
                        {
                            return;
                        }

                        Debug.LogError("游戏接受到机台短按的数据：Spin");
                        EventData<bool> res = new EventData<bool>(PanelEvent.SpinButtonClick, false); // isLongClick
                        OnBtnStartClick();
                    },
                }
            };
        }
        public override void OnOpen(PageName name, EventData data)
        {
            base.OnOpen(name, data);
            InitParam(data);
        }


        public override void OnClose(EventData data = null)
        {
            //effectPag.StopWithDefaults();

            StopAll();
            base.OnClose(data);
        }

        public void InitParam(EventData data)
        {
            if (data != null) _data = data;

            if (!isInit) return;
            CancelAutoModeSimulatedClick();

            btnStart = this.contentPane.GetChild("closeBtn").asButton;

            GComponent loadAnchorBg = contentPane.GetChild("anchorSpine").asCom;
            GComponent loadAnchorSpine = contentPane.GetChild("anchorSpine").asCom;
            if (loadAnchorSpine != anchorBg)
            {
                GameCommon.FguiUtils.DeleteWrapper(anchorBg);
                anchorBg = loadAnchorSpine;
                goAnchorSpineObj = GameObject.Instantiate(goAnchorSpine);
                spineAnim = goAnchorSpineObj.transform.GetChild(0).GetChild(0).GetComponent<Animator>();
                ChangeParent(btnStart, goAnchorSpineObj, "Anchor/Spine Mecanim GameObject (sg_bor_CJtsk)/SkeletonUtility-SkeletonRoot/root/bone/collect", -1.88f, 0f);
                GameCommon.FguiUtils.AddWrapper(anchorBg, goAnchorSpineObj);
            }

            btnStart.onClick.Clear();

            preLoadedCallback?.Invoke();

            if (!isOpen) return;
            PlayAnim(spineAnim, mode + curLang + "_start");

            AddTimer(1.5f, (object obj) =>
            {
                btnStart.onClick.Add(OnBtnStartClick);
                btnStart.touchable = true;
                isClose = false;
            });

            AddTimer(2f, (object obj) =>
            {
                ScheduleAutoModeSimulatedClick(btnStart, () => isClose);
            });
        }

        private void CancelAutoModeSimulatedClick()
        {
            if (_autoModeSimulatedClick == null) return;
            Timers.inst.Remove(_autoModeSimulatedClick);
            _activeTimers.Remove(_autoModeSimulatedClick);
            _autoModeSimulatedClick = null;
        }

        // 添加定时器并记录引用（用于后续清理）
        private void AddTimer(float delaySeconds, TimerCallback onComplete)
        {
            TimerCallback wrapper = null;
            wrapper = (obj) =>
            {
                onComplete?.Invoke(obj);
                _activeTimers.Remove(wrapper);
            };
            _activeTimers.Add(wrapper);
            Timers.inst.Add(delaySeconds, 1, wrapper);
        }

        // 终止所有后续步骤（条件不满足时调用）
        private void StopAll()
        {
            CancelAutoModeSimulatedClick();
            // 移除所有未执行的定时器
            foreach (var timer in _activeTimers)
            {
                Timers.inst.Remove(timer);
            }

            _activeTimers.Clear();
        }

        private void ChangeParent(GObject gComponent, GameObject go, string path, float xDistance, float yDistance)
        {
            Transform num01 = go.transform.Find(path);
            if (gComponent.displayObject?.gameObject != null)
            {
                Transform t = gComponent.displayObject.gameObject.transform;
                t.SetParent(num01, false);
                t.localPosition = new Vector3(xDistance, yDistance, 0);
                t.localScale = new Vector3(0.01f, 0.01f, 1);
            }
        }

        private void ScheduleAutoModeSimulatedClick(GButton target, Func<bool> skipWhenTrue)
        {
            CancelAutoModeSimulatedClick();
            if (!TestManager.Instance.IsAutoModeRunning || target == null)
                return;

            _autoModeSimulatedClick = (obj) =>
            {
                try
                {
                    if (skipWhenTrue != null && skipWhenTrue())
                        return;
                    if (target != null && contentPane != null && contentPane.visible)
                        target.onClick.Call();
                }
                finally
                {
                    var cb = _autoModeSimulatedClick;
                    if (cb != null)
                    {
                        Timers.inst.Remove(cb);
                        _activeTimers.Remove(cb);
                        _autoModeSimulatedClick = null;
                    }
                }
            };
            _activeTimers.Add(_autoModeSimulatedClick);
            Timers.inst.Add(AutoModeSimulateClickDelaySeconds, 1, _autoModeSimulatedClick);
        }

        private void PlayAnim(Animator animator, string animName)
        {
            animator.Rebind();
            animator.Play(animName, -1, 0);
            animator.Update(0);
        }

        private void OnBtnStartClick()
        {
            if (isClose) return;
            isClose = true;

            PlayAnim(spineAnim, mode + curLang + "_end");


            AddTimer(0.9f, (object obj) =>
            {
                CloseSelf(new EventData<string>("Result", "i am here 1"));
            });
        }
    }
}