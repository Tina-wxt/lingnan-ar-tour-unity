using UnityEngine;
using Valve.VR.InteractionSystem;
using System.Collections;
using Valve.VR;
using VRTK;

/// <summary>
/// 收藏系统输入控制器
/// 统一处理所有输入（键盘、鼠标、VR手柄）
/// 符合MVC架构中的Controller层
/// </summary>
public class CollectionInputController : MonoBehaviour
{
    /// <summary>
    /// 单例实例，提供全局唯一访问点
    /// </summary>
    public static CollectionInputController Instance { get; private set; }

    [Header("输入设置")]
    /// <summary>
    /// 切换收藏物品显示的键盘按键
    /// </summary>
    [Tooltip("切换收藏物品显示的按键")]
    public KeyCode toggleKey = KeyCode.E;

    /// <summary>
    /// 恢复物品到面前的键盘按键
    /// </summary>
    [Tooltip("恢复物品到面前的按键")]
    public KeyCode restoreKey = KeyCode.Alpha1;

    /// <summary>
    /// 是否启用鼠标收藏物品功能
    /// </summary>
    [Tooltip("收藏物品的鼠标按键组合：按住右键 + 按下左键")]
    public bool enableMouseCollection = true;

    /// <summary>
    /// 是否启用调试日志（保留此字段以供运行时调试使用）
    /// </summary>
    [Tooltip("启用调试日志")]
    public bool enableDebugLog = true;

    /// <summary>
    /// 单例初始化
    /// 确保全局只有一个实例，并在场景切换时不被销毁
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 保持在场景切换时不被销毁
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 每帧检测输入
    /// 处理所有输入类型的检测和响应
    /// </summary>
    private void Update()
    {
        // 处理E键/SteamVR菜单键 - 切换收藏物品显示
        HandleToggleInput();

        // 处理数字1键 - 恢复物品到面前
        HandleRestoreInput();

        // 处理鼠标输入 - 收藏物品
        HandleMouseCollectionInput();

        // 处理SteamVR输入 - 收藏物品
        HandleSteamVRCollectionInput();
    }

    /// <summary>
    /// 处理切换收藏物品显示的输入
    /// 支持键盘E键和SteamVR菜单键
    /// </summary>
    private void HandleToggleInput()
    {
        // 遍历所有SteamVR设备
        for (uint i = 0; i < OpenVR.k_unMaxTrackedDeviceCount; i++)
        {
            var device = SteamVR_Controller.Input((int)i);
            
            // 跳过无效设备
            if (!device.valid)
                continue;

            // 跳过HMD（头显）
            if (i == OpenVR.k_unTrackedDeviceIndex_Hmd)
                continue;

            // 检查菜单键是否被按下
            if (device.GetPressDown(Valve.VR.EVRButtonId.k_EButton_ApplicationMenu))
            {
                // 检查是否抓取了物品，如果没有抓取物品则切换收藏显示
                if (!IsHoldingItem((int)i))
                {
                    OnToggleCollectedItems();
                    return;
                }
            }
        }

        // 键盘E键
        if (Input.GetKeyDown(toggleKey))
        {
            OnToggleCollectedItems();
        }
    }

    /// <summary>
    /// 检查指定控制器是否抓取了物品
    /// 支持VRTK和SteamVR两种方式检测
    /// </summary>
    /// <param name="controllerIndex">控制器索引</param>
    /// <returns>true表示正在抓取物品，false表示没有抓取</returns>
    private bool IsHoldingItem(int controllerIndex)
    {
        // 方式1：通过VRTK查找
        VRTK_InteractableObject[] vrtkObjects = FindObjectsOfType<VRTK_InteractableObject>();
        
        foreach (var vrtkObject in vrtkObjects)
        {
            if (vrtkObject.IsGrabbed())
            {
                // 检查是否被指定控制器抓取
                var grabbingController = vrtkObject.GetGrabbingObject();
                if (grabbingController != null)
                {
                    var controllerEvents = grabbingController.GetComponent<VRTK_ControllerEvents>();
                    if (controllerEvents != null)
                    {
                        // VRTK的控制器索引获取方式可能不同，这里简化处理
                        return true;
                    }
                }
            }
        }

        // 方式2：通过SteamVR Hand查找（备用）
        Hand[] hands = FindObjectsOfType<Hand>();
        
        foreach (var hand in hands)
        {
            if (hand.controller != null && hand.controller.index == controllerIndex)
            {
                // 检查是否抓取了物品
                return hand.currentAttachedObject != null;
            }
        }
        
        return false;
    }

    /// <summary>
    /// 处理恢复物品到前面的输入
    /// 监听数字1键，触发恢复功能
    /// </summary>
    private void HandleRestoreInput()
    {
        if (Input.GetKeyDown(restoreKey))
        {
            OnRestoreCollectedItem();
        }
    }

    /// <summary>
    /// 处理鼠标收藏物品的输入
    /// 监听鼠标右键+左键组合，使用射线检测收藏物品
    /// </summary>
    private void HandleMouseCollectionInput()
    {
        if (!enableMouseCollection) return;

        // 检测鼠标右键+左键组合
        if (Input.GetMouseButton(1) && Input.GetMouseButtonDown(0))
        {
            OnCollectItemWithMouse();
        }
    }

    /// <summary>
    /// 处理SteamVR收藏物品的输入
    /// 监听VR手柄菜单键，查找并收藏当前抓取的物品
    /// </summary>
    private void HandleSteamVRCollectionInput()
    {
        // 遍历所有连接的SteamVR设备
        for (uint i = 0; i < OpenVR.k_unMaxTrackedDeviceCount; i++)
        {
            var device = SteamVR_Controller.Input((int)i);
            
            // 检查设备是否有效
            if (!device.valid)
                continue;
            
            // 检查是否是控制器（不是HMD）
            if (i == OpenVR.k_unTrackedDeviceIndex_Hmd)
                continue;
            
            // 检查菜单键是否被按下
            if (device.GetPressDown(Valve.VR.EVRButtonId.k_EButton_ApplicationMenu))
            {
                // 查找当前抓取的物品
                FindAndCollectAttachedItem((int)i);
            }
        }
    }

    /// <summary>
    /// 查找并收藏当前抓取的物品
    /// 支持VRTK和SteamVR两种方式查找物品
    /// </summary>
    /// <param name="controllerIndex">控制器索引</param>
    private void FindAndCollectAttachedItem(int controllerIndex)
    {
        // 方式1：通过VRTK查找
        VRTK_InteractableObject[] vrtkObjects = FindObjectsOfType<VRTK_InteractableObject>();
        
        foreach (var vrtkObject in vrtkObjects)
        {
            // 检查VRTK对象是否被抓取
            if (vrtkObject.IsGrabbed())
            {
                // 检查是否有ItemCollectionPickup组件
                var pickup = vrtkObject.GetComponent<ItemCollectionPickup>();
                if (pickup != null)
                {
                    pickup.CollectItem();
                    return; // 收藏成功，直接返回
                }
            }
        }

        // 方式2：通过SteamVR Hand查找（备用）
        Hand[] hands = FindObjectsOfType<Hand>();
        
        foreach (var hand in hands)
        {
            // 检查手部是否属于当前控制器
            if (hand.controller != null && hand.controller.index == controllerIndex)
            {
                GameObject attachedObject = hand.currentAttachedObject;
                
                if (attachedObject != null)
                {
                    var pickup = attachedObject.GetComponent<ItemCollectionPickup>();
                    if (pickup != null)
                    {
                        pickup.CollectItem();
                        return;
                    }
                }
            }
        }
    }

    /// <summary>
    /// 切换收藏物品显示
    /// 调用CollectedItemToggleService执行切换操作
    /// </summary>
    private void OnToggleCollectedItems()
    {
        if (CollectedItemToggleService.Instance != null)
        {
            CollectedItemToggleService.Instance.ToggleCollectedItems();
        }
    }

    /// <summary>
    /// 恢复物品到面前
    /// 调用ItemCollectionManager执行恢复操作
    /// </summary>
    private void OnRestoreCollectedItem()
    {
        if (ItemCollectionManager.Instance != null && 
            ItemCollectionManager.Instance.GetCollectionCount() > 0)
        {
            ItemCollectionManager.Instance.RestoreCollectedItemToFront(0);
        }
    }

    /// <summary>
    /// 使用鼠标收藏物品
    /// 通过射线检测鼠标指向的物品并收藏
    /// </summary>
    private void OnCollectItemWithMouse()
    {
        if (Camera.main == null)
        {
            return;
        }

        // 使用射线检测鼠标指向的物品
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            // 查找ItemCollectionPickup组件（包括子物体）
            var pickup = hit.collider.GetComponentInParent<ItemCollectionPickup>();
            if (pickup != null)
            {
                pickup.CollectItem();
            }
        }
    }

    /// <summary>
    /// 手动触发收藏物品（供外部调用）
    /// </summary>
    /// <param name="pickup">要收藏的物品</param>
    public void CollectItem(ItemCollectionPickup pickup)
    {
        if (pickup != null)
        {
            pickup.CollectItem();
        }
    }

    /// <summary>
    /// 手动触发切换收藏物品（供外部调用）
    /// </summary>
    public void ToggleCollectedItems()
    {
        OnToggleCollectedItems();
    }

    /// <summary>
    /// 手动触发恢复物品（供外部调用）
    /// </summary>
    public void RestoreCollectedItem()
    {
        OnRestoreCollectedItem();
    }
}