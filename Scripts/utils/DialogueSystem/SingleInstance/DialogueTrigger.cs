using UnityEngine;

namespace DialogueSystem
{
    /// <summary>
    /// 对话触发器
    /// 附加到NPC或可交互对象上，用于触发对话
    /// </summary>
    public class DialogueTrigger : MonoBehaviour
    {
        [Header("对话配置")]
        [Tooltip("对话ID")]
        [SerializeField] private string dialogueId = "001";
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
        [Tooltip("触发条件")]
        [SerializeField] private string requiredVariable = "";
        [Tooltip("触发条件值")]
        [SerializeField] private int requiredValue = 0;

        private bool hasTriggered = false;
        private bool isPlayerInRange = false;
        private Transform playerTransform;

        private void Start()
        {
            // 自动查找玩家
            playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;

            // 注册角色头像
            if (!string.IsNullOrEmpty(characterName) && characterAvatar != null)
            {
                DialogueUI.Instance?.RegisterCharacterAvatar(characterName, characterAvatar);
            }

            // 隐藏交互提示
            if (interactionIndicator != null)
            {
                interactionIndicator.SetActive(false);
            }
        }

        private void Update()
        {
            // 检查玩家是否在范围内
            CheckPlayerInRange();

            // 检查交互输入
            if (isPlayerInRange && requireInteraction)
            {
                if (Input.GetKeyDown(interactionKey))
                {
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
                Debug.Log($"触发条件不满足: {requiredVariable}");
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
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(dialogueId);

                // 标记为已触发
                if (oneTimeOnly)
                {
                    hasTriggered = true;
                }

                Debug.Log($"触发对话: {dialogueId}");
            }
            else
            {
                Debug.LogError("DialogueManager不存在");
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
            if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive())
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
                return true;
            }

            // 检查变量值
            int currentValue = GameDataManager.Instance.GetVariable<int>(requiredVariable, 0);
            return currentValue >= requiredValue;
        }

        /// <summary>
        /// 重置触发状态
        /// </summary>
        public void ResetTrigger()
        {
            hasTriggered = false;
        }

        /// <summary>
        /// 设置对话ID
        /// </summary>
        public void SetDialogueId(string id)
        {
            dialogueId = id;
        }

        /// <summary>
        /// 在编辑器中绘制交互范围
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactionDistance);
        }

        /// <summary>
        /// 对话完成回调（需要外部订阅）
        /// </summary>
        public void OnDialogueComplete()
        {
            // 可以在这里添加对话完成后的逻辑
            Debug.Log($"对话完成: {dialogueId}");
        }
    }
}