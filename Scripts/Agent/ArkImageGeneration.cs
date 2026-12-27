using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;           // ✅ 添加这一行
using UnityEngine.Networking;
using System.Collections;
using Newtonsoft.Json;


// 豆包 Seedream 5.0 图片生成 API
// 对应 curl：https://ark.cn-beijing.volces.com/api/v3/images/generations
public class ArkImageGeneration : MonoBehaviour
{
    // 【必填】在这里填入你的 API Key
    public string ARK_API_KEY = "8cdaba72-a7f4-472c-9865-193cd66da3e8";
    
    // 模型名称
    public string model = "doubao-seedream-5-0-260128";
    
    // 提示词
    public string prompt = "星际穿越，黑洞，黑洞里冲出一辆快支离破碎的复古列车，抢视觉冲击力，电影大片，末日既视感，动感，对比色，oc渲染，光线追踪，动态模糊，景深，超现实主义，深蓝，画面通过细腻的丰富的色彩层次塑造主体与场景，质感真实，暗黑风背景的光影效果营造出氛围，整体兼具艺术幻想感，夸张的广角透视效果，耀光，反射，极致的光影，强引力，吞噬";


    // 可选：RawImage组件，用于显示生成的图片
    public RawImage displayImage;

    void Start()
    {
        Debug.Log("========== ArkImageGeneration 开始 ==========");
        
        // ✅ 添加空值检查，避免在编辑器中报错
        if (Application.isPlaying)
        {
            // StartCoroutine(GenerateImage());
        }
    }

    IEnumerator GenerateImage()
    {
        Debug.Log("✅ 开始生成图片");
        
        string url = "https://ark.cn-beijing.volces.com/api/v3/images/generations";

        // ====================== 构建请求体 ======================
        var requestData = new
        {
            model = this.model,
            prompt = this.prompt,
            sequential_image_generation = "disabled",
            response_format = "url",
            size = "2K",
            stream = false,
            watermark = true
        };

        string jsonBody = JsonConvert.SerializeObject(requestData);
        Debug.Log("✅ 请求体构建完成");
        
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        // ====================== 创建请求 ======================
        UnityWebRequest request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Authorization", "Bearer " + ARK_API_KEY);
        request.SetRequestHeader("Content-Type", "application/json");

        Debug.Log("✅ 开始发送网络请求");
        yield return request.SendWebRequest();
        Debug.Log("✅ 网络请求完成");

        // ====================== 处理响应 ======================
        if (!request.isNetworkError && !request.isHttpError)
        {
            Debug.Log("✅ 图片生成成功");
            string result = request.downloadHandler.text;
            
            try
            {
                Debug.Log("✅ 开始解析JSON");
                var responseObj = JsonConvert.DeserializeObject<ImageGenerationResponse>(result);
                
                // 获取图片URL
                string imageUrl = responseObj.data[0].url;
                
                Debug.Log("========== 图片URL ==========");
                Debug.Log(imageUrl);
                Debug.Log("==============================");

                // 下载并显示图片
                if (displayImage != null)
                {
                    StartCoroutine(DownloadAndDisplayImage(imageUrl));
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("❌ 解析错误：" + e.Message);
                Debug.LogError("❌ 完整JSON：" + result);
            }
        }
        else
        {
            Debug.LogError("❌ 图片生成失败");
            Debug.LogError("❌ 错误信息：" + request.error);
            Debug.LogError("❌ 响应内容：" + request.downloadHandler.text);
        }
    }

    // 下载并显示图片
    IEnumerator DownloadAndDisplayImage(string imageUrl)
    {
        Debug.Log("✅ 开始下载图片：" + imageUrl);
        
        UnityWebRequest imageRequest = UnityWebRequestTexture.GetTexture(imageUrl);
        yield return imageRequest.SendWebRequest();

        if (!imageRequest.isNetworkError && !imageRequest.isHttpError)
        {
            Debug.Log("✅ 图片下载成功");
            Texture2D texture = ((DownloadHandlerTexture)imageRequest.downloadHandler).texture;
            
            // ✅ 添加空值检查
            if (displayImage != null)
            {
                displayImage.texture = texture;
            }
        }
        else
        {
            Debug.LogError("❌ 图片下载失败：" + imageRequest.error);
        }
    }

    // JSON 解析类定义
    [System.Serializable]
    public class ImageGenerationResponse
    {
        public int created;
        public ImageData[] data;
    }

    [System.Serializable]
    public class ImageData
    {
        public string url;
        public string b64_json;
    }
}