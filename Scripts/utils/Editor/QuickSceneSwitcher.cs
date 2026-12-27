using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 快速场景切换编辑器窗口
/// 支持动态扫描、搜索过滤、双击打开场景（替换/追加模式）
/// </summary>
public class QuickSceneSwitcherWindow : EditorWindow
{
    // 场景数据缓存
    private List<SceneItem> _sceneItems = new List<SceneItem>();
    // 搜索过滤相关
    private string _searchText = "";
    private Vector2 _scrollPos;
    // 样式缓存（优化绘制性能）
    private GUIStyle _sceneItemStyle;

    /// <summary>
    /// 场景数据结构
    /// </summary>
    private class SceneItem
    {
        public string Path;       // 场景完整路径
        public string Name;       // 场景名称（无扩展名）
        public string Folder;     // 所在文件夹
        public bool IsOpen;       // 是否已打开
    }

    // ========== 窗口入口 ==========
    [MenuItem("Tools/快速场景切换/打开场景切换窗口 %#S", false, 0)]
    private static void OpenWindow()
    {
        // 打开/聚焦窗口
        QuickSceneSwitcherWindow window = GetWindow<QuickSceneSwitcherWindow>("快速场景切换");
        window.minSize = new Vector2(300, 400);
        window.maxSize = new Vector2(800, 800);
        window.RefreshSceneList(); // 初始化场景列表
        window.Show();
    }

    // ========== 窗口生命周期 ==========
    private void OnEnable()
    {
        // 初始化样式
        InitStyles();
        // 首次加载场景列表
        if (_sceneItems.Count == 0)
        {
            RefreshSceneList();
        }
        // 监听场景打开/关闭事件，实时更新场景状态
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorSceneManager.sceneClosed += OnSceneClosed;
    }

    private void OnDisable()
    {
        // 移除事件监听，避免内存泄漏
        EditorSceneManager.sceneOpened -= OnSceneOpened;
        EditorSceneManager.sceneClosed -= OnSceneClosed;
    }

    private void OnGUI()
    {
        DrawToolbar();
        DrawSceneList();
        DrawFooter();
    }

    // ========== 事件监听 ==========
    private void OnSceneOpened(UnityEngine.SceneManagement.Scene scene, OpenSceneMode mode)
    {
        RefreshSceneStatus(); // 更新场景打开状态
        Repaint();
    }

    private void OnSceneClosed(UnityEngine.SceneManagement.Scene scene)
    {
        RefreshSceneStatus(); // 更新场景打开状态
        Repaint();
    }

    // ========== 界面绘制 ==========
    /// <summary>
    /// 绘制顶部工具栏（搜索框+刷新按钮）
    /// </summary>
    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        
        // 搜索框
        _searchText = EditorGUILayout.TextField(
            GUIContent.none, 
            _searchText, 
            EditorStyles.toolbarSearchField,
            GUILayout.MinWidth(100)
        );
        
        GUILayout.FlexibleSpace();
        
        // 刷新按钮
        if (GUILayout.Button("刷新", EditorStyles.toolbarButton))
        {
            RefreshSceneList();
        }
        
        // 打开场景文件夹按钮
        if (GUILayout.Button("打开场景文件夹", EditorStyles.toolbarButton))
        {
            OpenSceneFolder();
        }
        
        EditorGUILayout.EndHorizontal();
    }

    /// <summary>
    /// 绘制场景列表
    /// </summary>
    private void DrawSceneList()
    {
        _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
        
        // 过滤场景列表
        var filteredScenes = string.IsNullOrEmpty(_searchText)
            ? _sceneItems
            : _sceneItems.Where(s => 
                s.Name.ToLower().Contains(_searchText.ToLower()) || 
                s.Folder.ToLower().Contains(_searchText.ToLower())
            ).ToList();

        // 绘制空状态
        if (filteredScenes.Count == 0)
        {
            EditorGUILayout.LabelField(
                string.IsNullOrEmpty(_searchText) ? "未找到任何场景文件" : "无匹配的场景",
                EditorStyles.centeredGreyMiniLabel,
                GUILayout.Height(100)
            );
            EditorGUILayout.EndScrollView();
            return;
        }

        // 绘制场景列表项
        for (int i = 0; i < filteredScenes.Count; i++)
        {
            var scene = filteredScenes[i];
            DrawSceneItem(scene, i);
        }
        
        EditorGUILayout.EndScrollView();
    }

    /// <summary>
    /// 绘制单个场景项
    /// </summary>
    private void DrawSceneItem(SceneItem scene, int index)
    {
        // 交替行背景色 + 已打开场景高亮
        Color baseColor = index % 2 == 0 ? new Color(0.18f, 0.18f, 0.18f) : new Color(0.22f, 0.22f, 0.22f);
        GUI.backgroundColor = scene.IsOpen ? new Color(0.25f, 0.35f, 0.45f) : baseColor;
        
        EditorGUILayout.BeginVertical(_sceneItemStyle);
        
        // 场景名称（主文本）+ 已打开标记
        string displayName = scene.IsOpen ? $"{scene.Name} [已打开]" : scene.Name;
        EditorGUILayout.LabelField(displayName, _sceneItemStyle);
        
        // 场景路径（次要文本）
        EditorGUILayout.LabelField(
            $"路径：{scene.Path}", 
            EditorStyles.miniLabel,
            GUILayout.Height(16)
        );
        
        EditorGUILayout.EndVertical();
        
        // 处理鼠标事件
        Rect itemRect = GUILayoutUtility.GetLastRect();
        Event evt = Event.current;
        
        // 鼠标悬停高亮
        if (itemRect.Contains(evt.mousePosition))
        {
            EditorGUI.DrawRect(itemRect, new Color(0.3f, 0.3f, 0.3f, 0.8f));
            
            // 双击事件：Alt键=追加打开，无Alt=替换打开
            if (evt.type == EventType.MouseDown && evt.clickCount == 2)
            {
                bool isAdditive = Event.current.alt; // 检测Alt键是否按下
                OpenScene(scene.Path, isAdditive);
                evt.Use(); // 消费事件，避免重复触发
            }
            
            // 右键菜单
            if (evt.type == EventType.ContextClick && itemRect.Contains(evt.mousePosition))
            {
                ShowSceneContextMenu(scene);
                evt.Use();
            }
        }
        
        GUI.backgroundColor = Color.white; // 重置背景色
    }

    /// <summary>
    /// 绘制底部信息栏
    /// </summary>
    private void DrawFooter()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField(
            $"共找到 {_sceneItems.Count} 个场景 | 双击=替换打开 | Alt+双击=追加打开 | 支持搜索过滤",
            EditorStyles.centeredGreyMiniLabel
        );
    }

    // ========== 核心功能 ==========
    /// <summary>
    /// 刷新场景列表（重新扫描项目）
    /// </summary>
    public void RefreshSceneList()
    {
        _sceneItems.Clear();
        
        // 扫描所有场景文件（通过AssetDatabase，更可靠）
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene");
        
        foreach (string guid in sceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith("Assets/") && path.EndsWith(".unity"))
            {
                _sceneItems.Add(new SceneItem
                {
                    Path = path,
                    Name = Path.GetFileNameWithoutExtension(path),
                    Folder = Path.GetDirectoryName(path),
                    IsOpen = IsSceneOpen(path) // 初始状态检测
                });
            }
        }
        
        // 按名称排序
        _sceneItems = _sceneItems.OrderBy(s => s.Name).ToList();
        
        Debug.Log($"场景列表已刷新，共找到 {_sceneItems.Count} 个场景");
        Repaint(); // 重绘窗口
    }

    /// <summary>
    /// 刷新场景打开状态（不重新扫描，只更新IsOpen标记）
    /// </summary>
    private void RefreshSceneStatus()
    {
        foreach (var sceneItem in _sceneItems)
        {
            sceneItem.IsOpen = IsSceneOpen(sceneItem.Path);
        }
    }

    /// <summary>
    /// 检查场景是否已打开
    /// </summary>
    private bool IsSceneOpen(string scenePath)
    {
        for (int i = 0; i < EditorSceneManager.loadedSceneCount; i++)
        {
            var loadedScene = EditorSceneManager.GetSceneAt(i);
            if (loadedScene.path == scenePath)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 打开指定场景
    /// </summary>
    /// <param name="scenePath">场景路径</param>
    /// <param name="isAdditive">是否追加打开（true=追加，false=替换）</param>
    private void OpenScene(string scenePath, bool isAdditive = false)
    {
        if (!File.Exists(scenePath))
        {
            EditorUtility.DisplayDialog("错误", $"场景文件不存在：{scenePath}", "确定");
            return;
        }

        // 如果是追加打开，且场景已打开，提示并返回
        if (isAdditive && IsSceneOpen(scenePath))
        {
            EditorUtility.DisplayDialog("提示", $"场景「{Path.GetFileNameWithoutExtension(scenePath)}」已打开，无需重复追加", "确定");
            return;
        }

        // 替换模式：提示保存当前场景；追加模式：无需保存（保留现有场景）
        bool canOpen = true;
        if (!isAdditive)
        {
            canOpen = EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        if (canOpen)
        {
            OpenSceneMode mode = isAdditive ? OpenSceneMode.Additive : OpenSceneMode.Single;
            EditorSceneManager.OpenScene(scenePath, mode);
            
            // 提示信息
            string openType = isAdditive ? "追加打开" : "切换到";
            EditorUtility.DisplayDialog("成功", $"已{openType}场景：{Path.GetFileNameWithoutExtension(scenePath)}", "确定");
            
            // 更新场景状态
            RefreshSceneStatus();
        }
    }

    /// <summary>
    /// 打开场景文件夹
    /// </summary>
    private void OpenSceneFolder()
    {
        string sceneFolder = Path.Combine(Application.dataPath, "Scenes");
        if (!Directory.Exists(sceneFolder))
        {
            sceneFolder = Application.dataPath;
        }
        EditorUtility.RevealInFinder(sceneFolder);
    }

    /// <summary>
    /// 显示场景右键菜单（修复AddItem参数错误）
    /// </summary>
    private void ShowSceneContextMenu(SceneItem scene)
    {
        GenericMenu menu = new GenericMenu();
        
        // 替换打开（始终可用）
        menu.AddItem(new GUIContent("替换打开场景"), false, () => OpenScene(scene.Path, false));
        
        // 追加打开：通过AddDisabledItem处理禁用逻辑（修复核心错误）
        if (scene.IsOpen)
        {
            // 场景已打开，添加禁用的菜单项
            menu.AddDisabledItem(new GUIContent("追加打开场景（已打开）"));
        }
        else
        {
            // 场景未打开，添加可用的菜单项
            menu.AddItem(new GUIContent("追加打开场景"), false, () => OpenScene(scene.Path, true));
        }
        
        menu.AddSeparator("");
        menu.AddItem(new GUIContent("在资源管理器中显示"), false, () => 
        {
            EditorUtility.RevealInFinder(scene.Path);
        });
        menu.AddItem(new GUIContent("复制场景路径"), false, () => 
        {
            EditorGUIUtility.systemCopyBuffer = scene.Path;
        });
        
        menu.ShowAsContext();
    }

    // ========== 样式初始化 ==========
    private void InitStyles()
    {
        // 场景项基础样式
        _sceneItemStyle = new GUIStyle(EditorStyles.helpBox)
        {
            padding = new RectOffset(8, 8, 4, 4),
            margin = new RectOffset(4, 4, 2, 2),
            fontSize = 14,
            fontStyle = FontStyle.Normal
        };
    }
}