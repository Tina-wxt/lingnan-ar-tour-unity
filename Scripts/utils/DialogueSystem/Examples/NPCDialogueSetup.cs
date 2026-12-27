using UnityEngine;

namespace DialogueSystem
{
    /// <summary>
    /// NPC对话设置示例脚本
    /// 演示如何为NPC配置多实例对话系统
    /// </summary>
    public class NPCDialogueSetup : MonoBehaviour
    {
        [Header("Canvas设置")]
        [Tooltip("对话Canvas")]
        public Canvas dialogueCanvas;
        [Tooltip("Canvas相对NPC的位置偏移")]
        public Vector3 canvasOffset = new Vector3(0, 2f, 1f);
        [Tooltip("跟随速度")]
        [Range(0, 1)] public float followSpeed = 0.5f;
        [Tooltip("旋转速度")]
        [Range(0, 1)] public float rotateSpeed = 0.5f;

        [Header("对话配置")]
        [Tooltip("对话ID")]
        public string dialogueId = "001";
        [Tooltip("是否需要交互")]
        public bool requireInteraction = true;
        [Tooltip("交互距离")]
        public float interactionDistance = 3f;

        [Header("角色信息")]
        [Tooltip("角色名称")]
        public string characterName = "";
        [Tooltip("角色头像")]
        public Sprite characterAvatar;

        // 组件引用
        private NPCDialogueCanvas npcDialogueCanvas;
        private DialogueInstanceUI dialogueInstanceUI;
        private DialogueInstance dialogueInstance;
        private DialogueTriggerMulti dialogueTrigger;

        #region 生命周期

        private void Start()
        {
            SetupDialogueSystem();
        }

        #endregion

        #region 设置对话系统

        /// <summary>
        /// 设置对话系统
        /// </summary>
        private void SetupDialogueSystem()
        {
            // 1. 设置Canvas
            SetupCanvas();

            // 2. 设置UI
            SetupUI();

            // 3. 设置对话实例
            SetupDialogueInstance();

            // 4. 设置触发器
            SetupTrigger();
        }

        /// <summary>
        /// 设置Canvas
        /// </summary>
        private void SetupCanvas()
        {
            // 如果没有指定Canvas，尝试查找或创建
            if (dialogueCanvas == null)
            {
                dialogueCanvas = GetComponentInChildren<Canvas>();
            }

            if (dialogueCanvas != null)
            {
                // 确保是World Space模式
                dialogueCanvas.renderMode = RenderMode.WorldSpace;

                // 添加或获取NPCDialogueCanvas组件
                npcDialogueCanvas = dialogueCanvas.GetComponent<NPCDialogueCanvas>();
                if (npcDialogueCanvas == null)
                {
                    npcDialogueCanvas = dialogueCanvas.gameObject.AddComponent<NPCDialogueCanvas>();
                }

                // 配置Canvas跟随和旋转
                npcDialogueCanvas.SetTargetNPC(transform);
                npcDialogueCanvas.SetOffset(canvasOffset);
                npcDialogueCanvas.followSpeed = followSpeed;
                npcDialogueCanvas.rotateSpeed = rotateSpeed;

                Debug.Log($"[NPCDialogueSetup] Canvas设置完成: {dialogueCanvas.name}");
            }
            else
            {
                Debug.LogWarning("[NPCDialogueSetup] 未找到Canvas");
            }
        }

        /// <summary>
        /// 设置UI
        /// </summary>
        private void SetupUI()
        {
            if (dialogueCanvas != null)
            {
                // 添加或获取DialogueInstanceUI组件
                dialogueInstanceUI = dialogueCanvas.GetComponent<DialogueInstanceUI>();
                if (dialogueInstanceUI == null)
                {
                    dialogueInstanceUI = dialogueCanvas.gameObject.AddComponent<DialogueInstanceUI>();
                }

                // 注册角色头像
                if (!string.IsNullOrEmpty(characterName) && characterAvatar != null)
                {
                    dialogueInstanceUI.RegisterCharacterAvatar(characterName, characterAvatar);
                }

                Debug.Log("[NPCDialogueSetup] UI设置完成");
            }
        }

        /// <summary>
        /// 设置对话实例
        /// </summary>
        private void SetupDialogueInstance()
        {
            if (DialogueSystemManager.Instance != null && dialogueInstanceUI != null)
            {
                // 创建对话实例
                dialogueInstance = DialogueSystemManager.Instance.CreateDialogueInstance(dialogueInstanceUI, gameObject);

                if (dialogueInstance != null)
                {
                    Debug.Log($"[NPCDialogueSetup] 对话实例创建成功: {dialogueInstance.InstanceId}");
                }
            }
            else
            {
                Debug.LogWarning("[NPCDialogueSetup] 无法创建对话实例");
            }
        }

        /// <summary>
        /// 设置触发器
        /// </summary>
        private void SetupTrigger()
        {
            // 添加或获取DialogueTriggerMulti组件
            dialogueTrigger = GetComponent<DialogueTriggerMulti>();
            if (dialogueTrigger == null)
            {
                dialogueTrigger = gameObject.AddComponent<DialogueTriggerMulti>();
            }

            // 配置触发器
            dialogueTrigger.SetDialogueId(dialogueId);
            dialogueTrigger.SetDialogueUI(dialogueInstanceUI);
            dialogueTrigger.SetCharacterInfo(characterName, characterAvatar);

            // 设置交互距离（通过反射或公共方法）
            // 注意：这里需要根据实际需求调整

            Debug.Log("[NPCDialogueSetup] 触发器设置完成");
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 手动触发对话
        /// </summary>
        public void TriggerDialogue()
        {
            if (dialogueTrigger != null)
            {
                dialogueTrigger.TriggerDialogue();
            }
            else if (dialogueInstance != null)
            {
                dialogueInstance.StartDialogue(dialogueId);
            }
        }

        /// <summary>
        /// 设置对话ID
        /// </summary>
        public void SetDialogueId(string id)
        {
            dialogueId = id;
            if (dialogueTrigger != null)
            {
                dialogueTrigger.SetDialogueId(id);
            }
        }

        /// <summary>
        /// 更新Canvas偏移
        /// </summary>
        public void UpdateCanvasOffset(Vector3 newOffset)
        {
            canvasOffset = newOffset;
            if (npcDialogueCanvas != null)
            {
                npcDialogueCanvas.SetOffset(newOffset);
            }
        }

        /// <summary>
        /// 获取对话实例
        /// </summary>
        public DialogueInstance GetDialogueInstance()
        {
            return dialogueInstance;
        }

        /// <summary>
        /// 获取对话UI
        /// </summary>
        public DialogueInstanceUI GetDialogueUI()
        {
            return dialogueInstanceUI;
        }

        #endregion
    }
}