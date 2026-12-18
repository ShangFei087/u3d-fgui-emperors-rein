using FairyGUI;
using GameMaker;
using SlotMaker;
using UnityEngine;

namespace MeiHouWang_3983
{
    /// <summary>美猴王底部面板。大奖赢分框挂在面板根的 anchorWinBorder 上。</summary>
    public class PanelController3983 : PanelBaseController
    {
        protected override string PanelPackagePath => "Assets/GameRes/Panel/Panel3983/FGUIs";

        const string SgWinBorderPath = "Assets/GameRes/Panel/Panel3983/Prefabs/Eff_sg_winborder.prefab";

        GameObject _winBorderPrefab;
        GameObject _winBorderClone;
        GComponent _anchorWinBorder;

        public GComponent AnchorWinBorder => _anchorWinBorder;

        protected override void InitParam()
        {
            base.InitParam();
            _anchorWinBorder = gOwnerPanel?.GetChild("anchorWinBorder")?.asCom;
            if (_anchorWinBorder == null || _winBorderPrefab != null)
                return;

            ResourceManager02.Instance.LoadAsset<GameObject>(SgWinBorderPath, prefab =>
            {
                _winBorderPrefab = prefab;
                EnsureWinBorder();
            });
        }

        /// <summary>拖尾到达时亮一下大奖赢分框。</summary>
        public void ShowSgWinBorder()
        {
            if (!EnsureWinBorder() || _winBorderClone == null)
                return;

            SetHolderVisible(true);
            _winBorderClone.SetActive(true);
            ParticleSystem[] particles = _winBorderClone.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particles.Length; i++)
            {
                particles[i].Clear(true);
                particles[i].Play(true);
            }
        }

        /// <summary>只隐藏赢分框，不销毁。</summary>
        public void HideSgWinBorder()
        {
            if (_winBorderClone == null)
                return;

            ParticleSystem[] particles = _winBorderClone.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particles.Length; i++)
            {
                particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particles[i].Clear(true);
            }

            _winBorderClone.SetActive(false);
            SetHolderVisible(false);
        }

        bool EnsureWinBorder()
        {
            if (_anchorWinBorder == null && gOwnerPanel != null)
                _anchorWinBorder = gOwnerPanel.GetChild("anchorWinBorder")?.asCom;
            if (_anchorWinBorder == null || _winBorderPrefab == null)
                return false;

            bool created = _winBorderClone == null;
            if (created)
            {
                _winBorderClone = Object.Instantiate(_winBorderPrefab);
                _winBorderClone.SetActive(false);
            }

            GameObject current = GameCommon.FguiUtils.GetWrapperTarget(_anchorWinBorder);
            if (current == null)
                GameCommon.FguiUtils.AddWrapper(_anchorWinBorder, _winBorderClone);
            else if (current != _winBorderClone)
                GameCommon.FguiUtils.ChangeWrapperTarget(_anchorWinBorder, _winBorderClone, true);

            GameCommon.FguiUtils.RefreshWrapper(_anchorWinBorder);
            if (created)
                HideSgWinBorder();
            return true;
        }

        void SetHolderVisible(bool visible)
        {
            GGraph holder = _anchorWinBorder?.GetChild("holder")?.asGraph;
            if (holder != null)
                holder.visible = visible;
        }
    }
}
