using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimController : MonoBehaviour
{
    [Header("参数名称")]
    public string[] paramName;
    
    private Animator animator;
    
    
    void Start()
    {
        animator = GetComponent<Animator>();
    
        // 添加调试检查
        if (animator == null)
        {
            Debug.LogError("未找到Animator组件！请确保游戏对象上有Animator组件");
            return;
        }
    }

    void Update()
    {
        if (Input.GetKey(KeyCode.T))
        {
            animator.SetBool(paramName[0],true);
        }
        if (Input.GetKey(KeyCode.F))
        {
            animator.SetBool(paramName[0],false);
        }
    }
    
    // 在动画片段中添加动画事件
    public void OnAnimationStart()
    {
        Debug.Log("动画开始播放");
    }

    public void OnAnimationEnd()
    {
        Debug.Log("动画播放结束");
    }

    
    // 播放指定动画状态
    public void PlayAnimation(string stateName)
    {
        animator.Play(stateName);
    }
    
    // 使用触发器过渡
    public void TriggerAnimation(string triggerName)
    {
        animator.SetTrigger(triggerName);
    }
    
    // 使用布尔值控制
    public void SetBoolParameter(string paramName, bool value)
    {
        animator.SetBool(paramName, value);
    }
    
    // 使用浮点数控制（如速度）
    public void SetFloatParameter(string paramName, float value)
    {
        animator.SetFloat(paramName, value);
    }
    
    // 使用整数控制
    public void SetIntParameter(string paramName, int value)
    {
        animator.SetInteger(paramName, value);
    }
    
}
