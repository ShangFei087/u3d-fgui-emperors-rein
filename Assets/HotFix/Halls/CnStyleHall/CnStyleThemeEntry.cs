using UnityEngine;

namespace CnStyleHall
{
    /// <summary>
    /// 测试主题入口：预载/打开/返回/关闭 CnStyleHallMain（可进全部已配置子游戏）。
    /// </summary>
    public sealed class CnStyleThemeEntry : IThemeEntry
    {
        static readonly CnStyleThemeEntry _instance = new CnStyleThemeEntry();

        public static CnStyleThemeEntry Instance => _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void AutoRegister()
        {
            Register();
        }

        public static void Register()
        {
            ThemeRuntime.Register(ThemeKind.CnStyle, _instance);
        }

        public void PreloadHall()
        {
            PageManager.Instance.PreloadPage(ThemeProfile.CnStyle.HallPageName, null);
        }

        public void OpenHall()
        {
            CnStyleHallMain.OpenCnStyleHallMain();
        }

        public void ReturnToHall()
        {
            CnStyleHallMain.OpenCnStyleHallMain();
        }

        public void CloseHall()
        {
            PageManager.Instance.ClosePage(ThemeProfile.CnStyle.CloseHallPageName);
        }
    }
}
