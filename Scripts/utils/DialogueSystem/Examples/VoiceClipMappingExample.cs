using UnityEngine;
using DialogueSystem;

namespace DialogueSystem.Examples
{
    /// <summary>
    /// 音频映射配置使用示例
    /// </summary>
    public class VoiceClipMappingExample : MonoBehaviour
    {
        [Header("示例配置")]
        [SerializeField] private DialogueConfigLoader configLoader;
        [SerializeField] private AudioSource testAudioSource;

        [Header("测试数据")]
        [SerializeField] private string testVoiceName = "shopkeeper_001";

        void Start()
        {
            if (configLoader == null)
            {
                Debug.LogError("请先在Inspector中配置DialogueConfigLoader");
                return;
            }

            // 加载对话配置
            var dialogues = configLoader.LoadAllData();

            Debug.Log($"成功加载 {dialogues.Count} 条对话配置");

            // 遍历所有对话，检查音频配置
            foreach (var dialogue in dialogues.Values)
            {
                if (!string.IsNullOrEmpty(dialogue.voiceClipName))
                {
                    bool hasAudio = dialogue.voiceClip != null;
                    string status = hasAudio ? "✅" : "❌";
                    Debug.Log($"{status} 对话ID: {dialogue.dialogueId}, 配音: {dialogue.voiceClipName}");
                }
            }
        }

        /// <summary>
        /// 测试播放指定配音
        /// </summary>
        [ContextMenu("测试播放指定配音")]
        public void TestPlayVoice()
        {
            if (testAudioSource == null)
            {
                Debug.LogError("请先配置testAudioSource");
                return;
            }

            // 加载对话配置
            var dialogues = configLoader.LoadAllData();

            // 查找包含指定配音的对话
            foreach (var dialogue in dialogues.Values)
            {
                if (dialogue.voiceClipName == testVoiceName)
                {
                    if (dialogue.voiceClip != null)
                    {
                        testAudioSource.clip = dialogue.voiceClip;
                        testAudioSource.Play();
                        Debug.Log($"正在播放: {dialogue.voiceClip.name}");
                    }
                    else
                    {
                        Debug.LogError($"未找到配音: {testVoiceName}");
                    }
                    return;
                }
            }

            Debug.LogError($"未找到配音名称为 {testVoiceName} 的对话");
        }

        /// <summary>
        /// 打印所有已配置的音频映射
        /// </summary>
        [ContextMenu("打印所有音频映射")]
        public void PrintAllVoiceMappings()
        {
            var dialogues = configLoader.LoadAllData();

            Debug.Log("=== 所有音频映射 ===");

            int count = 0;
            foreach (var dialogue in dialogues.Values)
            {
                if (!string.IsNullOrEmpty(dialogue.voiceClipName))
                {
                    count++;
                    bool hasAudio = dialogue.voiceClip != null;
                    string status = hasAudio ? "✅ 已配置" : "❌ 未配置";
                    Debug.Log($"{count}. {status} - {dialogue.voiceClipName}");
                }
            }

            Debug.Log($"总计: {count} 个音频映射");
        }

        /// <summary>
        /// 检查配置是否完整
        /// </summary>
        [ContextMenu("检查配置完整性")]
        public void CheckConfiguration()
        {
            var dialogues = configLoader.LoadAllData();

            int total = 0;
            int configured = 0;
            int missing = 0;

            foreach (var dialogue in dialogues.Values)
            {
                if (!string.IsNullOrEmpty(dialogue.voiceClipName))
                {
                    total++;
                    if (dialogue.voiceClip != null)
                    {
                        configured++;
                    }
                    else
                    {
                        missing++;
                        Debug.LogWarning($"缺失音频: {dialogue.voiceClipName} (对话ID: {dialogue.dialogueId})");
                    }
                }
            }

            Debug.Log($"=== 配置检查结果 ===");
            Debug.Log($"总计音频: {total}");
            Debug.Log($"已配置: {configured} ✅");
            Debug.Log($"缺失: {missing} ❌");

            if (missing == 0)
            {
                Debug.Log("🎉 所有音频配置完整！");
            }
            else
            {
                Debug.LogWarning($"⚠️ 有 {missing} 个音频未配置，请检查Inspector中的Voice Clip Mappings");
            }
        }
    }
}