using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 榫卯凿的刀片
/// 检测切割速度和方向
/// </summary>
public class ChiselBlade : MonoBehaviour
{
    [Header("设置")]
    [Tooltip("是否启用调试显示")]
    public bool showDebug = false;

    private Vector3 lastPosition;
    private Vector3 velocity;

    void Start()
    {
        lastPosition = transform.position;
    }

    void Update()
    {
        // 计算当前速度
        Vector3 currentPosition = transform.position;
        velocity = (currentPosition - lastPosition) / Time.deltaTime;
        lastPosition = currentPosition;

        if (showDebug)
        {
            Debug.Log($"[ChiselBlade] 速度: {velocity.magnitude:F2} m/s");
        }
    }

    /// <summary>
    /// 获取当前运动速度
    /// </summary>
    public Vector3 GetVelocity()
    {
        return velocity;
    }

    /// <summary>
    /// 获取速度大小
    /// </summary>
    public float GetSpeed()
    {
        return velocity.magnitude;
    }
}