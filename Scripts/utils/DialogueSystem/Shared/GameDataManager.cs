using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DialogueSystem
{
    /// <summary>
    /// 游戏数据管理器 - 单例
    /// 管理好感度、剧情进度、分支记录等游戏状态
    /// </summary>
    public class GameDataManager : MonoBehaviour
    {
        public static GameDataManager Instance { get; private set; }

        [Header("数据保存")]
        [SerializeField] private string saveFileName = "GameData.json";
        [SerializeField] private bool autoSave = true;
        [SerializeField] private float autoSaveInterval = 30f;

        [Header("初始好感度配置")]
        [SerializeField] private List<CharacterAffection> initialAffections = new List<CharacterAffection>();

        // 角色好感度字典
        private Dictionary<string, CharacterAffection> characterAffections = new Dictionary<string, CharacterAffection>();

        // 剧情记录字典
        private Dictionary<string, PlotRecord> plotRecords = new Dictionary<string, PlotRecord>();

        // 分支记录列表
        private List<BranchRecord> branchRecords = new List<BranchRecord>();

        // 游戏变量（用于条件判断）
        private Dictionary<string, object> gameVariables = new Dictionary<string, object>();

        private float autoSaveTimer;

        #region 事件

        /// <summary>
        /// 好感度变化事件
        /// </summary>
        public event Action<string, int, int> OnAffectionChanged; // characterId, oldValue, newValue

        /// <summary>
        /// 剧情完成事件
        /// </summary>
        public event Action<string> OnPlotCompleted; // plotId

        /// <summary>
        /// 分支选择事件
        /// </summary>
        public event Action<string, string> OnBranchSelected; // branchId, selectedDialogueId

        #endregion

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeData();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            if (autoSave)
            {
                autoSaveTimer += Time.deltaTime;
                if (autoSaveTimer >= autoSaveInterval)
                {
                    SaveData();
                    autoSaveTimer = 0f;
                }
            }
        }

        /// <summary>
        /// 初始化游戏数据
        /// </summary>
        private void InitializeData()
        {
            // 初始化好感度
            characterAffections.Clear();
            foreach (var affection in initialAffections)
            {
                characterAffections[affection.characterId] = new CharacterAffection(
                    affection.characterId,
                    affection.characterName,
                    affection.currentAffection,
                    affection.maxAffection
                );
            }

            // 尝试加载保存的数据
            LoadData();
        }

        /// <summary>
        /// 获取角色好感度
        /// </summary>
        public int GetAffection(string characterId)
        {
            if (characterAffections.TryGetValue(characterId, out var affection))
            {
                return affection.currentAffection;
            }

            // 如果角色不存在，创建默认好感度
            characterAffections[characterId] = new CharacterAffection(characterId, characterId, 0, 100);
            return 0;
        }

        /// <summary>
        /// 设置角色好感度
        /// </summary>
        public void SetAffection(string characterId, int value)
        {
            if (!characterAffections.TryGetValue(characterId, out var affection))
            {
                affection = new CharacterAffection(characterId, characterId, value, 100);
                characterAffections[characterId] = affection;
                return;
            }

            int oldValue = affection.currentAffection;
            affection.currentAffection = Mathf.Clamp(value, 0, affection.maxAffection);
            OnAffectionChanged?.Invoke(characterId, oldValue, affection.currentAffection);

            if (autoSave)
            {
                SaveData();
            }
        }

        /// <summary>
        /// 增加角色好感度
        /// </summary>
        public void AddAffection(string characterId, int amount)
        {
            if (!characterAffections.TryGetValue(characterId, out var affection))
            {
                affection = new CharacterAffection(characterId, characterId, 0, 100);
                characterAffections[characterId] = affection;
            }

            int oldValue = affection.currentAffection;
            affection.AddAffection(amount);
            OnAffectionChanged?.Invoke(characterId, oldValue, affection.currentAffection);

            if (autoSave)
            {
                SaveData();
            }
        }

        /// <summary>
        /// 获取好感度数据
        /// </summary>
        public CharacterAffection GetCharacterAffection(string characterId)
        {
            if (characterAffections.TryGetValue(characterId, out var affection))
            {
                return affection;
            }
            return null;
        }

        /// <summary>
        /// 获取所有好感度数据
        /// </summary>
        public List<CharacterAffection> GetAllAffections()
        {
            return new List<CharacterAffection>(characterAffections.Values);
        }

        /// <summary>
        /// 检查剧情是否完成
        /// </summary>
        public bool IsPlotCompleted(string plotId)
        {
            if (plotRecords.TryGetValue(plotId, out var record))
            {
                return record.isCompleted;
            }
            return false;
        }

        /// <summary>
        /// 完成剧情
        /// </summary>
        public void CompletePlot(string plotId)
        {
            if (!plotRecords.ContainsKey(plotId))
            {
                plotRecords[plotId] = new PlotRecord(plotId, true);
                OnPlotCompleted?.Invoke(plotId);

                if (autoSave)
                {
                    SaveData();
                }
            }
        }

        /// <summary>
        /// 记录分支选择
        /// </summary>
        public void RecordBranch(string branchId, string selectedDialogueId)
        {
            branchRecords.Add(new BranchRecord(branchId, selectedDialogueId));
            OnBranchSelected?.Invoke(branchId, selectedDialogueId);

            if (autoSave)
            {
                SaveData();
            }
        }

        /// <summary>
        /// 获取分支选择
        /// </summary>
        public string GetBranchSelection(string branchId)
        {
            foreach (var record in branchRecords)
            {
                if (record.branchId == branchId)
                {
                    return record.selectedDialogueId;
                }
            }
            return null;
        }

        /// <summary>
        /// 设置游戏变量
        /// </summary>
        public void SetVariable(string key, object value)
        {
            if (gameVariables.ContainsKey(key))
            {
                gameVariables[key] = value;
            }
            else
            {
                gameVariables.Add(key, value);
            }
        }

        /// <summary>
        /// 获取游戏变量
        /// </summary>
        public T GetVariable<T>(string key, T defaultValue = default(T))
        {
            if (gameVariables.TryGetValue(key, out object value))
            {
                try
                {
                    return (T)Convert.ChangeType(value, typeof(T));
                }
                catch
                {
                    return defaultValue;
                }
            }
            return defaultValue;
        }

        /// <summary>
        /// 检查游戏变量是否存在
        /// </summary>
        public bool HasVariable(string key)
        {
            return gameVariables.ContainsKey(key);
        }

        /// <summary>
        /// 保存游戏数据
        /// </summary>
        public void SaveData()
        {
            try
            {
                GameSaveData saveData = new GameSaveData
                {
                    affections = new List<CharacterAffection>(characterAffections.Values),
                    plotRecords = new List<PlotRecord>(plotRecords.Values),
                    branchRecords = branchRecords,
                    gameVariables = gameVariables
                };

                string json = JsonUtility.ToJson(saveData, true);
                string path = Path.Combine(Application.persistentDataPath, saveFileName);
                File.WriteAllText(path, json);

                Debug.Log("游戏数据已保存: " + path);
            }
            catch (Exception e)
            {
                Debug.LogError("保存游戏数据失败: " + e.Message);
            }
        }

        /// <summary>
        /// 加载游戏数据
        /// </summary>
        public void LoadData()
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, saveFileName);
                
                if (!File.Exists(path))
                {
                    Debug.Log("未找到存档文件，使用初始数据");
                    return;
                }

                string json = File.ReadAllText(path);
                GameSaveData saveData = JsonUtility.FromJson<GameSaveData>(json);

                if (saveData != null)
                {
                    // 恢复好感度
                    characterAffections.Clear();
                    foreach (var affection in saveData.affections)
                    {
                        characterAffections[affection.characterId] = affection;
                    }

                    // 恢复剧情记录
                    plotRecords.Clear();
                    foreach (var record in saveData.plotRecords)
                    {
                        plotRecords[record.plotId] = record;
                    }

                    // 恢复分支记录
                    branchRecords = saveData.branchRecords ?? new List<BranchRecord>();

                    // 恢复游戏变量
                    gameVariables = saveData.gameVariables ?? new Dictionary<string, object>();

                    Debug.Log("游戏数据已加载");
                }
            }
            catch (Exception e)
            {
                Debug.LogError("加载游戏数据失败: " + e.Message);
            }
        }

        /// <summary>
        /// 删除存档
        /// </summary>
        public void DeleteSaveData()
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, saveFileName);
                
                if (File.Exists(path))
                {
                    File.Delete(path);
                    Debug.Log("存档已删除");
                }

                // 重置数据
                InitializeData();
            }
            catch (Exception e)
            {
                Debug.LogError("删除存档失败: " + e.Message);
            }
        }

        /// <summary>
        /// 重置所有游戏数据
        /// </summary>
        public void ResetAllData()
        {
            characterAffections.Clear();
            plotRecords.Clear();
            branchRecords.Clear();
            gameVariables.Clear();

            // 重新初始化
            InitializeData();

            Debug.Log("游戏数据已重置");
        }

        /// <summary>
        /// 导出数据（用于调试）
        /// </summary>
        public string ExportDataToString()
        {
            GameSaveData saveData = new GameSaveData
            {
                affections = new List<CharacterAffection>(characterAffections.Values),
                plotRecords = new List<PlotRecord>(plotRecords.Values),
                branchRecords = branchRecords,
                gameVariables = gameVariables
            };

            return JsonUtility.ToJson(saveData, true);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && autoSave)
            {
                SaveData();
            }
        }

        private void OnApplicationQuit()
        {
            if (autoSave)
            {
                SaveData();
            }
        }
    }

    /// <summary>
    /// 游戏存档数据结构
    /// </summary>
    [Serializable]
    public class GameSaveData
    {
        public List<CharacterAffection> affections;
        public List<PlotRecord> plotRecords;
        public List<BranchRecord> branchRecords;
        
        // 游戏变量需要特殊处理（字典不能直接序列化）
        [SerializeField] private List<VariableData> variableList;

        [NonSerialized]
        public Dictionary<string, object> gameVariables;

        public List<VariableData> VariableList
        {
            get => variableList;
            set
            {
                variableList = value;
                gameVariables = new Dictionary<string, object>();
                if (variableList != null)
                {
                    foreach (var var in variableList)
                    {
                        gameVariables[var.key] = var.value;
                    }
                }
            }
        }
    }

    /// <summary>
    /// 变量数据（用于序列化）
    /// </summary>
    [Serializable]
    public class VariableData
    {
        public string key;
        public string value; // 使用字符串存储所有类型的值

        public VariableData(string key, object value)
        {
            this.key = key;
            this.value = value?.ToString() ?? "";
        }
    }
}