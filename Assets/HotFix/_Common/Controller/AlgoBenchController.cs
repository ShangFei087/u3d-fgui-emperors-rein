using FairyGUI;
using MeiZhouHeiBao_3993;
using SBoxApi;
using SlotMaker;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 算法跑局页。换游戏只切算法卡，不打开滚轴。Spin 连跑指定付费局并刷新算法统计。
/// </summary>
public class AlgoBenchController : MonoBehaviour
{
    const string PackageItem = "ui://9ffscgs4abch01";
    const string RoundBoxUrl = "ui://9ffscgs4abch04";
    const string RoundItemUrl = "ui://9ffscgs4abch03";

    static readonly PageName[] GamePages =
    {
        PageName.SlotZhuZaiJinBiPageGameMain,
        PageName.SlotZhuZaiJinBiPopupBigWin,
        PageName.SlotZhuZaiJinBiPopupGameLoading,
        PageName.SlotZhuZaiJinBiPopupFreeSpinTrigger,
        PageName.MeiZhouHeiBaoPopupGameLoading,
        PageName.MeiZhouHeiBaoPageGameMain,
        PageName.MeiZhouHeiBaoPopupBigWin,
        PageName.MeiZhouHeiBaoPopupFreeSpinTrigger,
        PageName.MeiZhouHeiBaoPopupFreeSpinResult,
        PageName.MeiZhouHeiBaoPopupSmallGameTrigger,
        PageName.MeiZhouHeiBaoPopupSmallGameResult,
        PageName.MeiZhouHeiBaoPopupSmallGameJackpotWin,
        PageName.CaiFuHuoChePopupGameLoading,
        PageName.CaiFuHuoChePopupFreeSpinTrigger,
        PageName.CaiFuHuoChePopupJackpotGameTrigger,
        PageName.CaiFuHuoChePopupJackpotGameExit,
        PageName.CaiFuHuoChePopupFreeSpinResult,
        PageName.CaiFuHuoChePageGameMain,
        PageName.CaiFuZhiJiaPopupGameLoading,
        PageName.CaiFuZhiJiaPageGameMain,
        PageName.CaiFuZhiJiaPopupBigWin,
        PageName.CaiFuZhiJiaPopupSmallGameWin,
        PageName.CaiFuZhiJiaPopupFreeSpinTrigger,
        PageName.CaiFuZhiJiaPopupFreeSpinResult,
        PageName.CaiFuZhiJiaPopupSmallGameTrigger,
        PageName.CaiFuZhiJiaPopupSmallGameResult,
        PageName.XingYunZhiLunPopupGameLoading,
        PageName.XingYunZhiLunPageGameMain,
        PageName.XingYunZhiLunPopupJackpotGameResult,
        PageName.XingYunZhiLunPopupFreeSpinTrigger,
        PageName.XingYunZhiLunPopupFreeSpinResult,
        PageName.XingYunZhiLunPopupJackpotGameTrigger,
        PageName.XingYunZhiLunPopupJackpotGameExit,
        PageName.XingYunZhiLunPopupJackpotGameEnter,
        PageName.XingYunZhiLunPopupJackpotGameQuit,
        PageName.XingYunZhiLunPopupZhuanPan,
        PageName.CaiFuZhiMenPopupGameLoading,
        PageName.CaiFuZhiMenPageGameMain,
        PageName.CaiFuZhiMenPopupFreeSpinTrigger,
        PageName.CaiFuZhiMenPopupJackpotGame,
        PageName.CaiFuZhiMenPopupJackpotResult,
        PageName.CaiFuZhiMenPopupFreeSpinResult,
        PageName.CaiFuZhiMenPopupJackpotTrigger,
        PageName.CaiFuZhiMenPopupJackpotLoad,
    };

    static AlgoBenchController _host;

    GComponent _view;
    GList _listGame;
    GTextInput _inputRounds;
    GButton _btnSpin;
    GTextField _txtGameId;
    GTextField _txtProgress;
    GTextField _txtTip;
    GList _listRound;
    GTextField _txtRoundDetail;
    Coroutine _runCo;
    int _selectedGameId;
    int _paid;
    int _targetPaid = 100000;
    bool _running;
    bool _stop;
    bool _switchReady;
    bool _hideWhenIdle;
    bool _listening;

    public static void Open()
    {
        if (ApplicationSettings.Instance.isMock)
        {
            TestManager.Instance.ShowTip("算法跑局需要真机");
            return;
        }

        if (_host == null)
        {
            var go = new GameObject(nameof(AlgoBenchController));
            DontDestroyOnLoad(go);
            _host = go.AddComponent<AlgoBenchController>();
        }

        _host.Show();
    }

    void Show()
    {
        if (_view == null)
            CreateView();
        _view.visible = true;
        _hideWhenIdle = false;
        _view.sortingOrder = 300;
        BindStatsEvents();
        FillGameList();
    }

    void CreateView()
    {
        _view = UIPackage.CreateObjectFromURL(PackageItem)?.asCom;
        if (_view == null)
            _view = BuildFallbackView();

        GRoot.inst.AddChild(_view);
        _view.SetSize(GRoot.inst.width, GRoot.inst.height);
        _view.AddRelation(GRoot.inst, RelationType.Size);
        GGraph bg = _view.GetChild("bg") as GGraph;
        if (bg != null)
        {
            bg.SetSize(_view.width, _view.height);
            bg.DrawRect(_view.width, _view.height, 0, Color.clear, new Color(0.08f, 0.08f, 0.08f, 0.96f));
            bg.AddRelation(_view, RelationType.Size);
        }

        _listGame = _view.GetChild("listGame").asList;
        _inputRounds = _view.GetChild("inputRounds").asTextInput;
        _btnSpin = _view.GetChild("btnSpin").asButton;
        _txtGameId = _view.GetChild("txtGameId").asTextField;
        _txtProgress = _view.GetChild("txtProgress").asTextField;
        _txtTip = _view.GetChild("txtTip").asTextField;

        _btnSpin.onClick.Set(OnClickSpin);
        _view.GetChild("btnClose").asButton.onClick.Set(OnClickClose);
        EnsureRoundList();
        _inputRounds.text = "100000";
        _txtProgress.text = "0/100000";
        _txtGameId.text = "游戏: --";
        RefreshSpinButton();
    }

    void FillGameList()
    {
        _listGame.RemoveChildrenToPool();
        IReadOnlyList<int> gameIds = ThemeRuntime.Profile.GameIds;
        for (int i = 0; i < gameIds.Count; i++)
        {
            int gameId = gameIds[i];
            GButton item = _listGame.AddItemFromPool().asButton;
            item.title = gameId.ToString();
            item.onClick.Set(() => SelectGame(gameId));
        }
    }

    void SelectGame(int gameId)
    {
        if (_running)
            return;

        _selectedGameId = gameId;
        _switchReady = false;
        _txtGameId.text = $"游戏: {gameId}";
        SetTip(gameId == AlgoRunner3993.GameId ? "正在切换游戏" : "该游戏未接通算法跑局");
        RefreshSpinButton();

        PagLifecycle.ReleaseCurrentGame();
        for (int i = 0; i < GamePages.Length; i++)
        {
            PageName page = GamePages[i];
            if (PageManager.Instance.pageCacheDict.ContainsKey(page) && PageManager.Instance.pageCacheDict[page].IsOpen())
                PageManager.Instance.ClosePage(page);
        }

        if (ThemeRuntime.HasCurrent)
            ThemeRuntime.Current.CloseHall();
        else
            PageManager.Instance.ClosePage(ThemeRuntime.Profile.CloseHallPageName);

        if (!ApplicationSettings.Instance.isMock)
            SBoxIdea.GameSwitch(gameId);
    }

    void OnClickSpin()
    {
        if (_running)
        {
            _stop = true;
            SetTip("当前付费局结束后停止");
            return;
        }

        if (_selectedGameId != AlgoRunner3993.GameId || !_switchReady)
        {
            SetTip(_selectedGameId == AlgoRunner3993.GameId ? "等待切换游戏完成" : "请选择 3993");
            return;
        }

        if (!AlgoRunner3993.TryPrepare(out string prepareError))
        {
            SetTip(prepareError);
            return;
        }

        if (!int.TryParse(_inputRounds.text, out _targetPaid) || _targetPaid <= 0)
            _targetPaid = 100000;

        _paid = 0;
        _stop = false;
        _running = true;
        ClearRounds();
        _txtProgress.text = $"0/{_targetPaid}";
        RefreshSpinButton();
        SetTip("");
        _runCo = StartCoroutine(RunLoop());
    }

    IEnumerator RunLoop()
    {
        yield return AlgoRunner3993.Run(_targetPaid, () => _stop, OnPaid, RequestStats, OnRunError, OnRound);
        _running = false;
        _runCo = null;
        RefreshSpinButton();
        if (_hideWhenIdle)
            Hide();
        else if (_paid >= _targetPaid)
            SetTip("跑局结束");
    }

    void OnPaid(int paid)
    {
        _paid = paid;
        if (_txtProgress != null)
            _txtProgress.text = $"{paid}/{_targetPaid}";
    }

    void OnRound(AlgoRunner3993.AlgoRoundRow row)
    {
        if (_listRound == null || row == null)
            return;

        GComponent item = CreateRoundItem();
        if (item == null)
            return;
        GObject title = item.GetChild("title");
        if (title != null)
            title.text = row.Summary;
        item.data = row.Detail;
        item.onClick.Set(OnClickRound);
        _listRound.AddChildAt(item, 0);
        if (_listRound.numChildren > AlgoRunner3993.MaxVisibleRounds)
            RemoveRoundAt(_listRound.numChildren - 1);
        if (_listRound.scrollPane != null)
            _listRound.scrollPane.ScrollTop();
        if (_txtRoundDetail != null)
            _txtRoundDetail.text = row.Detail;
    }

    void OnClickRound(EventContext context)
    {
        GObject item = context.sender as GObject;
        while (item != null && !(item.data is string))
            item = item.parent;
        if (_txtRoundDetail != null && item?.data is string detail)
            _txtRoundDetail.text = detail;
    }

    void ClearRounds()
    {
        if (_listRound != null)
        {
            for (int i = _listRound.numChildren - 1; i >= 0; i--)
                RemoveRoundAt(i);
        }
        if (_txtRoundDetail != null)
            _txtRoundDetail.text = "";
    }

    void EnsureRoundList()
    {
        if (_view.GetChild("roundBox") == null)
            AddRoundBox(_view);

        _listRound = _view.GetChild("roundBox").asCom.GetChild("menu").asList;
        if (UIPackage.GetItemByURL(RoundItemUrl) != null)
            _listRound.defaultItem = RoundItemUrl;
        _listRound.autoResizeItem = true;
        _listRound.RemoveChildrenToPool();
        _txtRoundDetail = _view.GetChild("txtRoundDetail").asTextField;
    }

    void OnRunError(string message)
    {
        SetTip(string.IsNullOrEmpty(message) ? "跑局中断" : message);
    }

    void OnClickClose()
    {
        if (_running)
        {
            _stop = true;
            _hideWhenIdle = true;
            SetTip("当前付费局结束后关闭");
            return;
        }

        Hide();
    }

    void Hide()
    {
        if (_view != null)
            _view.visible = false;
        UnbindStatsEvents();
    }

    void RequestStats()
    {
        SBoxIdea.GetDebugInfo();
        SBoxIdea.GetTableControlInfo();
    }

    void BindStatsEvents()
    {
        if (_listening)
            return;
        _listening = true;
        EventCenter.Instance.AddEventListener<SBoxDebugInfo>(SBoxEventHandle.SBOX_DEBUG_INFO, OnDebugInfo);
        EventCenter.Instance.AddEventListener<TableControlStats>(SBoxEventHandle.SBOX_TABLECONTROL_INFO, OnTableControl);
        EventCenter.Instance.AddEventListener<int>(SBoxEventHandle.SBOX_SWITCH_GAME, OnGameSwitched);
    }

    void UnbindStatsEvents()
    {
        if (!_listening)
            return;
        _listening = false;
        EventCenter.Instance.RemoveEventListener<SBoxDebugInfo>(SBoxEventHandle.SBOX_DEBUG_INFO, OnDebugInfo);
        EventCenter.Instance.RemoveEventListener<TableControlStats>(SBoxEventHandle.SBOX_TABLECONTROL_INFO, OnTableControl);
        EventCenter.Instance.RemoveEventListener<int>(SBoxEventHandle.SBOX_SWITCH_GAME, OnGameSwitched);
    }

    void OnGameSwitched(int gameId)
    {
        if (gameId != _selectedGameId)
            return;
        _switchReady = true;
        SetTip(gameId == AlgoRunner3993.GameId ? "" : "该游戏未接通算法跑局");
        RefreshSpinButton();
    }

    void OnDebugInfo(SBoxDebugInfo info)
    {
        if (info == null || _view == null || !_view.visible)
            return;

        long play = info.dwPlayScore;
        long total = info.dwTotalPlayTime;
        SetRow("TotalPlayTime", total.ToString());
        SetRow("PlayScore", play.ToString());
        SetRow("WinScore", info.dwWinScore.ToString());
        SetRow("TotalRTP", FormatPercent(CalcRatio(info.dwWinScore, play)));
        SetRow("BaseRTP", FormatPercent(CalcRatio(info.dwBaseWinScore, play)));
        SetRow("FreeRTP", FormatPercent(CalcRatio(info.dwFreeWinScore, play)));
        SetRow("BounsRTP", FormatPercent(CalcRatio(info.dwBonusWinScore, play)));
        SetRow("LoseProb", FormatPercent(CalcRatio(info.dwLooseTime, total)));
        SetRow("WinProb", FormatPercent(CalcRatio(info.dwNormalWinTime, total)));
        SetRow("FreeGameProb", FormatPercent(CalcRatio(info.dwFreeGameTime, total)));
        SetRow("BonusGamesProb", FormatPercent(CalcRatio(info.dwBonusTime, total)));
    }

    void OnTableControl(TableControlStats info)
    {
        if (info == null || _view == null || !_view.visible)
            return;

        SetRow("paidBase", info.paidBase.ToString());
        SetRow("paidFree", info.paidFree.ToString());
        SetRow("paidBonus", info.paidBonus.ToString());
        SetRow("paidJackpot", info.paidJackpot.ToString());
    }

    void SetRow(string name, string value)
    {
        GObject row = _view.GetChild(name);
        if (row == null)
            return;
        GObject val = row.asCom.GetChild("value");
        if (val != null)
            val.text = value;
    }

    void SetTip(string text)
    {
        if (_txtTip != null)
            _txtTip.text = text ?? "";
    }

    void RefreshSpinButton()
    {
        if (_btnSpin == null)
            return;
        _btnSpin.title = _running ? "停止" : "Spin";
        _btnSpin.enabled = _running || (_selectedGameId == AlgoRunner3993.GameId && _switchReady);
        if (_listGame != null)
            _listGame.touchable = !_running;
        if (_inputRounds != null)
            _inputRounds.touchable = !_running;
    }

    static double CalcRatio(long numerator, long denominator)
    {
        if (denominator <= 0)
            return 0d;
        return numerator * 1.0d / denominator;
    }

    static string FormatPercent(double ratio)
    {
        return $"{ratio * 100d:F2}%";
    }

    void OnDestroy()
    {
        if (_runCo != null)
            StopCoroutine(_runCo);
        AlgoRunner3993.Shutdown();
        UnbindStatsEvents();
        if (_view != null)
        {
            _view.Dispose();
            _view = null;
        }
        if (_host == this)
            _host = null;
    }

    static GComponent BuildFallbackView()
    {
        var view = new GComponent();
        view.opaque = true;
        view.SetSize(1080, 1920);

        var bg = new GGraph();
        bg.name = "bg";
        bg.SetSize(view.width, view.height);
        bg.DrawRect(view.width, view.height, 0, Color.clear, new Color(0.08f, 0.08f, 0.08f, 0.96f));
        bg.AddRelation(view, RelationType.Size);
        view.AddChild(bg);

        var list = new GList();
        list.name = "listGame";
        list.SetXY(16, 16);
        list.SetSize(248, 1888);
        list.defaultItem = "ui://9ffscgs4rl7yk";
        view.AddChild(list);

        AddLabel(view, "txtGameId", 280, 70, 340, 40, "游戏: --", 28, Color.white);
        AddLabel(view, "txtProgress", 280, 114, 340, 40, "0/100000", 28, new Color(0.4f, 1f, 0.4f));
        AddLabel(view, "txtTip", 280, 160, 780, 36, "", 24, new Color(1f, 0.8f, 0.4f));

        var input = new GTextInput();
        input.name = "inputRounds";
        input.SetXY(640, 24);
        input.SetSize(200, 48);
        TextFormat inputFormat = input.textFormat;
        inputFormat.size = 28;
        input.textFormat = inputFormat;
        input.color = Color.white;
        input.align = AlignType.Center;
        input.verticalAlign = VertAlignType.Middle;
        input.text = "100000";
        view.AddChild(input);

        AddButton(view, "btnSpin", 860, 20, "Spin");
        AddButton(view, "btnClose", 860, 78, "关闭");

        AddStat(view, "TotalPlayTime", 280, 210, "总局数:");
        AddStat(view, "PlayScore", 280, 262, "总玩分:");
        AddStat(view, "WinScore", 280, 314, "总赢分:");
        AddStat(view, "paidBase", 280, 366, "基础奖赢分:");
        AddStat(view, "paidFree", 280, 418, "免费奖赢分:");
        AddStat(view, "paidBonus", 280, 470, "大奖赢分:");
        AddStat(view, "paidJackpot", 280, 522, "本地彩金赢分:");
        AddStat(view, "TotalRTP", 680, 210, "总RTP:");
        AddStat(view, "BaseRTP", 680, 262, "基础RTP:");
        AddStat(view, "FreeRTP", 680, 314, "免费RTP:");
        AddStat(view, "BounsRTP", 680, 366, "大奖RTP:");
        AddStat(view, "LoseProb", 680, 418, "输概率:");
        AddStat(view, "WinProb", 680, 470, "赢概率:");
        AddStat(view, "FreeGameProb", 680, 522, "免费概率:");
        AddStat(view, "BonusGamesProb", 680, 574, "大奖概率:");
        AddRoundBox(view);
        return view;
    }

    static void AddRoundBox(GComponent view)
    {
        AddLabel(view, "txtRoundTitle", 280, 640, 400, 36, "最近200局", 26, Color.white);

        GComponent box = UIPackage.CreateObjectFromURL(RoundBoxUrl)?.asCom
                         ?? UIPackage.CreateObjectFromURL("ui://9ffscgs4gvcxnq").asCom;
        box.name = "roundBox";
        box.SetXY(280, 680);
        view.AddChild(box);
        box.SetSize(780, 620);

        var detail = new GTextField();
        detail.name = "txtRoundDetail";
        detail.SetXY(280, 1310);
        detail.SetSize(780, 520);
        TextFormat format = detail.textFormat;
        format.size = 22;
        detail.textFormat = format;
        detail.color = new Color(0.85f, 0.9f, 0.85f);
        detail.autoSize = AutoSizeType.None;
        detail.touchable = false;
        view.AddChild(detail);
    }

    GComponent CreateRoundItem()
    {
        GObject packed = _listRound.GetFromPool(RoundItemUrl);
        if (packed != null)
            return packed.asCom;

        var item = new GComponent();
        item.SetSize(760, 36);
        item.touchable = true;
        var title = new GTextField();
        title.name = "title";
        title.SetSize(760, 36);
        title.touchable = true;
        title.color = Color.white;
        TextFormat format = title.textFormat;
        format.size = 22;
        title.textFormat = format;
        title.autoSize = AutoSizeType.None;
        item.AddChild(title);
        return item;
    }

    void RemoveRoundAt(int index)
    {
        GObject child = _listRound.GetChildAt(index);
        if (string.IsNullOrEmpty(child.resourceURL))
            _listRound.RemoveChildAt(index).Dispose();
        else
            _listRound.RemoveChildToPoolAt(index);
    }

    static void AddLabel(GComponent parent, string name, float x, float y, float w, float h, string text, int fontSize, Color color)
    {
        var label = new GTextField();
        label.name = name;
        label.SetXY(x, y);
        label.SetSize(w, h);
        TextFormat format = label.textFormat;
        format.size = fontSize;
        label.textFormat = format;
        label.color = color;
        label.autoSize = AutoSizeType.None;
        label.text = text;
        parent.AddChild(label);
    }

    static void AddButton(GComponent parent, string name, float x, float y, string title)
    {
        GButton button = UIPackage.CreateObjectFromURL("ui://9ffscgs4gh8wny").asButton;
        button.name = name;
        button.SetXY(x, y);
        button.SetSize(200, 48);
        button.title = title;
        parent.AddChild(button);
    }

    static void AddStat(GComponent parent, string name, float x, float y, string key)
    {
        GComponent row = UIPackage.CreateObjectFromURL("ui://9ffscgs4t3gynr").asCom;
        row.name = name;
        row.SetXY(x, y);
        row.SetSize(390, 48);
        row.GetChild("key").text = key;
        row.GetChild("value").text = "0";
        parent.AddChild(row);
    }
}
