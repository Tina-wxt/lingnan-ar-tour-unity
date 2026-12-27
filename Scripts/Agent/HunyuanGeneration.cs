using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

namespace Agent
{
    public class HunyuanGeneration : MonoBehaviour
    {
        [Header("API 配置")]
        [SerializeField] private string apiKey = "YOUR_HUNYUAN_API_KEY"; // 请在 Inspector 中设置
        [SerializeField] private string baseUrl = "https://api.ai3d.cloud.tencent.com/v1/ai3d";
        
        [Header("AI 3D 生成参数")]
        [SerializeField] private string prompt = "小狗";

        // 请求数据结构
        [Serializable]
        private class AI3DSubmitRequest
        {
            public string Prompt;
        }

        // 响应数据结构（根据实际API响应调整）
        [Serializable]
        private class AI3DSubmitResponse
        {
            public string RequestId;
            public string Status;
            public string Message;
        }

        void Start()
        {
            // 开始生成AI 3D模型
            StartCoroutine(SubmitAI3DGeneration());
        }

        /// <summary>
        /// 提交AI 3D生成任务
        /// </summary>
        IEnumerator SubmitAI3DGeneration()
        {
            // 构建请求对象
            var requestBody = new AI3DSubmitRequest
            {
                Prompt = prompt
            };

            // 序列化为 JSON
            string jsonBody = JsonConvert.SerializeObject(requestBody);
            
            Debug.Log("发送AI 3D生成请求...");
            Debug.Log($"请求URL: {baseUrl}/submit");
            Debug.Log($"请求体: {jsonBody}");
            
            // 创建 Web 请求
            string url = $"{baseUrl}/submit";
            using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
            {
                // 设置请求头
                request.SetRequestHeader("Authorization", apiKey);
                request.SetRequestHeader("Content-Type", "application/json");
                
                // 设置请求体
                byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                
                // 发送请求
                yield return request.SendWebRequest();
                
                // 处理响应
                if (request.isHttpError || request.isNetworkError)
                {
                    Debug.LogError($"AI 3D生成请求失败！\n错误: {request.error}\n响应: {request.downloadHandler.text}");
                    OnAI3DGenerationError(request.error);
                }
                else
                {
                    string jsonResponse = request.downloadHandler.text;
                    Debug.Log($"AI 3D生成请求成功！\n响应: {jsonResponse}");
                    
                    try
                    {
                        // 反序列化响应
                        var response = JsonConvert.DeserializeObject<AI3DSubmitResponse>(jsonResponse);
                        
                        if (response != null && !string.IsNullOrEmpty(response.RequestId))
                        {
                            Debug.Log($"任务提交成功！RequestId: {response.RequestId}");
                            OnAI3DGenerationSuccess(response.RequestId);
                            
                            // 可选：轮询查询任务状态
                            // StartCoroutine(QueryAI3DStatus(response.RequestId));
                        }
                        else
                        {
                            Debug.LogWarning("响应中未找到 RequestId");
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"解析响应失败: {e.Message}\n原始响应: {jsonResponse}");
                    }
                }
            }
        }

        /// <summary>
        /// 查询AI 3D生成任务状态
        /// </summary>
        IEnumerator QueryAI3DStatus(string requestId)
        {
            string url = $"{baseUrl}/query?RequestId={requestId}";
            
            using (UnityWebRequest request = new UnityWebRequest(url, "GET"))
            {
                request.SetRequestHeader("Authorization", apiKey);
                request.SetRequestHeader("Content-Type", "application/json");
                request.downloadHandler = new DownloadHandlerBuffer();
                
                yield return request.SendWebRequest();
                
                if (request.isHttpError || request.isNetworkError)
                {
                    Debug.LogError($"查询状态失败: {request.error}");
                }
                else
                {
                    string jsonResponse = request.downloadHandler.text;
                    Debug.Log($"查询状态响应: {jsonResponse}");
                    
                    // 解析状态并决定是否继续轮询
                    // 根据实际API响应结构解析
                }
            }
        }

        /// <summary>
        /// AI 3D生成成功回调
        /// </summary>
        private void OnAI3DGenerationSuccess(string requestId)
        {
            Debug.Log($"AI 3D模型生成任务已提交，RequestId: {requestId}");
            
            // 可以在这里触发事件或通知其他方法
            // EventManager.Instance.OnAI3DGenerated?.Invoke(requestId);
        }

        /// <summary>
        /// AI 3D生成错误回调
        /// </summary>
        private void OnAI3DGenerationError(string error)
        {
            Debug.LogError($"AI 3D生成失败: {error}");
            
            // 可以在这里显示错误提示或通知UI
        }

        void Update()
        {
            
        }

        // ==================== 公共方法 ====================

        /// <summary>
        /// 使用自定义提示词生成AI 3D模型
        /// </summary>
        public void GenerateAI3DWithPrompt(string customPrompt)
        {
            this.prompt = customPrompt;
            StartCoroutine(SubmitAI3DGeneration());
        }

        /// <summary>
        /// 使用自定义API Key生成AI 3D模型
        /// </summary>
        public void GenerateAI3DWithApiKey(string customApiKey, string customPrompt)
        {
            this.apiKey = customApiKey;
            this.prompt = customPrompt;
            StartCoroutine(SubmitAI3DGeneration());
        }

        /// <summary>
        /// 查询指定任务的状态
        /// </summary>
        public void QueryStatus(string requestId)
        {
            StartCoroutine(QueryAI3DStatus(requestId));
        }
    }
}