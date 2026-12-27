# 对话系统 - 旧版Text组件使用说明

## 📋 更新说明

对话系统已从 **TextMeshPro** 迁移到 **旧版Unity UI Text组件**，以解决中文字体显示不全的问题。

---

## ✅ 已完成的修改

### 1. DialogueUI.cs 修改

- 移除了 `using TMPro;` 引用
- 将所有 `TextMeshProUGUI` 替换为 `UnityEngine.UI.Text`
- 修改了字体资源类型：
  - 从 `TMP_FontAsset` 改为 `Font`
- 更新了字体加载逻辑，支持旧的TTF字体文件

### 2. 受影响的UI组件

以下组件已改为使用旧版Text：
- `speakerNameText` - 说话者名称文本
- `dialogueText` - 对话内容文本
- `affectionText` - 好感度文本
- 选项按钮的文本组件

---

## 🚀 使用步骤

### 第一步：准备中文字体文件

1. 将中文字体TTF文件放入以下目录之一：
   - `Assets/Resources/Fonts/汉仪尚巍手书W.ttf`
   - `Assets/Resources/Fonts/HPSIMPLIFIEDHANS-REGULAR.ttf`
   - `Assets/Resources/Fonts/HPSIMPLIFIEDHANS-LIGHT.ttf`

2. 或者使用你自己的中文字体文件

### 第二步：配置Unity场景中的UI

1. 打开你的对话场景
2. 找到挂载了 `DialogueUI` 组件的GameObject
3. 在Scene视图中定位对话面板

### 第三步：修改UI组件类型

**重要：** 你需要将场景中的TextMeshPro组件替换为旧版Text组件

#### 对话文本组件：
1. 选中对话文本对象
2. 如果是TextMeshPro组件，右键点击 → UI → Text
3. 删除旧的TextMeshPro组件
4. 设置新Text组件：
   - Font: 选择中文字体（如"汉仪尚巍手书W"）
   - Font Size: 根据需要调整（建议18-24）
   - Alignment: 居中或左对齐
   - Color: 白色或你喜欢的颜色

#### 说话者名称组件：
1. 选中说话者名称对象
2. 按上述步骤替换为Text组件
3. 设置字体和样式

#### 好感度文本组件：
1. 选中好感度文本对象
2. 替换为Text组件
3. 设置字体

#### 选项按钮预制体：
1. 找到选项按钮预制体（`Resources/Prefabs/OptionsButton.prefab`）
2. 选中按钮对象
3. 找到子对象中的Text组件
4. 如果是TextMeshPro，删除并添加旧版Text组件
5. 设置中文字体

### 第四步：重新绑定UI引用

1. 选中挂载了 `DialogueUI` 组件的GameObject
2. 在Inspector中，重新拖拽绑定：
   - `Speaker Name Text` - 说话者名称Text组件
   - `Dialogue Text` - 对话内容Text组件
   - `Affection Text` - 好感度Text组件

### 第五步：配置字体资源（可选）

在DialogueUI组件的Inspector中：
- `Dialogue Font`: 指定对话文本使用的字体
- `Option Font`: 指定选项按钮使用的字体
- `Speaker Name Font`: 指定说话者名称使用的字体

**提示：** 如果留空，系统会自动从Resources/Fonts/目录加载中文字体

---

## 🔧 字体自动加载优先级

系统会按以下顺序尝试加载字体：

1. 用户在Inspector中手动指定的字体
2. `Resources/Fonts/汉仪尚巍手书W`
3. `Resources/Fonts/HPSIMPLIFIEDHANS-REGULAR`
4. `Resources/Fonts/HPSIMPLIFIEDHANS-LIGHT`

---

## 📝 代码变化对比

### 修改前（TextMeshPro）：
```csharp
using TMPro;

[SerializeField] private TextMeshProUGUI speakerNameText;
[SerializeField] private TextMeshProUGUI dialogueText;
[SerializeField] private TMP_FontAsset dialogueFont;

dialogueText.font = dialogueFont;  // TMP_FontAsset
```

### 修改后（旧版Text）：
```csharp
using UnityEngine.UI;

[SerializeField] private Text speakerNameText;
[SerializeField] private Text dialogueText;
[SerializeField] private Font dialogueFont;

dialogueText.font = dialogueFont;  // Font
```

---

## ⚠️ 注意事项

### 1. 重新创建UI组件

如果场景中使用的是TextMeshPro组件，**必须**替换为旧版Text组件，否则会出现以下错误：
```
MissingReferenceException: The object of type 'TextMeshProUGUI' has been destroyed
```

### 2. 字体文件格式

- 旧版Text使用 `.ttf` 或 `.otf` 格式的字体文件
- TextMeshPro使用 `.asset` 格式的字体资源
- 确保你的字体文件是正确的格式

### 3. 文本渲染差异

旧版Text和TextMeshPro在文本渲染上有些差异：
- 旧版Text不支持富文本的所有标签（但支持基本的`<b>`、`<i>`、`<color>`）
- 字体渲染质量可能不如TextMeshPro
- 如果需要更好的效果，可以使用TextMeshPro，但需要正确配置中文字体资源

### 4. 预制体更新

如果你使用了选项按钮预制体，需要：
1. 打开预制体编辑模式
2. 将TextMeshPro组件替换为Text组件
3. 保存预制体

---

## 🐛 常见问题

### Q: 字体还是显示不全？

**A:** 请检查：
1. 确认UI组件使用的是旧版Text而不是TextMeshPro
2. 确认字体文件已正确导入到Resources/Fonts/目录
3. 在Inspector中手动指定字体资源
4. 尝试不同的中文字体文件

### Q: 运行时报错找不到TextMeshProUGUI？

**A:** 这是正常的，因为我们已经移除了对TextMeshPro的引用。请：
1. 检查场景中的UI组件是否已替换为旧版Text
2. 确保预制体中的组件也已更新

### Q: 如何确认UI组件类型？

**A:** 
1. 在Scene视图中选中GameObject
2. 在Inspector中查看组件列表
3. 应该看到 `Text` 组件，而不是 `TextMeshPro - Text (UI)`

### Q: 可以同时使用TextMeshPro和旧版Text吗？

**A:** 可以，但对话系统统一使用旧版Text组件。其他UI可以继续使用TextMeshPro。

---

## 📦 相关文件

- `DialogueUI.cs` - 对话UI控制器（已修改）
- `DialogueManager.cs` - 对话管理器（无需修改）
- `DialogueConfigLoader.cs` - 配置加载器（无需修改）
- `FIX_README.md` - 字体和配音修复说明

---

## 🔄 回退到TextMeshPro

如果需要回退到TextMeshPro版本：

1. 使用版本控制系统回退代码
2. 将所有 `UnityEngine.UI.Text` 改回 `TextMeshProUGUI`
3. 将 `Font` 改回 `TMP_FontAsset`
4. 在场景中将Text组件替换为TextMeshPro组件
5. 确保正确配置TextMeshPro的中文字体资源

---

**最后更新：** 2026-02-07
**版本：** 2.0 (旧版Text组件版)