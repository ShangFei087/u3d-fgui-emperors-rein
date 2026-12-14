using System.Collections.Generic;
using FairyGUI;
using GameMaker;
using SlotMaker;
using System;
using UnityEngine;

namespace ZhongGuoGuDao_3990
{
    public class PopupFreeSpinExit : MachinePageBase
    {
        public new const string pkgName = "ZhongGuoGuDao_3990";
        public new const string resName = "PopupFreeSpinExit";

        private new bool isInit = false;
        private bool isClose = false;

        private EventData _data;

        private GameObject go, goObj;
        private Animator goAnim;

        private GButton exitBtn;
        private GComponent anchorSpine;
        private GTextField sorceTxt;
        private Action callBack;


        private List<TimerCallback> _activeTimers = new List<TimerCallback>(); // 活跃定时器列表

        private string curLang = "ENG";


        private const float AutoModeSimulateClickDelaySeconds = 3f;
        private TimerCallback _autoModeSimulatedClick;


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
                "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PopupFreeGame/ExitSpine.prefab",
                (GameObject clone) =>
                {
                    go = clone;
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

            StopAll();
            base.OnClose(data);
        }


        public void InitParam(EventData data)
        {
            if (data != null) _data = data;

            if (!isInit) return;

            CancelAutoModeSimulatedClick();

            exitBtn = this.contentPane.GetChild("exitBtn").asButton;
            sorceTxt = contentPane.GetChild("score").asTextField;

            GComponent loadAnchor = this.contentPane.GetChild("anchorSpine").asCom;
            if (loadAnchor != anchorSpine)
            {
                GameCommon.FguiUtils.DeleteWrapper(anchorSpine);
                anchorSpine = loadAnchor;
                goObj = GameObject.Instantiate(go);
                goAnim = goObj.transform.GetChild(0).GetChild(0).GetComponent<Animator>();
                //ChangeParent(sorceTxt, goObj, "Anchor/Spine Mecanim GameObject (fg_bor_MFjsk)/SkeletonUtility-SkeletonRoot/root/bone/bone2", -1.3f, 1.68f);
                ChangeParent(exitBtn, goObj, "Anchor/Spine Mecanim GameObject (fg_bor_MFjsk)/SkeletonUtility-SkeletonRoot/root/bone/COLLECT", -1.95f, -2.4f);
                GameCommon.FguiUtils.AddWrapper(anchorSpine, goObj);
            }


            preLoadedCallback?.Invoke();

            exitBtn.touchable = false;
            if (!isOpen) return;
            exitBtn.visible = true;

            if (_data != null)
            {
                Dictionary<string, object> argDic = (Dictionary<string, object>)_data.value;
                sorceTxt.text = argDic["baseGameWinCredit"].ToString();
                if (argDic.ContainsKey("callback"))
                {
                    callBack = (Action)argDic["callback"];
                }
            }
            else
            {
                sorceTxt.text = "99999";
                callBack = null;
            }

            exitBtn.onClick.Clear();
            exitBtn.onClick.Add(OnBtnStartClick);


            PlayAnim(goAnim, curLang + "_start");
            sorceTxt.visible = true;

            AddTimer(1.2f, (object obj) =>
            {
                exitBtn.touchable = true;
            });

            AddTimer(1.5f, (object obj) =>
            {
                ScheduleAutoModeSimulatedClick(exitBtn, () => isClose);
            });

        }


        private void OnBtnStartClick()
        {
            if (isClose) return;
            isClose = true;

            PlayAnim(goAnim, curLang + "_end");
            sorceTxt.visible = false;

            AddTimer(1.2f, (object obj) =>
            {
                exitBtn.visible = false;
            });

            AddTimer(1.33f, (object obj) =>
            {
                CloseSelf(new EventData<string>("Result", "i am here 1"));
            });
        }



        private void PlayAnim(Animator animator, string animName)
        {
            animator.Rebind();
            animator.Play(animName, -1, 0);
            animator.Update(0);
        }



        private void PlayEffectAnim(Transform effect)
        {
            ParticleSystem particle = effect.GetComponent<ParticleSystem>();
            particle.Play();

            // 递归播放所有子物体的粒子系统
            foreach (Transform child in effect)
            {
                PlayEffectAnim(child);
            }
        }

        private void StopEffectAnim(Transform effect)
        {
            ParticleSystem particle = effect.GetComponent<ParticleSystem>();
            particle.Stop();
            foreach (Transform child in effect)
            {
                // 递归暂停所有子物体的粒子系统
                StopEffectAnim(child);
            }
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

        private void CancelAutoModeSimulatedClick()
        {
            if (_autoModeSimulatedClick == null) return;
            Timers.inst.Remove(_autoModeSimulatedClick);
            _activeTimers.Remove(_autoModeSimulatedClick);
            _autoModeSimulatedClick = null;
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
    }
}