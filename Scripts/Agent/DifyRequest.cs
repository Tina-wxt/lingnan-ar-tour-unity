using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;
using System.Text;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.ComponentModel;
using System.Timers;

public class DifyRequest : MonoBehaviour
{
    [Header("API 配置")]
    public string apiKey = "YOUR_DIFY_API_KEY";
    public string apiUrl = "https://api.dify.ai/v1/chat-messages";

    [Header("UI 引用")]
    [Tooltip("AI输出文本框")]
    public Text agentText;    
    [Tooltip("预设的图片")]
    public Texture2D[] presetImage;
    [Tooltip("图片展示位")] 
    public RawImage imageDisplay;
    [Tooltip("发送按钮")]
    public Button sendButton;   
    [Tooltip("语言识别的内容")] public Text languageText;
    [Tooltip("引导词")] public string[] userPrompt;
    [Tooltip("引导词按钮")] public Button[] guideButton;

    [Header("动画控制")]
    [Tooltip("角色动画器")]
    public Animator characterAnimator;
    [Tooltip("打字速度（秒/字符）")]
    public float typingSpeed = 0.05f;

    // 保存对话 ID
    private string conversationId = "";
    private bool isShowDialogueButton = true;
    private int showImage = 0;

    void Start()
    {
        if (sendButton != null)
        {
            sendButton.onClick.AddListener(OnSendButtonClick);
        }
    }

    public void OnSendButtonClick()
    {
        string userPrompt = languageText.text;
        print("发送内容：" + userPrompt);
        if (!string.IsNullOrEmpty(userPrompt))
        {
            StartCoroutine(CallDifyApi(userPrompt));
            agentText.text = "正在连接 Dify...";
            DisableButton();
        }
    }

    public void OnGuideButton_1_Click()
    {
        print("发送内容：" + userPrompt[0]);
        if (!string.IsNullOrEmpty(userPrompt[0]))
        {
            StartCoroutine(CallDifyApi(userPrompt[0]));
            agentText.text = "正在连接 Dify...";
            DisableButton();
        }
        showImage = 0;
    }

    public void OnGuideButton_2_Click()
    {
        print("发送内容：" + userPrompt[1]);
        if (!string.IsNullOrEmpty(userPrompt[1]))
        {
            StartCoroutine(CallDifyApi(userPrompt[1]));
            agentText.text = "正在连接 Dify...";
            DisableButton();
        }
        showImage = 1;
    }
    
    public void OnGuideButton_3_Click()
    {
        print("发送内容：" + userPrompt[2]);
        if (!string.IsNullOrEmpty(userPrompt[2]))
        {
            StartCoroutine(CallDifyApi(userPrompt[2]));
            agentText.text = "正在连接 Dify...";
            DisableButton();
        }
        showImage = 2;
    }
    
    private void EnableButton()
    {
        sendButton.interactable = true;
        if (guideButton == null)
        {
            print("请确保引导词按钮已设置");
            return;
        }
        guideButton[0].interactable = true;
        guideButton[1].interactable = true;
        guideButton[2].interactable = true;
    }
    
    private void DisableButton()
    {
        sendButton.interactable = false;
        if (guideButton == null) 
        {
            print("请确保引导词按钮已设置");
            return;
        }
        guideButton[0].interactable = false;
        guideButton[1].interactable = false;
        guideButton[2].interactable = false;
    }

    // 逐字显示文字效果
    IEnumerator TypewriterEffect(string fullText)
    {
        // 开始对话动画
        if (characterAnimator != null)
        {
            characterAnimator.SetBool("isDialogue", true);
        }
        
        // 清空当前文本
        agentText.text = "";
        
        // 逐字显示
        foreach (char character in fullText)
        {
            agentText.text += character;
            yield return new WaitForSeconds(typingSpeed);
        }
        
        // 结束对话动画
        if (characterAnimator != null)
        {
            characterAnimator.SetBool("isDialogue", false);
        }
    }

    IEnumerator CallDifyApi(string prompt)
    {
        var requestData = new
        {
            inputs = new Dictionary<string, string>(),
            query = prompt,
            response_mode = "blocking",
            conversation_id = conversationId,
            user = "unity_user_123"
        };

        string jsonPayload = JsonConvert.SerializeObject(requestData);

        using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            
            request.SetRequestHeader("Authorization", "Bearer " + apiKey);
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            bool hasError = false;
            #if UNITY_2020_1_OR_NEWER
                if (request.result != UnityWebRequest.Result.Success) hasError = true;
            #else
                if (request.isNetworkError || request.isHttpError) hasError = true;
            #endif

            if (!hasError)
            {
                string jsonResponse = request.downloadHandler.text;
                try
                {
                    var responseObj = JsonConvert.DeserializeObject<DifyResponseData>(jsonResponse);
                    conversationId = responseObj.conversation_id;

                    // 开始逐字显示文字
                    StartCoroutine(TypewriterEffect(responseObj.answer));

                    // 显示预设图片
                    if (presetImage != null && presetImage.Length > showImage && showImage >= 0)
                    {
                        imageDisplay.texture = presetImage[showImage];
                    }
                }
                catch (System.Exception e)
                {
                    agentText.text = "解析失败: " + e.Message;
                }
            }
            else
            {
                Debug.LogError("API 错误: " + request.error);
                agentText.text = "网络错误或 API 拒绝访问: " + request.error;
            }
        }

        EnableButton();
        showImage = -1;
    }
}

public class DifyResponseData
{
    public string answer;
    public string conversation_id;
}