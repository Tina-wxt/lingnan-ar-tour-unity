using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using Object = UnityEngine.Object;

namespace DialogueSystem
{
    /// <summary>
    /// 音频映射配置辅助工具（编辑器专用）
    /// </summary>
    public class VoiceClipMappingHelper : EditorWindow
    {
        private DialogueConfigLoader configLoader;
        private Vector2 scrollPosition;

        [MenuItem("Dialogue System/音频映射配置助手")]
        public static void ShowWindow()
        {
            GetWindow<VoiceClipMappingHelper>("音频映射配置");
        }

        private void OnGUI()
        {
            GUILayout.Label("对话音频映射配置助手", EditorStyles.boldLabel);
            GUILayout.Space(10);

            // 选择DialogueConfigLoader
            configLoader = (DialogueConfigLoader)EditorGUILayout.ObjectField(
                "配置加载器:",
                configLoader,
                typeof(DialogueConfigLoader),
                true);

            GUILayout.Space(10);

            if (configLoader == null)
            {
                EditorGUILayout.HelpBox("请先选择一个DialogueConfigLoader组件", MessageType.Info);
                return;
            }

            // 显示当前配置
            GUILayout.Label("当前音频映射配置:", EditorStyles.boldLabel);
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            UnityEditor.SerializedObject serializedObject = new UnityEditor.SerializedObject(configLoader);
            UnityEditor.SerializedProperty mappingsProperty = serializedObject.FindProperty("voiceClipMappings");

            if (mappingsProperty != null)
            {
                // 自定义绘制音频映射列表
                DrawVoiceClipMappings(mappingsProperty);
            }

            EditorGUILayout.EndScrollView();

            // 操作按钮
            GUILayout.Space(10);
            GUILayout.Label("快速操作:", EditorStyles.boldLabel);

            if (GUILayout.Button("从Project选中项添加音频"))
            {
                AddSelectedAudioClips();
            }

            if (GUILayout.Button("自动扫描Resources中的音频"))
            {
                ScanResourcesAudioClips();
            }

            if (GUILayout.Button("创建示例映射"))
            {
                CreateExampleMappings();
            }

            if (GUILayout.Button("清空所有映射"))
            {
                if (EditorUtility.DisplayDialog("确认", "确定要清空所有音频映射吗？", "确定", "取消"))
                {
                    ClearAllMappings();
                }
            }

            // 应用更改
            if (GUI.changed)
            {
                serializedObject?.ApplyModifiedProperties();
                if (configLoader != null)
                {
                    EditorUtility.SetDirty(configLoader);
                }
            }
        }

        /// <summary>
        /// 自定义绘制音频映射列表
        /// </summary>
        private void DrawVoiceClipMappings(UnityEditor.SerializedProperty property)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // 显示数组大小
            EditorGUI.BeginChangeCheck();
            int newSize = EditorGUILayout.IntField("音频映射数量", property.arraySize);
            if (EditorGUI.EndChangeCheck())
            {
                property.arraySize = newSize;
            }

            EditorGUILayout.Space();

            // 绘制每个元素
            for (int i = 0; i < property.arraySize; i++)
            {
                UnityEditor.SerializedProperty element = property.GetArrayElementAtIndex(i);
                UnityEditor.SerializedProperty voiceNameProp = element.FindPropertyRelative("voiceName");
                UnityEditor.SerializedProperty voiceClipProp = element.FindPropertyRelative("voiceClip");

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"[{i}]", GUILayout.Width(30));

                EditorGUI.BeginChangeCheck();

                // 绘制VoiceClip
                Object newClip = EditorGUILayout.ObjectField(
                    voiceClipProp.objectReferenceValue,
                    typeof(AudioClip),
                    false,
                    GUILayout.Width(200));

                // 如果AudioClip改变，自动更新VoiceName
                if (EditorGUI.EndChangeCheck())
                {
                    if (newClip != null)
                    {
                        // 自动设置VoiceName为AudioClip的名称
                        voiceNameProp.stringValue = newClip.name;
                    }
                    voiceClipProp.objectReferenceValue = newClip;
                }

                // 显示VoiceName（只读，自动从AudioClip名称获取）
                EditorGUILayout.LabelField("Voice Name: " + voiceNameProp.stringValue, EditorStyles.boldLabel);

                // 删除按钮
                if (GUILayout.Button("×", GUILayout.Width(25)))
                {
                    property.DeleteArrayElementAtIndex(i);
                    i--;
                    continue;
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// 从Project选中的AudioClip添加
        /// </summary>
        private void AddSelectedAudioClips()
        {
            Object[] selectedObjects = Selection.GetFiltered(typeof(AudioClip), SelectionMode.Assets);

            if (selectedObjects.Length == 0)
            {
                EditorUtility.DisplayDialog("提示", "请在Project窗口中先选中要添加的AudioClip文件", "确定");
                return;
            }

            UnityEditor.SerializedObject serializedObject = new UnityEditor.SerializedObject(configLoader);
            UnityEditor.SerializedProperty mappingsProperty = serializedObject.FindProperty("voiceClipMappings");

            int oldSize = mappingsProperty.arraySize;
            mappingsProperty.arraySize += selectedObjects.Length;

            for (int i = 0; i < selectedObjects.Length; i++)
            {
                AudioClip clip = selectedObjects[i] as AudioClip;
                if (clip != null)
                {
                    UnityEditor.SerializedProperty element = mappingsProperty.GetArrayElementAtIndex(oldSize + i);
                    // 自动使用AudioClip的名称作为VoiceName
                    element.FindPropertyRelative("voiceName").stringValue = clip.name;
                    element.FindPropertyRelative("voiceClip").objectReferenceValue = clip;
                }
            }

            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(configLoader);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog("完成", $"已添加 {selectedObjects.Length} 个音频映射", "确定");
        }

        /// <summary>
        /// 扫描Resources中的音频文件
        /// </summary>
        private void ScanResourcesAudioClips()
        {
            if (configLoader == null)
            {
                EditorUtility.DisplayDialog("错误", "请先选择一个DialogueConfigLoader组件", "确定");
                return;
            }

            string[] audioGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources" });

            if (audioGuids.Length == 0)
            {
                EditorUtility.DisplayDialog("提示", "在Resources文件夹中未找到音频文件", "确定");
                return;
            }

            UnityEditor.SerializedObject serializedObject = new UnityEditor.SerializedObject(configLoader);
            UnityEditor.SerializedProperty mappingsProperty = serializedObject.FindProperty("voiceClipMappings");

            int oldSize = mappingsProperty.arraySize;
            mappingsProperty.arraySize += audioGuids.Length;

            for (int i = 0; i < audioGuids.Length; i++)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(audioGuids[i]);
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);

                if (clip != null)
                {
                    UnityEditor.SerializedProperty element = mappingsProperty.GetArrayElementAtIndex(oldSize + i);
                    // 使用AudioClip的名称作为VoiceName
                    element.FindPropertyRelative("voiceName").stringValue = clip.name;
                    element.FindPropertyRelative("voiceClip").objectReferenceValue = clip;
                }
            }

            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(configLoader);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog("完成", $"已扫描并添加 {audioGuids.Length} 个音频映射", "确定");
        }

        /// <summary>
        /// 创建示例映射（空模板）
        /// </summary>
        private void CreateExampleMappings()
        {
            if (configLoader == null)
            {
                EditorUtility.DisplayDialog("错误", "请先选择一个DialogueConfigLoader组件", "确定");
                return;
            }

            UnityEditor.SerializedObject serializedObject = new UnityEditor.SerializedObject(configLoader);
            UnityEditor.SerializedProperty mappingsProperty = serializedObject.FindProperty("voiceClipMappings");

            int oldSize = mappingsProperty.arraySize;
            mappingsProperty.arraySize += 6;

            for (int i = 0; i < 6; i++)
            {
                UnityEditor.SerializedProperty element = mappingsProperty.GetArrayElementAtIndex(oldSize + i);
                element.FindPropertyRelative("voiceName").stringValue = "";
                element.FindPropertyRelative("voiceClip").objectReferenceValue = null;
            }

            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(configLoader);

            EditorUtility.DisplayDialog("完成", "已创建6个空映射模板，请拖入AudioClip，VoiceName将自动设置", "确定");
        }

        /// <summary>
        /// 清空所有映射
        /// </summary>
        private void ClearAllMappings()
        {
            if (configLoader == null)
            {
                EditorUtility.DisplayDialog("错误", "请先选择一个DialogueConfigLoader组件", "确定");
                return;
            }

            if (!EditorUtility.DisplayDialog("确认", "确定要清空所有音频映射吗？", "确定", "取消"))
            {
                return;
            }

            UnityEditor.SerializedObject serializedObject = new UnityEditor.SerializedObject(configLoader);
            UnityEditor.SerializedProperty mappingsProperty = serializedObject.FindProperty("voiceClipMappings");
            mappingsProperty.ClearArray();

            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(configLoader);
            AssetDatabase.SaveAssets();
        }
    }

    /// <summary>
    /// 自定义编辑器，在Inspector中显示更多信息
    /// </summary>
    [UnityEditor.CustomEditor(typeof(DialogueConfigLoader))]
    public class DialogueConfigLoaderEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            GUILayout.Space(10);
            EditorGUILayout.HelpBox(
                "使用说明:\\n" +
                "1. 确保useResourcesLoading为false\\n" +
                "2. 在Voice Clip Mappings中拖入AudioClip，VoiceName会自动设置为AudioClip的名称\\n" +
                "3. CSV中的配音文件名必须与AudioClip名称一致\\n" +
                "4. 点击菜单 Dialogue System/音频映射配置助手 快速配置",
                MessageType.Info);

            if (GUILayout.Button("打开音频映射配置助手"))
            {
                VoiceClipMappingHelper.ShowWindow();
            }
        }
    }
}