using UnityEngine;
using Valve.VR;
using Valve.VR.InteractionSystem;

public class SteamVRCollectionDebug : MonoBehaviour
{
    public bool enableDebug = true;
    
    void Update()
    {
        if (!enableDebug) return;
        
        // 每60帧（约1秒）输出一次基本信息
        if (Time.frameCount % 60 == 0)
        {
            Debug.Log("=== SteamVR 系统状态 ===");
            Debug.Log($"SteamVR.instance: {(SteamVR.instance != null ? "✓" : "✗")}");
            Debug.Log($"OpenVR.System: {(OpenVR.System != null ? "✓" : "✗")}");
            
            // 检查所有设备
            int deviceCount = 0;
            for (uint i = 0; i < OpenVR.k_unMaxTrackedDeviceCount; i++)
            {
                var device = SteamVR_Controller.Input((int)i);
                if (device.valid)
                {
                    deviceCount++;
                    string deviceType = i == OpenVR.k_unTrackedDeviceIndex_Hmd ? "HMD" : "Controller";
                    Debug.Log($"设备 {i}: {deviceType} (有效)");
                }
            }
            Debug.Log($"总设备数: {deviceCount}");
            
            // 检查Hand组件
            Hand[] hands = FindObjectsOfType<Hand>();
            Debug.Log($"场景中Hand组件数量: {hands.Length}");
            foreach (var hand in hands)
            {
                Debug.Log($"  Hand: {hand.name}, 控制器索引: {(hand.controller != null ? hand.controller.index.ToString() : "null")}, 当前持有: {(hand.currentAttachedObject != null ? hand.currentAttachedObject.name : "无")}");
            }
            
            Debug.Log("======================");
        }
        
        // 检测所有按键（用于调试）
        for (uint i = 0; i < OpenVR.k_unMaxTrackedDeviceCount; i++)
        {
            var device = SteamVR_Controller.Input((int)i);
            
            if (!device.valid)
                continue;
            
            if (i == OpenVR.k_unTrackedDeviceIndex_Hmd)
                continue;
            
            // 检测所有按键
            if (device.GetPressDown(Valve.VR.EVRButtonId.k_EButton_ApplicationMenu))
            {
                Debug.Log($"🔴 菜单键被按下 - 设备 {i}");
            }
            
            if (device.GetPressDown(Valve.VR.EVRButtonId.k_EButton_Grip))
            {
                Debug.Log($"🟢 Grip键被按下 - 设备 {i}");
            }
            
            if (device.GetPressDown(Valve.VR.EVRButtonId.k_EButton_SteamVR_Trigger))
            {
                Debug.Log($"🔵 Trigger键被按下 - 设备 {i}");
            }
            
            if (device.GetPressDown(Valve.VR.EVRButtonId.k_EButton_SteamVR_Touchpad))
            {
                Debug.Log($"🟡 Touchpad键被按下 - 设备 {i}");
            }
        }
    }
}