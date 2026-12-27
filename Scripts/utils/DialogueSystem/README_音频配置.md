# 对话音频配置使用说明

## ✨ 新功能

已将对话音频加载方式改造为 **从界面加载AudioClip，自动将AudioClip名称作为VoiceName**。

---

## 🚀 快速开始

### 方法一：批量添加（推荐）

1. **在Project窗口选中多个AudioClip文件**

2. **打开配置助手**
   - 菜单栏：`Dialogue System > 音频映射配置助手`

3. **点击"从Project选中项添加音频"**
   - VoiceName会自动设置为AudioClip的名称
   - 无需手动填写！

### 方法二：拖拽配置

1. **在场景中找到挂载了 `DialogueConfigLoader` 的GameObject**

2. **在Inspector面板中配置：**
   - ✅ 确保 `Use Resources Loading` 为 `false`
   - ✅ 展开 `Voice Clip Mappings` 数组
   - ✅ 增加数组大小

3. **拖入AudioClip**
   - 从Project窗口拖入AudioClip
   - VoiceName会**自动设置为AudioClip的名称** ✨

---

## 📋 配置示例

### CSV配置文件
```csv
对话ID,说话者,对话内容,配音文件,下个对话ID,好感度变化,选项
001,店主,欢迎光临！,shopkeeper_001,002,0,
002,店主,今天商品不错哦,shopkeeper_002,003,0,
```

### Inspector配置

**Voice Clip Mappings:**
| Voice Clip | Voice Name (自动生成) |
|-----------|---------------------|
| [shopkeeper_001.mp3] | shopkeeper_001 |
| [shopkeeper_002.mp3] | shopkeeper_002 |

---

## ✨ 核心功能

### 1. **自动设置VoiceName**
- 拖入AudioClip时，VoiceName自动设置为AudioClip的名称
- 无需手动填写，避免拼写错误

### 2. **批量添加**
- 在Project窗口选中多个AudioClip
- 一键添加到映射列表
- VoiceName自动设置

### 3. **可视化界面**
- 直接看到所有音频映射
- 清晰显示VoiceName和对应的AudioClip
- 支持删除单个映射

---

## 🎯 使用步骤

### 步骤1：准备AudioClip
- 确保AudioClip文件名与CSV中的配音文件名一致
- 例如：CSV中是 `shopkeeper_001`，AudioClip文件名也应该是 `shopkeeper_001`

### 步骤2：选择配置方式
- **批量添加**：选中多个AudioClip → 点击"从Project选中项添加音频"
- **拖拽添加**：手动拖入AudioClip → VoiceName自动设置

### 步骤3：验证配置
- 检查CSV中的配音文件名与AudioClip名称是否一致
- 大小写必须完全匹配

---

## 📌 重要说明

### ✅ 优势
- **自动匹配**：VoiceName自动从AudioClip名称获取
- **批量操作**：一次添加多个音频
- **避免错误**：无需手动输入，减少拼写错误
- **可视化**：清晰看到所有映射关系

### ⚠️ 注意事项
1. **AudioClip名称必须与CSV中的配音文件名完全一致**
2. **大小写敏感**：`shopkeeper_001` 和 `Shopkeeper_001` 是不同的
3. **不含扩展名**：CSV中的文件名不要包含 `.mp3`、`.wav` 等扩展名

### 🔧 配置助手功能

| 功能 | 说明 |
|-----|------|
| 从Project选中项添加音频 | 批量添加选中的AudioClip |
| 自动扫描Resources中的音频 | 扫描Resources文件夹下的所有音频 |
| 创建示例映射 | 创建空映射模板 |
| 清空所有映射 | 清除所有配置 |

---

## 🛠️ 故障排除

### 问题1：音频播放失败

**检查清单：**
- [ ] CSV中的配音文件名是否与AudioClip名称一致？
- [ ] 大小写是否完全匹配？
- [ ] `Use Resources Loading` 是否为 `false`？
- [ ] Voice Clip是否已正确拖入？

### 问题2：VoiceName没有自动设置

**解决方法：**
1. 确保拖入的是AudioClip类型
2. 检查AudioClip文件名是否合法
3. 重新拖入AudioClip

### 问题3：找不到音频

**解决方法：**
1. 打开音频映射配置助手
2. 点击"从Project选中项添加音频"
3. 检查Console中的日志输出

---

## 💡 最佳实践

### 命名规范
建议使用一致的命名规范：
```
角色名_序号.扩展名
示例：
- shopkeeper_001.mp3
- shopkeeper_002.mp3
- npc_001.wav
- npc_002.wav
```

### 工作流程
1. **准备音频**：按照命名规范重命名AudioClip
2. **批量添加**：选中所有AudioClip → 一键添加
3. **验证**：检查CSV文件名与AudioClip名称是否一致
4. **测试**：运行游戏测试音频播放

---

## 🔍 技术细节

### 自动设置VoiceName原理
```csharp
// 当拖入AudioClip时
if (newClip != null)
{
    // 自动设置VoiceName为AudioClip的名称
    voiceNameProp.stringValue = newClip.name;
}
```

### 加载逻辑
```csharp
private AudioClip LoadVoiceClip(string voiceClipName)
{
    // 1. 从界面配置查找
    foreach (var mapping in voiceClipMappings)
    {
        if (mapping.voiceName == voiceClipName)
            return mapping.voiceClip;
    }

    // 2. 备用：Resources加载
    if (useResourcesLoading)
    {
        return Resources.Load<AudioClip>(path);
    }

    return null;
}
```

---

## 📝 更新日志

**2024-03-25**
- ✅ 新增自动设置VoiceName功能
- ✅ 新增批量添加AudioClip功能
- ✅ 优化配置助手界面
- ✅ 简化配置流程