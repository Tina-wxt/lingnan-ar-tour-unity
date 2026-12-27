using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VRTK;

/// <summary>
/// 枪的控制
/// </summary>
public class SingleGunControl : MonoBehaviour
{
    private VRTK_ControllerEvents controller;

    private void Awake()
    {
        // 找控制事件的组件
        controller = GetComponent<VRTK_ControllerEvents>();
    }

    private void OnEnable()
    {
        // 注册触发器按下事件
       controller.TriggerPressed += OnTriggerPress;
    }

    private void OnDisable()
    {
        // 取消注册触发器按下事件
        controller.TriggerPressed -= OnTriggerPress;
    }

    // 按下扳机键时执行
    // ReSharper disable Unity.PerformanceAnalysis
    private void OnTriggerPress(object sender, ControllerInteractionEventArgs e)
    {
        // e.touchpadAngle 触摸角度
        Debug.LogFormat("{0}--{1}",sender,e.touchpadAngle);
        
    }

    private void Update()
    {
        if (controller.triggerPressed)
        {
            print("按住扳机键");
        }
    }
}
