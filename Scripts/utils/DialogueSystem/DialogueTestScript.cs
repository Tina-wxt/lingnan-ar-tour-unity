using UnityEngine;

namespace DialogueSystem
{
    /// <summary>
    /// 对话系统测试脚本
    /// 用于测试对话系统的基本功能
    /// </summary>
    public class DialogueTestScript : MonoBehaviour
    {
        [Header("测试配置")]
        [SerializeField] private string testDialogueId = "001";
        [SerializeField] private KeyCode testKey = KeyCode.T;

        private void Update()
        {
            // 按T键测试对话
            if (Input.GetKeyDown(testKey))
            {
                TestDialogue();
            }
        }

        /// <summary>
        /// 测试对话系统
        /// </summary>
        [ContextMenu("测试对话 (001)")]
        public void TestDialogue()
        {
            Debug.Log("========== 开始对话测试 ==========");

            // 检查系统是否就绪
            if (DialogueSystemController.Instance == null)
            {
                Debug.LogError("DialogueSystemController 不存在！");
                return;
            }

            if (!DialogueSystemController.Instance.IsSystemReady())
            {
                Debug.LogError("对话系统未就绪！");
                return;
            }

            Debug.Log("对话系统就绪，开始测试对话...");

            // 打印系统状态
            DialogueSystemController.Instance.PrintSystemStatus();

            // 打印所有对话ID
            DialogueSystemController.Instance.PrintAllDialogueIds();

            // 开始对话
            DialogueSystemController.Instance.StartDialogue(testDialogueId);

            Debug.Log("========== 对话测试启动完成 ==========");
        }

        /// <summary>
        /// 测试特定对话ID
        /// </summary>
        public void TestDialogue(string dialogueId)
        {
            Debug.Log($"========== 开始测试对话 {dialogueId} ==========");
            DialogueSystemController.Instance.StartDialogue(dialogueId);
        }

        /// <summary>
        /// 测试好感度系统
        /// </summary>
        [ContextMenu("测试好感度系统")]
        public void TestAffectionSystem()
        {
            Debug.Log("========== 测试好感度系统 ==========");

            if (DialogueSystemController.Instance == null) return;

            // 获取店主好感度
            int affection = DialogueSystemController.Instance.GetAffection("店主");
            Debug.Log($"当前店主好感度: {affection}");

            // 增加好感度
            DialogueSystemController.Instance.AddAffection("店主", 10);
            affection = DialogueSystemController.Instance.GetAffection("店主");
            Debug.Log($"增加10后店主好感度: {affection}");

            // 打印所有好感度
            DialogueSystemController.Instance.PrintAllAffections();

            Debug.Log("========== 好感度系统测试完成 ==========");
        }

        /// <summary>
        /// 测试存档系统
        /// </summary>
        [ContextMenu("测试存档系统")]
        public void TestSaveSystem()
        {
            Debug.Log("========== 测试存档系统 ==========");

            if (DialogueSystemController.Instance == null) return;

            // 保存数据
            DialogueSystemController.Instance.SaveData();
            Debug.Log("数据已保存");

            // 修改数据
            DialogueSystemController.Instance.SetVariable("testVar", 123);
            Debug.Log("已设置测试变量");

            // 加载数据
            DialogueSystemController.Instance.LoadData();
            Debug.Log("数据已加载");

            // 获取变量
            int testVar = DialogueSystemController.Instance.GetVariable<int>("testVar", 0);
            Debug.Log($"测试变量值: {testVar}");

            Debug.Log("========== 存档系统测试完成 ==========");
        }

        /// <summary>
        /// 重置所有数据
        /// </summary>
        [ContextMenu("重置所有数据")]
        public void ResetAllData()
        {
            Debug.Log("========== 重置所有数据 ==========");

            if (DialogueSystemController.Instance == null) return;

            DialogueSystemController.Instance.ResetAllData();
            Debug.Log("所有数据已重置");

            Debug.Log("========== 数据重置完成 ==========");
        }

        /// <summary>
        /// 打印当前对话信息
        /// </summary>
        [ContextMenu("打印当前对话信息")]
        public void PrintCurrentDialogue()
        {
            Debug.Log("========== 当前对话信息 ==========");

            if (DialogueSystemController.Instance == null) return;

            bool isActive = DialogueSystemController.Instance.IsDialogueActive();
            Debug.Log($"对话激活: {isActive}");

            if (isActive)
            {
                var currentDialogue = DialogueSystemController.Instance.GetCurrentDialogue();
                if (currentDialogue != null)
                {
                    Debug.Log($"对话ID: {currentDialogue.dialogueId}");
                    Debug.Log($"说话者: {currentDialogue.speaker}");
                    Debug.Log($"内容: {currentDialogue.content}");
                    Debug.Log($"下个对话ID: {currentDialogue.nextDialogueId}");
                    Debug.Log($"选项数量: {currentDialogue.options?.Count ?? 0}");
                }
            }

            Debug.Log("========== 当前对话信息结束 ==========");
        }
    }
}