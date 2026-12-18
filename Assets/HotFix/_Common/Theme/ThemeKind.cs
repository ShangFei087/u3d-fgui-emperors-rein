/// <summary>
/// 产品主题种类。公共层只认枚举，不依赖具体大厅/子游戏类型。
/// </summary>
public enum ThemeKind
{
    /// <summary>财富主题（TreasuryHall，游戏 3999/3998/3997/3996）</summary>
    Treasury = 0,

    /// <summary>Savage 主题（SavageHall，游戏 3995/3994/3993）</summary>
    Savage = 1,

    /// <summary>测试大厅（TestHall，可进全部已配置子游戏；仅调试用）</summary>
    Test = 2,
    /// <summary>中国风大厅（CnStyle，游戏3990-中国古道/3983-美猴王/3992-财神发发发2）</summary>
    CnStyle = 3,
}
