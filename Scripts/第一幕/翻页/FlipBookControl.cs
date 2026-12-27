using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VRTK;

public class FlipBookControl : MonoBehaviour
{
    [Header("材质获取")]
    [Tooltip("获取翻页手札材质")]
    public MeshRenderer FlipBookMeshRender;
    
    [Header("翻页设置")]
    [Tooltip("抓取手札后，设置翻页动画的时间,默认2秒")]
    public float pickUpFlipBookAnimationTime = 2f;
    [Tooltip("放下手札后，设置翻页动画的时间,默认0.5秒")]
    public float putDownflipBookAnimationTime = 0.5f;
    [Tooltip("最大翻页数")]
    public int maxFlipCount = 3;

    private int FlipCounter = 0;// 翻页计数器
    private bool isPickUpBook = false;// 是否拿起手札
    private bool isAnimating = false; // 是否正在动画中
    private Coroutine currentAnimationCoroutine; // 当前动画协程
    
    // 角度范围定义
    private readonly float angle1Min = 10f;
    private readonly float angle1Max = 170f;
    private readonly float angle2Min = 10f;
    private readonly float angle2Max = 169f;
    private readonly float angle3Min = 10f;
    private readonly float angle3Max = 168f;
    
    
    private VRTK_ControllerEvents controller;

    private void OnEnable()
    {
        // 订阅 VRTK 事件，当可交互对象被抓取和停止抓取时触发
        GetComponent<VRTK_InteractableObject>().InteractableObjectGrabbed += OnGrab;
        GetComponent<VRTK_InteractableObject>().InteractableObjectUngrabbed += OnUngrab;
    }
    
    private void OnGrab(object sender, InteractableObjectEventArgs e)
    {
        isPickUpBook = true;
        // 监听抓取时手柄的扳机事件
        StartCoroutine(getParentVrtkController());// 开启协程
        print("抓取祖父手札");
    }
    
    private IEnumerator getParentVrtkController()
    {
        yield return new WaitForSeconds(0); 
        controller =  transform.parent?.parent?.GetComponent<VRTK_ControllerEvents>();
        if (controller == null)
        {
            print("可交互对象附加点的子对象：未获取VRTK控制器");
        }
        else
        {
            // 订阅 VRTK 事件，当扳机按下时触发
            controller.TriggerPressed += OnTriggerPress;
        }

    }
    
    private void OnTriggerPress(object sender, ControllerInteractionEventArgs e)
    {
        // 检查是否正在动画中
        if (isAnimating)
        {
            print("动画正在进行中，请等待");
            return;
        }
        // 检查是否达到最大翻页数
        if (FlipCounter >= maxFlipCount)
        {
            print("已经翻到最后一页");
            return;
        }

        VRTK_ControllerHaptics.TriggerHapticPulse(VRTK_ControllerReference.GetControllerReference(gameObject),1);// 手柄震动
        // 使用协程实现翻页动画, 根据翻页计数器执行相应的动画
        switch (FlipCounter)
        {
            case 0:
                currentAnimationCoroutine = StartCoroutine(AnimateAngleCoroutine("_Angle3", angle3Max, angle3Min, pickUpFlipBookAnimationTime, true));
                break;
            case 1:
                currentAnimationCoroutine = StartCoroutine(AnimateAngleCoroutine("_Angle2", angle2Max, angle2Min, pickUpFlipBookAnimationTime, true));
                break;
            case 2:
                currentAnimationCoroutine = StartCoroutine(AnimateAngleCoroutine("_Angle1", angle1Max, angle1Min, pickUpFlipBookAnimationTime, true));
                break;
        }

    }

    private void OnUngrab(object sender, InteractableObjectEventArgs e)
    {
        isPickUpBook = false;
        // 停止 VRTK控制器 扳机事件订阅
        if (controller != null)
        {
            controller.TriggerPressed -= OnTriggerPress;
        }
        
        // 停止当前动画
        if (currentAnimationCoroutine != null)
        {
            StopCoroutine(currentAnimationCoroutine);
            currentAnimationCoroutine = null;
            isAnimating = false;
        }
        
        // 获取当前角度值
        float currentAngle1 = FlipBookMeshRender.material.GetFloat("_Angle1");
        float currentAngle2 = FlipBookMeshRender.material.GetFloat("_Angle2");
        float currentAngle3 = FlipBookMeshRender.material.GetFloat("_Angle3");
        
        // 从当前值恢复到初始状态
        StartCoroutine(AnimateAngleCoroutine("_Angle1", currentAngle1, angle1Max, putDownflipBookAnimationTime, false));
        StartCoroutine(AnimateAngleCoroutine("_Angle2", currentAngle2, angle2Max, putDownflipBookAnimationTime + 0.1f, false));
        StartCoroutine(AnimateAngleCoroutine("_Angle3", currentAngle3, angle3Max, putDownflipBookAnimationTime + 0.2f, false));
        
       
        print("放下手札，当前翻页计数器为：0");

    }
    
    // 使用协程实现翻页动画
    private IEnumerator AnimateAngleCoroutine(string angleName,float fromValue, float toValue, float duration,bool isAddFlipCounter)
    {
        isAnimating = true;
        
        float elapsedTime = 0f;
    
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsedTime / duration);// 计算进度 (0 到 1)
            float currentValue = Mathf.Lerp(fromValue, toValue, progress);// 使用 Lerp 计算当前值
            
            FlipBookMeshRender.material.SetFloat(angleName, currentValue);// 每帧更新shader参数，修改翻页手札的材质 shaderlab中Properties的角度参数
            yield return null; // 等待下一帧
        }
        // 确保最终值精确设置
        FlipBookMeshRender.material.SetFloat(angleName, toValue);
        
        // 动画完成后更新计数器
        if (isAddFlipCounter)
        {
            FlipCounter++;
            print($"翻页完成，当前翻页计数器为：{FlipCounter}");
        }
        else
        {
            FlipCounter = 0;
        }
        
        isAnimating = false;
        currentAnimationCoroutine = null;
    }
    
    private void OnDisable()
    {
        GetComponent<VRTK_InteractableObject>().InteractableObjectGrabbed -= OnGrab;
        GetComponent<VRTK_InteractableObject>().InteractableObjectUngrabbed -= OnUngrab;
        
        // 清理
        if (controller != null)
        {
            controller.TriggerPressed -= OnTriggerPress;
        }
    }

}
