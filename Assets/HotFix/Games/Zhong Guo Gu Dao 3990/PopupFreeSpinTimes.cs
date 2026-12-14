using FairyGUI;
using GameMaker;
using SlotMaker;
using System;
using System.Collections.Generic;
using System.Xml.Linq;
using UnityEngine;

namespace ZhongGuoGuDao_3990
{
    public class PopupFreeSpinTimes : MachinePageBase
    {
        public new const string pkgName = "ZhongGuoGuDao_3990";
        public new const string resName = "PopupFreeSpinTimes";

        private EventData _data;

        private GComponent anchorSpine;
        private GameObject goBtn, goSpine, spineObj;
        private Animator spineAnim;

        private Animator[] animators = new Animator[5];
        private GButton[] exitBtns = new GButton[5];
        private GameObject[] exitObj = new GameObject[5];

        private Action callBack;

        private List<TimerCallback> _activeTimers = new List<TimerCallback>(); // 活跃定时器列表

        private string curLang = "_en";


        private const float AutoModeSimulateClickDelaySeconds = 3f;
        private TimerCallback _autoModeSimulatedClick;

        private bool isClose = false;

        protected override void OnInit()
        {
            this.contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
            base.OnInit();

            int count = 2;

            Action callback = () =>
            {
                if (--count == 0)
                {
                    isInit = true;
                    InitParam(null);
                }
            };

            ResourceManager02.Instance.LoadAsset<GameObject>(
                "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PopupFreeGame/ChooseBtn.prefab",
                (GameObject clone) =>
                {
                    goBtn = clone;
                    callback();
                });

            ResourceManager02.Instance.LoadAsset<GameObject>(
                "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/PopupFreeGame/FreeTimesBg.prefab",
                (GameObject clone) =>
                {
                    goSpine = clone;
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
                        OnBtnStartClick(0);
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

            GComponent anchorFreeTimeBg = contentPane.GetChild("anchorSpine").asCom;
            if(anchorSpine != anchorFreeTimeBg)
            {
                GameCommon.FguiUtils.DeleteWrapper(anchorSpine);
                anchorSpine = anchorFreeTimeBg;
                spineObj = GameObject.Instantiate(goSpine);
                spineAnim = spineObj.transform.GetChild(0).GetChild(0).GetComponent<Animator>();
                GameCommon.FguiUtils.AddWrapper(anchorSpine, spineObj);
            }


            for(int i = 0; i < 5; i++)
            {
                GButton gButton = contentPane.GetChild("chooseBtn" + i).asButton;
                int index = i;
                if (exitBtns[i] != gButton)
                {
                    if (exitBtns[i] != null)
                    {
                        GameCommon.FguiUtils.DeleteWrapper(exitBtns[i].GetChild("anchorBtn").asCom);
                    }
                    exitBtns[i] = gButton;
                    GComponent example = exitBtns[i].GetChild("anchorBtn").asCom;
                    exitObj[i] = GameObject.Instantiate(goBtn);
                    animators[i] = exitObj[i].transform.GetChild(0).GetChild(0).GetComponent<Animator>();
                    GameCommon.FguiUtils.AddWrapper(example, exitObj[i]);
                }
                exitBtns[i].visible = false;

                exitBtns[i].onClick.Clear();
                exitBtns[i].onClick.Add(() => OnBtnStartClick(index));
            }


            preLoadedCallback?.Invoke();

            if (!isOpen) return;

            PlayAnim(spineAnim, "start" + curLang);


            AddTimer(0.2f, (object obj) =>
            {
                for (int i = 0; i < 5; i++)
                {
                    exitBtns[i].visible = true;
                }
            });

            AddTimer(1.5f, (object obj) =>
            {
                ScheduleAutoModeSimulatedClick(exitBtns[0], () => isClose);
            });

        }

        private void OnBtnStartClick(int index)
        {
            if (isClose) return;
            isClose = true;


            PlayAnim(animators[index], "end");
            AddTimer(0.5f, (object obj) =>
            {
                PlayAnim(spineAnim, "end" + curLang);
            });
            

            AddTimer(1f, (object obj) =>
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
