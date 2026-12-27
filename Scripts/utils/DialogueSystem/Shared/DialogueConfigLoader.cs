using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace DialogueSystem
{
    /// <summary>
    /// 音频映射配置
    /// </summary>
    [Serializable]
    public class VoiceClipMapping
    {
        public string voiceName;      // 配音名称（与CSV中的voiceClipName对应）
        public AudioClip voiceClip;    // 配音AudioClip

        // 无参构造函数（序列化需要）
        public VoiceClipMapping() { }

        public VoiceClipMapping(string voiceName, AudioClip voiceClip)
        {
            this.voiceName = voiceName;
            this.voiceClip = voiceClip;
        }
    }

    /// <summary>
    /// Excel配置加载器
    /// 注意：需要安装NPOI库来读取Excel文件
    /// 通过Unity Package Manager安装：https://github.com/nissl-lab/npoi-for-unity
    /// </summary>
    public class DialogueConfigLoader : MonoBehaviour
    {
        [Header("配置路径")]
        [SerializeField] private string excelFilePath = "DialogueConfig.csv";

        [Header("音频配置")]
        [SerializeField] private VoiceClipMapping[] voiceClipMappings;
        [SerializeField] private bool useResourcesLoading = false; // 是否使用Resources加载（备用）
        [SerializeField] private string voiceClipPath = "Audio/Videos/Voices"; // Resources加载路径

        [Header("调试选项")]
        [SerializeField] private bool loadOnAwake;
        [SerializeField] private bool debugLog = true;

        private void Awake()
        {
            if (loadOnAwake)
            {
                LoadAllData();
            }
        }

        /// <summary>
        /// 加载所有对话数据
        /// </summary>
        public Dictionary<string, DialogueData> LoadAllData()
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, excelFilePath);
            
            if (!File.Exists(fullPath))
            {
                Debug.LogError($"Excel配置文件不存在: {fullPath}");
                return new Dictionary<string, DialogueData>();
            }

            try
            {
                var dialogues = LoadDialoguesFromExcel(fullPath);
                if (debugLog)
                {
                    Debug.Log($"成功加载 {dialogues.Count} 条对话配置");
                }
                return dialogues;
            }
            catch (Exception e)
            {
                Debug.LogError($"加载Excel配置失败: {e.Message}");
                return new Dictionary<string, DialogueData>();
            }
        }

        /// <summary>
        /// 从Excel加载对话数据
        /// </summary>
        private Dictionary<string, DialogueData> LoadDialoguesFromExcel(string filePath)
        {
            Dictionary<string, DialogueData> dialogues = new Dictionary<string, DialogueData>();

            // 尝试使用NPOI读取Excel
            try
            {
                // 检查NPOI是否可用
                Assembly npoiAssembly = null;
                try
                {
                    npoiAssembly = Assembly.Load("NPOI");
                }
                catch
                {
                    // NPOI未安装
                }

                if (npoiAssembly == null)
                {
                    Debug.LogWarning("未找到NPOI库，使用CSV格式作为替代方案");
                    return LoadFromCsv(filePath.Replace(".xlsx", ".csv"));
                }

                // 使用NPOI读取Excel
                Type workbookFactoryType = npoiAssembly.GetType("NPOI.SS.UserModel.WorkbookFactory");
                if (workbookFactoryType == null)
                {
                    return LoadFromCsv(filePath.Replace(".xlsx", ".csv"));
                }

                MethodInfo createMethod = workbookFactoryType.GetMethod("Create", new[] { typeof(string) });
                if (createMethod == null)
                {
                    return LoadFromCsv(filePath.Replace(".xlsx", ".csv"));
                }

                object workbook = createMethod.Invoke(null, new object[] { filePath });
                if (workbook == null)
                {
                    return LoadFromCsv(filePath.Replace(".xlsx", ".csv"));
                }

                MethodInfo getSheetMethod = workbook.GetType().GetMethod("GetSheetAt");
                object sheet = getSheetMethod.Invoke(workbook, new object[] { 0 });

                PropertyInfo lastRowNumProperty = sheet.GetType().GetProperty("LastRowNum");
                int rowCount = (int)lastRowNumProperty.GetValue(sheet);

                // 从第2行开始读取（第1行是标题）
                for (int i = 1; i <= rowCount; i++)
                {
                    MethodInfo getRowMethod = sheet.GetType().GetMethod("GetRow");
                    object row = getRowMethod.Invoke(sheet, new object[] { i });
                    if (row == null) continue;

                    DialogueData dialogue = ParseRow(row, i);
                    if (dialogue != null && !string.IsNullOrEmpty(dialogue.dialogueId))
                    {
                        dialogues[dialogue.dialogueId] = dialogue;
                    }
                }

                MethodInfo closeMethod = workbook.GetType().GetMethod("Close");
                closeMethod.Invoke(workbook, null);
            }
            catch (Exception e)
            {
                Debug.LogError($"使用NPOI读取Excel失败: {e.Message}，尝试使用CSV格式");
                return LoadFromCsv(filePath.Replace(".xlsx", ".csv"));
            }

            return dialogues;
        }

        /// <summary>
        /// 解析Excel行数据
        /// </summary>
        private DialogueData ParseRow(object row, int rowIndex)
        {
            try
            {
                DialogueData dialogue = new DialogueData();
                
                // 按列顺序读取数据
                dialogue.dialogueId = GetCellValue(row, 0);
                dialogue.speaker = GetCellValue(row, 1);
                dialogue.content = GetCellValue(row, 2);
                dialogue.voiceClipName = GetCellValue(row, 3);
                dialogue.nextDialogueId = GetCellValue(row, 4);
                
                string affectionStr = GetCellValue(row, 5);
                dialogue.defaultAffectionChange = string.IsNullOrEmpty(affectionStr) ? 0 : int.Parse(affectionStr);
                
                // 解析选项
                string optionsStr = GetCellValue(row, 6);
                if (!string.IsNullOrEmpty(optionsStr))
                {
                    dialogue.options = ParseOptions(optionsStr);
                }

                // 加载配音
                if (!string.IsNullOrEmpty(dialogue.voiceClipName))
                {
                    dialogue.voiceClip = LoadVoiceClip(dialogue.voiceClipName);
                }

                return dialogue;
            }
            catch (Exception e)
            {
                Debug.LogError($"解析第{rowIndex}行数据失败: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 获取单元格值
        /// </summary>
        private string GetCellValue(object row, int columnIndex)
        {
            try
            {
                MethodInfo getCellMethod = row.GetType().GetMethod("GetCell");
                object cell = getCellMethod.Invoke(row, new object[] { columnIndex });
                if (cell == null) return "";

                Type cellType = cell.GetType();
                PropertyInfo stringCellValueProperty = cellType.GetProperty("StringCellValue");
                object stringCellValue = stringCellValueProperty.GetValue(cell);
                return stringCellValue?.ToString() ?? "";
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
        /// 解析选项字符串
        /// 格式：选项文本|好感度变化|下个对话ID||选项文本|好感度变化|下个对话ID
        /// </summary>
        private List<DialogueOption> ParseOptions(string optionsStr)
        {
            List<DialogueOption> options = new List<DialogueOption>();
            
            string[] optionArray = optionsStr.Split(new[] { "||" }, StringSplitOptions.RemoveEmptyEntries);
            
            foreach (string optionStr in optionArray)
            {
                string[] parts = optionStr.Split('|');
                
                if (parts.Length >= 3)
                {
                    string optionText = parts[0].Trim();
                    int affectionChange = int.Parse(parts[1].Trim());
                    string nextDialogueId = parts[2].Trim();
                    string condition = parts.Length > 3 ? parts[3].Trim() : "";
                    
                    options.Add(new DialogueOption(optionText, affectionChange, nextDialogueId, condition));
                }
            }
            
            return options;
        }

        /// <summary>
        /// 从CSV文件加载（备用方案）
        /// </summary>
        private Dictionary<string, DialogueData> LoadFromCsv(string csvPath)
        {
            Dictionary<string, DialogueData> dialogues = new Dictionary<string, DialogueData>();

            if (!File.Exists(csvPath))
            {
                Debug.LogError($"CSV文件不存在: {csvPath}");
                return dialogues;
            }

            string[] lines = File.ReadAllLines(csvPath, System.Text.Encoding.UTF8);
            
            if (debugLog) Debug.Log($"开始解析CSV文件: {csvPath}, 共{lines.Length}行");

            // 从第2行开始读取（第1行是标题）
            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;

                try
                {
                    string[] parts = ParseCsvLine(lines[i]);
                    if (parts.Length < 5) continue;

                    DialogueData dialogue = new DialogueData();
                    dialogue.dialogueId = parts[0].Trim();
                    dialogue.speaker = parts[1].Trim();
                    dialogue.content = parts[2].Trim();
                    dialogue.voiceClipName = parts[3].Trim();
                    dialogue.nextDialogueId = parts[4].Trim();
                    dialogue.defaultAffectionChange = parts.Length > 5 ? int.Parse(parts[5].Trim()) : 0;

                    if (parts.Length > 6 && !string.IsNullOrEmpty(parts[6]))
                    {
                        dialogue.options = ParseOptions(parts[6]);
                    }

                    if (!string.IsNullOrEmpty(dialogue.voiceClipName))
                    {
                        dialogue.voiceClip = LoadVoiceClip(dialogue.voiceClipName);
                    }

                    dialogues[dialogue.dialogueId] = dialogue;

                    if (debugLog)
                    {
                        Debug.Log($"成功加载对话: ID={dialogue.dialogueId}, 说话者={dialogue.speaker}, 内容={dialogue.content}, 选项数量={dialogue.options?.Count ?? 0}");
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"解析CSV第{i}行失败: {e.Message}\n行内容: {lines[i]}");
                }
            }

            if (debugLog) Debug.Log($"CSV解析完成，共加载{dialogues.Count}条对话");

            return dialogues;
        }

        /// <summary>
        /// 解析CSV行，处理可能包含逗号的内容
        /// </summary>
        private string[] ParseCsvLine(string line)
        {
            List<string> result = new List<string>();
            string currentField = "";
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(currentField);
                    currentField = "";
                }
                else
                {
                    currentField += c;
                }
            }

            result.Add(currentField);
            return result.ToArray();
        }

        /// <summary>
        /// 加载角色好感度配置
        /// </summary>
        public Dictionary<string, CharacterAffection> LoadCharacterAffection()
        {
            Dictionary<string, CharacterAffection> affections = new Dictionary<string, CharacterAffection>();
            
            // 这里可以从Excel的第二个Sheet读取
            // 或者从另一个文件读取
            
            return affections;
        }

        /// <summary>
        /// 重新加载配置
        /// </summary>
        public void ReloadConfig()
        {
            LoadAllData();
        }

        /// <summary>
        /// 加载配音音频 - 优先从界面配置获取
        /// </summary>
        private AudioClip LoadVoiceClip(string voiceClipName)
        {
            // 优先从界面配置的AudioClip中查找
            if (!useResourcesLoading && voiceClipMappings != null && voiceClipMappings.Length > 0)
            {
                foreach (var mapping in voiceClipMappings)
                {
                    if (mapping != null && mapping.voiceClip != null &&
                        mapping.voiceName == voiceClipName)
                    {
                        if (debugLog) Debug.Log($"[DialogueConfigLoader] 从界面配置加载配音: {voiceClipName}");
                        return mapping.voiceClip;
                    }
                }

                // 尝试去除扩展名匹配
                string nameWithoutExt = System.IO.Path.GetFileNameWithoutExtension(voiceClipName);
                foreach (var mapping in voiceClipMappings)
                {
                    if (mapping != null && mapping.voiceClip != null &&
                        mapping.voiceName == nameWithoutExt)
                    {
                        if (debugLog) Debug.Log($"[DialogueConfigLoader] 从界面配置加载配音(去除扩展名): {nameWithoutExt}");
                        return mapping.voiceClip;
                    }
                }
            }

            // 如果启用了Resources加载或界面配置未找到，则尝试从Resources加载
            if (useResourcesLoading)
            {
                AudioClip clip = Resources.Load<AudioClip>($"{voiceClipPath}/{voiceClipName}");
                if (clip != null)
                {
                    if (debugLog) Debug.Log($"[DialogueConfigLoader] 从Resources路径加载配音: {voiceClipPath}/{voiceClipName}");
                    return clip;
                }

                // 尝试不带扩展名的路径
                string nameWithoutExt = System.IO.Path.GetFileNameWithoutExtension(voiceClipName);
                clip = Resources.Load<AudioClip>($"{voiceClipPath}/{nameWithoutExt}");
                if (clip != null)
                {
                    if (debugLog) Debug.Log($"[DialogueConfigLoader] 从Resources路径加载配音(去除扩展名): {voiceClipPath}/{nameWithoutExt}");
                    return clip;
                }
            }

            if (debugLog)
            {
                string mode = useResourcesLoading ? "Resources加载模式" : "界面配置模式";
                Debug.LogWarning($"[DialogueConfigLoader] 未找到配音文件: {voiceClipName} [{mode}]");
            }

            return null;
        }

        /// <summary>
        /// 在编辑器中创建示例CSV文件
        /// </summary>
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Dialogue System/Create Example Csv")]
        public static void CreateExampleCsv()
        {
            string csvContent = "对话ID,说话者,对话内容,配音文件,下个对话ID,好感度变化,选项\n" +
                "001,店主,欢迎光临！有什么我可以帮您的吗？,shopkeeper_001,002,0,\n" +
                "002,店主,今天的商品都很不错哦。,shopkeeper_002,003,0,我想买些药水|5|004|好感度>30||随便看看|0|005\n" +
                "003,店主,您需要什么帮助吗？,shopkeeper_003,,0,\n" +
                "004,店主,好的，这是您要的药水。,shopkeeper_004,006,0,\n" +
                "005,店主,好的，有需要随时叫我。,shopkeeper_005,006,-2,\n" +
                "006,店主,期待下次光临！,shopkeeper_006,,0,\n";

            string path = Path.Combine(Application.streamingAssetsPath, "DialogueConfig.csv");
            
            if (!Directory.Exists(Application.streamingAssetsPath))
            {
                Directory.CreateDirectory(Application.streamingAssetsPath);
            }

            File.WriteAllText(path, csvContent, System.Text.Encoding.UTF8);
            UnityEditor.AssetDatabase.Refresh();
            Debug.Log($"示例CSV文件已创建: {path}");
        }
#endif
    }
}