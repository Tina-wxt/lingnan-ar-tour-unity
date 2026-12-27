# 岭南文化 AR 互动导览（Unity）

基于 Unity 的岭南文化 AR / VR 互动叙事项目：以岭南传统建筑「镬耳屋」为场景，玩家通过翻书、烧制青砖、抓取木栏等交互推进剧情，NPC（周小满、解放阿婆）以数字人形式出场，对话内容由 AI 实时生成；后续章节还包含凿刻切割、物品收藏、答题、绘画等 VR 交互玩法。

## 内容范围（请先看这一节）

| 内容 | 是否收录 |
|---|---|
| 第一幕「镬耳屋」脚本 + 主场景 `Scenes/第一幕_镬耳屋2.unity` | ✅ 已收录 |
| 第二幕 / VR 章（`Scripts/VR_02/`：切割、收藏、答题、物品描述、绘画笔、工具挂载） | ✅ 脚本已收录，**场景文件（.unity）不在本机备份中，暂缺** |
| 对话配置 `StreamingAssets/DialogueConfig_第一幕.csv` | ✅ 已收录 |
| 美术素材 `Resources/`（259 个 fbx 模型、贴图、56 段音频，约 2.6 GB） | ❌ 未收录，原因见下 |

> 也就是说：**代码层面第一幕和第二幕的交互逻辑都在**，但场景文件只有第一幕一个。若手上有第二幕的 `.unity` 场景、`ProjectSettings/`、`Packages/`，补传进来就能完整还原工程。

## 功能模块

| 模块 | 目录 | 说明 |
|---|---|---|
| 第一幕交互 | `Scripts/第一幕/` | 翻书（`FlipBookControl`）、青砖烧制触发（`FiringBricksTrigger`）、木栏抓取吸附（`GrabWoodenFence` / `WoodenFenceControl`） |
| 切割 / 凿刻系统 | `Scripts/VR_02/` | 凿子刀具（`ChiselBlade`）、网格切割（`MeshCutter`）、可切割物体（`SlicableObject`） |
| 收藏系统 | `Scripts/VR_02/` | 物品拾取（`ItemCollectionPickup`）、收藏管理（`ItemCollectionManager`）、输入控制与显隐（`CollectionInputController` / `CollectedItemToggleService`）、SteamVR 调试视图 |
| 物品描述 | `Scripts/VR_02/` | 物品信息控制器与 UI 面板（`ItemInfoController` / `ItemInfoPanelView`） |
| 答题系统 | `Scripts/VR_02/` | 题目系统（`J_myQuestionSystem`）、单选交互（`ItemQuestionSelection`）、简答题（`MySimpleQuestion`） |
| 绘画笔 | `Scripts/VR_02/` | `MarkPen` 手绘标注 |
| VR 身体与工具挂载 | `Scripts/VR_02/` | 玩家身体跟随（`PlayerBodyFollow`）、工具腰挂（`ToolHolsterManager`） |
| 数字人动画 | `Scripts/人物/`、`Scripts/utils/AnimationParamChange/` | 人物 `Animator` 参数驱动、表情与动作切换（周小满、解放阿婆） |
| AI 对话 | `Scripts/Agent/` | Dify 对话请求（`DifyRequest`）、腾讯混元文本生成（`HunyuanGeneration`）、方舟文生图（`ArkImageGeneration`） |
| 对话系统 | `Scripts/utils/DialogueSystem/` | 多实例 UI 对话框架：触发器、数据加载、音频与语音片段映射，附完整中文使用手册 |
| 语音交互 | `Scripts/VoiceRecognition/` | 语音识别输入、录音与结果回调 |
| 启动与场景流程 | `Scripts/StartGame/`、`Scripts/utils/SceneManager/` | 开场按钮、异步场景加载、编辑器内快速切场景工具 |

## 目录说明

```
素材与源码/
├── Scripts/            # C# 脚本（60 个 .cs，含 .meta 与 5 份中文使用文档）
│   ├── 第一幕/         # 翻书、青砖烧制、木栏抓取
│   ├── VR_02/          # 第二幕 / VR 章节：切割、收藏、答题、描述、绘画、工具挂载
│   ├── 人物/           # 数字人动画控制
│   ├── Agent/          # Dify / 混元 / 方舟 AI 接口
│   ├── VoiceRecognition/
│   ├── StartGame/
│   └── utils/          # 对话系统、场景管理、音频加载、动画参数等
├── Scenes/             # 第一幕主场景（14.6 MB）
├── StreamingAssets/    # 运行时读取的对话配置 CSV
└── Resources/          # 美术素材（约 2.6 GB，未入库）
```

> **为什么没有 `Resources/`**：259 个 fbx 模型与贴图中单体最大 342 MB，超出 GitHub 单文件 100 MB 限制与仓库体积上限，故仅本地/网盘备份。

## 使用方法

1. 新建 Unity 工程（建议 Unity 2021 LTS 及以上，VR 章节需接入 SteamVR）。
2. 把本仓库的 `Scripts/`、`Scenes/`、`StreamingAssets/` 拷入工程的 `Assets/` 下。
3. 将本地备份的 `Resources/` 一并拷入 `Assets/`（脚本通过 `Resources.Load` 读取模型与音频）。
4. 打开 `Scenes/第一幕_镬耳屋2.unity` 运行。

## 配置密钥

`Scripts/Agent/DifyRequest.cs` 与 `Scripts/Agent/HunyuanGeneration.cs` 中的密钥已替换为占位符，运行前请填入自己的值（建议改为从配置文件读取，避免再次提交密钥）：

- `YOUR_DIFY_API_KEY` — Dify 应用 API Key
- `YOUR_HUNYUAN_API_KEY` — 腾讯混元 API Key

## 说明

本项目为课程/竞赛作品，美术资源版权归各自作者所有，仅作学习交流使用。
