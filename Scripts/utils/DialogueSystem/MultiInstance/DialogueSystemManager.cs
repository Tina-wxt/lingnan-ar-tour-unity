using System;
using System.Collections.Generic;
using UnityEngine;

namespace DialogueSystem
{
    /// <summary>
    /// 对话系统管理器 - 单例
    /// 管理所有对话实例的创建、销毁和协调
    /// </summary>
    public class DialogueSystemManager : MonoBehaviour
    {
        public static DialogueSystemManager Instance { get; private set; }

        [Header("配置")]
        [Tooltip("对话配置加载器")]
        [SerializeField] private DialogueConfigLoader configLoader;
        [Tooltip("游戏数据管理器")]
        [SerializeField] private GameDataManager gameDataManager;
        [Tooltip("最大同时活跃的对话实例数量")]
        [SerializeField] private int maxActiveInstances = 5;
        [Tooltip("是否自动清理已完成的对话实例")]
        [SerializeField] private bool autoCleanup = true;
        [Tooltip("自动清理延迟时间（秒）")]
        [SerializeField] private float cleanupDelay = 30f;

        [Header("调试")]
        [Tooltip("是否启用调试模式")]
        [SerializeField] private bool debugMode = false;

        // 所有对话实例
        private Dictionary<string, DialogueInstance> _dialogueInstances = new Dictionary<string, DialogueInstance>();

        // 活跃的对话实例
        private List<DialogueInstance> _activeInstances = new List<DialogueInstance>();

        // 待清理的对话实例
        private Dictionary<DialogueInstance, float> _instancesToCleanup = new Dictionary<DialogueInstance, float>();

        #region 生命周期

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                Initialize();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            // 自动清理已完成的对话实例
            if (autoCleanup)
            {
                CleanupInstances();
            }
        }

        private void OnDestroy()
        {
            // 清理所有对话实例
            ClearAllInstances();
        }

        #endregion

        #region 初始化

        /// <summary>
        /// 初始化
        /// </summary>
        private void Initialize()
        {
            // 自动查找组件
            if (configLoader == null)
            {
                configLoader = FindObjectOfType<DialogueConfigLoader>();
            }

            if (gameDataManager == null)
            {
                gameDataManager = FindObjectOfType<GameDataManager>();
            }

            if (debugMode)
            {
                Debug.Log("[DialogueSystemManager] 初始化完成");
            }
        }

        #endregion

        #region 实例管理

        /// <summary>
        /// 创建对话实例
        /// </summary>
        public DialogueInstance CreateDialogueInstance(DialogueInstanceUI dialogueUI, GameObject parent = null)
        {
            if (dialogueUI == null)
            {
                Debug.LogError("[DialogueSystemManager] 对话UI不能为空");
                return null;
            }

            // 检查最大实例数量
            if (_activeInstances.Count >= maxActiveInstances)
            {
                Debug.LogWarning($"[DialogueSystemManager] 已达到最大对话实例数量: {maxActiveInstances}");
                return null;
            }

            // 创建对话实例GameObject
            GameObject instanceObj = new GameObject($"DialogueInstance_{Guid.NewGuid().ToString().Substring(0, 8)}");
            
            if (parent != null)
            {
                instanceObj.transform.SetParent(parent.transform);
            }
            else
            {
                DontDestroyOnLoad(instanceObj);
            }

            // 添加DialogueInstance组件
            DialogueInstance instance = instanceObj.AddComponent<DialogueInstance>();

            // 设置引用
            instance.SetDialogueUI(dialogueUI);
            if (gameDataManager != null)
            {
                instance.SetGameDataManager(gameDataManager);
            }

            // 订阅事件
            instance.OnDialogueComplete.AddListener(() => OnInstanceCompleted(instance));

            // 添加到实例字典
            _dialogueInstances[instance.InstanceId] = instance;
            _activeInstances.Add(instance);

            if (debugMode)
            {
                Debug.Log($"[DialogueSystemManager] 创建对话实例: {instance.InstanceId}");
            }

            return instance;
        }

        /// <summary>
        /// 获取对话实例
        /// </summary>
        public DialogueInstance GetDialogueInstance(string instanceId)
        {
            if (_dialogueInstances.TryGetValue(instanceId, out var instance))
            {
                return instance;
            }
            return null;
        }

        /// <summary>
        /// 销毁对话实例
        /// </summary>
        public void DestroyDialogueInstance(DialogueInstance instance)
        {
            if (instance == null) return;

            // 从字典中移除
            _dialogueInstances.Remove(instance.InstanceId);
            _activeInstances.Remove(instance);
            _instancesToCleanup.Remove(instance);

            // 销毁GameObject
            if (instance.gameObject != null)
            {
                Destroy(instance.gameObject);
            }

            if (debugMode)
            {
                Debug.Log($"[DialogueSystemManager] 销毁对话实例: {instance.InstanceId}");
            }
        }

        /// <summary>
        /// 销毁对话实例（通过ID）
        /// </summary>
        public void DestroyDialogueInstance(string instanceId)
        {
            DialogueInstance instance = GetDialogueInstance(instanceId);
            if (instance != null)
            {
                DestroyDialogueInstance(instance);
            }
        }

        /// <summary>
        /// 清理所有对话实例
        /// </summary>
        public void ClearAllInstances()
        {
            // 复制一份列表，避免在遍历时修改
            var instances = new List<DialogueInstance>(_dialogueInstances.Values);
            
            foreach (var instance in instances)
            {
                DestroyDialogueInstance(instance);
            }

            if (debugMode)
            {
                Debug.Log("[DialogueSystemManager] 清理所有对话实例");
            }
        }

        /// <summary>
        /// 对话实例完成时调用
        /// </summary>
        private void OnInstanceCompleted(DialogueInstance instance)
        {
            if (autoCleanup)
            {
                // 标记为待清理
                _instancesToCleanup[instance] = Time.time + cleanupDelay;
            }
        }

        /// <summary>
        /// 清理已完成的对话实例
        /// </summary>
        private void CleanupInstances()
        {
            if (_instancesToCleanup.Count == 0) return;

            var toRemove = new List<DialogueInstance>();

            foreach (var kvp in _instancesToCleanup)
            {
                if (Time.time >= kvp.Value)
                {
                    toRemove.Add(kvp.Key);
                }
            }

            foreach (var instance in toRemove)
            {
                DestroyDialogueInstance(instance);
            }
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 获取所有对话实例
        /// </summary>
        public List<DialogueInstance> GetAllInstances()
        {
            return new List<DialogueInstance>(_dialogueInstances.Values);
        }

        /// <summary>
        /// 获取活跃的对话实例
        /// </summary>
        public List<DialogueInstance> GetActiveInstances()
        {
            return new List<DialogueInstance>(_activeInstances);
        }

        /// <summary>
        /// 获取活跃的对话实例数量
        /// </summary>
        public int GetActiveInstanceCount()
        {
            return _activeInstances.Count;
        }

        /// <summary>
        /// 检查是否有活跃的对话
        /// </summary>
        public bool HasActiveDialogue()
        {
            foreach (var instance in _activeInstances)
            {
                if (instance.IsDialogueActive())
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 结束所有对话
        /// </summary>
        public void EndAllDialogues()
        {
            foreach (var instance in _activeInstances)
            {
                if (instance.IsDialogueActive())
                {
                    instance.EndAllDialogue();
                }
            }
        }

        /// <summary>
        /// 暂停所有对话
        /// </summary>
        public void PauseAllDialogues()
        {
            // TODO: 实现暂停功能
            Debug.Log("[DialogueSystemManager] 暂停所有对话");
        }

        /// <summary>
        /// 恢复所有对话
        /// </summary>
        public void ResumeAllDialogues()
        {
            // TODO: 实现恢复功能
            Debug.Log("[DialogueSystemManager] 恢复所有对话");
        }

        /// <summary>
        /// 设置最大实例数量
        /// </summary>
        public void SetMaxActiveInstances(int max)
        {
            maxActiveInstances = Mathf.Max(1, max);
        }

        /// <summary>
        /// 设置自动清理
        /// </summary>
        public void SetAutoCleanup(bool enable)
        {
            autoCleanup = enable;
        }

        /// <summary>
        /// 设置清理延迟
        /// </summary>
        public void SetCleanupDelay(float delay)
        {
            cleanupDelay = Mathf.Max(0, delay);
        }

        /// <summary>
        /// 设置调试模式
        /// </summary>
        public void SetDebugMode(bool enable)
        {
            debugMode = enable;
        }

        #endregion

        #region 快捷方法

        /// <summary>
        /// 快速创建并开始对话
        /// </summary>
        public DialogueInstance QuickStartDialogue(DialogueInstanceUI dialogueUI, string dialogueId, GameObject parent = null)
        {
            DialogueInstance instance = CreateDialogueInstance(dialogueUI, parent);
            if (instance != null)
            {
                instance.StartDialogue(dialogueId);
            }
            return instance;
        }

        #endregion
    }
}