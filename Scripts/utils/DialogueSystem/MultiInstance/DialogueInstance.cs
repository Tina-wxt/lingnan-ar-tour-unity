using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace DialogueSystem
{
    /// <summary>
    /// 对话实例 - 多实例对话系统的核心逻辑控制器
    /// 每个实例可以独立运行，支持多个对话同时进行
    /// </summary>
    public class DialogueInstance : MonoBehaviour
    {
        [Header("配置")]
        [Tooltip("对话数据加载器")]
        [SerializeField] private DialogueConfigLoader configLoader;
        [Tooltip("游戏数据管理器")]
        [SerializeField] private GameDataManager gameDataManager;
        [Tooltip("对话UI实例")]
        [SerializeField] private DialogueInstanceUI dialogueUI;
        [Tooltip("语音播放音频源")]
        [SerializeField] private AudioSource voiceAudioSource;
        [Tooltip("打字速度（秒/字符）")]
        [SerializeField] private float typingSpeed = 0.05f;
        [Tooltip("是否自动播放配音")]
        [SerializeField] private bool autoPlayVoice = true;

        [Header("事件")]
        public UnityEvent<DialogueData> OnDialogueStart;
        public UnityEvent<DialogueData> OnDialogueUpdate;
        public UnityEvent<DialogueData> OnDialogueEnd;
        public UnityEvent<List<DialogueOption>> OnOptionsShow;
        public UnityEvent OnDialogueComplete;
        [Tooltip("触发事件：通知对话打字效果完成")]
        public UnityEvent OnDialogueTypingComplete;
        [Tooltip("触发事件：通知对话打字效果开始")]
        public UnityEvent OnDialogueTypingStart;

        // 实例ID
        public string InstanceId { get; private set; }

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
            // 生成唯一实例ID
            InstanceId = Guid.NewGuid().ToString();
            
            Initialize();
        }

        private void Initialize()
        {
            // 自动获取配置加载器
            if (configLoader == null)
            {
                configLoader = FindObjectOfType<DialogueConfigLoader>();
            }

            // 自动获取游戏数据管理器
            if (gameDataManager == null)
            {
                gameDataManager = FindObjectOfType<GameDataManager>();
            }

            // 自动获取UI实例
            if (dialogueUI == null)
            {
                dialogueUI = GetComponentInChildren<DialogueInstanceUI>();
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
                Debug.Log($"[DialogueInstance {InstanceId}] 对话数据加载完成，共 {dialogueDataMap.Count} 条对话");
            }
            else
            {
                Debug.LogWarning($"[DialogueInstance {InstanceId}] 未找到配置加载器");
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
            Debug.LogWarning($"[DialogueInstance {InstanceId}] 未找到对话ID: {dialogueId}");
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
            if (!dialogueDataMap.TryGetValue(dialogueId, out var dialogue))
            {
                Debug.LogError($"[DialogueInstance {InstanceId}] 未找到对话ID: {dialogueId}");
                return;
            }

            if (clearHistory)
            {
                dialogueHistory.Clear();
            }

            isDialogueActive = true;// 正在对话中
            currentDialogue = dialogue;// 当前对话

            // 添加到历史记录
            AddToHistory(dialogueId);

            // 触发事件
            OnDialogueStart?.Invoke(currentDialogue);// 对话开始

            // 通知UI显示对话
            if (dialogueUI != null)
            {
                dialogueUI.OnDialogueStart(currentDialogue);
            }

            // 应用默认好感度变化
            if (currentDialogue.defaultAffectionChange != 0 && gameDataManager != null)
            {
                gameDataManager.AddAffection(currentDialogue.speaker, currentDialogue.defaultAffectionChange);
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

            var availableOptions = currentDialogue.GetAvailableOptions(gameDataManager);
            if (optionIndex < 0 || optionIndex >= availableOptions.Count)
            {
                Debug.LogError($"[DialogueInstance {InstanceId}] 选项索引超出范围: {optionIndex}");
                return;
            }

            DialogueOption selectedOption = availableOptions[optionIndex];

            // 应用好感度变化
            if (selectedOption.affectionChange != 0 && gameDataManager != null)
            {
                gameDataManager.AddAffection(currentDialogue.speaker, selectedOption.affectionChange);
            }

            // 记录分支选择
            if (gameDataManager != null)
            {
                gameDataManager.RecordBranch(currentDialogue.dialogueId, selectedOption.nextDialogueId);
            }

            // 通知UI隐藏选项
            if (dialogueUI != null)
            {
                dialogueUI.HideOptions();
            }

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
                print("结束当前对话");
                OnDialogueEnd?.Invoke(currentDialogue);

                if (dialogueUI != null)
                {
                    dialogueUI.OnDialogueEnd(currentDialogue);
                }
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

            if (dialogueUI != null)
            {
                dialogueUI.OnDialogueComplete();
            }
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

        /// <summary>
        /// 回退到上一个对话
        /// </summary>
        public void GoBack()
        {
            if (dialogueHistory.Count > 1)
            {
                dialogueHistory.Pop(); // 移除当前对话
                string previousDialogueId = dialogueHistory.Peek();
                
                EndCurrentDialogue();
                StartDialogue(previousDialogueId, false);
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
            print("[TypingCoroutine] 打字开始");
            OnDialogueTypingStart?.Invoke();// 触发事件：通知开始打字效果            
            typingCoroutine = StartCoroutine(TypingCoroutine());
        }

        /// <summary>
        /// 打字协程
        /// </summary>
        private System.Collections.IEnumerator TypingCoroutine()
        {
            if (dialogueUI != null)
            {
                dialogueUI.ClearDialogueText();
            }

            string fullText = currentDialogue.content;
            int currentLength = 0;

            Debug.Log($"[TypingCoroutine] 开始打字效果，文本长度: {fullText.Length}");
            Debug.Log($"[TypingCoroutine] 当前对话是否有选项: {currentDialogue.HasOptions()}");
            if (currentDialogue.HasOptions())
            {
                var availableOptions = currentDialogue.GetAvailableOptions(gameDataManager);
                Debug.Log($"[TypingCoroutine] 可用选项数量: {availableOptions.Count}");
                for (int i = 0; i < availableOptions.Count; i++)
                {
                    Debug.Log($"[TypingCoroutine] 选项{i}: {availableOptions[i].optionText}");
                }
            }

            while (currentLength < fullText.Length)
            {
                currentLength++;
                string displayedText = fullText.Substring(0, currentLength);

                if (dialogueUI != null)
                {
                    dialogueUI.UpdateDialogueText(displayedText);
                }

                OnDialogueUpdate?.Invoke(currentDialogue);

                yield return new WaitForSeconds(typingSpeed);
            }

            isTyping = false;
            
            OnDialogueTypingComplete?.Invoke();// 通知打字完成
            Debug.Log("[TypingCoroutine] 打字完成");

            // 显示选项（如果有）
            if (currentDialogue.HasOptions() && dialogueUI != null)
            {
                Debug.Log("[TypingCoroutine] 准备显示选项...");
                var availableOptions = currentDialogue.GetAvailableOptions(gameDataManager);
                dialogueUI.ShowOptions(availableOptions, this);
                OnOptionsShow?.Invoke(availableOptions);
            }
            else
            {
                Debug.Log($"[TypingCoroutine] 不显示选项 - HasOptions: {currentDialogue.HasOptions()}, dialogueUI: {dialogueUI != null}");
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
            if (dialogueUI != null)
            {
                dialogueUI.UpdateDialogueText(currentDialogue.content);
            }

            // 显示选项（如果有）
            if (currentDialogue.HasOptions() && dialogueUI != null)
            {
                var availableOptions = currentDialogue.GetAvailableOptions(gameDataManager);
                dialogueUI.ShowOptions(availableOptions, this);
                OnOptionsShow?.Invoke(availableOptions);
            }
        }

        /// <summary>
        /// 停止打字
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

        #region 语音播放

        /// <summary>
        /// 播放配音
        /// </summary>
        private void PlayVoice(AudioClip clip)
        {
            if (voiceAudioSource != null && clip != null)
            {
                voiceAudioSource.Stop();
                voiceAudioSource.clip = clip;
                voiceAudioSource.Play();
            }
        }

        /// <summary>
        /// 停止配音
        /// </summary>
        private void StopVoice()
        {
            if (voiceAudioSource != null)
            {
                voiceAudioSource.Stop();
            }
        }

        /// <summary>
        /// 设置语音音量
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
            if (dialogueHistory.Count >= MAX_HISTORY_SIZE)
            {
                // 移除最旧的记录（使用临时栈）
                var tempStack = new Stack<string>();
                while (dialogueHistory.Count > MAX_HISTORY_SIZE - 1)
                {
                    tempStack.Push(dialogueHistory.Pop());
                }
                // 清空临时栈
                tempStack.Clear();
            }
            dialogueHistory.Push(dialogueId);
        }

        /// <summary>
        /// 获取历史记录
        /// </summary>
        public Stack<string> GetHistory()
        {
            return new Stack<string>(dialogueHistory);
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 检查对话是否活跃
        /// </summary>
        public bool IsDialogueActive()
        {
            return isDialogueActive;
        }

        /// <summary>
        /// 检查是否正在打字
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
        /// 设置打字速度
        /// </summary>
        public void SetTypingSpeed(float speed)
        {
            typingSpeed = Mathf.Max(0.01f, speed);
        }

        /// <summary>
        /// 设置自动播放配音
        /// </summary>
        public void SetAutoPlayVoice(bool autoPlay)
        {
            autoPlayVoice = autoPlay;
        }

        /// <summary>
        /// 设置对话UI
        /// </summary>
        public void SetDialogueUI(DialogueInstanceUI ui)
        {
            dialogueUI = ui;
        }

        /// <summary>
        /// 设置游戏数据管理器
        /// </summary>
        public void SetGameDataManager(GameDataManager manager)
        {
            gameDataManager = manager;
        }

        #endregion
    }
}