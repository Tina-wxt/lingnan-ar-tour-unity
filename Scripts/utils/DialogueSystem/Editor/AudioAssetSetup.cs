#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// 音频资源设置工具
    /// 帮助将音频文件从Assets/Audio/Videos/复制到Resources/Audio/Voices/
    /// </summary>
    public class AudioAssetSetup
    {
        private const string SourceAudioPath = "Assets/Audio/Videos";
        private const string TargetAudioPath = "Assets/Resources/Audio/Voices";

        [MenuItem("Dialogue System/Setup Audio Assets/复制音频文件到Resources目录")]
        public static void CopyAudioFilesToResources()
        {
            try
            {
                string sourcePath = Path.Combine(Application.dataPath, "Audio/Videos");
                string targetPath = Path.Combine(Application.dataPath, "Resources/Audio/Voices");

                // 检查源目录是否存在
                if (!Directory.Exists(sourcePath))
                {
                    EditorUtility.DisplayDialog("错误", $"找不到源音频目录: {sourcePath}", "确定");
                    return;
                }

                // 创建目标目录
                if (!Directory.Exists(targetPath))
                {
                    Directory.CreateDirectory(targetPath);
                    AssetDatabase.Refresh();
                }

                // 获取所有音频文件
                string[] audioFiles = Directory.GetFiles(sourcePath, "*.mp3");

                if (audioFiles.Length == 0)
                {
                    EditorUtility.DisplayDialog("提示", "没有找到MP3音频文件", "确定");
                    return;
                }

                // 复制文件
                int copiedCount = 0;
                foreach (string sourceFile in audioFiles)
                {
                    string fileName = Path.GetFileName(sourceFile);
                    string targetFile = Path.Combine(targetPath, fileName);

                    // 检查目标文件是否已存在
                    if (!File.Exists(targetFile))
                    {
                        File.Copy(sourceFile, targetFile);
                        copiedCount++;
                        Debug.Log($"已复制: {fileName}");
                    }
                    else
                    {
                        Debug.Log($"文件已存在，跳过: {fileName}");
                    }
                }

                // 刷新资源数据库
                AssetDatabase.Refresh();

                EditorUtility.DisplayDialog("完成", $"成功复制 {copiedCount} 个音频文件到 {TargetAudioPath}", "确定");
                Debug.Log($"[AudioAssetSetup] 音频文件复制完成，共复制 {copiedCount} 个文件");
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("错误", $"复制音频文件失败: {e.Message}", "确定");
                Debug.LogError($"[AudioAssetSetup] 复制音频文件失败: {e.Message}");
            }
        }

        [MenuItem("Dialogue System/Setup Audio Assets/检查音频资源")]
        public static void CheckAudioAssets()
        {
            string targetPath = Path.Combine(Application.dataPath, "Resources/Audio/Voices");

            if (!Directory.Exists(targetPath))
            {
                EditorUtility.DisplayDialog("检查结果", "Resources/Audio/Voices 目录不存在\n请先执行'复制音频文件到Resources目录'", "确定");
                return;
            }

            string[] audioFiles = Directory.GetFiles(targetPath, "*.mp3");
            string message = $"Resources/Audio/Voices 目录中有 {audioFiles.Length} 个音频文件：\n\n";

            foreach (string file in audioFiles)
            {
                message += $"- {Path.GetFileName(file)}\n";
            }

            EditorUtility.DisplayDialog("检查结果", message, "确定");
        }

        [MenuItem("Dialogue System/Setup Audio Assets/删除Resources中的音频文件")]
        public static void DeleteAudioFilesFromResources()
        {
            if (!EditorUtility.DisplayDialog("确认", "确定要删除Resources/Audio/Voices目录中的所有音频文件吗？", "确定", "取消"))
            {
                return;
            }

            try
            {
                string targetPath = Path.Combine(Application.dataPath, "Resources/Audio/Voices");

                if (!Directory.Exists(targetPath))
                {
                    EditorUtility.DisplayDialog("提示", "Resources/Audio/Voices 目录不存在", "确定");
                    return;
                }

                string[] audioFiles = Directory.GetFiles(targetPath, "*.mp3");
                int deletedCount = 0;

                foreach (string file in audioFiles)
                {
                    File.Delete(file);
                    deletedCount++;
                    Debug.Log($"已删除: {Path.GetFileName(file)}");
                }

                AssetDatabase.Refresh();

                EditorUtility.DisplayDialog("完成", $"成功删除 {deletedCount} 个音频文件", "确定");
                Debug.Log($"[AudioAssetSetup] 音频文件删除完成，共删除 {deletedCount} 个文件");
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("错误", $"删除音频文件失败: {e.Message}", "确定");
                Debug.LogError($"[AudioAssetSetup] 删除音频文件失败: {e.Message}");
            }
        }
    }
}
#endif