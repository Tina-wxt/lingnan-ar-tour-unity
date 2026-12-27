using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace DialogueSystem
{
    /// <summary>
    /// 对话管理器 - 单例
    /// 核心对话逻辑控制器
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        [Header("配置")]
        [Tooltip("获取对话数据加载器，提取excel对话数据")]
        [SerializeField] private DialogueConfigLoader configLoader;
        [Tooltip("语音播放音频源，用于播放角色配音")]
        [SerializeField] private AudioSource voiceAudioSource;
        [Tooltip("对话内容会进行逐字显示，设定打字速度，每帧间隔时间（秒）")]
        [SerializeField] private float typingSpeed = 0.05f;
        [Tooltip("是否自动播放角色配音")]
        [SerializeField] private bool autoPlayVoice = true;

        [Header("事件")]
        public UnityEvent<DialogueData> OnDialogueStart;
        public UnityEvent<DialogueData> OnDialogueUpdate;
        public UnityEvent<DialogueData> OnDialogueEnd;
        public UnityEvent<List<DialogueOption>> OnOptionsShow;
        public UnityEvent OnDialogueComplete;

        // 对话数据字典
        private Dictionary<string, DialogueData> dialogueDataMap = new Dictionary<string, DialogueData>();

        // 当前对话状态
        private DialogueData currentDialogue;
        private bool isDialogueActive = false;
        private bool isTyping = false;
        private Coroutine typingCoroutine;

        // 对话历史（用于回退功能）
        private Stack<string> dialogueHistory = new Stack<string>();
        private const int MAX_HISTORY_SIZE = 50;

        #region 生命周期

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);// 保持单例,切换场景时不销毁
                Initialize();// 初始化，自动获取配置加载器和语音播放音频源
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Initialize()
        {
            // 自动获取配置加载器
            if (configLoader == null)
            {
                configLoader = FindObjectOfType<DialogueConfigLoader>();
            }

            // 自动获取AudioSource
            if (voiceAudioSource == null)
            {
                voiceAudioSource = gameObject.AddComponent<AudioSource>();
            }

            // 加载对话数据
            LoadDialogueData();
        }

        #endregion

        #region 数据加载

        /// <summary>
        /// 加载对话数据
        /// </summary>
        public void LoadDialogueData()
        {
            if (configLoader != null)
            {
                dialogueDataMap = configLoader.LoadAllData();
                Debug.Log($"[DialogueManager] 对话数据加载完成，共 {dialogueDataMap.Count} 条对话");

                // 打印所有对话ID用于调试
                Debug.Log($"[DialogueManager] 已加载的对话ID: {string.Join(", ", dialogueDataMap.Keys)}");
            }
            else
            {
                Debug.LogWarning("未找到配置加载器");
            }
        }

        /// <summary>
        /// 重新加载对话数据
        /// </summary>
        public void ReloadDialogueData()
        {
            LoadDialogueData();
        }

        /// <summary>
        /// 获取对话数据
        /// </summary>
        public DialogueData GetDialogueData(string dialogueId)
        {
            if (dialogueDataMap.TryGetValue(dialogueId, out var data))
            {
                return data;
            }
            Debug.LogWarning($"未找到对话ID: {dialogueId}");
            return null;
        }

        #endregion

        #region 对话控制

        /// <summary>
        /// 开始对话
        /// </summary>
        /// <param name="dialogueId">对话ID</param>
        /// <param name="clearHistory">是否清除历史记录</param>
        public void StartDialogue(string dialogueId, bool clearHistory = true)
        {
            Debug.Log($"[DialogueManager] 尝试开始对话: {dialogueId}");

            if (!dialogueDataMap.TryGetValue(dialogueId, out var dialogue))
            {
                Debug.LogError($"[DialogueManager] 未找到对话ID: {dialogueId}");
                Debug.LogError($"[DialogueManager] 当前已加载的对话ID列表: {string.Join(", ", dialogueDataMap.Keys)}");
                return;
            }

            Debug.Log($"[DialogueManager] 找到对话: ID={dialogue.dialogueId}, 说话者={dialogue.speaker}, 内容={dialogue.content}");

            if (clearHistory)
            {
                dialogueHistory.Clear();
            }

            isDialogueActive = true;
            currentDialogue = dialogue;

            // 添加到历史记录
            AddToHistory(dialogueId);

            Debug.Log($"[DialogueManager] 触发对话开始事件: {dialogue.dialogueId}");
            // 触发事件
            OnDialogueStart?.Invoke(currentDialogue);

            // 应用默认好感度变化
            if (currentDialogue.defaultAffectionChange != 0)
            {
                GameDataManager.Instance?.AddAffection(currentDialogue.speaker, currentDialogue.defaultAffectionChange);
            }

            // 播放配音
            if (autoPlayVoice && currentDialogue.voiceClip != null)
            {
                PlayVoice(currentDialogue.voiceClip);
            }

            // 开始打字效果
            StartTypingEffect();
        }

        /// <summary>
        /// 下一条对话
        /// </summary>
        public void NextDialogue()
        {
            if (!isDialogueActive)
            {
                return;
            }

            // 如果正在打字，完成打字
            if (isTyping)
            {
                CompleteTyping();
                return;
            }

            // 如果有选项，不能直接跳到下一条
            if (currentDialogue.HasOptions())
            {
                return;
            }

            // 跳转到下一条对话
            if (!string.IsNullOrEmpty(currentDialogue.nextDialogueId))
            {
                string nextId = currentDialogue.nextDialogueId;
                EndCurrentDialogue();
                StartDialogue(nextId, false);
            }
            else
            {
                // 对话结束
                EndAllDialogue();
            }
        }

        /// <summary>
        /// 选择选项
        /// </summary>
        /// <param name="optionIndex">选项索引</param>
        public void SelectOption(int optionIndex)
        {
            if (!isDialogueActive || currentDialogue == null)
            {
                return;
            }

            var availableOptions = currentDialogue.GetAvailableOptions(GameDataManager.Instance);
            if (optionIndex < 0 || optionIndex >= availableOptions.Count)
            {
                Debug.LogError($"选项索引超出范围: {optionIndex}");
                return;
            }

            DialogueOption selectedOption = availableOptions[optionIndex];

            // 应用好感度变化
            if (selectedOption.affectionChange != 0)
            {
                GameDataManager.Instance?.AddAffection(currentDialogue.speaker, selectedOption.affectionChange);
            }

            // 记录分支选择
            GameDataManager.Instance?.RecordBranch(currentDialogue.dialogueId, selectedOption.nextDialogueId);

            // 跳转到下一条对话
            string nextId = selectedOption.nextDialogueId;
            EndCurrentDialogue();

            if (!string.IsNullOrEmpty(nextId))
            {
                StartDialogue(nextId, false);
            }
            else
            {
                EndAllDialogue();
            }
        }

        /// <summary>
        /// 结束当前对话
        /// </summary>
        private void EndCurrentDialogue()
        {
            if (currentDialogue != null)
            {
                OnDialogueEnd?.Invoke(currentDialogue);
            }

            StopTyping();
            StopVoice();
        }

        /// <summary>
        /// 结束所有对话
        /// </summary>
        public void EndAllDialogue()
        {
            EndCurrentDialogue();
            isDialogueActive = false;
            currentDialogue = null;
            OnDialogueComplete?.Invoke();
        }

        /// <summary>
        /// 跳过当前对话
        /// </summary>
        public void SkipDialogue()
        {
            if (!isDialogueActive)
            {
                return;
            }

            CompleteTyping();

            if (currentDialogue.HasOptions())
            {
                return;
            }

            if (!string.IsNullOrEmpty(currentDialogue.nextDialogueId))
            {
                string nextId = currentDialogue.nextDialogueId;
                EndCurrentDialogue();
                StartDialogue(nextId, false);
            }
            else
            {
                EndAllDialogue();
            }
        }

        #endregion

        #region 打字效果

        /// <summary>
        /// 开始打字效果
        /// </summary>
        private void StartTypingEffect()
        {
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
            }

            isTyping = true;
            typingCoroutine = StartCoroutine(TypingCoroutine());
        }

        /// <summary>
        /// 打字协程
        /// </summary>
        private System.Collections.IEnumerator TypingCoroutine()
        {
            Debug.Log($"[DialogueManager] 开始打字效果: {currentDialogue.dialogueId}");

            if (DialogueUI.Instance != null)
            {
                DialogueUI.Instance.ClearDialogueText();
            }

            string fullText = currentDialogue.content;
            int currentLength = 0;

            while (currentLength < fullText.Length)
            {
                currentLength++;
                string displayedText = fullText.Substring(0, currentLength);

                if (DialogueUI.Instance != null)
                {
                    DialogueUI.Instance.UpdateDialogueText(displayedText);
                }

                OnDialogueUpdate?.Invoke(currentDialogue);

                yield return new WaitForSeconds(typingSpeed);
            }

            isTyping = false;

            Debug.Log($"[DialogueManager] 打字效果完成，检查是否有选项: {currentDialogue.HasOptions()}");

            // 显示选项（如果有）
            if (currentDialogue.HasOptions())
            {
                var availableOptions = currentDialogue.GetAvailableOptions(GameDataManager.Instance);
                Debug.Log($"[DialogueManager] 可用选项数量: {availableOptions.Count}");
                OnOptionsShow?.Invoke(availableOptions);
            }
        }

        /// <summary>
        /// 完成打字效果
        /// </summary>
        private void CompleteTyping()
        {
            if (!isTyping)
            {
                return;
            }

            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }

            isTyping = false;

            // 显示完整文本
            if (DialogueUI.Instance != null)
            {
                DialogueUI.Instance.UpdateDialogueText(currentDialogue.content);
            }

            // 显示选项（如果有）
            if (currentDialogue.HasOptions())
            {
                var availableOptions = currentDialogue.GetAvailableOptions(GameDataManager.Instance);
                OnOptionsShow?.Invoke(availableOptions);
            }
        }

        /// <summary>
        /// 停止打字效果
        /// </summary>
        private void StopTyping()
        {
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }
            isTyping = false;
        }

        #endregion

        #region 音频播放

        /// <summary>
        /// 播放配音
        /// </summary>
        private void PlayVoice(AudioClip clip)
        {
            if (voiceAudioSource != null && clip != null)
            {
                voiceAudioSource.clip = clip;
                voiceAudioSource.Play();
            }
        }

        /// <summary>
        /// 停止配音
        /// </summary>
        private void StopVoice()
        {
            if (voiceAudioSource != null && voiceAudioSource.isPlaying)
            {
                voiceAudioSource.Stop();
            }
        }

        /// <summary>
        /// 设置配音音量
        /// </summary>
        public void SetVoiceVolume(float volume)
        {
            if (voiceAudioSource != null)
            {
                voiceAudioSource.volume = Mathf.Clamp01(volume);
            }
        }

        #endregion

        #region 历史记录

        /// <summary>
        /// 添加到历史记录
        /// </summary>
        private void AddToHistory(string dialogueId)
        {
            dialogueHistory.Push(dialogueId);

            if (dialogueHistory.Count > MAX_HISTORY_SIZE)
            {
                // 限制历史记录大小
                var temp = new Stack<string>();
                for (int i = 0; i < MAX_HISTORY_SIZE; i++)
                {
                    temp.Push(dialogueHistory.Pop());
                }
                dialogueHistory = temp;
            }
        }

        /// <summary>
        /// 回退到上一个对话
        /// </summary>
        public bool GoBack()
        {
            if (dialogueHistory.Count <= 1)
            {
                return false;
            }

            // 弹出当前对话
            dialogueHistory.Pop();

            // 获取上一个对话
            string previousDialogueId = dialogueHistory.Peek();

            // 重新开始上一个对话
            EndCurrentDialogue();
            StartDialogue(previousDialogueId, false);

            return true;
        }

        /// <summary>
        /// 获取历史记录
        /// </summary>
        public List<string> GetHistory()
        {
            return new List<string>(dialogueHistory);
        }

        #endregion

        #region 状态查询

        /// <summary>
        /// 对话是否激活
        /// </summary>
        public bool IsDialogueActive()
        {
            return isDialogueActive;
        }

        /// <summary>
        /// 是否正在打字
        /// </summary>
        public bool IsTyping()
        {
            return isTyping;
        }

        /// <summary>
        /// 获取当前对话
        /// </summary>
        public DialogueData GetCurrentDialogue()
        {
            return currentDialogue;
        }

        /// <summary>
        /// 获取对话总数
        /// </summary>
        public int GetDialogueCount()
        {
            return dialogueDataMap.Count;
        }

        #endregion

        #region 调试

        /// <summary>
        /// 打印所有对话ID
        /// </summary>
        public void PrintAllDialogueIds()
        {
            Debug.Log("=== 所有对话ID ===");
            foreach (var kvp in dialogueDataMap)
            {
                Debug.Log($"ID: {kvp.Key}, 说话者: {kvp.Value.speaker}, 内容: {kvp.Value.content}");
            }
        }

        /// <summary>
        /// 设置打字速度
        /// </summary>
        public void SetTypingSpeed(float speed)
        {
            typingSpeed = Mathf.Max(0.01f, speed);
        }

        #endregion
    }
}