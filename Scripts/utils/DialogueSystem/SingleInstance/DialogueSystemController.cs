using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace DialogueSystem
{
    /// <summary>
    /// 对话系统统一控制器 - 单例
    /// 统一管理整个对话系统的所有组件，提供简化的API接口
    /// </summary>
    public class DialogueSystemController : MonoBehaviour
    {
        public static DialogueSystemController Instance { get; private set; }

        [Header("系统组件")]
        [Tooltip("获取对话管理器")]
        [SerializeField] private DialogueManager dialogueManager;
        [Tooltip("对话UI")]
        [SerializeField] private DialogueUI dialogueUI;
        [Tooltip("数据管理器")]
        [SerializeField] private GameDataManager gameDataManager;
        [Tooltip("对话配置加载器")]
        [SerializeField] private DialogueConfigLoader configLoader;

        [Header("系统配置")]
        [Tooltip("是否在 Awake 中初始化")]
        [SerializeField] private bool initializeOnAwake = true;
        [Tooltip("是否为调试模式")]
        [SerializeField] private bool debugMode = false;

        [Header("默认设置")]
        [Tooltip("对话速度")]
        [SerializeField] private float defaultTypingSpeed = 0.05f;
        [Tooltip("是否自动播放语音")]
        [SerializeField] private bool defaultAutoPlayVoice = true;
        [Tooltip("语音音量")]
        [SerializeField] private float defaultVoiceVolume = 1f;

        // 事件系统
        [Header("事件")]
        public UnityEvent<string> OnDialogueStart;           // 对话开始 (dialogueId)
        public UnityEvent<string> OnDialogueUpdate;          // 对话更新 (dialogueId)
        public UnityEvent<string> OnDialogueEnd;             // 对话结束 (dialogueId)
        public UnityEvent OnDialogueComplete;                 // 对话全部完成
        public UnityEvent<int> OnOptionSelected;             // 选项选择 (optionIndex)
        public UnityEvent<string, int, int> OnAffectionChanged; // 好感度变化 (characterId, oldValue, newValue)

        // 系统状态
        private bool isInitialized = false;
        private bool isSystemReady = false;

        #region 生命周期

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);

                if (initializeOnAwake)
                {
                    Initialize();
                }
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            // 订阅内部组件事件
            SubscribeToEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        #endregion

        #region 初始化

        /// <summary>
        /// 初始化对话系统
        /// </summary>
        public void Initialize()
        {
            if (isInitialized)
            {
                if (debugMode) Debug.Log("对话系统已初始化，跳过重复初始化");
                return;
            }

            if (debugMode) Debug.Log("开始初始化对话系统...");

            // 自动查找组件
            AutoFindComponents();

            // 初始化各组件
            InitializeComponents();

            // 应用默认设置
            ApplyDefaultSettings();

            isInitialized = true;
            isSystemReady = true;

            if (debugMode) Debug.Log("对话系统初始化完成！");
        }

        /// <summary>
        /// 自动查找组件
        /// </summary>
        private void AutoFindComponents()
        {
            if (dialogueManager == null)
            {
                dialogueManager = FindObjectOfType<DialogueManager>();
                if (dialogueManager == null && debugMode)
                    Debug.LogWarning("未找到 DialogueManager，请手动添加");
            }

            if (dialogueUI == null)
            {
                dialogueUI = FindObjectOfType<DialogueUI>();
                if (dialogueUI == null && debugMode)
                    Debug.LogWarning("未找到 DialogueUI，请手动添加");
            }

            if (gameDataManager == null)
            {
                gameDataManager = FindObjectOfType<GameDataManager>();
                if (gameDataManager == null && debugMode)
                    Debug.LogWarning("未找到 GameDataManager，请手动添加");
            }

            if (configLoader == null)
            {
                configLoader = FindObjectOfType<DialogueConfigLoader>();
                if (configLoader == null && debugMode)
                    Debug.LogWarning("未找到 DialogueConfigLoader，请手动添加");
            }
        }

        /// <summary>
        /// 初始化各组件
        /// </summary>
        private void InitializeComponents()
        {
            // 加载对话配置
            if (configLoader != null)
            {
                configLoader.LoadAllData();
            }

            // 如果需要，可以在这里初始化其他组件
        }

        /// <summary>
        /// 应用默认设置
        /// </summary>
        private void ApplyDefaultSettings()
        {
            if (dialogueManager != null)
            {
                dialogueManager.SetTypingSpeed(defaultTypingSpeed);
                dialogueManager.SetVoiceVolume(defaultVoiceVolume);
            }
        }

        /// <summary>
        /// 检查系统是否就绪
        /// </summary>
        public bool IsSystemReady()
        {
            if (!isInitialized)
            {
                Debug.LogError("对话系统未初始化，请先调用 Initialize()");
                return false;
            }

            if (dialogueManager == null)
            {
                Debug.LogError("DialogueManager 不存在");
                return false;
            }

            if (dialogueUI == null)
            {
                Debug.LogError("DialogueUI 不存在");
                return false;
            }

            return true;
        }

        #endregion

        #region 订阅事件

        private void SubscribeToEvents()
        {
            if (dialogueManager == null) return;

            dialogueManager.OnDialogueStart.AddListener(OnDialogueStartInternal);
            dialogueManager.OnDialogueUpdate.AddListener(OnDialogueUpdateInternal);
            dialogueManager.OnDialogueEnd.AddListener(OnDialogueEndInternal);
            dialogueManager.OnDialogueComplete.AddListener(OnDialogueCompleteInternal);
            dialogueManager.OnOptionsShow.AddListener(OnOptionsShowInternal);

            if (gameDataManager != null)
            {
                gameDataManager.OnAffectionChanged += OnAffectionChangedInternal;
            }
        }

        private void UnsubscribeFromEvents()
        {
            if (dialogueManager == null) return;

            dialogueManager.OnDialogueStart.RemoveListener(OnDialogueStartInternal);
            dialogueManager.OnDialogueUpdate.RemoveListener(OnDialogueUpdateInternal);
            dialogueManager.OnDialogueEnd.RemoveListener(OnDialogueEndInternal);
            dialogueManager.OnDialogueComplete.RemoveListener(OnDialogueCompleteInternal);
            dialogueManager.OnOptionsShow.RemoveListener(OnOptionsShowInternal);

            if (gameDataManager != null)
            {
                gameDataManager.OnAffectionChanged -= OnAffectionChangedInternal;
            }
        }

        #endregion

        #region 内部事件处理

        private void OnDialogueStartInternal(DialogueData dialogue)
        {
            if (debugMode) Debug.Log($"对话开始: {dialogue.dialogueId}");
            OnDialogueStart?.Invoke(dialogue.dialogueId);
        }

        private void OnDialogueUpdateInternal(DialogueData dialogue)
        {
            OnDialogueUpdate?.Invoke(dialogue.dialogueId);
        }

        private void OnDialogueEndInternal(DialogueData dialogue)
        {
            if (debugMode) Debug.Log($"对话结束: {dialogue.dialogueId}");
            OnDialogueEnd?.Invoke(dialogue.dialogueId);
        }

        private void OnDialogueCompleteInternal()
        {
            if (debugMode) Debug.Log("对话全部完成");
            OnDialogueComplete?.Invoke();
        }

        private void OnOptionsShowInternal(List<DialogueOption> options)
        {
            // 选项显示时可以在这里处理额外逻辑
        }

        private void OnAffectionChangedInternal(string characterId, int oldValue, int newValue)
        {
            if (debugMode) Debug.Log($"好感度变化: {characterId} {oldValue} -> {newValue}");
            OnAffectionChanged?.Invoke(characterId, oldValue, newValue);
        }

        #endregion

        #region 对话控制 - 简化API

        /// <summary>
        /// 开始对话
        /// </summary>
        /// <param name="dialogueId">对话ID</param>
        public void StartDialogue(string dialogueId)
        {
            if (!IsSystemReady()) return;

            if (debugMode) Debug.Log($"启动对话: {dialogueId}");
            dialogueManager.StartDialogue(dialogueId);
        }

        /// <summary>
        /// 下一条对话
        /// </summary>
        public void NextDialogue()
        {
            if (!IsSystemReady()) return;

            dialogueManager.NextDialogue();
        }

        /// <summary>
        /// 选择选项
        /// </summary>
        /// <param name="optionIndex">选项索引</param>
        public void SelectOption(int optionIndex)
        {
            if (!IsSystemReady()) return;

            if (debugMode) Debug.Log($"选择选项: {optionIndex}");
            dialogueManager.SelectOption(optionIndex);
            OnOptionSelected?.Invoke(optionIndex);
        }

        /// <summary>
        /// 结束所有对话
        /// </summary>
        public void EndAllDialogue()
        {
            if (!IsSystemReady()) return;

            if (debugMode) Debug.Log("结束所有对话");
            dialogueManager.EndAllDialogue();
        }

        /// <summary>
        /// 跳过当前对话
        /// </summary>
        public void SkipDialogue()
        {
            if (!IsSystemReady()) return;

            if (debugMode) Debug.Log("跳过当前对话");
            dialogueManager.SkipDialogue();
        }

        /// <summary>
        /// 回退到上一个对话
        /// </summary>
        public void GoBack()
        {
            if (!IsSystemReady()) return;

            if (dialogueManager.GoBack())
            {
                if (debugMode) Debug.Log("回退到上一个对话");
            }
            else
            {
                if (debugMode) Debug.Log("无法回退，没有更多历史记录");
            }
        }

        #endregion

        #region 好感度管理

        /// <summary>
        /// 获取好感度
        /// </summary>
        public int GetAffection(string characterId)
        {
            if (gameDataManager == null) return 0;
            return gameDataManager.GetAffection(characterId);
        }

        /// <summary>
        /// 设置好感度
        /// </summary>
        public void SetAffection(string characterId, int value)
        {
            if (gameDataManager == null) return;
            gameDataManager.SetAffection(characterId, value);
        }

        /// <summary>
        /// 增加好感度
        /// </summary>
        public void AddAffection(string characterId, int amount)
        {
            if (gameDataManager == null) return;
            gameDataManager.AddAffection(characterId, amount);
        }

        /// <summary>
        /// 获取好感度数据
        /// </summary>
        public CharacterAffection GetCharacterAffection(string characterId)
        {
            if (gameDataManager == null) return null;
            return gameDataManager.GetCharacterAffection(characterId);
        }

        #endregion

        #region 剧情管理

        /// <summary>
        /// 检查剧情是否完成
        /// </summary>
        public bool IsPlotCompleted(string plotId)
        {
            if (gameDataManager == null) return false;
            return gameDataManager.IsPlotCompleted(plotId);
        }

        /// <summary>
        /// 完成剧情
        /// </summary>
        public void CompletePlot(string plotId)
        {
            if (gameDataManager == null) return;
            gameDataManager.CompletePlot(plotId);
            if (debugMode) Debug.Log($"剧情完成: {plotId}");
        }

        /// <summary>
        /// 获取分支选择
        /// </summary>
        public string GetBranchSelection(string branchId)
        {
            if (gameDataManager == null) return null;
            return gameDataManager.GetBranchSelection(branchId);
        }

        #endregion

        #region 游戏变量

        /// <summary>
        /// 设置游戏变量
        /// </summary>
        public void SetVariable(string key, object value)
        {
            if (gameDataManager == null) return;
            gameDataManager.SetVariable(key, value);
        }

        /// <summary>
        /// 获取游戏变量
        /// </summary>
        public T GetVariable<T>(string key, T defaultValue = default)
        {
            if (gameDataManager == null) return defaultValue;
            return gameDataManager.GetVariable<T>(key, defaultValue);
        }

        #endregion

        #region 存档管理

        /// <summary>
        /// 保存数据
        /// </summary>
        public void SaveData()
        {
            if (gameDataManager == null) return;
            gameDataManager.SaveData();
            if (debugMode) Debug.Log("数据已保存");
        }

        /// <summary>
        /// 加载数据
        /// </summary>
        public void LoadData()
        {
            if (gameDataManager == null) return;
            gameDataManager.LoadData();
            if (debugMode) Debug.Log("数据已加载");
        }

        /// <summary>
        /// 删除存档
        /// </summary>
        public void DeleteSaveData()
        {
            if (gameDataManager == null) return;
            gameDataManager.DeleteSaveData();
            if (debugMode) Debug.Log("存档已删除");
        }

        /// <summary>
        /// 重置所有数据
        /// </summary>
        public void ResetAllData()
        {
            if (gameDataManager == null) return;
            gameDataManager.ResetAllData();
            if (debugMode) Debug.Log("所有数据已重置");
        }

        #endregion

        #region 配置管理

        /// <summary>
        /// 重新加载对话配置
        /// </summary>
        public void ReloadConfig()
        {
            if (configLoader == null) return;
            configLoader.ReloadConfig();
            if (dialogueManager != null)
            {
                dialogueManager.ReloadDialogueData();
            }
            if (debugMode) Debug.Log("配置已重新加载");
        }

        /// <summary>
        /// 获取对话数据
        /// </summary>
        public DialogueData GetDialogueData(string dialogueId)
        {
            if (dialogueManager == null) return null;
            return dialogueManager.GetDialogueData(dialogueId);
        }

        /// <summary>
        /// 获取所有对话ID
        /// </summary>
        public List<string> GetAllDialogueIds()
        {
            if (dialogueManager == null) return new List<string>();

            var ids = new List<string>();
            // 这里需要访问dialogueManager的私有字典
            // 暂时通过打印获取
            return ids;
        }

        #endregion

        #region UI设置

        /// <summary>
        /// 注册角色头像
        /// </summary>
        public void RegisterCharacterAvatar(string characterId, Sprite avatar)
        {
            if (dialogueUI == null) return;
            dialogueUI.RegisterCharacterAvatar(characterId, avatar);
        }

        /// <summary>
        /// 设置说话者颜色
        /// </summary>
        public void SetSpeakerColor(Color color)
        {
            if (dialogueUI == null) return;
            dialogueUI.SetSpeakerColor(color);
        }

        /// <summary>
        /// 设置选项颜色
        /// </summary>
        public void SetOptionColors(Color normalColor, Color highlightColor)
        {
            if (dialogueUI == null) return;
            dialogueUI.SetOptionColors(normalColor, highlightColor);
        }

        /// <summary>
        /// 设置好感度面板可见性
        /// </summary>
        public void SetAffectionPanelVisible(bool visible)
        {
            if (dialogueUI == null) return;
            dialogueUI.SetAffectionPanelVisible(visible);
        }

        #endregion

        #region 系统设置

        /// <summary>
        /// 设置打字速度
        /// </summary>
        public void SetTypingSpeed(float speed)
        {
            if (dialogueManager == null) return;
            dialogueManager.SetTypingSpeed(speed);
        }

        /// <summary>
        /// 设置配音音量
        /// </summary>
        public void SetVoiceVolume(float volume)
        {
            if (dialogueManager == null) return;
            dialogueManager.SetVoiceVolume(volume);
        }

        /// <summary>
        /// 启用/禁用自动播放配音
        /// </summary>
        public void SetAutoPlayVoice(bool enable)
        {
            if (dialogueManager == null) return;
            // 需要在DialogueManager中添加该方法
            if (debugMode) Debug.Log($"自动播放配音: {(enable ? "启用" : "禁用")}");
        }

        /// <summary>
        /// 启用/禁用调试模式
        /// </summary>
        public void SetDebugMode(bool enable)
        {
            debugMode = enable;
            Debug.Log($"调试模式: {(enable ? "启用" : "禁用")}");
        }

        #endregion

        #region 状态查询

        /// <summary>
        /// 对话是否激活
        /// </summary>
        public bool IsDialogueActive()
        {
            if (dialogueManager == null) return false;
            return dialogueManager.IsDialogueActive();
        }

        /// <summary>
        /// 是否正在打字
        /// </summary>
        public bool IsTyping()
        {
            if (dialogueManager == null) return false;
            return dialogueManager.IsTyping();
        }

        /// <summary>
        /// 获取当前对话
        /// </summary>
        public DialogueData GetCurrentDialogue()
        {
            if (dialogueManager == null) return null;
            return dialogueManager.GetCurrentDialogue();
        }

        /// <summary>
        /// 获取对话总数
        /// </summary>
        public int GetDialogueCount()
        {
            if (dialogueManager == null) return 0;
            return dialogueManager.GetDialogueCount();
        }

        /// <summary>
        /// 获取对话历史
        /// </summary>
        public List<string> GetDialogueHistory()
        {
            if (dialogueManager == null) return new List<string>();
            return dialogueManager.GetHistory();
        }

        #endregion

        #region 调试功能

        /// <summary>
        /// 打印所有对话ID
        /// </summary>
        public void PrintAllDialogueIds()
        {
            if (dialogueManager == null) return;
            dialogueManager.PrintAllDialogueIds();
        }

        /// <summary>
        /// 打印系统状态
        /// </summary>
        public void PrintSystemStatus()
        {
            Debug.Log("=== 对话系统状态 ===");
            Debug.Log($"系统初始化: {isInitialized}");
            Debug.Log($"系统就绪: {isSystemReady}");
            Debug.Log($"对话管理器: {(dialogueManager != null ? "已连接" : "未连接")}");
            Debug.Log($"对话UI: {(dialogueUI != null ? "已连接" : "未连接")}");
            Debug.Log($"数据管理器: {(gameDataManager != null ? "已连接" : "未连接")}");
            Debug.Log($"配置加载器: {(configLoader != null ? "已连接" : "未连接")}");
            Debug.Log($"对话总数: {GetDialogueCount()}");
            Debug.Log($"对话激活: {IsDialogueActive()}");
            Debug.Log($"正在打字: {IsTyping()}");
            Debug.Log("===================");
        }

        /// <summary>
        /// 打印所有好感度
        /// </summary>
        public void PrintAllAffections()
        {
            if (gameDataManager == null) return;

            Debug.Log("=== 所有好感度 ===");
            var affections = gameDataManager.GetAllAffections();
            foreach (var affection in affections)
            {
                Debug.Log($"{affection.characterName}: {affection.currentAffection}/{affection.maxAffection}");
            }
            Debug.Log("==================");
        }

        #endregion

        #region 快捷方法

        /// <summary>
        /// 快速开始对话（带回调）
        /// </summary>
        public void QuickStartDialogue(string dialogueId, Action onComplete = null)
        {
            if (onComplete != null)
            {
                OnDialogueComplete.AddListener(() => onComplete?.Invoke());
            }
            StartDialogue(dialogueId);
        }

        /// <summary>
        /// 显示对话面板
        /// </summary>
        public void ShowDialoguePanel()
        {
            if (dialogueUI == null) return;
            dialogueUI.ShowDialoguePanel();
        }

        /// <summary>
        /// 隐藏对话面板
        /// </summary>
        public void HideDialoguePanel()
        {
            if (dialogueUI == null) return;
            dialogueUI.HideDialoguePanel();
        }

        #endregion
    }
}