using System;
using System.Collections.Generic;
using UnityEngine;

namespace DialogueSystem
{
    /// <summary>
    /// 对话选项数据
    /// </summary>
    [Serializable]
    public class DialogueOption
    {
        public string optionText;          // 选项文本
        public int affectionChange;        // 好感度变化
        public string nextDialogueId;      // 选择后的下一个对话ID
        public string condition;           // 触发条件（可选）

        public DialogueOption(string optionText, int affectionChange, string nextDialogueId, string condition = "")
        {
            this.optionText = optionText;
            this.affectionChange = affectionChange;
            this.nextDialogueId = nextDialogueId;
            this.condition = condition;
        }
    }

    /// <summary>
    /// 单条对话数据
    /// </summary>
    [Serializable]
    public class DialogueData
    {
        public string dialogueId;          // 对话ID（唯一标识）
        public string speaker;             // 说话者名称
        public string content;             // 对话内容
        public string voiceClipName;       // 配音文件名（不带扩展名）
        public string nextDialogueId;      // 默认下一个对话ID（无选项时）
        public int defaultAffectionChange; // 默认好感度变化
        public List<DialogueOption> options; // 选项列表
        
        [NonSerialized]
        public AudioClip voiceClip;        // 配音AudioClip（运行时加载）

        public DialogueData()
        {
            options = new List<DialogueOption>();
        }

        /// <summary>
        /// 是否有选项
        /// </summary>
        public bool HasOptions()
        {
            return options != null && options.Count > 0;
        }

        /// <summary>
        /// 获取可用的选项（根据条件过滤）
        /// </summary>
        public List<DialogueOption> GetAvailableOptions(GameDataManager gameData)
        {
            List<DialogueOption> availableOptions = new List<DialogueOption>();
            
            foreach (var option in options)
            {
                if (string.IsNullOrEmpty(option.condition))
                {
                    availableOptions.Add(option);
                }
                else if (CheckCondition(option.condition, gameData))
                {
                    availableOptions.Add(option);
                }
            }
            
            return availableOptions;
        }

        /// <summary>
        /// 检查条件是否满足
        /// </summary>
        private bool CheckCondition(string condition, GameDataManager gameData)
        {
            // 简单的条件检查示例
            // 格式：好感度>50 或者 affection>50
            if (condition.Contains("好感度>") || condition.Contains("affection>"))
            {
                string[] parts = condition.Split('>');
                if (parts.Length == 2 && int.TryParse(parts[1], out int threshold))
                {
                    return gameData.GetAffection(speaker) >= threshold;
                }
            }
            
            // 可以扩展更多条件类型
            return true;
        }
    }

    /// <summary>
    /// 角色好感度数据
    /// </summary>
    [Serializable]
    public class CharacterAffection
    {
        public string characterId;
        public string characterName;
        public int currentAffection;
        public int maxAffection;

        public CharacterAffection(string characterId, string characterName, int currentAffection, int maxAffection = 100)
        {
            this.characterId = characterId;
            this.characterName = characterName;
            this.currentAffection = currentAffection;
            this.maxAffection = maxAffection;
        }

        /// <summary>
        /// 增加好感度
        /// </summary>
        public void AddAffection(int amount)
        {
            currentAffection = Mathf.Clamp(currentAffection + amount, 0, maxAffection);
        }

        /// <summary>
        /// 获取好感度百分比
        /// </summary>
        public float GetAffectionPercentage()
        {
            return (float)currentAffection / maxAffection;
        }
    }

    /// <summary>
    /// 剧情记录
    /// </summary>
    [Serializable]
    public class PlotRecord
    {
        public string plotId;
        public bool isCompleted;
        public long timestamp;

        public PlotRecord(string plotId, bool isCompleted = false)
        {
            this.plotId = plotId;
            this.isCompleted = isCompleted;
            this.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }

    /// <summary>
    /// 剧情分支记录
    /// </summary>
    [Serializable]
    public class BranchRecord
    {
        public string branchId;
        public string selectedDialogueId;
        public long timestamp;

        public BranchRecord(string branchId, string selectedDialogueId)
        {
            this.branchId = branchId;
            this.selectedDialogueId = selectedDialogueId;
            this.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }
}