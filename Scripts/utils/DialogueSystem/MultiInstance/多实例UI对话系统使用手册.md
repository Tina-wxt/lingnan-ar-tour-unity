# 多实例UI对话系统使用手册

## 📚 目录

1. [系统概述](#系统概述)
2. [系统架构](#系统架构)
3. [快速开始](#快速开始)
4. [核心组件详解](#核心组件详解)
5. [配置指南](#配置指南)
6. [使用示例](#使用示例)
7. [API参考](#api参考)
8. [高级功能](#高级功能)
9. [常见问题](#常见问题)
10. [最佳实践](#最佳实践)

---

## 系统概述

### 什么是多实例UI对话系统？

多实例UI对话系统是一个专为Unity游戏设计的对话系统框架，支持同时运行多个独立的对话实例。每个实例可以拥有自己的UI界面和配置，非常适合：

- **VR游戏**：多个NPC同时与玩家交互
- **开放世界**：多个角色同时进行对话
- **多人游戏**：每个玩家有独立的对话UI
- **复杂场景**：需要多个对话窗口同时显示

### 核心特性

| 特性 | 说明 |
|------|------|
| 🎯 **多实例支持** | 同时运行多个独立对话实例 |
| 🌐 **3D UI支持** | 支持World Space Canvas跟随NPC |
| 🔄 **自动跟随** | Canvas自动跟随NPC移动 |
| 🎭 **面朝玩家** | Canvas始终面朝向玩家，平滑旋转 |
| 💾 **数据共享** | 好感度和剧情记录跨实例共享 |
| 🔧 **灵活配置** | 支持预制体和动态创建 |
| 🎨 **完全定制** | UI外观、动画、字体均可自定义 |
| 📊 **条件分支** | 支持基于好感度的对话分支 |
| 🔊 **配音系统** | 内置语音播放支持 |
| 💾 **存档系统** | 自动保存游戏进度 |

---

## 系统架构

### 文件结构

```
Assets/Scripts/utils/DialogueSystem/
├── MultiInstance/                  # 多实例系统
│   ├── DialogueSystemManager.cs    # 系统管理器（单例）
│   ├── DialogueInstance.cs         # 对话实例核心
│   ├── DialogueInstanceUI.cs       # UI控制器
│   ├── NPCDialogueCanvas.cs        # Canvas跟随组件
│   └── DialogueTriggerMulti.cs     # 触发器组件
├── Shared/                         # 共享组件
│   ├── DialogueData.cs             # 数据结构
│   ├── GameDataManager.cs          # 游戏数据管理
│   └── DialogueConfigLoader.cs     # 配置加载器
└── Examples/                       # 示例代码
```

### 组件关系图

```
DialogueSystemManager (单例)
    ↓ 创建/管理
DialogueInstance (实例)
    ↓ 控制
DialogueInstanceUI (UI)
    ↓ 显示
Canvas & UI Elements
    ↓ 跟随
NPCDialogueCanvas (跟随逻辑)
    ↓ 触发
DialogueTriggerMulti (触发器)
```

---

## 快速开始

### 步骤1：场景全局设置（只需一次）

在Unity场景中创建全局管理器GameObject：

```
DialogueSystemManager (空GameObject)
├── DialogueSystemManager.cs
├── GameDataManager.cs
└── DialogueConfigLoader.cs
```

**配置说明**：

| 组件 | 作用 | 必需 |
|------|------|------|
| DialogueSystemManager | 管理所有对话实例 | ✅ |
| GameDataManager | 管理游戏数据（好感度、剧情） | ✅ |
| DialogueConfigLoader | 加载对话配置文件 | ✅ |

### 步骤2：准备对话配置文件

在`StreamingAssets`文件夹中创建`DialogueConfig.csv`文件：

```csv
对话ID,说话者,对话内容,配音文件,下个对话ID,好感度变化,选项
npc_001,店主,欢迎光临！有什么我可以帮您的吗？,,npc_002,0,
npc_002,店主,今天的商品都很不错哦。,,npc_003,0,我想买些药水|5|npc_004|好感度>30||随便看看|0|npc_005
npc_003,店主,您需要什么帮助吗？,,,0,
npc_004,店主,好的，这是您要的药水。,,npc_006,0,
npc_005,店主,好的，有需要随时叫我。,,npc_006,-2,
npc_006,店主,期待下次光临！,,,0,
```

**CSV格式说明**：

| 列名 | 说明 | 示例 |
|------|------|------|
| 对话ID | 唯一标识符 | npc_001 |
| 说话者 | 角色名称 | 店主 |
| 对话内容 | 对话文本 | 欢迎光临！ |
| 配音文件 | 配音文件名（不含扩展名） | shopkeeper_001 |
| 下个对话ID | 默认下一条对话 | npc_002 |
| 好感度变化 | 默认好感度变化值 | 0 |
| 选项 | 选项列表（用\|\|分隔） | 选项1\|5\|001\|\|选项2\|0\|002 |

**选项格式**：
```
选项文本|好感度变化|下个对话ID|触发条件
```

多个选项用`||`分隔。

### 步骤3：创建NPC对话UI

#### 方案A：使用预制体（推荐）

1. **创建World Space Canvas**

创建一个Canvas，设置：
- Render Mode: **World Space**
- Canvas Scaler: 动态像素每单位 = 10（根据需要调整）

2. **添加UI元素**

在Canvas下创建以下层级：

```
DialogueCanvas (World Space Canvas)
├── DialoguePanel (Panel)
│   ├── SpeakerName (Text)
│   ├── DialogueText (Text)
│   ├── SpeakerAvatar (Image)
│   ├── ContinueIndicator (GameObject)
│   ├── OptionsPanel (Panel)
│   │   └── OptionsContainer (Vertical Layout Group)
│   └── AffectionPanel (Panel)
│       ├── AffectionText (Text)
│       └── AffectionSlider (Slider)
├── NPCDialogueCanvas (脚本组件)
├── DialogueInstanceUI (脚本组件)
├── DialogueInstance (脚本组件)
└── DialogueTriggerMulti (脚本组件)
```

3. **配置NPCDialogueCanvas**

| 参数 | 说明 | 推荐值 |
|------|------|--------|
| Target NPC | 跟随的目标NPC | NPC自身 |
| Offset Position | 相对NPC的位置偏移 | (0, 2, 1) |
| Follow Speed | 跟随速度（0=直接，1=平滑） | 0.5 |
| Rotate Speed | 旋转速度 | 0.5 |
| Max Distance | 最大显示距离 | 10 |
| Min Distance | 最小显示距离 | 1 |

4. **配置DialogueTriggerMulti**

| 参数 | 说明 | 示例值 |
|------|------|--------|
| Dialogue ID | 对话ID | npc_001 |
| Require Interaction | 是否需要交互 | true |
| Interaction Distance | 交互距离 | 3 |
| Interaction Key | 交互按键 | E |
| Character Name | 角色名称 | 店主 |
| Character Avatar | 角色头像 | (拖入头像Sprite) |

5. **保存为预制体**

将配置好的GameObject保存为预制体，之后可以重复使用。

#### 方案B：代码动态创建

```csharp
using UnityEngine;
using DialogueSystem;

public class CreateNPCDialogue : MonoBehaviour
{
    public GameObject npcPrefab;
    
    void Start()
    {
        // 创建NPC
        GameObject npc = Instantiate(npcPrefab);
        
        // 添加对话系统组件
        AddDialogueComponents(npc);
    }
    
    void AddDialogueComponents(GameObject npc)
    {
        // 创建Canvas
        GameObject canvasObj = new GameObject("DialogueCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();
        
        // 设置Canvas为NPC的子对象
        canvasObj.transform.SetParent(npc.transform);
        
        // 添加对话组件
        NPCDialogueCanvas dialogueCanvas = canvasObj.AddComponent<NPCDialogueCanvas>();
        dialogueCanvas.targetNPC = npc.transform;
        dialogueCanvas.offsetPosition = new Vector3(0, 2f, 1f);
        
        // 添加其他组件...
    }
}
```

### 步骤4：测试运行

1. 确保场景中有玩家对象（Tag为"Player"）
2. 将NPC预制体拖入场景
3. 运行游戏
4. 靠近NPC，按E键触发对话
5. 看到对话UI出现在NPC头顶

---

## 核心组件详解

### 1. DialogueSystemManager

**作用**：系统管理器，负责创建和管理所有对话实例。

**关键属性**：

```csharp
public int maxActiveInstances = 5;      // 最大同时活跃的对话实例数量
public bool autoCleanup = true;         // 是否自动清理已完成的对话实例
public float cleanupDelay = 30f;        // 自动清理延迟时间（秒）
public bool debugMode = false;          // 是否启用调试模式
```

**关键方法**：

```csharp
// 创建对话实例
public DialogueInstance CreateDialogueInstance(DialogueInstanceUI dialogueUI, GameObject parent = null)

// 获取对话实例
public DialogueInstance GetDialogueInstance(string instanceId)

// 销毁对话实例
public void DestroyDialogueInstance(DialogueInstance instance)

// 快速创建并开始对话
public DialogueInstance QuickStartDialogue(DialogueInstanceUI dialogueUI, string dialogueId, GameObject parent = null)

// 结束所有对话
public void EndAllDialogues()

// 获取活跃的对话实例数量
public int GetActiveInstanceCount()
```

### 2. DialogueInstance

**作用**：对话实例核心逻辑，控制对话流程。

**关键属性**：

```csharp
public float typingSpeed = 0.05f;           // 打字速度（秒/字符）
public bool autoPlayVoice = true;           // 是否自动播放配音
```

**事件**：

```csharp
public UnityEvent<DialogueData> OnDialogueStart;     // 对话开始
public UnityEvent<DialogueData> OnDialogueUpdate;    // 对话更新
public UnityEvent<DialogueData> OnDialogueEnd;       // 对话结束
public UnityEvent<List<DialogueOption>> OnOptionsShow; // 显示选项
public UnityEvent OnDialogueComplete;                  // 对话完成
```

**关键方法**：

```csharp
// 开始对话
public void StartDialogue(string dialogueId, bool clearHistory = true)

// 下一条对话
public void NextDialogue()

// 选择选项
public void SelectOption(int optionIndex)

// 跳过对话
public void SkipDialogue()

// 回退对话
public void GoBack()

// 结束所有对话
public void EndAllDialogue()

// 设置打字速度
public void SetTypingSpeed(float speed)

// 设置语音音量
public void SetVoiceVolume(float volume)
```

### 3. DialogueInstanceUI

**作用**：UI控制器，负责显示对话界面、文本、选项等。

**UI元素配置**：

```csharp
// UI面板
[SerializeField] private GameObject dialoguePanel;
[SerializeField] private Animator panelAnimator;

// 对话内容
[SerializeField] private Text speakerNameText;
[SerializeField] private Text dialogueText;
[SerializeField] private Image speakerAvatar;
[SerializeField] private GameObject continueIndicator;

// 选项按钮
[SerializeField] private GameObject optionsPanel;
[SerializeField] private GameObject optionButtonPrefab;
[SerializeField] private Transform optionsContainer;

// 好感度显示
[SerializeField] private GameObject affectionPanel;
[SerializeField] private Text affectionText;
[SerializeField] private Slider affectionSlider;
```

**关键方法**：

```csharp
// 更新对话文本
public void UpdateDialogueText(string text)

// 显示选项
public void ShowOptions(List<DialogueOption> options, DialogueInstance dialogueInstance)

// 隐藏选项
public void HideOptions()

// 注册角色头像
public void RegisterCharacterAvatar(string characterName, Sprite avatar)

// 设置说话者颜色
public void SetSpeakerColor(Color color)

// 设置选项颜色
public void SetOptionColors(Color normalColor, Color highlightColor)
```

### 4. NPCDialogueCanvas

**作用**：使Canvas跟随NPC并始终面朝向玩家。

**跟随设置**：

```csharp
public Transform targetNPC;              // 跟随的目标NPC
public Vector3 offsetPosition;           // 相对NPC的位置偏移
[Range(0, 1)] public float followSpeed; // 跟随速度
[Range(0, 1)] public float rotateSpeed; // 旋转速度
```

**显示设置**：

```csharp
public float maxDistance = 10f;          // 最大显示距离
public float minDistance = 1f;           // 最小显示距离
public bool useFrustumCheck = false;     // 是否使用视锥体检测
public bool hideWhenNotVisible = true;   // 不在视野内是否自动隐藏
```

**VR设置**：

```csharp
public bool useVR = false;               // 是否使用VR相机
public Transform vrCameraRig;            // VR相机Rig
```

**事件**：

```csharp
public UnityEvent OnCanvasShow;          // Canvas显示时
public UnityEvent OnCanvasHide;          // Canvas隐藏时
public UnityEvent OnPlayerInRange;       // 玩家进入范围时
public UnityEvent OnPlayerOutOfRange;    // 玩家离开范围时
```

**关键方法**：

```csharp
// 设置目标NPC
public void SetTargetNPC(Transform target)

// 设置位置偏移
public void SetOffset(Vector3 offset)

// 手动设置可见性
public void SetVisible(bool visible)

// 强制更新位置
public void ForceUpdatePosition()

// 强制更新旋转
public void ForceUpdateRotation()

// 获取与玩家的距离
public float GetDistanceToPlayer()
```

### 5. DialogueTriggerMulti

**作用**：对话触发器，附加到NPC或可交互对象上。

**对话配置**：

```csharp
[SerializeField] private string dialogueId;           // 对话ID
[SerializeField] private DialogueInstance dialogueInstance;  // 对话实例引用
[SerializeField] private DialogueInstanceUI dialogueUI;     // 对话UI引用
```

**触发设置**：

```csharp
[SerializeField] private bool oneTimeOnly = false;   // 一次只能触发一次
[SerializeField] private bool requireInteraction = true;  // 需要交互
```

**交互设置**：

```csharp
[SerializeField] private float interactionDistance = 3f;   // 交互距离
[SerializeField] private KeyCode interactionKey = KeyCode.E;  // 交互按键
[SerializeField] private GameObject interactionIndicator;    // 交互指示器
```

**角色信息**：

```csharp
[SerializeField] private string characterName = "";    // 角色名称
[SerializeField] private Sprite characterAvatar;       // 头像
```

**触发条件**：

```csharp
[SerializeField] private string requiredVariable = "";    // 触发条件变量
[SerializeField] private int requiredValue = 0;          // 触发条件值
```

**关键方法**：

```csharp
// 触发对话
public void TriggerDialogue()

// 设置对话ID
public void SetDialogueId(string id)

// 设置角色信息
public void SetCharacterInfo(string name, Sprite avatar)

// 重置触发状态
public void ResetTrigger()

// 检查是否已触发
public bool HasTriggered()
```

### 6. GameDataManager

**作用**：管理游戏数据（好感度、剧情、变量等）。

**关键方法**：

```csharp
// 好感度管理
public int GetAffection(string characterId)
public void SetAffection(string characterId, int value)
public void AddAffection(string characterId, int amount)
public CharacterAffection GetCharacterAffection(string characterId)

// 剧情管理
public bool IsPlotCompleted(string plotId)
public void CompletePlot(string plotId)

// 分支记录
public void RecordBranch(string branchId, string selectedDialogueId)
public string GetBranchSelection(string branchId)

// 游戏变量
public void SetVariable(string key, object value)
public T GetVariable<T>(string key, T defaultValue = default(T))

// 存档管理
public void SaveData()
public void LoadData()
public void DeleteSaveData()
public void ResetAllData()
```

**事件**：

```csharp
public event Action<string, int, int> OnAffectionChanged;  // 好感度变化
public event Action<string> OnPlotCompleted;               // 剧情完成
public event Action<string, string> OnBranchSelected;       // 分支选择
```

---

## 配置指南

### 对话配置文件格式

#### CSV格式（推荐）

```csv
对话ID,说话者,对话内容,配音文件,下个对话ID,好感度变化,选项
001,店主,欢迎光临！,,,002,0,
002,店主,今天的商品都不错。,,003,0,买药水|5|004|好感度>30||随便看看|0|005
```

#### 选项详解

选项格式：`选项文本|好感度变化|下个对话ID|触发条件`

示例：
```
我想买些药水|5|npc_004|好感度>30
```

| 部分 | 说明 | 示例 |
|------|------|------|
| 选项文本 | 显示给玩家的选项内容 | 我想知道更多 |
| 好感度变化 | 选择该选项后的好感度变化 | 5（增加5点） |
| 下个对话ID | 跳转的对话ID | npc_004 |
| 触发条件 | 显示该选项的条件（可选） | 好感度>30 |

#### 条件分支

支持的条件类型：

| 条件 | 格式 | 示例 |
|------|------|------|
| 好感度大于 | `好感度>X` 或 `affection>X` | 好感度>50 |
| 好感度小于 | `好感度<X` 或 `affection<X` | 好感度<20 |
| 变量判断 | `变量名=值` | hasKey=true |

### 配音文件配置

1. 将配音文件放入`Resources`文件夹：
   ```
   Resources/
   └── Audio/
       └── Voices/
           ├── shopkeeper_001.ogg
           ├── shopkeeper_002.ogg
           └── ...
   ```

2. 在CSV配置文件中指定配音文件名（不含扩展名）：
   ```csv
   对话ID,说话者,对话内容,配音文件,...
   npc_001,店主,欢迎光临！,shopkeeper_001,...
   ```

3. 系统会自动在以下路径查找配音文件：
   - 主路径：`Audio/Videos/Voices/`
   - 备用路径：`Audio/Voices/`, `Voices/`, `Audio/Videos/`

### 初始好感度配置

在GameDataManager的Inspector中配置初始好感度：

| 字段 | 说明 | 示例 |
|------|------|------|
| Character Id | 角色ID | shopkeeper |
| Character Name | 角色名称 | 店主 |
| Current Affection | 当前好感度 | 0 |
| Max Affection | 最大好感度 | 100 |

---

## 使用示例

### 示例1：创建简单的NPC对话

```csharp
using UnityEngine;
using DialogueSystem;

public class SimpleNPCDialogue : MonoBehaviour
{
    public DialogueTriggerMulti dialogueTrigger;
    
    void Start()
    {
        // 设置对话ID
        dialogueTrigger.SetDialogueId("npc_001");
        
        // 设置角色信息
        Sprite avatar = Resources.Load<Sprite>("Characters/Shopkeeper");
        dialogueTrigger.SetCharacterInfo("店主", avatar);
    }
}
```

### 示例2：动态创建对话实例

```csharp
using UnityEngine;
using DialogueSystem;

public class DynamicDialogue : MonoBehaviour
{
    public GameObject npc;
    
    void Start()
    {
        // 获取或创建对话UI
        DialogueInstanceUI dialogueUI = npc.GetComponentInChildren<DialogueInstanceUI>();
        
        if (dialogueUI == null)
        {
            Debug.LogError("未找到DialogueInstanceUI组件");
            return;
        }
        
        // 创建对话实例
        DialogueInstance instance = DialogueSystemManager.Instance.CreateDialogueInstance(dialogueUI, npc);
        
        if (instance != null)
        {
            // 订阅事件
            instance.OnDialogueStart.AddListener(OnDialogueStart);
            instance.OnDialogueComplete.AddListener(OnDialogueComplete);
            
            // 开始对话
            instance.StartDialogue("npc_001");
        }
    }
    
    void OnDialogueStart(DialogueData dialogue)
    {
        Debug.Log($"对话开始: {dialogue.speaker} - {dialogue.content}");
    }
    
    void OnDialogueComplete()
    {
        Debug.Log("对话完成");
    }
}
```

### 示例3：好感度系统

```csharp
using UnityEngine;
using DialogueSystem;

public class AffectionSystem : MonoBehaviour
{
    void Start()
    {
        // 订阅好感度变化事件
        GameDataManager.Instance.OnAffectionChanged += OnAffectionChanged;
    }
    
    void OnAffectionChanged(string characterId, int oldValue, int newValue)
    {
        Debug.Log($"{characterId} 好感度变化: {oldValue} -> {newValue}");
        
        // 根据好感度执行不同逻辑
        if (newValue >= 80)
        {
            Debug.Log("好感度很高，可以解锁特殊对话");
        }
        else if (newValue >= 50)
        {
            Debug.Log("好感度中等");
        }
        else
        {
            Debug.Log("好感度较低");
        }
    }
    
    void OnDestroy()
    {
        // 取消订阅事件
        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.OnAffectionChanged -= OnAffectionChanged;
        }
    }
}
```

### 示例4：条件分支对话

```csharp
using UnityEngine;
using DialogueSystem;

public class ConditionalDialogue : MonoBehaviour
{
    public DialogueTriggerMulti dialogueTrigger;
    
    void Update()
    {
        // 检查玩家是否持有钥匙
        bool hasKey = GameDataManager.Instance.GetVariable<bool>("hasKey", false);
        
        // 根据条件设置不同的对话
        if (hasKey)
        {
            dialogueTrigger.SetDialogueId("npc_with_key");
        }
        else
        {
            dialogueTrigger.SetDialogueId("npc_without_key");
        }
    }
}
```

### 示例5：存档管理

```csharp
using UnityEngine;
using DialogueSystem;

public class SaveSystem : MonoBehaviour
{
    public void SaveGame()
    {
        // 保存游戏数据
        GameDataManager.Instance.SaveData();
        Debug.Log("游戏已保存");
    }
    
    public void LoadGame()
    {
        // 加载游戏数据
        GameDataManager.Instance.LoadData();
        Debug.Log("游戏已加载");
    }
    
    public void DeleteSave()
    {
        // 删除存档
        GameDataManager.Instance.DeleteSaveData();
        Debug.Log("存档已删除");
    }
    
    public void ResetGame()
    {
        // 重置所有数据
        GameDataManager.Instance.ResetAllData();
        Debug.Log("游戏已重置");
    }
}
```

### 示例6：VR环境配置

```csharp
using UnityEngine;
using DialogueSystem;

public class VRDialogueSetup : MonoBehaviour
{
    public NPCDialogueCanvas dialogueCanvas;
    public Transform vrCameraRig;
    
    void Start()
    {
        // 启用VR模式
        dialogueCanvas.useVR = true;
        
        // 设置VR相机Rig
        dialogueCanvas.vrCameraRig = vrCameraRig;
        
        // 调整位置偏移（VR中通常需要更高的位置）
        dialogueCanvas.SetOffset(new Vector3(0, 2.5f, 1.5f));
        
        // 调整显示距离
        dialogueCanvas.maxDistance = 5f;
        dialogueCanvas.minDistance = 0.5f;
    }
}
```

---

## API参考

### DialogueSystemManager

#### 静态属性
```csharp
public static DialogueSystemManager Instance { get; }  // 单例实例
```

#### 实例管理
```csharp
// 创建对话实例
public DialogueInstance CreateDialogueInstance(DialogueInstanceUI dialogueUI, GameObject parent = null)

// 获取对话实例
public DialogueInstance GetDialogueInstance(string instanceId)

// 销毁对话实例
public void DestroyDialogueInstance(DialogueInstance instance)
public void DestroyDialogueInstance(string instanceId)

// 清理所有对话实例
public void ClearAllInstances()
```

#### 查询方法
```csharp
// 获取所有对话实例
public List<DialogueInstance> GetAllInstances()

// 获取活跃的对话实例
public List<DialogueInstance> GetActiveInstances()

// 获取活跃的对话实例数量
public int GetActiveInstanceCount()

// 检查是否有活跃的对话
public bool HasActiveDialogue()
```

#### 控制方法
```csharp
// 结束所有对话
public void EndAllDialogues()

// 暂停所有对话
public void PauseAllDialogues()

// 恢复所有对话
public void ResumeAllDialogues()
```

#### 配置方法
```csharp
// 设置最大实例数量
public void SetMaxActiveInstances(int max)

// 设置自动清理
public void SetAutoCleanup(bool enable)

// 设置清理延迟
public void SetCleanupDelay(float delay)

// 设置调试模式
public void SetDebugMode(bool enable)
```

#### 快捷方法
```csharp
// 快速创建并开始对话
public DialogueInstance QuickStartDialogue(DialogueInstanceUI dialogueUI, string dialogueId, GameObject parent = null)
```

### DialogueInstance

#### 属性
```csharp
public string InstanceId { get; }  // 实例唯一ID
```

#### 对话控制
```csharp
// 开始对话
public void StartDialogue(string dialogueId, bool clearHistory = true)

// 下一条对话
public void NextDialogue()

// 选择选项
public void SelectOption(int optionIndex)

// 跳过对话
public void SkipDialogue()

// 回退对话
public void GoBack()

// 结束所有对话
public void EndAllDialogue()
```

#### 状态查询
```csharp
// 检查对话是否活跃
public bool IsDialogueActive()

// 检查是否正在打字
public bool IsTyping()

// 获取当前对话
public DialogueData GetCurrentDialogue()

// 获取历史记录
public Stack<string> GetHistory()
```

#### 配置方法
```csharp
// 设置打字速度
public void SetTypingSpeed(float speed)

// 设置自动播放配音
public void SetAutoPlayVoice(bool autoPlay)

// 设置语音音量
public void SetVoiceVolume(float volume)

// 设置对话UI
public void SetDialogueUI(DialogueInstanceUI ui)

// 设置游戏数据管理器
public void SetGameDataManager(GameDataManager manager)
```

#### 数据加载
```csharp
// 加载对话数据
public void LoadDialogueData()

// 重新加载对话数据
public void ReloadDialogueData()

// 获取对话数据
public DialogueData GetDialogueData(string dialogueId)
```

#### 事件
```csharp
public UnityEvent<DialogueData> OnDialogueStart;     // 对话开始
public UnityEvent<DialogueData> OnDialogueUpdate;    // 对话更新
public UnityEvent<DialogueData> OnDialogueEnd;       // 对话结束
public UnityEvent<List<DialogueOption>> OnOptionsShow; // 显示选项
public UnityEvent OnDialogueComplete;                  // 对话完成
```

### DialogueInstanceUI

#### UI更新
```csharp
// 更新对话文本
public void UpdateDialogueText(string text)

// 清空对话文本
public void ClearDialogueText()

// 显示选项
public void ShowOptions(List<DialogueOption> options, DialogueInstance dialogueInstance)

// 隐藏选项
public void HideOptions()

// 显示继续提示
public void ShowContinueIndicator()

// 隐藏继续提示
public void HideContinueIndicator()
```

#### 外观设置
```csharp
// 注册角色头像
public void RegisterCharacterAvatar(string characterName, Sprite avatar)

// 设置说话者颜色
public void SetSpeakerColor(Color color)

// 设置选项颜色
public void SetOptionColors(Color normalColor, Color highlightColor)

// 设置好感度面板可见性
public void SetAffectionPanelVisible(bool visible)
```

#### 组件设置
```csharp
// 设置对话面板
public void SetDialoguePanel(GameObject panel)

// 设置选项按钮预制体
public void SetOptionButtonPrefab(GameObject prefab)

// 设置对话实例
public void SetDialogueInstance(DialogueInstance instance)
```

### NPCDialogueCanvas

#### 跟随设置
```csharp
// 设置目标NPC
public void SetTargetNPC(Transform target)

// 设置位置偏移
public void SetOffset(Vector3 offset)
```

#### 显示控制
```csharp
// 手动设置可见性
public void SetVisible(bool visible)

// 强制更新位置
public void ForceUpdatePosition()

// 强制更新旋转
public void ForceUpdateRotation()
```

#### 查询方法
```csharp
// 获取与玩家的距离
public float GetDistanceToPlayer()

// 检查是否可见
public bool IsVisible { get; }

// 检查玩家是否在范围内
public bool IsPlayerInRange { get; }
```

#### 事件
```csharp
public UnityEvent OnCanvasShow;          // Canvas显示时
public UnityEvent OnCanvasHide;          // Canvas隐藏时
public UnityEvent OnPlayerInRange;       // 玩家进入范围时
public UnityEvent OnPlayerOutOfRange;    // 玩家离开范围时
```

### DialogueTriggerMulti

#### 触发方法
```csharp
// 触发对话
public void TriggerDialogue()

// 尝试触发对话（会检查条件）
public void TryTriggerDialogue()
```

#### 配置方法
```csharp
// 设置对话ID
public void SetDialogueId(string id)

// 设置对话实例
public void SetDialogueInstance(DialogueInstance instance)

// 设置对话UI
public void SetDialogueUI(DialogueInstanceUI ui)

// 设置角色信息
public void SetCharacterInfo(string name, Sprite avatar)
```

#### 状态管理
```csharp
// 重置触发状态
public void ResetTrigger()

// 检查是否已触发
public bool HasTriggered()
```

### GameDataManager

#### 好感度管理
```csharp
// 获取好感度
public int GetAffection(string characterId)

// 设置好感度
public void SetAffection(string characterId, int value)

// 增加好感度
public void AddAffection(string characterId, int amount)

// 获取好感度数据
public CharacterAffection GetCharacterAffection(string characterId)

// 获取所有好感度数据
public List<CharacterAffection> GetAllAffections()
```

#### 剧情管理
```csharp
// 检查剧情是否完成
public bool IsPlotCompleted(string plotId)

// 完成剧情
public void CompletePlot(string plotId)
```

#### 分支记录
```csharp
// 记录分支选择
public void RecordBranch(string branchId, string selectedDialogueId)

// 获取分支选择
public string GetBranchSelection(string branchId)
```

#### 游戏变量
```csharp
// 设置变量
public void SetVariable(string key, object value)

// 获取变量
public T GetVariable<T>(string key, T defaultValue = default(T))

// 检查变量是否存在
public bool HasVariable(string key)
```

#### 存档管理
```csharp
// 保存游戏数据
public void SaveData()

// 加载游戏数据
public void LoadData()

// 删除存档
public void DeleteSaveData()

// 重置所有游戏数据
public void ResetAllData()

// 导出数据（用于调试）
public string ExportDataToString()
```

#### 事件
```csharp
// 好感度变化事件
public event Action<string, int, int> OnAffectionChanged;

// 剧情完成事件
public event Action<string> OnPlotCompleted;

// 分支选择事件
public event Action<string, string> OnBranchSelected;
```

---

## 高级功能

### 1. 自定义UI动画

#### 使用Animator

1. 为DialoguePanel添加Animator组件
2. 创建动画状态机：
   - Idle状态（默认）
   - Show状态（淡入/滑入）
   - Hide状态（淡出/滑出）

3. 配置过渡条件：
   - Idle -> Show: 触发参数 `Show = true`
   - Show -> Idle: 触发参数 `Show = false`
   - Idle -> Hide: 触发参数 `Hide = true`
   - Hide -> Idle: 触发参数 `Hide = false`

4. 在DialogueInstanceUI中配置：
   - Use Animations: true
   - Show Animation: Show
   - Hide Animation: Hide

#### 代码控制动画

```csharp
using UnityEngine;
using DialogueSystem;

public class CustomAnimation : MonoBehaviour
{
    public DialogueInstanceUI dialogueUI;
    public Animator panelAnimator;
    
    void Start()
    {
        // 订阅对话事件
        DialogueInstance instance = GetComponent<DialogueInstance>();
        instance.OnDialogueStart.AddListener(OnDialogueStart);
        instance.OnDialogueComplete.AddListener(OnDialogueComplete);
    }
    
    void OnDialogueStart(DialogueData dialogue)
    {
        // 自定义显示动画
        panelAnimator.SetTrigger("CustomShow");
    }
    
    void OnDialogueComplete()
    {
        // 自定义隐藏动画
        panelAnimator.SetTrigger("CustomHide");
    }
}
```

### 2. 动态选项系统

```csharp
using UnityEngine;
using DialogueSystem;

public class DynamicOptions : MonoBehaviour
{
    public DialogueInstance dialogueInstance;
    
    void Start()
    {
        // 订阅选项显示事件
        dialogueInstance.OnOptionsShow.AddListener(OnOptionsShow);
    }
    
    void OnOptionsShow(List<DialogueOption> options)
    {
        // 动态修改选项
        foreach (var option in options)
        {
            // 根据游戏状态修改选项文本
            if (option.optionText.Contains("药水"))
            {
                int potionCount = GameDataManager.Instance.GetVariable<int>("potionCount", 0);
                option.optionText = $"买药水 (拥有: {potionCount})";
            }
        }
    }
}
```

### 3. 多语言支持

```csharp
using System.Collections.Generic;
using UnityEngine;
using DialogueSystem;

public class MultiLanguageDialogue : MonoBehaviour
{
    public enum Language
    {
        Chinese,
        English,
        Japanese
    }
    
    public Language currentLanguage = Language.Chinese;
    
    private Dictionary<string, Dictionary<Language, string>> translations = 
        new Dictionary<string, Dictionary<Language, string>>();
    
    void Start()
    {
        // 初始化翻译数据
        InitializeTranslations();
        
        // 订阅对话事件
        DialogueInstance instance = GetComponent<DialogueInstance>();
        instance.OnDialogueStart.AddListener(OnDialogueStart);
    }
    
    void InitializeTranslations()
    {
        // 添加翻译
        AddTranslation("欢迎光临！", Language.Chinese, "欢迎光临！");
        AddTranslation("欢迎光临！", Language.English, "Welcome!");
        AddTranslation("欢迎光临！", Language.Japanese, "いらっしゃいませ！");
    }
    
    void AddTranslation(string original, Language lang, string translation)
    {
        if (!translations.ContainsKey(original))
        {
            translations[original] = new Dictionary<Language, string>();
        }
        translations[original][lang] = translation;
    }
    
    void OnDialogueStart(DialogueData dialogue)
    {
        // 翻译对话内容
        if (translations.TryGetValue(dialogue.content, out var langDict))
        {
            if (langDict.TryGetValue(currentLanguage, out string translatedText))
            {
                dialogue.content = translatedText;
            }
        }
    }
}
```

### 4. 对话历史记录

```csharp
using System.Collections.Generic;
using UnityEngine;
using DialogueSystem;

public class DialogueHistory : MonoBehaviour
{
    public DialogueInstance dialogueInstance;
    private List<DialogueData> history = new List<DialogueData>();
    
    void Start()
    {
        // 订阅对话事件
        dialogueInstance.OnDialogueStart.AddListener(OnDialogueStart);
    }
    
    void OnDialogueStart(DialogueData dialogue)
    {
        // 记录对话历史
        history.Add(dialogue);
        
        // 限制历史记录数量
        if (history.Count > 100)
        {
            history.RemoveAt(0);
        }
    }
    
    // 显示对话历史
    public void ShowHistory()
    {
        foreach (var dialogue in history)
        {
            Debug.Log($"{dialogue.speaker}: {dialogue.content}");
        }
    }
    
    // 导出对话历史
    public string ExportHistory()
    {
        string output = "";
        foreach (var dialogue in history)
        {
            output += $"{dialogue.speaker}: {dialogue.content}\n";
        }
        return output;
    }
}
```

### 5. 对话队列系统

```csharp
using System.Collections.Generic;
using UnityEngine;
using DialogueSystem;

public class DialogueQueue : MonoBehaviour
{
    public DialogueInstance dialogueInstance;
    private Queue<string> dialogueQueue = new Queue<string>();
    private bool isProcessing = false;
    
    public void EnqueueDialogue(string dialogueId)
    {
        dialogueQueue.Enqueue(dialogueId);
        
        if (!isProcessing)
        {
            ProcessNextDialogue();
        }
    }
    
    void ProcessNextDialogue()
    {
        if (dialogueQueue.Count == 0)
        {
            isProcessing = false;
            return;
        }
        
        isProcessing = true;
        string dialogueId = dialogueQueue.Dequeue();
        dialogueInstance.StartDialogue(dialogueId);
    }
    
    void Start()
    {
        // 订阅对话完成事件
        dialogueInstance.OnDialogueComplete.AddListener(OnDialogueComplete);
    }
    
    void OnDialogueComplete()
    {
        ProcessNextDialogue();
    }
}
```

### 6. 音效系统集成

```csharp
using UnityEngine;
using DialogueSystem;

public class DialogueSoundEffects : MonoBehaviour
{
    public DialogueInstance dialogueInstance;
    public AudioClip typewriterSound;
    public AudioClip optionHoverSound;
    public AudioClip optionSelectSound;
    
    private AudioSource audioSource;
    
    void Start()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        
        // 订阅对话事件
        dialogueInstance.OnDialogueUpdate.AddListener(OnTyping);
    }
    
    void OnTyping(DialogueData dialogue)
    {
        // 播放打字音效
        if (typewriterSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(typewriterSound);
        }
    }
    
    public void OnOptionHover()
    {
        // 播放选项悬停音效
        if (optionHoverSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(optionHoverSound);
        }
    }
    
    public void OnOptionSelect()
    {
        // 播放选项选择音效
        if (optionSelectSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(optionSelectSound);
        }
    }
}
```

---

## 常见问题

### Q1: 对话UI不显示？

**可能原因**：
1. Canvas未正确设置为World Space模式
2. NPCDialogueCanvas的Target NPC未设置
3. 玩家超出显示距离范围
4. 对话ID在配置文件中不存在

**解决方案**：
```csharp
// 检查Canvas设置
Canvas canvas = GetComponent<Canvas>();
Debug.Log($"Canvas Render Mode: {canvas.renderMode}");

// 检查目标NPC
NPCDialogueCanvas dialogueCanvas = GetComponent<NPCDialogueCanvas>();
Debug.Log($"Target NPC: {dialogueCanvas.targetNPC?.name}");

// 检查距离
float distance = dialogueCanvas.GetDistanceToPlayer();
Debug.Log($"Distance to player: {distance}");

// 检查对话数据
DialogueData data = dialogueInstance.GetDialogueData("npc_001");
Debug.Log($"Dialogue data found: {data != null}");
```

### Q2: 配音文件无法播放？

**可能原因**：
1. 配音文件路径不正确
2. 文件名与配置不一致
3. 文件格式不支持

**解决方案**：
```csharp
// 检查文件路径
string path = "Audio/Voices/shopkeeper_001";
AudioClip clip = Resources.Load<AudioClip>(path);
Debug.Log($"AudioClip loaded: {clip != null}");

// 检查所有可能的路径
string[] paths = {
    "Audio/Videos/Voices/shopkeeper_001",
    "Audio/Voices/shopkeeper_001",
    "Voices/shopkeeper_001"
};

foreach (string p in paths)
{
    clip = Resources.Load<AudioClip>(p);
    if (clip != null)
    {
        Debug.Log($"Found at: {p}");
        break;
    }
}
```

### Q3: 好感度不保存？

**可能原因**：
1. 自动保存未启用
2. 存档路径无写入权限
3. 数据序列化失败

**解决方案**：
```csharp
// 启用自动保存
GameDataManager.Instance.autoSave = true;
GameDataManager.Instance.autoSaveInterval = 30f;

// 手动保存
GameDataManager.Instance.SaveData();

// 检查存档路径
string savePath = System.IO.Path.Combine(
    Application.persistentDataPath,
    "GameData.json"
);
Debug.Log($"Save path: {savePath}");
Debug.Log($"File exists: {System.IO.File.Exists(savePath)}");

// 导出数据检查
string data = GameDataManager.Instance.ExportDataToString();
Debug.Log($"Game data: {data}");
```

### Q4: 多个NPC同时对话时UI重叠？

**解决方案**：
```csharp
using UnityEngine;
using DialogueSystem;

public class DialogueUIOverlapFix : MonoBehaviour
{
    public List<DialogueInstanceUI> allDialogues;
    
    void Update()
    {
        // 按照距离玩家的距离排序
        allDialogues.Sort((a, b) => {
            float distA = Vector3.Distance(
                a.transform.position,
                Camera.main.transform.position
            );
            float distB = Vector3.Distance(
                b.transform.position,
                Camera.main.transform.position
            );
            return distA.CompareTo(distB);
        });
        
        // 设置Canvas的Sorting Order
        for (int i = 0; i < allDialogues.Count; i++)
        {
            Canvas canvas = allDialogues[i].GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.sortingOrder = i;
            }
        }
    }
}
```

### Q5: VR环境中UI显示不正确？

**可能原因**：
1. 未启用VR模式
2. VR Camera Rig未设置
3. 位置偏移不合适

**解决方案**：
```csharp
NPCDialogueCanvas dialogueCanvas = GetComponent<NPCDialogueCanvas>();

// 启用VR模式
dialogueCanvas.useVR = true;

// 设置VR Camera Rig
dialogueCanvas.vrCameraRig = Camera.main.transform.root;

// 调整位置偏移
dialogueCanvas.SetOffset(new Vector3(0, 2.5f, 1.5f));

// 调整显示距离
dialogueCanvas.maxDistance = 5f;
dialogueCanvas.minDistance = 0.5f;

// 调整Canvas Scale
Canvas canvas = GetComponent<Canvas>();
canvas.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
```

### Q6: 对话选项不显示？

**可能原因**：
1. 选项配置格式错误
2. 触发条件不满足
3. 选项按钮预制体未设置

**解决方案**：
```csharp
// 检查对话数据
DialogueData data = dialogueInstance.GetDialogueData("npc_002");
if (data != null)
{
    Debug.Log($"Has options: {data.HasOptions()}");
    Debug.Log($"Options count: {data.options?.Count ?? 0}");
    
    // 检查可用选项
    var availableOptions = data.GetAvailableOptions(GameDataManager.Instance);
    Debug.Log($"Available options: {availableOptions.Count}");
    
    foreach (var option in availableOptions)
    {
        Debug.Log($"Option: {option.optionText}");
    }
}

// 检查选项按钮预制体
DialogueInstanceUI dialogueUI = GetComponent<DialogueInstanceUI>();
Debug.Log($"Option button prefab: {dialogueUI.optionButtonPrefab != null}");
```

---

## 最佳实践

### 1. 命名规范

**对话ID命名**：
```
{角色}_{场景}_{编号}
示例：shopkeeper_town_001
```

**配音文件命名**：
```
{角色}_{编号}
示例：shopkeeper_001
```

### 2. 配置文件管理

**使用版本控制**：
```
StreamingAssets/
├── DialogueConfig.csv
├── DialogueConfig_v2.csv
└── DialogueConfig_backup.csv
```

**注释和说明**：
```csv
# 对话配置文件
# 版本: 1.0
# 最后更新: 2024-01-01

对话ID,说话者,对话内容,配音文件,下个对话ID,好感度变化,选项
```

### 3. 性能优化

**限制同时运行的对话实例**：
```csharp
// 设置最大实例数量
DialogueSystemManager.Instance.SetMaxActiveInstances(3);

// 启用自动清理
DialogueSystemManager.Instance.SetAutoCleanup(true);
DialogueSystemManager.Instance.SetCleanupDelay(30f);
```

**对象池管理**：
```csharp
using UnityEngine;
using DialogueSystem;

public class DialoguePool : MonoBehaviour
{
    private Queue<DialogueInstance> pool = new Queue<DialogueInstance>();
    
    public DialogueInstance GetInstance(DialogueInstanceUI ui)
    {
        if (pool.Count > 0)
        {
            return pool.Dequeue();
        }
        return DialogueSystemManager.Instance.CreateDialogueInstance(ui);
    }
    
    public void ReturnInstance(DialogueInstance instance)
    {
        pool.Enqueue(instance);
    }
}
```

### 4. 错误处理

**添加日志和验证**：
```csharp
public void StartDialogue(string dialogueId)
{
    // 验证对话ID
    if (string.IsNullOrEmpty(dialogueId))
    {
        Debug.LogError("[Dialogue] 对话ID不能为空");
        return;
    }
    
    // 验证对话数据
    DialogueData data = GetDialogueData(dialogueId);
    if (data == null)
    {
        Debug.LogError($"[Dialogue] 未找到对话数据: {dialogueId}");
        return;
    }
    
    // 开始对话
    StartDialogue(dialogueId);
}
```

### 5. 调试工具

**创建调试面板**：
```csharp
#if UNITY_EDITOR
using UnityEngine;
using DialogueSystem;

public class DialogueDebugPanel : MonoBehaviour
{
    [Header("对话系统信息")]
    [SerializeField] private int activeDialogues;
    [SerializeField] private string currentDialogueId;
    [SerializeField] private int currentAffection;
    
    void Update()
    {
        activeDialogues = DialogueSystemManager.Instance.GetActiveInstanceCount();
        
        DialogueInstance instance = GetComponent<DialogueInstance>();
        if (instance != null && instance.IsDialogueActive())
        {
            DialogueData data = instance.GetCurrentDialogue();
            if (data != null)
            {
                currentDialogueId = data.dialogueId;
                currentAffection = GameDataManager.Instance.GetAffection(data.speaker);
            }
        }
    }
}
#endif
```

### 6. 测试和验证

**创建测试脚本**：
```csharp
using UnityEngine;
using DialogueSystem;

public class DialogueTest : MonoBehaviour
{
    public DialogueInstance dialogueInstance;
    
    [ContextMenu("测试开始对话")]
    public void TestStartDialogue()
    {
        dialogueInstance.StartDialogue("npc_001");
    }
    
    [ContextMenu("测试好感度系统")]
    public void TestAffectionSystem()
    {
        GameDataManager.Instance.SetAffection("店主", 50);
        Debug.Log($"当前好感度: {GameDataManager.Instance.GetAffection("店主")}");
    }
    
    [ContextMenu("测试存档系统")]
    public void TestSaveSystem()
    {
        GameDataManager.Instance.SaveData();
        Debug.Log("存档已保存");
        
        GameDataManager.Instance.ResetAllData();
        Debug.Log("数据已重置");
        
        GameDataManager.Instance.LoadData();
        Debug.Log("存档已加载");
    }
}
```

### 7. 文档和注释

**代码注释**：
```csharp
/// <summary>
/// 对话系统控制器
/// 管理NPC的对话交互逻辑
/// </summary>
public class NPCDialogueController : MonoBehaviour
{
    /// <summary>
    /// 触发对话
    /// </summary>
    /// <param name="dialogueId">对话ID</param>
    public void TriggerDialogue(string dialogueId)
    {
        // 实现代码...
    }
}
```

**配置文件注释**：
```csv
# 对话ID格式: {角色}_{场景}_{编号}
# 选项格式: 选项文本|好感度变化|下个对话ID|触发条件
# 触发条件示例: 好感度>50, hasKey=true
```

---

## 附录

### A. 完整的CSV配置示例

```csv
对话ID,说话者,对话内容,配音文件,下个对话ID,好感度变化,选项
shop_001,店主,欢迎光临！有什么我可以帮您的吗？,shopkeeper_001,shop_002,0,
shop_002,店主,今天的商品都很不错哦。,shopkeeper_002,shop_003,0,我想买些药水|5|shop_004|好感度>30||随便看看|0|shop_005||询问任务|0|shop_006|hasTask=true
shop_003,店主,您需要什么帮助吗？,shopkeeper_003,,0,
shop_004,店主,好的，这是您要的药水。,shopkeeper_004,shop_007,0,
shop_005,店主,好的，有需要随时叫我。,shopkeeper_005,shop_007,-2,
shop_006,店主,您是想打听关于那个任务的事吗？,shopkeeper_006,shop_008,0,
shop_007,店主,期待下次光临！,shopkeeper_007,,0,
shop_008,店主,那个任务很危险，你要小心。,shopkeeper_008,shop_009,0,我准备好了|0|shop_010||再考虑一下|0|shop_007
shop_009,店主,听说森林深处有宝藏，但也有很多怪物。,shopkeeper_009,,0,
shop_010,店主,祝你好运！,shopkeeper_010,,10,
```

### B. Unity编辑器快捷操作

**创建示例CSV文件**：
```
菜单: Dialogue System -> Create Example Csv
```

### C. 系统要求

- **Unity版本**: 2019.4 或更高
- **平台**: PC, Mac, Linux, iOS, Android, VR平台
- **依赖**: 无外部依赖（NPOI可选，用于Excel支持）

### D. 版本历史

| 版本 | 日期 | 说明 |
|------|------|------|
| 1.0.0 | 2024-01-01 | 初始版本 |
| 1.1.0 | 2024-02-01 | 添加VR支持 |
| 1.2.0 | 2024-03-01 | 添加多实例管理 |

### E. 联系与支持

如有问题或建议，请联系开发团队或提交Issue。

---

**文档版本**: 1.0.0  
**最后更新**: 2024-01-01  
**维护者**: 对话系统开发团队