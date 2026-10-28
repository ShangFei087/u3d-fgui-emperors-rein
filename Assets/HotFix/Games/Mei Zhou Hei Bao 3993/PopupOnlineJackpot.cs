using FairyGUI;
using GameMaker;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeiZhouHeiBao_3993
{
    /// <summary>
    /// 大厅联网彩金中奖弹窗。按 jackpotId 切换 Grand / Major / Minor / Mini 展示框。
    /// 序列帧动画由 FairyGUI 的 MovieClip 播放，节点名是 mcSweep、mcStars、mcText 加档位名。
    /// </summary>
    public class PopupOnlineJackpot : MachinePageBase
    {
        /// <summary>FairyGUI 包名。</summary>
        public new const string pkgName = "MeiZhouHeiBao";
        /// <summary>弹窗组件名。</summary>
        public new const string resName = "PopupOnlineJackpot";

        private static readonly string[] TierNames = { "Grand", "Major", "Minor", "Mini" };
        /// <summary>展示结束后自动关页，秒。不受 timeScale 影响。</summary>
        private const float AutoCloseSeconds = 5f;

        /// <summary>中奖分数，网络层已经换成机台分。</summary>
        private long _winCredit;
        /// <summary>0 Grand，1 Major，2 Minor，3 Mini。</summary>
        private int _jackpotType;
        /// <summary>防止收集连点。</summary>
        private bool _isClosed;
        /// <summary>到时关页。</summary>
        private TimerCallback _autoClickCallback;

        protected override void OnInit()
        {
            contentPane = UIPackage.CreateObject(pkgName, resName).asCom;
            base.OnInit();

            machineBtnClickHelper = new MachineButtonClickHelper()
            {
                shortClickHandler = new Dictionary<MachineButtonKey, Action<MachineButtonInfo>>()
                {
                    [MachineButtonKey.BtnSpin] = (info) =>
                    {
                        //if (PanelBaseController.ShouldBlockPhysicalSpinInput)
                        //    return;
                        ClosePopup();
                    },
                }
            };

            isInit = true;
            preLoadedCallback?.Invoke();
        }

        public override void OnOpen(PageName currentPageName, EventData eventData)
        {
            base.OnOpen(currentPageName, eventData);
            _isClosed = false;
            _winCredit = 0;
            _jackpotType = 0;

            EventData<Dictionary<string, object>> dictData = eventData as EventData<Dictionary<string, object>>;
            if (dictData?.value != null)
            {
                if (dictData.value.TryGetValue("winCredit", out object creditObj) && creditObj != null)
                    _winCredit = Convert.ToInt64(creditObj);
                if (dictData.value.TryGetValue("jackpotType", out object typeObj) && typeObj != null)
                    _jackpotType = Convert.ToInt32(typeObj);
            }

            if (_jackpotType < 0 || _jackpotType >= TierNames.Length)
                _jackpotType = 0;

            InitParam();
        }

        public override void InitParam()
        {
            if (!isOpen || contentPane == null)
                return;

            Controller jackpotCtrl = contentPane.GetController("jackpotType");
            if (jackpotCtrl != null)
                jackpotCtrl.selectedIndex = _jackpotType;

            GTextField txtWin = contentPane.GetChild("txtWin")?.asTextField;
            if (txtWin != null)
                txtWin.text = _winCredit.ToString("N0");

            GButton btnCollect = contentPane.GetChild("btnCollect")?.asButton;
            if (btnCollect != null)
            {
                btnCollect.onClick.Clear();
                btnCollect.onClick.Add(() => ClosePopup());
            }

            string tier = TierNames[_jackpotType];
            PlayMovieClip("mcSweep" + tier, false);
            PlayMovieClip("mcStars" + tier, true);
            PlayMovieClip("mcText" + tier, false);

            if (_autoClickCallback != null)
                Timers.inst.Remove(_autoClickCallback);
            _autoClickCallback = obj => ClosePopup();
            Timers.inst.Add(AutoCloseSeconds, 1, _autoClickCallback);
        }

        public override void OnClose(EventData eventData = null)
        {
            if (_autoClickCallback != null)
            {
                Timers.inst.Remove(_autoClickCallback);
                _autoClickCallback = null;
            }

            _isClosed = true;
            base.OnClose(eventData);
        }

        /// <summary>星星循环，扫光和标题字只播一轮。节点还没在编辑器里做成 MovieClip 时跳过。</summary>
        private void PlayMovieClip(string childName, bool loop)
        {
            GObject child = contentPane.GetChild(childName);
            GMovieClip clip = child?.asMovieClip;
            if (clip == null)
                return;

            clip.visible = true;
            clip.playing = true;
            clip.SetPlaySettings(0, -1, loop ? 0 : 1, -1);
        }

        private void ClosePopup()
        {
            if (_isClosed)
                return;
            _isClosed = true;
            CloseSelf(null);
        }
    }
}
