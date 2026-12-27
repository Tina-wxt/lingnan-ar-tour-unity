using UnityEngine;
using UnityEngine.Windows.Speech;
using UnityEngine.UI;

public class VoiceRecognition : MonoBehaviour
{
    [Header("UI显示")]
    [Tooltip("拖入用于显示识别结果的Text组件")]
    public Text displayText;
    
    [Header("控制按钮")]
    [Tooltip("拖入开始语音识别的按钮")]
    public Button startButton;
    
    [Tooltip("拖入停止语音识别的按钮")]
    public Button stopButton;
    
    [Header("识别设置")]
    [Tooltip("是否在识别开始时清空文本")]
    public bool clearTextOnStart = true;
    
    [Tooltip("识别结果的自动清空时间（秒），0表示不清空")]
    public float autoClearTime = 0f;
    
    [Tooltip("是否自动启动识别")]
    public bool autoStartOnAwake = false;
    
    [Tooltip("显示模式：累积模式显示所有内容，实时模式只显示最新内容")]
    public DisplayMode displayMode = DisplayMode.Cumulative;
    
    public enum DisplayMode
    {
        Cumulative,    // 累积模式：显示所有识别的内容
        RealTime       // 实时模式：只显示当前正在说的内容
    }
    
    private DictationRecognizer dictationRecognizer;
    private string fullText = "";          // 累积的识别文本
    private string currentHypothesis = ""; // 当前临时识别文本
    private float lastResultTime = 0f;
    private bool isRecognizing = false;

    void Start()
    {
        // 初始化Text组件
        if (displayText == null)
        {
            displayText = GetComponent<Text>();
            if (displayText == null)
            {
                Debug.LogWarning("未找到Text组件，请在Inspector中手动拖入！");
            }
        }
        
        // 清空初始文本
        if (clearTextOnStart && displayText != null)
        {
            displayText.text = "等待语音输入...";
        }
        
        // 创建听写识别器
        try
        {
            dictationRecognizer = new DictationRecognizer();
            
            // 注册事件
            dictationRecognizer.DictationResult += OnDictationResult;
            dictationRecognizer.DictationHypothesis += OnDictationHypothesis;
            dictationRecognizer.DictationComplete += OnDictationComplete;
            dictationRecognizer.DictationError += OnDictationError;
            
            Debug.Log("语音识别器已初始化");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"语音识别初始化失败: {e.Message}");
        }
        
        // 绑定按钮事件
        if (startButton != null)
        {
            startButton.onClick.AddListener(StartRecognition);
        }
        else
        {
            Debug.LogWarning("未设置开始按钮，请在Inspector中拖入Button组件");
        }
        
        if (stopButton != null)
        {
            stopButton.onClick.AddListener(StopRecognition);
        }
        else
        {
            Debug.LogWarning("未设置停止按钮，请在Inspector中拖入Button组件");
        }
        
        // 更新按钮状态
        UpdateButtonStates();
        
        // 自动启动识别
        if (autoStartOnAwake)
        {
            StartRecognition();
        }
    }

    /// <summary>
    /// 开始语音识别
    /// </summary>
    public void StartRecognition()
    {
        if (dictationRecognizer == null)
        {
            Debug.LogError("语音识别器未初始化");
            return;
        }
        
        if (dictationRecognizer.Status == SpeechSystemStatus.Running)
        {
            Debug.Log("语音识别已在运行中");
            return;
        }
        
        try
        {
            dictationRecognizer.Start();
            isRecognizing = true;
            
            // 清空文本
            if (clearTextOnStart)
            {
                fullText = "";
                currentHypothesis = "";
                if (displayText != null)
                {
                    displayText.text = "正在听，请说话...";
                }
            }
            
            UpdateButtonStates();
            Debug.Log("语音识别已启动");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"启动语音识别失败: {e.Message}");
        }
    }

    /// <summary>
    /// 停止语音识别
    /// </summary>
    public void StopRecognition()
    {
        if (dictationRecognizer == null)
        {
            Debug.LogError("语音识别器未初始化");
            return;
        }
        
        if (!(dictationRecognizer.Status == SpeechSystemStatus.Running))
        {
            Debug.Log("语音识别未在运行");
            return;
        }
        
        try
        {
            dictationRecognizer.Stop();
            isRecognizing = false;
            currentHypothesis = "";
            
            // 显示最终结果
            UpdateDisplayText();
            
            UpdateButtonStates();
            Debug.Log("语音识别已停止");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"停止语音识别失败: {e.Message}");
        }
    }

    /// <summary>
    /// 更新按钮状态
    /// </summary>
    private void UpdateButtonStates()
    {
        if (startButton != null)
        {
            startButton.interactable = !isRecognizing;
        }
        
        if (stopButton != null)
        {
            stopButton.interactable = isRecognizing;
        }
    }

    /// <summary>
    /// 更新显示文本
    /// </summary>
    private void UpdateDisplayText()
    {
        if (displayText == null) return;
        
        switch (displayMode)
        {
            case DisplayMode.Cumulative:
                // 累积模式：显示所有识别内容
                if (currentHypothesis.Length > 0)
                {
                    displayText.text = fullText + currentHypothesis;
                }
                else
                {
                    displayText.text = fullText;
                }
                break;
                
            case DisplayMode.RealTime:
                // 实时模式：只显示当前正在说的内容
                if (currentHypothesis.Length > 0)
                {
                    displayText.text = currentHypothesis;
                }
                else if (fullText.Length > 0)
                {
                    displayText.text = fullText;
                }
                else if (isRecognizing)
                {
                    displayText.text = "正在听，请说话...";
                }
                else
                {
                    displayText.text = "等待语音输入...";
                }
                break;
        }
    }

    /// <summary>
    /// 实时识别结果（临时结果）- 这就是实时更新的关键
    /// </summary>
    private void OnDictationHypothesis(string text)
    {
        currentHypothesis = text;
        UpdateDisplayText();
        Debug.Log($"临时识别: {text}");
    }

    /// <summary>
    /// 最终识别结果
    /// </summary>
    private void OnDictationResult(string text, ConfidenceLevel confidence)
    {
        fullText += text; // 累积识别文本
        lastResultTime = Time.time;
        currentHypothesis = ""; // 清空临时识别
        
        UpdateDisplayText();
        Debug.Log($"识别完成: {text} (置信度: {confidence})");
    }

    /// <summary>
    /// 识别完成事件
    /// </summary>
    private void OnDictationComplete(DictationCompletionCause cause)
    {
        if (cause != DictationCompletionCause.Complete)
        {
            Debug.LogWarning($"识别完成原因: {cause}");
            
            // 如果是因为超时，自动停止
            if (cause == DictationCompletionCause.TimeoutExceeded)
            {
                Debug.Log("识别超时，自动停止");
                isRecognizing = false;
                currentHypothesis = "";
                UpdateDisplayText();
                UpdateButtonStates();
            }
        }
        else
        {
            Debug.Log("识别正常完成");
        }
    }

    /// <summary>
    /// 识别错误事件
    /// </summary>
    private void OnDictationError(string error, int hresult)
    {
        Debug.LogError($"语音识别错误: {error} (错误代码: {hresult})");
        
        isRecognizing = false;
        currentHypothesis = "";
        
        if (displayText != null)
        {
            displayText.text = $"识别错误: {error}";
        }
        
        UpdateButtonStates();
    }

    void Update()
    {
        // 自动清空功能
        if (autoClearTime > 0 && Time.time - lastResultTime > autoClearTime && fullText.Length > 0)
        {
            fullText = "";
            currentHypothesis = "";
            UpdateDisplayText();
        }
    }

    void OnDestroy()
    {
        // 停止并释放识别器
        if (dictationRecognizer != null)
        {
            if (dictationRecognizer.Status == SpeechSystemStatus.Running)
            {
                dictationRecognizer.Stop();
            }
            
            dictationRecognizer.DictationResult -= OnDictationResult;
            dictationRecognizer.DictationHypothesis -= OnDictationHypothesis;
            dictationRecognizer.DictationComplete -= OnDictationComplete;
            dictationRecognizer.DictationError -= OnDictationError;
            
            dictationRecognizer.Dispose();
            dictationRecognizer = null;
        }
        
        // 移除按钮事件监听
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(StartRecognition);
        }
        
        if (stopButton != null)
        {
            stopButton.onClick.RemoveListener(StopRecognition);
        }
    }
    
    /// <summary>
    /// 清空识别文本内容
    /// </summary>
    public void ClearText()
    {
        fullText = "";
        currentHypothesis = "";
        lastResultTime = 0f;
        UpdateDisplayText();
    }
    
    /// <summary>
    /// 重新启动识别
    /// </summary>
    public void RestartRecognition()
    {
        StopRecognition();
        StartRecognition();
    }
    
    /// <summary>
    /// 获取当前识别状态
    /// </summary>
    public bool IsRecognizing()
    {
        return isRecognizing;
    }
    
    /// <summary>
    /// 获取当前识别的完整文本
    /// </summary>
    public string GetFullText()
    {
        return fullText;
    }
    
    /// <summary>
    /// 获取当前临时识别文本
    /// </summary>
    public string GetCurrentHypothesis()
    {
        return currentHypothesis;
    }
}