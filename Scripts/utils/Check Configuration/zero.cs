using System.Collections;
using UnityEngine;

public class zero : MonoBehaviour
{
    [Header("配置设置")]
    [Tooltip("是否启用显卡检测")]
    public bool enableGPUDetection = true;
    
    [Tooltip("最低要求的显卡型号")]
    public GPURequirement minimumGPURequirement = GPURequirement.RTX3050;
    
    [Tooltip("如果没有达到最低显卡要求是否退出游戏")]
    public bool quitIfBelowRequirement = true;
    
    [Tooltip("显示调试信息")]
    public bool showDebugInfo = true;

    public enum GPURequirement
    {
        GTX1050 = 1, GTX1060 = 2, GTX1650 = 3, GTX1660 = 4,
        RTX2050 = 5, RTX3050 = 6, RTX3050Ti = 7, RTX2060 = 8,
        RTX2070 = 9, RTX2080 = 10, RTX3060 = 11, RTX3070 = 12,
        RTX3080 = 13, RTX3090 = 14, RTX4060 = 15, RTX4070 = 16,
        RTX4080 = 17, RTX4090 = 18, Unknown = 0
    }

    void Start()
    {
        if (!enableGPUDetection)
        {
            DebugLog("显卡检测已禁用");
            return;
        }
        CheckGPUConfiguration();
    }

    void CheckGPUConfiguration()
    {
        string currentGPU = SystemInfo.graphicsDeviceName;
        GPURequirement currentGPULevel = GetGPULevel(currentGPU);
        
        if (showDebugInfo)
        {
            Debug.Log($"显卡: {currentGPU}");
            Debug.Log($"检测等级: {currentGPULevel}, 最低要求: {minimumGPURequirement}");
        }

        if ((int)currentGPULevel >= (int)minimumGPURequirement)
        {
            Debug.Log($"✅ 显卡配置符合要求");
        }
        else
        {
            Debug.LogError($"❌ 显卡配置不符合要求: {currentGPU}");
            if (quitIfBelowRequirement)
                StartCoroutine(QuitGame());
        }
    }

    GPURequirement GetGPULevel(string gpuName)
    {
        if (string.IsNullOrEmpty(gpuName))
            return GPURequirement.Unknown;

        string upperGPU = gpuName.ToUpper();

        // 从高到低检查
        if (upperGPU.Contains("4090")) return GPURequirement.RTX4090;
        if (upperGPU.Contains("4080")) return GPURequirement.RTX4080;
        if (upperGPU.Contains("4070")) return GPURequirement.RTX4070;
        if (upperGPU.Contains("4060")) return GPURequirement.RTX4060;
        if (upperGPU.Contains("3090")) return GPURequirement.RTX3090;
        if (upperGPU.Contains("3080")) return GPURequirement.RTX3080;
        if (upperGPU.Contains("3070")) return GPURequirement.RTX3070;
        if (upperGPU.Contains("3060")) return GPURequirement.RTX3060;
        if (upperGPU.Contains("2080")) return GPURequirement.RTX2080;
        if (upperGPU.Contains("2070")) return GPURequirement.RTX2070;
        if (upperGPU.Contains("2060")) return GPURequirement.RTX2060;
        if (upperGPU.Contains("3050TI")) return GPURequirement.RTX3050Ti;
        if (upperGPU.Contains("3050")) return GPURequirement.RTX3050;
        if (upperGPU.Contains("2050")) return GPURequirement.RTX2050;
        if (upperGPU.Contains("1660")) return GPURequirement.GTX1660;
        if (upperGPU.Contains("1650")) return GPURequirement.GTX1650;
        if (upperGPU.Contains("1060")) return GPURequirement.GTX1060;
        if (upperGPU.Contains("1050")) return GPURequirement.GTX1050;

        return GPURequirement.Unknown;
    }

    void DebugLog(string message)
    {
        if (showDebugInfo)
            Debug.Log(message);
    }

    IEnumerator QuitGame()
    {
        Debug.Log("游戏将在3秒后退出...");
        yield return new WaitForSeconds(3);
        Application.Quit();
    }
}