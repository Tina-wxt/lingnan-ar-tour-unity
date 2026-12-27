using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VRTK;
/// <summary>
/// 用于监听和记录VR控制器射线的各种交互事件
/// 并在指针悬浮时改变对象颜色
/// </summary>
public class pointerChangerColor : MonoBehaviour
{
    /// <summary>
    /// 是否显示悬停状态事件
    /// 如果为true，则会监听并处理指针的悬停事件
    /// </summary>
    public bool showHoverState = false;

    /// <summary>
    /// 指针悬浮时对象显示的颜色
    /// </summary>
    public Color hoverColor = Color.yellow;

    /// <summary>
    /// 存储对象的原始颜色，用于指针离开时恢复
    /// Key: 对象的Transform，Value: 原始颜色
    /// </summary>
    private Dictionary<Transform, Color> originalColors = new Dictionary<Transform, Color>();

    /// <summary>
    /// 初始化方法
    /// 在脚本启动时调用，用于设置控制器事件监听器
    /// </summary>
    private void Start()
    {
        // 检查当前游戏对象是否包含必需的VRTK_DestinationMarker组件
        if (GetComponent<VRTK_DestinationMarker>() == null)
        {
            // 如果缺少组件，输出错误信息并返回
            VRTK_Logger.Error(VRTK_Logger.GetCommonMessage(VRTK_Logger.CommonMessageKeys.REQUIRED_COMPONENT_MISSING_FROM_GAMEOBJECT, "VRTK_ControllerPointerEvents_ListenerExample", "VRTK_DestinationMarker", "the Controller Alias"));
            return;
        }

        // 设置控制器事件监听器
        // 监听指针进入目标对象事件
        GetComponent<VRTK_DestinationMarker>().DestinationMarkerEnter += new DestinationMarkerEventHandler(DoPointerIn);
        // 如果启用了悬停状态显示，则监听指针悬停事件
        if (showHoverState)
        {
            GetComponent<VRTK_DestinationMarker>().DestinationMarkerHover += new DestinationMarkerEventHandler(DoPointerHover);
        }
        // 监听指针离开目标对象事件
        GetComponent<VRTK_DestinationMarker>().DestinationMarkerExit += new DestinationMarkerEventHandler(DoPointerOut);
        // 监听指针设置目标位置事件
        GetComponent<VRTK_DestinationMarker>().DestinationMarkerSet += new DestinationMarkerEventHandler(DoPointerDestinationSet);
    }

    /// <summary>
    /// 调试日志输出方法
    /// 将指针事件的详细信息输出到控制台
    /// </summary>
    /// <param name="index">控制器的索引标识</param>
    /// <param name="action">执行的动作类型（如：POINTER IN、POINTER OUT等）</param>
    /// <param name="target">目标对象的Transform组件</param>
    /// <param name="raycastHit">射线碰撞信息</param>
    /// <param name="distance">指针与目标的距离</param>
    /// <param name="tipPosition">指针尖端的位置坐标</param>
    private void DebugLogger(uint index, string action, Transform target, RaycastHit raycastHit, float distance, Vector3 tipPosition)
    {
        // 获取目标对象名称，如果目标为空则显示"<NO VALID TARGET>"
        string targetName = (target ? target.name : "<NO VALID TARGET>");
        // 获取碰撞体名称，如果碰撞体为空则显示"<NO VALID COLLIDER>"
        string colliderName = (raycastHit.collider ? raycastHit.collider.name : "<NO VALID COLLIDER>");
        // 输出详细的调试信息到控制台
        VRTK_Logger.Info("Controller on index '" + index + "' is " + action + " at a distance of " + distance + " on object named [" + targetName + "] on the collider named [" + colliderName + "] - the pointer tip position is/was: " + tipPosition);
    }

    /// <summary>
    /// 指针进入目标对象事件处理方法
    /// 当VR控制器的指针进入到一个可交互对象时触发
    /// 改变对象颜色为悬停颜色
    /// </summary>
    /// <param name="sender">事件发送者对象</param>
    /// <param name="e">目标标记事件参数，包含控制器引用、目标对象、碰撞信息等</param>
    private void DoPointerIn(object sender, DestinationMarkerEventArgs e)
    {
        // 调用调试日志记录方法，记录指针进入事件
        DebugLogger(VRTK_ControllerReference.GetRealIndex(e.controllerReference), "POINTER IN", e.target, e.raycastHit, e.distance, e.destinationPosition);

        // 改变对象颜色
        ChangeObjectColor(e.target, hoverColor);
    }

    /// <summary>
    /// 射线离开目标对象事件处理方法
    /// 当VR控制器的射线离开一个可交互对象时触发
    /// 恢复对象的原始颜色
    /// </summary>
    /// <param name="sender">事件发送者对象</param>
    /// <param name="e">目标标记事件参数，包含控制器引用、目标对象、碰撞信息等</param>
    private void DoPointerOut(object sender, DestinationMarkerEventArgs e)
    {
        // 调用调试日志记录方法，记录射线离开事件
        DebugLogger(VRTK_ControllerReference.GetRealIndex(e.controllerReference), "POINTER OUT", e.target, e.raycastHit, e.distance, e.destinationPosition);

        // 恢复对象颜色
        RestoreObjectColor(e.target);
    }

    /// <summary>
    /// 射线悬停事件处理方法
    /// 当VR控制器的射线悬停在一个可交互对象上时持续触发
    /// 只有在showHoverState设置为true时才会监听此事件
    /// </summary>
    /// <param name="sender">事件发送者对象</param>
    /// <param name="e">目标标记事件参数，包含控制器引用、目标对象、碰撞信息等</param>
    private void DoPointerHover(object sender, DestinationMarkerEventArgs e)
    {
        // 调用调试日志记录方法，记录指针悬停事件
        DebugLogger(VRTK_ControllerReference.GetRealIndex(e.controllerReference), "POINTER HOVER", e.target, e.raycastHit, e.distance, e.destinationPosition);
    }

    /// <summary>
    /// 射线目标设置事件处理方法
    /// 当VR控制器的射线设置目标位置时触发（如用于传送或放置物体时）
    /// </summary>
    /// <param name="sender">事件发送者对象</param>
    /// <param name="e">目标标记事件参数，包含控制器引用、目标对象、碰撞信息等</param>
    private void DoPointerDestinationSet(object sender, DestinationMarkerEventArgs e)
    {
        DebugLogger(VRTK_ControllerReference.GetRealIndex(e.controllerReference), "POINTER DESTINATION", e.target, e.raycastHit, e.distance, e.destinationPosition);
    }

    /// <summary>
    /// 改变对象颜色的方法
    /// 保存对象的原始颜色，然后应用新的颜色
    /// </summary>
    /// <param name="target">目标对象的Transform组件</param>
    /// <param name="newColor">要应用的新颜色</param>
    private void ChangeObjectColor(Transform target, Color newColor)
    {
        if (target == null) return;

        // 获取目标对象的Renderer组件
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null && renderer.material != null)
        {
            // 保存原始颜色（如果还没有保存过）
            if (!originalColors.ContainsKey(target))
            {
                originalColors[target] = renderer.material.color;
            }
            // 应用新的颜色
            renderer.material.color = newColor;
        }
    }

    /// <summary>
    /// 恢复对象原始颜色的方法
    /// 从字典中获取原始颜色并应用到对象上
    /// </summary>
    /// <param name="target">目标对象的Transform组件</param>
    private void RestoreObjectColor(Transform target)
    {
        if (target == null) return;

        // 获取目标对象的Renderer组件
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null && renderer.material != null)
        {
            // 如果字典中保存了该对象的原始颜色，则恢复它
            if (originalColors.ContainsKey(target))
            {
                renderer.material.color = originalColors[target];
                originalColors.Remove(target);
            }
        }
    }
}