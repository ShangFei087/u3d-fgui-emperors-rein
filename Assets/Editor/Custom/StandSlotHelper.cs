using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 游戏文件夹创建助手。
/// 右键 Hierarchy 面板 -> "创建游戏文件夹..."，输入项目名称后，
/// 会在 Assets/GameRes/Games 与 Assets/HotFix/Games 下，
/// 参考 "Cai Shen Fa Fa Fa 3992" 的目录结构创建文件夹。
/// </summary>
public class StandSlotHelper
{
    private const string GameResGamesRoot = "Assets/GameRes/Games";
    private const string HotFixGamesRoot = "Assets/HotFix/Games";
    private const string MockResourcesRoot = "Assets/GameRes/_Common/Game Maker/_Mock/Resources";

    /// <summary>
    /// GameRes 侧需要创建的文件夹（相对项目根目录）。
    /// </summary>
    private static readonly string[] GameResFolders =
    {
        // ArtRes（仅直接子文件夹）
        "ArtRes", "ArtRes/Effect", "ArtRes/Pag", "ArtRes/Sound", "ArtRes/Spine",

        // FGUIs
        "FGUIs",

        // Prefabs
        "Prefabs", "Prefabs/Game Controller", "Prefabs/PageGameMain", "Prefabs/PopupBigWin", "Prefabs/PopupFreeSpinResult", "Prefabs/PopupFreeSpinTrigger", "Prefabs/PopupGameLoading", "Prefabs/PopupSmallGameJackpotWin", "Prefabs/PopupSmallGameResult", "Prefabs/PopupSmallGameTrigger",
        "Prefabs/Symbols", "Prefabs/Symbols/Border", "Prefabs/Symbols/SymbolAppear",
    };

    /// <summary>
    /// HotFix 侧需要创建的文件夹（相对项目根目录）。
    /// </summary>
    private static readonly string[] HotFixFolders = { "Blackboard", "Controller", "Persistence", };

    /// <summary>
    /// HotFix 侧需要创建的脚本文件（相对 HotFix 项目根目录，数字编号用 "3992" 占位）。
    /// </summary>
    private static readonly string[] HotFixScriptFiles =
    {
        "PageGameMain.cs", "PopupBigWin.cs", "PopupFreeSpinResult.cs", "PopupFreeSpinTrigger.cs", "PopupGameLoading.cs", "PopupSmallGameJackpotWin.cs", "PopupSmallGameResult.cs", "PopupSmallGameTrigger.cs", "Blackboard/CustomModel.cs", "Blackboard/ContentModel.cs", "Blackboard/SoundModel.cs",
        "Controller/FreeSpinTimeController3992.cs", "Controller/GameSoundController3992.cs", "Controller/GameSoundHelper3992.cs", "Controller/MachineDataController3992.cs", "Controller/PanelController3992.cs", "Controller/PayTableController3992.cs", "Controller/PopupLang3992.cs",
        "Controller/SlotMachineController3992.cs", "Persistence/FreeSpinSessionSnapshotG3992.cs", "Persistence/FreeSpinSessionStoreG3992.cs",
    };

    [MenuItem("GameObject/Create Game Base", false, 0)]
    private static void OpenCreator()
    {
        GameFolderCreatorWindow window = EditorWindow.GetWindow<GameFolderCreatorWindow>("单机辅助开发面板");
        window.minSize = new Vector2(960, 540);
        window.maxSize = new Vector2(960, 540);
        window.Show();
    }

    /// <summary>
    /// 创建游戏文件夹。成功返回 true，失败返回 false。
    /// </summary>
    public static bool CreateGameFolders(string projectName, bool createGameRes, bool createHotFix, bool createHotFixScripts, bool createMockRes)
    {
        projectName = (projectName ?? string.Empty).Trim();

        if (string.IsNullOrEmpty(projectName))
        {
            EditorUtility.DisplayDialog("创建游戏文件夹", "项目名称不能为空。", "确定");
            return false;
        }

        if (projectName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            EditorUtility.DisplayDialog("创建游戏文件夹", "项目名称包含非法字符。", "确定");
            return false;
        }

        if (!createGameRes && !createHotFix && !createMockRes)
        {
            EditorUtility.DisplayDialog("创建游戏文件夹", "请至少选择一个要创建的文件夹。", "确定");
            return false;
        }

        string gameResProjectPath = GameResGamesRoot + "/" + projectName;
        string hotFixProjectPath = HotFixGamesRoot + "/" + projectName;

        if (createGameRes && AssetDatabase.IsValidFolder(gameResProjectPath))
        {
            EditorUtility.DisplayDialog("创建游戏文件夹", "项目文件夹已存在：" + projectName, "确定");
            return false;
        }

        if (createHotFix && AssetDatabase.IsValidFolder(hotFixProjectPath))
        {
            EditorUtility.DisplayDialog("创建游戏文件夹", "项目文件夹已存在：" + projectName, "确定");
            return false;
        }

        string mockResFolderName = string.Empty;
        string mockResFolderPath = string.Empty;

        if (createMockRes)
        {
            // 从项目名称中提取数字，用于创建 Mock 资源文件夹（格式：g{数字}_real）
            string digits = ExtractDigits(projectName);
            if (string.IsNullOrEmpty(digits))
            {
                EditorUtility.DisplayDialog("创建游戏文件夹", "无法从项目名称中提取数字，无法创建 Mock 资源文件夹。", "确定");
                return false;
            }

            mockResFolderName = "g" + digits + "_real";
            mockResFolderPath = MockResourcesRoot + "/" + mockResFolderName;

            if (AssetDatabase.IsValidFolder(mockResFolderPath))
            {
                EditorUtility.DisplayDialog("创建游戏文件夹", "Mock 资源文件夹已存在：" + mockResFolderName, "确定");
                return false;
            }
        }

        // 创建 GameRes 侧
        if (createGameRes)
        {
            CreateFolderRecursive(gameResProjectPath);
            foreach (string subFolder in GameResFolders)
            {
                CreateFolderRecursive(gameResProjectPath + "/" + subFolder);
            }
        }

        // 创建 HotFix 侧
        if (createHotFix)
        {
            CreateFolderRecursive(hotFixProjectPath);
            foreach (string subFolder in HotFixFolders)
            {
                CreateFolderRecursive(hotFixProjectPath + "/" + subFolder);
            }

            if (createHotFixScripts)
            {
                CreateHotFixScriptFiles(projectName, hotFixProjectPath);
            }
        }

        // 创建 Mock 资源文件夹
        if (createMockRes)
        {
            CreateFolderRecursive(mockResFolderPath);
        }

        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("创建游戏文件夹", "已成功创建项目文件夹：" + projectName, "确定");
        return true;
    }

    /// <summary>
    /// 创建 HotFix 侧脚本文件（参考 "Cai Shen Fa Fa Fa 3992" 的文件清单）。
    /// 只生成 .cs 文件骨架（命名空间 + 空类），不实现具体逻辑。
    /// </summary>
    private static void CreateHotFixScriptFiles(string projectName, string hotFixProjectPath)
    {
        string digits = ExtractDigits(projectName);
        if (string.IsNullOrEmpty(digits))
        {
            EditorUtility.DisplayDialog("创建游戏文件夹", "项目名称未包含数字编号，无法生成脚本文件。", "确定");
            return;
        }

        string namespaceName = BuildNamespace(projectName, digits);

        foreach (string templateFile in HotFixScriptFiles)
        {
            string targetFile = templateFile.Replace("3992", digits);
            string className = Path.GetFileNameWithoutExtension(targetFile);
            string content = "namespace " + namespaceName + "\n{\n    public class " + className + "\n    {\n    }\n}\n";
            string filePath = hotFixProjectPath + "/" + targetFile;
            string absolutePath = Path.GetFullPath(filePath);
            File.WriteAllText(absolutePath, content);
        }
    }

    /// <summary>
    /// 由项目名称构建命名空间名称，例如 "Cai Shen Fa Fa Fa 3992" -> "CaiShenFaFaFa_3992"。
    /// </summary>
    private static string BuildNamespace(string projectName, string digits)
    {
        string withoutSpaces = projectName.Replace(" ", "");
        string prefix = withoutSpaces;
        if (!string.IsNullOrEmpty(digits) && prefix.EndsWith(digits))
        {
            prefix = prefix.Substring(0, prefix.Length - digits.Length);
        }

        return prefix + "_" + digits;
    }

    /// <summary>
    /// 逐级创建文件夹（相对于 Assets，含 "Assets/" 前缀）。
    /// </summary>
    private static void CreateFolderRecursive(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        string[] parts = path.Split('/');
        string currentParent = string.Empty;

        foreach (string part in parts)
        {
            if (string.IsNullOrEmpty(part))
            {
                continue;
            }

            string childPath = string.IsNullOrEmpty(currentParent)
                ? part
                : currentParent + "/" + part;

            if (!AssetDatabase.IsValidFolder(childPath))
            {
                AssetDatabase.CreateFolder(currentParent, part);
            }

            currentParent = childPath;
        }
    }

    /// <summary>
    /// 提取字符串中的所有数字字符并拼接返回。
    /// </summary>
    private static string ExtractDigits(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        System.Text.StringBuilder stringBuilder = new System.Text.StringBuilder();
        foreach (char c in value)
        {
            if (char.IsDigit(c))
            {
                stringBuilder.Append(c);
            }
        }

        return stringBuilder.ToString();
    }
}

/// <summary>
/// 项目名称输入面板。
/// </summary>
public class GameFolderCreatorWindow : EditorWindow
{
    private string _projectName = string.Empty;
    private bool _createGameRes = true;
    private bool _createHotFix = true;
    private bool _createHotFixScripts = true;
    private bool _createMockRes = true;

    private void OnGUI()
    {
        GUILayout.Space(8);

        EditorGUILayout.LabelField("输入项目名称", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("将参考 \"Cai Shen Fa Fa Fa 3992\" 的目录结构创建文件夹。", MessageType.Info);
        GUILayout.Space(6);
        _projectName = EditorGUILayout.TextField("项目名称", _projectName);

        GUILayout.Space(12);

        EditorGUILayout.LabelField("选择要创建的文件夹", EditorStyles.boldLabel);
        _createGameRes = EditorGUILayout.Toggle("创建 GameRes 文件夹", _createGameRes);
        _createHotFix = EditorGUILayout.Toggle("创建 HotFix 文件夹", _createHotFix);
        EditorGUI.BeginDisabledGroup(!_createHotFix);
        _createHotFixScripts = EditorGUILayout.Toggle("创建 HotFix 脚本文件", _createHotFixScripts);
        EditorGUI.EndDisabledGroup();
        _createMockRes = EditorGUILayout.Toggle("创建 Mock 资源文件夹", _createMockRes);

        GUILayout.Space(12);

        bool canCreate = !string.IsNullOrEmpty(_projectName.Trim()) &&
                         (_createGameRes || _createHotFix || _createMockRes);

        EditorGUI.BeginDisabledGroup(!canCreate);
        if (GUILayout.Button("创建文件夹", GUILayout.Height(28)))
        {
            if (StandSlotHelper.CreateGameFolders(_projectName, _createGameRes, _createHotFix, _createHotFixScripts, _createMockRes))
            {
                Close();
            }
        }

        EditorGUI.EndDisabledGroup();
    }
}