using FairyGUI;
using GameMaker;
using SlotMaker;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ZhongGuoGuDao_3990
{
    public class PopupBigWin : MachinePageBase
    {
        public new const string pkgName = "ZhongGuoGuDao_3990";
        public new const string resName = "PopupBigWin";

        private EventData _data = null;

        private GTextField sorceText;

        private GameObject bigWinPref, bigWinObj;
        private GComponent anchorSpine;
        private Animator animator;

        private long score;//分数
        private string WinType;
        private int WinIndex;  //bigwin等级下标

        //定时器
        private List<TimerCallback> _timerCallbacks = new List<TimerCallback>();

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
                    //InitParam(null);
                }
            };
            // 加载预制体
            ResourceManager02.Instance.LoadAsset<GameObject>(
                "Assets/GameRes/Games/Zhong Guo Gu Dao 3990/Prefabs/GameBgEffect/BigWin.prefab",
                (GameObject clone) =>
                {
                    bigWinPref = clone;
                    callback();
                });
        }
    }
}