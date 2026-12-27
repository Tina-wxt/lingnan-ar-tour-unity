using UnityEngine;
using VRTK;

namespace DialogueSystem
{
    /// <summary>
    /// 多实例对话触发器
    /// 附加到NPC或可交互对象上，用于触发特定的对话实例
    /// </summary>
    public class DialogueTriggerMulti : MonoBehaviour
    {
        
        [Header("对话配置")]
        [Tooltip("对话ID")]
        [SerializeField] private string dialogueId = "001";
        [Tooltip("对话实例引用（如果不设置，会自动创建）")]
        [SerializeField] private DialogueInstance dialogueInstance;
        [Tooltip("对话UI引用")]
        [SerializeField] private DialogueInstanceUI dialogueUI;

        [Header("触发设置")]
        [Tooltip("一次只能触发一次")]
        [SerializeField] private bool oneTimeOnly = false;
        [Tooltip("需要交互")]
        [SerializeField] private bool requireInteraction = true;

        [Header("交互设置")]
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

        private bool hasTriggered = false;
        private bool isPlayerInRange = false;
        private Transform playerTransform;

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
        }

        private void Update()
        {
            // 检查玩家是否在范围内
            CheckPlayerInRange();

            // 检查交互输入
            if (isPlayerInRange && requireInteraction)
            {
                // 检测玩家按键
                if (Input.GetKeyDown(interactionKey))// 条件换成玩家进入特定碰撞体区域
                {
                    // 触发对话
                    TryTriggerDialogue();
                }
                
            }

            // 更新交互提示显示
            UpdateInteractionIndicator();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                isPlayerInRange = true;
                playerTransform = other.transform;

                // 自动触发（如果不需要交互）
                if (!requireInteraction)
                {
                    TryTriggerDialogue();
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                isPlayerInRange = false;
            }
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
                return;
            }

            // 检查触发条件
            if (!CheckTriggerCondition())
            {
                Debug.Log($"[DialogueTriggerMulti] 触发条件不满足: {requiredVariable}");
                return;
            }

            // 触发对话
            TriggerDialogue();
        }

        /// <summary>
        /// 触发对话
        /// </summary>
        public void TriggerDialogue()
        {
            // 确保有对话实例
            if (dialogueInstance == null)
            {
                TryFindOrCreateDialogueInstance();
            }

            if (dialogueInstance != null)
            {
                dialogueInstance.StartDialogue(dialogueId);// 开始对话

                // 标记为已触发
                if (oneTimeOnly)
                {
                    hasTriggered = true;
                }

                Debug.Log($"[DialogueTriggerMulti] 触发对话: {dialogueId}");
            }
            else
            {
                Debug.LogError("[DialogueTriggerMulti] 无法创建对话实例");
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
                return false;
            }

            // 检查对话是否正在进行
            if (dialogueInstance != null && dialogueInstance.IsDialogueActive())
            {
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
        }

        /// <summary>
        /// 检查是否已触发
        /// </summary>
        public bool HasTriggered()
        {
            return hasTriggered;
        }

        #endregion
    }
}