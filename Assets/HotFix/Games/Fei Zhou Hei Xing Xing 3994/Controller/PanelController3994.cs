using GameMaker;
using SlotMaker;

namespace FeiZhouHeiXingXing_3994
{
    public class PanelController3994 : PanelBaseController
    {
        protected override string PanelPackagePath => "Assets/GameRes/Panel/Panel3994/FGUIs";
        
        protected override void OnPropertyGameState(EventData res = null)
        {
            string gameState = (string)res?.value;

            if (gameState == GameState.Spin)
                win.text = 0.ToString();
            ClearSingleLineText();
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
    }
}

