using FairyGUI;
using GameMaker;
using slotEmperorsRein;
using SlotMaker;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PanelController3990 : SlotMaker.PanelBaseController
{
    new SpinButtonController spinBtnCtrl = new SpinButtonController();
    protected override string PanelPackagePath => "Assets/GameRes/Panel/Panel3990/FGUIs";

    //protected override string ShortSpinPrefabPath => "Assets/GameRes/Panel/Panel3995/Prefabs/Eff_ShortSpin.prefab";
    //protected override string LongSpinPrefabPath => "Assets/GameRes/Panel/Panel3995/Prefabs/Eff_LongSpin.prefab";

    private GComponent _anchorWinBorder;

    public GComponent AnchorWinBorder => _anchorWinBorder;

    protected override void InitParam()
    {
        base.InitParam();

        _anchorWinBorder = gOwnerPanel.GetChild("anchorWinBorder")?.asCom;
        if (_anchorWinBorder == null)
            return;
    }

    protected override void OnPropertyChangeBtnSpinState(EventData res = null)
    {
        base.OnPropertyChangeBtnSpinState(res);
    }

    protected override void OnPropertyGameState(EventData res = null)
    {
        string gameState = (string)res?.value;

        if (gameState == GameState.Spin)
        {
            win.text = 0.ToString();
            ClearSingleLineText();
        }

        else if (gameState == GameState.FreeSpin)
        {
            ClearSingleLineText();
        }
    }

    /// <summary>免费断电重连刷新Bet。</summary>
    public void ReconnectionApplyBet()
    {
        var betList = SBoxModel.Instance.betList;
        if (betList == null || betList.Count == 0 || bet == null)
            return;
        int betIndex = MainModel.Instance.contentMD.betIndex;
        if (betIndex < 0) betIndex = 0;
        if (betIndex >= betList.Count) betIndex = betList.Count - 1;
        MainModel.Instance.contentMD.betIndex = betIndex;
        MainModel.Instance.contentMD.totalBet = betList[betIndex];
        ChangeBetButtonInteractable(betIndex, betList.Count);
        RequestSetBetWithDedup((int)MainModel.Instance.contentMD.totalBet);
    }


    /// <summary>
    /// 返回大厅
    /// </summary>
    protected override void BackHall()
    {
        Debug.Log("返回大厅:" + MainModel.Instance.gameID);
        PagLifecycle.ReleaseCurrentGame();
        switch (MainModel.Instance.gameID)
        {
            case 1700:
                PageManager.Instance.ClosePage(PageName.SlotZhuZaiJinBiPageGameMain);
                break;
            case 3990:
                PageManager.Instance.ClosePage(PageName.ZhongGuoGuDaoPageGameMain);
                break;
            case 3993:
                PageManager.Instance.ClosePage(PageName.MeiZhouHeiBaoPageGameMain);
                break;
            case 3994:
                PageManager.Instance.ClosePage(PageName.FeiZhouHeiXingXingPageGameMain);
                break;
            case 3995:
                PageManager.Instance.ClosePage(PageName.HuoYanGongNiuPageGameMain);
                break;
            case 3999:
                PageManager.Instance.ClosePage(PageName.CaiFuZhiMenPageGameMain);
                break;
            case 3998:
                PageManager.Instance.ClosePage(PageName.XingYunZhiLunPageGameMain);
                break;
            case 3997:
                PageManager.Instance.ClosePage(PageName.CaiFuZhiJiaPageGameMain);
                break;
            case 3996:
                PageManager.Instance.ClosePage(PageName.CaiFuHuoChePageGameMain);
                break;
            case 4000:
                PageManager.Instance.ClosePage(PageName.SlotFanBeiChaoRenPageGameMain);
                break;
            case 4001:
                PageManager.Instance.ClosePage(PageName.SlotCkmTestPageGameMain);
                break;
        }

        if (ThemeRuntime.HasCurrent)
            ThemeRuntime.Current.ReturnToHall();
        else
            Debug.LogError($"[PanelBaseController] ThemeRuntime 无当前 IThemeEntry: {ThemeRuntime.SelectedKind}，无法返回大厅");
    }
}