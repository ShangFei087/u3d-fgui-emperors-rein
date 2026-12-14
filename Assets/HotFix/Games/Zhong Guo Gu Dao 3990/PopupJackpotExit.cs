using FairyGUI;
using GameMaker;
using SlotMaker;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace ZhongGuoGuDao_3990
{
    public class PopupJackpotExit : MachinePageBase
    {
        public new const string pkgName = "ZhongGuoGuDao_3990";
        public new const string resName = "PopupJackpotExit";

        private GameObject goAnchorSpine, goAnchorSpineObj;
        private GComponent anchorSpine;
        private Animator animator;
        private GButton closeBtn;
        private GTextField winCredit;

        private bool isClose = false;

        private EventData _data;
        private bool isInit = false;
        private List<TimerCallback> _activeTimers = new List<TimerCallback>(); // 活跃定时器列表
        private TimerCallback _autoModeSimulatedClick;
        private Action callback = null;
        private const float AutoModeSimulateClickDelaySeconds = 3f;

        private string curLang = "ENG";
        private const string mode = "JSK_";

        protected override void OnInit()
        {
            contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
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

            closeBtn = this.contentPane.GetChild("closeBtn").asButton;
            winCredit = this.contentPane.GetChild("socre").asTextField;
            winCredit.text = string.Empty;

            GComponent loadAnchorSpine = contentPane.GetChild("anchorSpine").asCom;
            if (loadAnchorSpine != anchorSpine)
            {
                GameCommon.FguiUtils.DeleteWrapper(anchorSpine);
                anchorSpine = loadAnchorSpine;
                goAnchorSpineObj = GameObject.Instantiate(goAnchorSpine);
                animator = goAnchorSpineObj.transform.GetChild(0).GetChild(0).GetComponent<Animator>();

                ChangeParent(closeBtn, goAnchorSpineObj, "Anchor/Spine Mecanim GameObject (sg_bor_CJtsk)/SkeletonUtility-SkeletonRoot/root/bone/collect", -1.88f, 0f);
                GameCommon.FguiUtils.AddWrapper(anchorSpine, goAnchorSpineObj);
            }

            closeBtn.onClick.Clear();

            preLoadedCallback?.Invoke();

            if (!isOpen) return;
            PlayAnim(mode + curLang + "_start");
            closeBtn.visible = true;

            AddTimer(0.5f, (object obj) =>
            {
                winCredit.visible = true;
                NumberAnimation.Instance.AnimateNumber(winCredit, 0, ContentModel.Instance.BonusBet + ContentModel.Instance.TotalJackpotBet, 1.0f, EaseType.Linear, () => { });
            });

            AddTimer(1.5f, (object obj) =>
            {
                closeBtn.onClick.Add(OnBtnStartClick);
                closeBtn.touchable = true;
                isClose = false;
            });

            AddTimer(2f, (object obj) =>
            {
                ScheduleAutoModeSimulatedClick(closeBtn, () => isClose);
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

        private void PlayAnim(string animName)
        {
            animator.Rebind();
            animator.Play(animName, -1, 0);
            animator.Update(0);
        }

        private void OnBtnStartClick()
        {
            if (isClose) return;
            isClose = true;

            PlayAnim(mode + curLang + "_end");
            winCredit.visible = false;


            AddTimer(0.6f, (object obj) =>
            {
                closeBtn.visible = false;
            });

            AddTimer(0.9f, (object obj) =>
            {
                CloseSelf(new EventData<string>("Result", "i am here 1"));
            });
        }
    }
}