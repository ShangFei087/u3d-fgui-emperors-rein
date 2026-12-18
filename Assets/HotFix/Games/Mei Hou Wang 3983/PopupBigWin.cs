using FairyGUI;
using GameMaker;
using Spine.Unity;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeiHouWang_3983
{
    /// <summary>普通局 Big / Huge / Massive 弹窗。播 start，数字滚动后自动关闭。</summary>
    public class PopupBigWin : MachinePageBase
    {
        public const string pkgName = "MeiHouWang";
        public const string resName = "PopupBigWin";

        private const string PrefabPath =
            "Assets/GameRes/Games/Mei Hou Wang 3983/Prefabs/PopupBigWin/PopupBigWin.prefab";

        private readonly float[] _closeBigWinTime = { 2.5f, 4.8f, 7.2f };
        private readonly string[] _winString = { "BIG", "HUGE", "MASSIVE" };
        private readonly string[] _skinTier = { "big", "super", "mega" };

        private long _score;
        private int _winIndex;
        private GTextField _textBigWin;
        private GameObject _goBigWin;
        private GameObject _cloneBigWin;
        private GComponent _anchorBigWin;
        private AnimPlayer _animBigWin;
        private TimerCallback _rollCallback;
        private TimerCallback _exitCallback;

        /// <summary>创建弹窗并加载 BigWin Spine。</summary>
        protected override void OnInit()
        {
            contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
            base.OnInit();
            ResourceManager02.Instance.LoadAsset<GameObject>(PrefabPath, clone =>
            {
                _goBigWin = clone;
                isInit = true;
                InitParam();
            });
        }

        /// <summary>解析赢分和档位，再刷新界面。</summary>
        public override void OnOpen(PageName currentPageName, EventData eventData)
        {
            base.OnOpen(currentPageName, eventData);
            if (eventData?.value is Dictionary<string, object> dic)
            {
                if (dic.TryGetValue("baseGameWinCredit", out object scoreVal) && scoreVal is long longScore)
                    _score = longScore;
                string winType = dic.TryGetValue("WinType", out object wt) ? wt.ToString() : "";
                _winIndex = Array.IndexOf(_winString, winType);
            }

            if (_winIndex < 0) _winIndex = 0;
            if (_winIndex > 2) _winIndex = 2;
            InitParam();
        }

        /// <summary>绑定赢分文本和 Spine。打开时播 start，并定时滚分、关页。</summary>
        public override void InitParam()
        {
            if (!isInit) return;
            preLoadedCallback?.Invoke();

            _textBigWin = contentPane.GetChild("txtWin").asTextField;
            _textBigWin.text = string.Empty;

            GComponent local = contentPane.GetChild("anchorBigWin").asCom;
            if (_cloneBigWin == null && _goBigWin != null)
                _cloneBigWin = UnityEngine.Object.Instantiate(_goBigWin);
            if (_anchorBigWin != local && _cloneBigWin != null)
            {
                GameCommon.FguiUtils.AddWrapper(local, _cloneBigWin);
                _anchorBigWin = local;
                _animBigWin = new AnimPlayer(_cloneBigWin);
            }

            if (!isOpen) return;

            ClearTimers();
            if (_anchorBigWin != null)
                _anchorBigWin.visible = true;
            ApplyBigWinSkin();
            _animBigWin?.Play("start");

            _rollCallback = _ =>
                NumberAnimation.Instance.AnimateNumber(_textBigWin, 0, _score, _closeBigWinTime[_winIndex] - 1f, EaseType.Linear, () => { });
            Timers.inst.Add(0, 1, _rollCallback);
            _exitCallback = Exit;
            Timers.inst.Add(_closeBigWinTime[_winIndex] / Time.timeScale, 1, _exitCallback);
        }

        /// <summary>关页时停掉滚分和定时器，并藏起 Spine。</summary>
        public override void OnClose(EventData eventData = null)
        {
            NumberAnimation.Instance.StopAllAnimations();
            ClearTimers();
            if (_anchorBigWin != null)
                _anchorBigWin.visible = false;
            base.OnClose(eventData);
        }

        /// <summary>到时关闭弹窗。</summary>
        private void Exit(object obj = null)
        {
            NumberAnimation.Instance.StopAllAnimations();
            if (_textBigWin != null)
                _textBigWin.text = string.Empty;
            ClearTimers();
            CloseSelf(null);
        }

        /// <summary>按档位和语言切换 Big / Super / Mega 皮肤。</summary>
        void ApplyBigWinSkin()
        {
            if (_cloneBigWin == null)
                return;

            SkeletonMecanim mecanim = _cloneBigWin.GetComponentInChildren<SkeletonMecanim>(true);
            if (mecanim == null)
                return;

            int tierIndex = _winIndex;
            if (tierIndex < 0 || tierIndex >= _skinTier.Length)
                tierIndex = 0;
            string lang = I18nMgr.language == I18nLang.en ? "en" : "cn";
            string skinName = _skinTier[tierIndex] + "_" + lang;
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

        /// <summary>移除滚分和关页定时器。</summary>
        private void ClearTimers()
        {
            if (_rollCallback != null)
                Timers.inst.Remove(_rollCallback);
            if (_exitCallback != null)
                Timers.inst.Remove(_exitCallback);
            _rollCallback = null;
            _exitCallback = null;
        }
    }
}
