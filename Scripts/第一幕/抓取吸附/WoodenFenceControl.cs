using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VRTK;

/// <summary>
/// 木栅控制
/// </summary>
public class WoodenFenceControl : MonoBehaviour
{
    private VRTK_ControllerEvents controller;
    public float pullForce = 1f;
    
  

    private void OnEnable()
    {
        // 捡木栅后 设置子物体 最后启用当前脚本
        controller = GetComponentInParent<VRTK_ControllerEvents>();
        if (controller == null)
        {
            this.enabled = false;
            return;
        }
        // 注册触发器按下事件
        controller.TriggerPressed += OnTriggerPress;
    }

    private void OnDisable()
    {
        if (controller == null)
        {
            return;
        }
        // 取消注册触发器按下事件
        controller.TriggerPressed -= OnTriggerPress;
    }

    // 按下扳机键时执行
    // ReSharper disable Unity.PerformanceAnalysis
    private void OnTriggerPress(object sender, ControllerInteractionEventArgs e)
    {
        print("手柄震动");
        //手柄震动
       VRTK_ControllerHaptics.TriggerHapticPulse(VRTK_ControllerReference.GetControllerReference(gameObject),pullForce);
        
    }

}
