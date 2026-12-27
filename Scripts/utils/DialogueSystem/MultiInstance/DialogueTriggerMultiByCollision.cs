using UnityEngine;
using System.Collections;
using UnityEngine.Events;

namespace DialogueSystem
{
    /// <summary>
    /// 多实例对话触发器（增强版）
    /// 支持碰撞体检测玩家进入区域自动触发对话
    /// </summary>
    public class DialogueTriggerMultiByCollision : MonoBehaviour
    {
        [Header("对话配置")]
        [Tooltip("对话ID")]
        [SerializeField] private string dialogueId = "001";
        [Tooltip("对话实例引用（如果不设置，会自动创建）,拖入DialogueInstanceUI组件")]
        [SerializeField] private DialogueInstance dialogueInstance;
        [Tooltip("对话UI引用")]
        [SerializeField] private DialogueInstanceUI dialogueUI;

        [Header("触发模式")]
        [Tooltip("触发模式：AutoEnter=进入自动触发，Manual=手动触发")]
        [SerializeField] private TriggerMode triggerMode = TriggerMode.AutoEnter;
        
        [Tooltip("一次只能触发一次")]
        [SerializeField] private bool oneTimeOnly = false;
        
        [Header("自动触发设置")]
        [Tooltip("触发延迟时间（秒）")]
        [SerializeField] private float triggerDelay = 0f;
        
        [Tooltip("离开区域后是否自动结束对话")]
        [SerializeField] private bool endDialogueOnExit = false;
        
        [Tooltip("冷却时间（秒），冷却结束后可重新触发）")]
        [SerializeField] private float cooldownTime = 5f;
        
        [Header("手动触发设置（仅Manual模式）")]
        [Tooltip("交互距离")]
        [SerializeField] private float interactionDistance = 3f;
        [Tooltip("交互按键")]
        [SerializeField] private KeyCode interactionKey = KeyCode.E;
        [Tooltip("交互指示器")]
        [SerializeField] private GameObject interactionIndicator;

        [Header("角色信息")]
        [Tooltip("角色名称")]
        [SerializeField] private string characterName = "";
        [Tooltip("头像")]
        [SerializeField] private Sprite characterAvatar;

        [Header("触发条件")]
        [Tooltip("触发条件变量")]
        [SerializeField] private string requiredVariable = "";
        [Tooltip("触发条件值")]
        [SerializeField] private int requiredValue = 0;

        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool debugMode = true;
        
        
        public UnityEvent OnDialogueStart;// 定义事件,对话开始
        public UnityEvent OnDialogueEnd;// 定义事件,对话结束

        // 触发模式枚举
        public enum TriggerMode
        {
            AutoEnter,      // 进入碰撞体自动触发
            Manual          // 手动触发（按E键）
        }

        // 状态变量
        private bool hasTriggered = false;
        private bool isPlayerInRange = false;
        private bool isCooldown = false;
        private Transform playerTransform;
        private Coroutine triggerCoroutine;

        #region 生命周期

        private void Start()
        {
            // 自动查找玩家
            playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;

            // 注册角色头像
            if (!string.IsNullOrEmpty(characterName) && characterAvatar != null && dialogueUI != null)
            {
                dialogueUI.RegisterCharacterAvatar(characterName, characterAvatar);
            }

            // 隐藏交互提示
            if (interactionIndicator != null)
            {
                interactionIndicator.SetActive(false);
            }

            // 如果没有对话实例，尝试查找或创建
            if (dialogueInstance == null)
            {
                TryFindOrCreateDialogueInstance();
            }

            if (debugMode)
            {
                Debug.Log($"[DialogueTriggerMultiEnhanced] 初始化完成，触发模式: {triggerMode}, 对话ID: {dialogueId}");
            }
        }
        

        private void Update()
        {
            // 手动模式：检查交互输入
            if (triggerMode == TriggerMode.Manual)
            {
                CheckPlayerInRange();

                if (isPlayerInRange && CanTrigger())
                {
                    // 检测玩家按键
                    if (Input.GetKeyDown(interactionKey))
                    {
                        TryTriggerDialogue();
                    }
                }

                // 更新交互提示显示
                UpdateInteractionIndicator();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            print("进入碰撞体区域"+other.name);
            if (other.CompareTag("Player"))
            {
                isPlayerInRange = true;
                playerTransform = other.transform;

                if (debugMode)
                {
                    Debug.Log($"[DialogueTriggerMultiEnhanced] 玩家进入碰撞体区域: {gameObject.name}");
                }

                // 自动触发模式
                if (triggerMode == TriggerMode.AutoEnter && CanTrigger())
                {
                    if (triggerDelay > 0)
                    {
                        // 延迟触发
                        if (triggerCoroutine != null)
                        {
                            StopCoroutine(triggerCoroutine);
                        }
                        triggerCoroutine = StartCoroutine(DelayedTrigger());
                    }
                    else
                    {
                        // 立即触发
                        TryTriggerDialogue();
                    }
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                isPlayerInRange = false;

                if (debugMode)
                {
                    Debug.Log($"[DialogueTriggerMultiEnhanced] 玩家离开碰撞体区域: {gameObject.name}");
                }

                // 取消延迟触发
                if (triggerCoroutine != null)
                {
                    StopCoroutine(triggerCoroutine);
                    triggerCoroutine = null;
                }

                // 离开区域后结束对话
                if (endDialogueOnExit && dialogueInstance != null && dialogueInstance.IsDialogueActive())
                {
                    dialogueInstance.EndAllDialogue();
                    if (debugMode)
                    {
                        Debug.Log($"[DialogueTriggerMultiEnhanced] 玩家离开，结束对话");
                    }
                }
            }
        }

        #endregion

        #region 延迟触发

        /// <summary>
        /// 延迟触发协程
        /// </summary>
        private IEnumerator DelayedTrigger()
        {
            if (debugMode)
            {
                Debug.Log($"[DialogueTriggerMultiEnhanced] 延迟 {triggerDelay} 秒后触发对话");
            }

            yield return new WaitForSeconds(triggerDelay);

            if (isPlayerInRange && CanTrigger())
            {
                TryTriggerDialogue();
            }
            else
            {
                if (debugMode)
                {
                    Debug.Log($"[DialogueTriggerMultiEnhanced] 延迟触发取消：玩家已离开或无法触发");
                }
            }

            triggerCoroutine = null;
        }

        #endregion

        #region 触发逻辑

        /// <summary>
        /// 检查玩家是否在交互范围内
        /// </summary>
        private void CheckPlayerInRange()
        {
            if (playerTransform != null)
            {
                float distance = Vector3.Distance(transform.position, playerTransform.position);
                isPlayerInRange = distance <= interactionDistance;
            }
        }

        /// <summary>
        /// 更新交互提示显示
        /// </summary>
        private void UpdateInteractionIndicator()
        {
            if (interactionIndicator != null)
            {
                interactionIndicator.SetActive(isPlayerInRange && !hasTriggered && CanTrigger());
            }
        }

        /// <summary>
        /// 尝试触发对话
        /// </summary>
        public void TryTriggerDialogue()
        {
            if (!CanTrigger())
            {
                if (debugMode)
                {
                    Debug.Log($"[DialogueTriggerMultiEnhanced] 无法触发对话");
                }
                return;
            }

            // 检查触发条件
            if (!CheckTriggerCondition())
            {
                if (debugMode)
                {
                    Debug.Log($"[DialogueTriggerMultiEnhanced] 触发条件不满足: {requiredVariable}");
                }
                return;
            }

            // 触发对话
            TriggerDialogue();
        }

        /// <summary>
        /// 触发对话
        /// </summary>
        private void TriggerDialogue()
        {
            // 确保有对话实例
            if (dialogueInstance == null)
            {
                TryFindOrCreateDialogueInstance();
            }

            if (dialogueInstance != null)
            {
                OnDialogueStart?.Invoke();// 触发事件，触发对话开始事件
                
                dialogueInstance.StartDialogue(dialogueId);

                // 标记为已触发
                if (oneTimeOnly)
                {
                    hasTriggered = true;
                }
                else
                {
                    // 启动冷却
                    if (cooldownTime > 0)
                    {
                        StartCoroutine(CooldownCoroutine());
                    }
                }

                if (debugMode)
                {
                    Debug.Log($"[DialogueTriggerMultiEnhanced] 触发对话: {dialogueId}");
                }
            }
            else
            {
                Debug.LogError("[DialogueTriggerMultiEnhanced] 无法创建对话实例");
            }
        }

        /// <summary>
        /// 冷却协程
        /// </summary>
        private IEnumerator CooldownCoroutine()
        {
            isCooldown = true;
            
            if (debugMode)
            {
                Debug.Log($"[DialogueTriggerMultiEnhanced] 进入冷却，时间: {cooldownTime}秒");
            }

            yield return new WaitForSeconds(cooldownTime);
            
            isCooldown = false;
            
            if (debugMode)
            {
                Debug.Log($"[DialogueTriggerMultiEnhanced] 冷却结束，可以重新触发");
            }
        }

        /// <summary>
        /// 检查是否可以触发
        /// </summary>
        private bool CanTrigger()
        {
            // 检查是否已触发
            if (oneTimeOnly && hasTriggered)
            {
                if (debugMode)
                {
                    Debug.Log($"[DialogueTriggerMultiEnhanced] 已触发一次，不再触发");
                }
                return false;
            }

            // 检查是否在冷却中
            if (isCooldown)
            {
                if (debugMode)
                {
                    Debug.Log($"[DialogueTriggerMultiEnhanced] 冷却中，无法触发");
                }
                return false;
            }

            // 检查对话是否正在进行
            if (dialogueInstance != null && dialogueInstance.IsDialogueActive())
            {
                if (debugMode)
                {
                    Debug.Log($"[DialogueTriggerMultiEnhanced] 对话正在进行中");
                }
                return false;
            }

            return true;
        }

        /// <summary>
        /// 检查触发条件
        /// </summary>
        private bool CheckTriggerCondition()
        {
            if (string.IsNullOrEmpty(requiredVariable))
            {
                return true;
            }

            if (GameDataManager.Instance == null)
            {
                return false;
            }

            // 检查变量值
            int value = GameDataManager.Instance.GetVariable<int>(requiredVariable, 0);
            return value >= requiredValue;
        }

        /// <summary>
        /// 尝试查找或创建对话实例
        /// </summary>
        private void TryFindOrCreateDialogueInstance()
        {
            // 首先尝试查找现有的对话实例
            if (dialogueInstance == null)
            {
                dialogueInstance = GetComponent<DialogueInstance>();
            }

            // 如果没有找到，尝试使用DialogueSystemManager创建
            if (dialogueInstance == null && dialogueUI != null)
            {
                if (DialogueSystemManager.Instance != null)
                {
                    dialogueInstance = DialogueSystemManager.Instance.CreateDialogueInstance(dialogueUI, gameObject);
                }
            }
        }

        #endregion

        #region 公共方法
        
        /// <summary>
        /// 设置对话ID
        /// </summary>
        public void SetDialogueId(string id)
        {
            dialogueId = id;
        }

        /// <summary>
        /// 设置对话实例
        /// </summary>
        public void SetDialogueInstance(DialogueInstance instance)
        {
            dialogueInstance = instance;
        }

        /// <summary>
        /// 设置对话UI
        /// </summary>
        public void SetDialogueUI(DialogueInstanceUI ui)
        {
            dialogueUI = ui;
        }

        /// <summary>
        /// 设置角色信息
        /// </summary>
        public void SetCharacterInfo(string name, Sprite avatar)
        {
            characterName = name;
            characterAvatar = avatar;

            if (!string.IsNullOrEmpty(name) && avatar != null && dialogueUI != null)
            {
                dialogueUI.RegisterCharacterAvatar(name, avatar);
            }
        }

        /// <summary>
        /// 重置触发状态
        /// </summary>
        public void ResetTrigger()
        {
            hasTriggered = false;
            isCooldown = false;
            
            if (debugMode)
            {
                Debug.Log($"[DialogueTriggerMultiEnhanced] 触发状态已重置");
            }
        }

        /// <summary>
        /// 检查是否已触发
        /// </summary>
        public bool HasTriggered()
        {
            return hasTriggered;
        }

        /// <summary>
        /// 手动触发对话（用于外部调用）
        /// </summary>
        public void ManualTrigger()
        {
            TryTriggerDialogue();
        }

        
        
        #endregion
    }
}