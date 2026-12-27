# 岭南文化 AR 数字导览 · 第一幕「镬耳屋」

基于 Unity 的 AR 互动叙事导览：以岭南传统建筑「镬耳屋」为场景，玩家通过翻书、烧制青砖、抓取木栏等交互推进剧情，NPC（周小满、解放阿婆）以数字人形式出场并与玩家对话，对话内容由 AI 实时生成。

## 功能模块

| 模块 | 目录 | 说明 |
|---|---|---|
| 第一幕交互 | `Scripts/第一幕/` | 翻书（`FlipBookControl`）、青砖烧制触发（`FiringBricksTrigger`）、木栏抓取吸附（`GrabWoodenFence` / `WoodenFenceControl`） |
| 数字人动画 | `Scripts/人物/`、`Scripts/utils/AnimationParamChange/` | 人物 `Animator` 参数驱动、表情与动作切换（周小满、解放阿婆） |
| AI 对话 | `Scripts/Agent/` | Dify 对话请求（`DifyRequest`）、腾讯混元文本生成（`HunyuanGeneration`）、方舟文本转图像（`ArkImageGeneration`） |
| 对话系统 | `Scripts/utils/DialogueSystem/` | 多实例 UI 对话框架：触发器、数据加载、音频与语音片段映射，附完整中文使用手册 |
| 语音交互 | `Scripts/VoiceRecognition/` | 语音识别输入、录音与结果回调 |
| 启动与流程 | `Scripts/StartGame/` | 开场按钮、场景流程控制 |
| 场景 | `Scenes/第一幕_镬耳屋2.unity` | 主场景（约 14.6 MB） |
| 对话配置 | `StreamingAssets/DialogueConfig_第一幕.csv` | 剧情文本与音频映射表，运行时读取 |

## 目录说明

```
素材与源码/
├── Scripts/            # C# 脚本（60 个 .cs，含 .meta 与使用文档）
├── Scenes/             # Unity 场景文件
├── StreamingAssets/    # 运行时读取的对话配置 CSV
└── Resources/          # 美术素材：fbx 模型、贴图、音频（约 2.6 GB，未入库）
```

> **为什么没有 `Resources/`**：其中含 259 个 fbx 模型与贴图（单体最大 342 MB），超出 GitHub 单文件 100 MB 与仓库体积限制，故仅在本地/网盘备份。仓库只收录代码、场景与配置。

## 使用方法

1. 新建 Unity 工程（建议 Unity 2021 LTS 及以上，URP 渲染管线）。
2. 把本仓库的 `Scripts/`、`Scenes/`、`StreamingAssets/` 拷入工程的 `Assets/` 下。
3. 将本地备份的 `Resources/` 一并拷入 `Assets/`（脚本通过 `Resources.Load` 读取模型与音频）。
4. 打开 `Scenes/第一幕_镬耳屋2.unity` 运行。

## 配置密钥

`Scripts/Agent/DifyRequest.cs` 与 `Scripts/Agent/HunyuanGeneration.cs` 中的密钥已替换为占位符，运行前请填入自己的值（或改为从配置文件读取，避免再次提交密钥）：

- `YOUR_DIFY_API_KEY` — Dify 应用 API Key
- `YOUR_HUNYUAN_API_KEY` — 腾讯混元 API Key

## 说明

本项目为课程/竞赛作品，美术资源版权归各自作者所有，仅作学习交流使用。
