using UnityEngine;
using VRTK;

/// <summary>
/// 玩家身体跟随器
/// 让物体的Y轴旋转跟随玩家的Y轴旋转（转身），但不跟随X/Z轴旋转（低头抬头）
/// </summary>
public class PlayerBodyFollow : MonoBehaviour
{
    [Header("跟随设置")]
    [Tooltip("是否跟随玩家移动")]
    public bool followPosition = true;
    
    [Tooltip("是否跟随玩家Y轴旋转（转身）")]
    public bool followRotation = true;
    
    [Tooltip("是否启用调试日志")]
    public bool enableDebugLog = false;

    public Transform headset;
    public Transform playArea;
    private float currentYRotation;

    private void Start()
    {
        // 获取头显和PlayArea
        // headset = VRTK_DeviceFinder.HeadsetTransform();
        // playArea = VRTK_DeviceFinder.PlayAreaTransform();

        if (headset == null)
        {
            Debug.LogError("[PlayerBodyFollow] 未找到头显！");
            enabled = false;
            return;
        }

        if (playArea == null)
        {
            Debug.LogError("[PlayerBodyFollow] 未找到PlayArea！");
            enabled = false;
            return;
        }

        // 初始化Y轴旋转
        currentYRotation = GetHeadsetYRotation();

        if (enableDebugLog)
        {
            Debug.Log("[PlayerBodyFollow] 初始化成功");
        }
    }

    private void Update()
    {
        if (headset == null || playArea == null)
        {
            return;
        }

        // 跟随玩家移动
        if (followPosition)
        {
            transform.position = new Vector3(
                headset.position.x,
                transform.position.y,  // 保持原来的Y高度
                headset.position.z
            );
        }

        // 跟随玩家Y轴旋转
        if (followRotation)
        {
            float targetYRotation = GetHeadsetYRotation();
            transform.rotation = Quaternion.Euler(0, targetYRotation, 0);
        }
    }

    /// <summary>
    /// 获取头显的Y轴旋转（欧拉角）
    /// </summary>
    private float GetHeadsetYRotation()
    {
        Vector3 eulerAngles = headset.rotation.eulerAngles;
        return eulerAngles.y;
    }
}