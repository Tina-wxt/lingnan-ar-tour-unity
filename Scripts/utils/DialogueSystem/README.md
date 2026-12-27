# 对话系统使用说明

## 系统概述

这是一个完整的Unity对话系统，支持：
- ✅ NPC对话管理
- ✅ 多选项分支
- ✅ 配音播放
- ✅ 好感度系统
- ✅ 剧情分支记录
- ✅ Excel/CSV配置文件
- ✅ 打字机效果
- ✅ 对话历史回退

## 文件结构

```
Assets/Scripts/Dialogue/
├── DialogueData.cs          # 对话数据结构定义
├── DialogueConfigLoader.cs  # Excel/CSV配置加载器
├── GameDataManager.cs       # 游戏数据管理（好感度、剧情）
├── DialogueManager.cs       # 对话管理器（核心逻辑）
└── DialogueUI.cs            # 对话UI控制器

Assets/StreamingAssets/
└── DialogueConfig.csv       # 对话配置文件
```

## 快速开始

### 1. 设置场景

在Unity场景中创建以下GameObject：

```
DialogueSystem (空GameObject)
├── GameDataManager
├── DialogueConfigLoader
├── DialogueManager
└── DialogueUI (带Canvas)
    └── DialoguePanel (UI面板)
        ├── SpeakerName (TextMeshPro)
        ├── DialogueText (TextMeshPro)
        ├── SpeakerAvatar (Image)
        ├── ContinueIndicator (GameObject)
        ├── OptionsPanel (GameObject)
        │   └── OptionsContainer (Vertical Layout Group)
        └── AffectionPanel (GameObject)
            ├── AffectionText (TextMeshPro)
            └── AffectionSlider (Slider)
```

### 2. 配置组件

#### DialogueConfigLoader
- `Excel File Path`: 对话配置文件名（默认：DialogueConfig.csv）
- `Voice Clip Path`: 配音文件路径（默认：Audio/Voices）
- `Load On Awake`: 是否在启动时加载数据

#### DialogueManager
- `Typing Speed`: 打字速度（默认：0.05秒/字符）
- `Auto Play Voice`: 是否自动播放配音

#### DialogueUI
- 拖入对应的UI元素
- 配置选项按钮预制体

### 3. 开始对话

```csharp
// 开始对话
DialogueManager.Instance.StartDialogue("001");

// 选择选项
DialogueManager.Instance.SelectOption(0);

// 下一条对话
DialogueManager.Instance.NextDialogue();

// 结束对话
DialogueManager.Instance.EndAllDialogue();
```

## 配置文件格式

### CSV格式（推荐）

```csv
对话ID,说话者,对话内容,配音文件,下个对话ID,好感度变化,选项
001,店主,欢迎光临！,shopkeeper_001,002,0,
002,店主,想买什么？,shopkeeper_002,003,0,买药水|5|004||随便看看|0|005
```

### Excel格式

| 列名 | 说明 | 示例 |
|------|------|------|
| 对话ID | 唯一标识符 | 001 |
| 说话者 | 角色名称 | 店主 |
| 对话内容 | 对话文本 | 欢迎光临！ |
| 配音文件 | 音频文件名（不带扩展名） | shopkeeper_001 |
| 下个对话ID | 默认下一条对话ID | 002 |
| 好感度变化 | 默认好感度变化值 | 0 |
| 选项 | 选项配置（见下文） | 选项文本\|好感度\|下个ID |

### 选项配置格式

```
选项文本|好感度变化|下个对话ID|条件||选项文本|好感度变化|下个对话ID|条件
```

多个选项用 `||` 分隔，每个选项的属性用 `|` 分隔。

**示例：**
```
我想买些药水|5|004|好感度>30||随便看看|0|005
```

### 条件格式

支持的条件类型：
- `好感度>50` 或 `affection>50` - 角色好感度大于50
- 可扩展更多条件类型

## 配音设置

1. 将配音文件放入 `Assets/Resources/Audio/Voices/` 目录
2. 配置文件中的配音文件名不需要包含扩展名
3. 系统会自动加载对应的AudioClip

## 好感度系统

### 初始化好感度

在GameDataManager的Inspector中配置初始好感度：

```csharp
// 初始好感度配置列表
List<CharacterAffection> initialAffections
```

### 代码操作好感度

```csharp
// 获取好感度
int affection = GameDataManager.Instance.GetAffection("店主");

// 增加好感度
GameDataManager.Instance.AddAffection("店主", 5);

// 设置好感度
GameDataManager.Instance.SetAffection("店主", 50);

// 获取好感度数据
var affectionData = GameDataManager.Instance.GetCharacterAffection("店主");
```

### 好感度事件

```csharp
GameDataManager.Instance.OnAffectionChanged += (characterId, oldValue, newValue) => {
    Debug.Log($"{characterId} 好感度从 {oldValue} 变为 {newValue}");
};
```

## 剧情分支

### 记录分支选择

系统会自动记录玩家的分支选择：

```csharp
// 获取之前的分支选择
string selectedDialogue = GameDataManager.Instance.GetBranchSelection("001");

// 检查剧情是否完成
bool isCompleted = GameDataManager.Instance.IsPlotCompleted("plot_001");

// 完成剧情
GameDataManager.Instance.CompletePlot("plot_001");
```

### 游戏变量

```csharp
// 设置变量
GameDataManager.Instance.SetVariable("hasKey", true);
GameDataManager.Instance.SetVariable("playerLevel", 10);

// 获取变量
bool hasKey = GameDataManager.Instance.GetVariable<bool>("hasKey");
int level = GameDataManager.Instance.GetVariable<int>("playerLevel", 1);
```

## 存档系统

### 自动保存

- 默认每30秒自动保存一次
- 应用暂停/退出时自动保存

### 手动保存/加载

```csharp
// 保存数据
GameDataManager.Instance.SaveData();

// 加载数据
GameDataManager.Instance.LoadData();

// 删除存档
GameDataManager.Instance.DeleteSaveData();

// 重置所有数据
GameDataManager.Instance.ResetAllData();
```

### 存档位置

- Windows: `%USERPROFILE%\AppData\LocalLow\[CompanyName]\[ProductName]\GameData.json`
- 存档文件名可在GameDataManager中配置

## UI定制

### 角色头像

```csharp
// 注册角色头像
Sprite avatar = Resources.Load<Sprite>("Characters/Shopkeeper");
DialogueUI.Instance.RegisterCharacterAvatar("店主", avatar);
```

### 颜色设置

```csharp
// 设置说话者名称颜色
DialogueUI.Instance.SetSpeakerColor(Color.red);

// 设置选项颜色
DialogueUI.Instance.SetOptionColors(Color.white, Color.yellow);
```

### 显示/隐藏面板

```csharp
// 显示/隐藏好感度面板
DialogueUI.Instance.SetAffectionPanelVisible(true);
```

## 高级功能

### 对话历史

```csharp
// 回退到上一个对话
DialogueManager.Instance.GoBack();

// 获取历史记录
List<string> history = DialogueManager.Instance.GetHistory();
```

### 调试功能

```csharp
// 打印所有对话ID
DialogueManager.Instance.PrintAllDialogueIds();

// 设置打字速度
DialogueManager.Instance.SetTypingSpeed(0.03f);

// 设置配音音量
DialogueManager.Instance.SetVoiceVolume(0.5f);
```

### 事件监听

```csharp
// 对话开始
DialogueManager.Instance.OnDialogueStart += (dialogue) => {
    Debug.Log($"对话开始: {dialogue.dialogueId}");
};

// 对话更新
DialogueManager.Instance.OnDialogueUpdate += (dialogue) => {
    // 处理打字更新
};

// 选项显示
DialogueManager.Instance.OnOptionsShow += (options) => {
    Debug.Log($"显示 {options.Count} 个选项");
};

// 对话完成
DialogueManager.Instance.OnDialogueComplete += () => {
    Debug.Log("对话完成");
};
```

## Excel支持（可选）

如需使用Excel格式，需要安装NPOI库：

1. 通过Unity Package Manager安装NPOI
2. 使用以下Git URL：`https://github.com/nissl-lab/npoi-for-unity.git`

如果未安装NPOI，系统会自动使用CSV格式。

## 创建示例配置

在Unity编辑器中：
1. 点击菜单 `Dialogue System > Create Example CSV`
2. 系统会在 `StreamingAssets` 目录下创建示例CSV文件

## 注意事项

1. **对话ID必须唯一** - 确保每条对话的ID不重复
2. **配音文件路径** - 配音文件必须放在 `Resources/Audio/Voices/` 目录下
3. **CSV编码** - 建议使用UTF-8编码保存CSV文件
4. **单例模式** - 所有管理器都是单例，不要手动创建多个实例
5. **DontDestroyOnLoad** - 管理器会在场景切换时保持存在

## 常见问题

### Q: 对话不显示？
A: 检查：
1. DialogueUI是否正确配置了UI元素
2. DialoguePanel是否正确设置
3. 对话ID是否存在于配置文件中

### Q: 配音不播放？
A: 检查：
1. 配音文件是否在正确路径
2. 文件名是否匹配（不含扩展名）
3. AudioSource是否正确配置

### Q: 好感度不变化？
A: 检查：
1. GameDataManager是否在场景中
2. 对话配置中的好感度值是否正确
3. 是否正确应用了好感度变化

### Q: 选项不显示？
A: 检查：
1. 选项按钮预制体是否设置
2. OptionsContainer是否正确配置
3. 选项格式是否正确

## 扩展开发

### 添加新的条件类型

在 `DialogueData.cs` 的 `CheckCondition` 方法中添加：

```csharp
private bool CheckCondition(string condition, GameDataManager gameData)
{
    // 添加你的条件检查
    if (condition.Contains("hasItem:"))
    {
        string itemName = condition.Replace("hasItem:", "");
        return gameData.GetVariable<bool>(itemName);
    }
    
    return true;
}
```

### 自定义UI效果

继承 `DialogueUI` 并重写相关方法：

```csharp
public class CustomDialogueUI : DialogueUI
{
    protected override void OnDialogueStart(DialogueData dialogue)
    {
        base.OnDialogueStart(dialogue);
        // 添加自定义效果
    }
}
```

## 许可证

本系统可自由使用和修改。

## 联系方式

如有问题或建议，欢迎反馈！