using UnityEngine;
using Valve.VR.InteractionSystem;
using VRTK;
using Valve.VR;

/// <summary>
/// 物品信息控制器
/// 负责监听VRTK_Pointer射线事件和SteamVR触控板射线，调用View显示物品信息
/// 符合MVC架构中的Controller层
/// </summary>
public class ItemInfoController : MonoBehaviour
{
    /// <summary>
    /// 单例实例，提供全局唯一访问点
    /// </summary>
    public static ItemInfoController Instance { get; private set; }

    [Header("VRTK Pointer引用")]
    /// <summary>
    /// 右手VRTK_Pointer引用（用于检测VRTK射线）
    /// </summary>
    [Tooltip("右手VRTK_Pointer（用于检测射线）")]
    public VRTK_Pointer rightHandPointer;

    /// <summary>
    /// 左手VRTK_Pointer引用（可选，用于检测VRTK射线）
    /// </summary>
    [Tooltip("左手VRTK_Pointer（可选，用于检测射线）")]
    public VRTK_Pointer leftHandPointer;

    [Header("显示设置")]
    /// <summary>
    /// 面板最大显示距离（米），超过此距离不显示物品信息
    /// </summary>
    [Tooltip("面板最大显示距离")]
    public float maxDisplayDistance = 5f;

    /// <summary>
    /// 是否启用调试日志（保留此字段以供运行时调试使用）
    /// </summary>
    [Tooltip("启用调试日志")]
    public bool enableDebugLog = false;

    [Header("输入模式")]
    /// <summary>
    /// 是否启用SteamVR触控板射线（VR模式）
    /// </summary>
    [Tooltip("启用SteamVR触控板射线（VR）")]
    public bool enableSteamVRRaycast = true;

    [Header("SteamVR设置")]
    /// <summary>
    /// SteamVR触控板按键（按压触控板发射射线）
    /// </summary>
    [Tooltip("SteamVR触控板按键（按压触控板发射射线）")]
    public Valve.VR.EVRButtonId touchpadButton = Valve.VR.EVRButtonId.k_EButton_SteamVR_Touchpad;

    /// <summary>
    /// 当前检测到的物品（VRTK射线）
    /// </summary>
    private ItemCollectionPickup currentDetectedItem;

    /// <summary>
    /// 当前检测到的物品（SteamVR触控板射线）
    /// </summary>
    private ItemCollectionPickup steamVRDetectedItem;

    /// <summary>
    /// 单例初始化
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 初始化组件
    /// 自动查找VRTK_Pointer并注册事件监听器
    /// </summary>
    private void Start()
    {
        // 自动查找或引用VRTK_Pointer
        SetupPointerReferences();
        
        // 注册事件监听器
        RegisterPointerEvents();
    }

    /// <summary>
    /// 销毁时注销事件监听器
    /// </summary>
    private void OnDestroy()
    {
        // 注销事件监听器
        UnregisterPointerEvents();
    }

    /// <summary>
    /// 每帧更新
    /// 处理SteamVR触控板射线检测和更新面板位置
    /// </summary>
    private void Update()
    {
        // 处理SteamVR触控板射线
        if (enableSteamVRRaycast)
        {
            HandleSteamVRRaycast();
        }

        // 更新面板位置（跟随物品）
        if (ItemInfoPanelView.Instance != null)
        {
            ItemInfoPanelView.Instance.UpdatePanelPosition();
        }
    }

    /// <summary>
    /// 处理SteamVR触控板射线检测
    /// 遍历所有SteamVR控制器，检测触控板按下状态并发射射线
    /// </summary>
    private void HandleSteamVRRaycast()
    {
        // 遍历所有SteamVR设备
        for (uint i = 0; i < OpenVR.k_unMaxTrackedDeviceCount; i++)
        {
            var device = SteamVR_Controller.Input((int)i);
            
            // 检查设备是否有效
            if (!device.valid)
                continue;
            
            // 跳过HMD（头显）
            if (i == OpenVR.k_unTrackedDeviceIndex_Hmd)
                continue;
            
            // 检查是否按下了触控板
            bool touchpadPressed = device.GetPress(touchpadButton);
            
            if (touchpadPressed)
            {
                // 获取控制器位置和朝向
                var transform = device.transform;
                Vector3 origin = transform.pos;
                Vector3 direction = transform.rot * Vector3.forward;
                
                // 发射射线
                Ray ray = new Ray(origin, direction);
                RaycastHit hit;
                
                if (Physics.Raycast(ray, out hit, maxDisplayDistance))
                {
                    // 查找ItemCollectionPickup组件
                    ItemCollectionPickup pickup = hit.collider.GetComponentInParent<ItemCollectionPickup>();
                    
                    // 检查是否切换了物品
                    if (steamVRDetectedItem != pickup)
                    {
                        steamVRDetectedItem = pickup;
                        HandleDetectedItem(pickup);
                    }
                }
                else
                {
                    // 射线没有击中任何物体
                    if (steamVRDetectedItem != null)
                    {
                        steamVRDetectedItem = null;
                        HandleDetectedItem(null);
                    }
                }
            }
            else
            {
                // 松开触控板时隐藏面板
                if (steamVRDetectedItem != null)
                {
                    steamVRDetectedItem = null;
                    HandleDetectedItem(null);
                }
            }
        }
    }

    /// <summary>
    /// 设置VRTK_Pointer引用
    /// 如果没有手动指定，尝试自动查找左右手的Pointer
    /// </summary>
    private void SetupPointerReferences()
    {
        // 如果没有手动指定，尝试自动查找右手Pointer
        if (rightHandPointer == null)
        {
            var pointers = FindObjectsOfType<VRTK_Pointer>();
            foreach (var pointer in pointers)
            {
                // 查找右手控制器上的Pointer（通过名称判断）
                if (pointer.name.ToLower().Contains("right") || pointer.name.Contains("右手"))
                {
                    rightHandPointer = pointer;
                    break;
                }
            }
        }

        // 如果没有手动指定，尝试自动查找左手Pointer
        if (leftHandPointer == null)
        {
            var pointers = FindObjectsOfType<VRTK_Pointer>();
            foreach (var pointer in pointers)
            {
                // 查找左手控制器上的Pointer（通过名称判断）
                if (pointer.name.ToLower().Contains("left") || pointer.name.Contains("左手"))
                {
                    leftHandPointer = pointer;
                    break;
                }
            }
        }
    }

    /// <summary>
    /// 注册Pointer事件监听器
    /// 订阅VRTK_Pointer的进入、离开、悬停事件
    /// </summary>
    private void RegisterPointerEvents()
    {
        if (rightHandPointer != null)
        {
            rightHandPointer.DestinationMarkerEnter += OnPointerEnter;
            rightHandPointer.DestinationMarkerExit += OnPointerExit;
            rightHandPointer.DestinationMarkerHover += OnPointerHover;
        }

        if (leftHandPointer != null)
        {
            leftHandPointer.DestinationMarkerEnter += OnPointerEnter;
            leftHandPointer.DestinationMarkerExit += OnPointerExit;
            leftHandPointer.DestinationMarkerHover += OnPointerHover;
        }
    }

    /// <summary>
    /// 注销Pointer事件监听器
    /// 取消订阅VRTK_Pointer的所有事件
    /// </summary>
    private void UnregisterPointerEvents()
    {
        if (rightHandPointer != null)
        {
            rightHandPointer.DestinationMarkerEnter -= OnPointerEnter;
            rightHandPointer.DestinationMarkerExit -= OnPointerExit;
            rightHandPointer.DestinationMarkerHover -= OnPointerHover;
        }

        if (leftHandPointer != null)
        {
            leftHandPointer.DestinationMarkerEnter -= OnPointerEnter;
            leftHandPointer.DestinationMarkerExit -= OnPointerExit;
            leftHandPointer.DestinationMarkerHover -= OnPointerHover;
        }
    }

    /// <summary>
    /// Pointer进入物体事件处理
    /// 当VRTK射线进入物体时触发
    /// </summary>
    private void OnPointerEnter(object sender, DestinationMarkerEventArgs e)
    {
        // 查找ItemCollectionPickup组件
        ItemCollectionPickup item = e.target.GetComponentInParent<ItemCollectionPickup>();
        HandleDetectedItem(item);
    }

    /// <summary>
    /// Pointer离开物体事件处理
    /// 当VRTK射线离开物体时触发
    /// </summary>
    private void OnPointerExit(object sender, DestinationMarkerEventArgs e)
    {
        // 隐藏面板
        HandleDetectedItem(null);
    }

    /// <summary>
    /// Pointer持续悬停事件处理
    /// 当VRTK射线持续悬停在物体上时触发
    /// </summary>
    private void OnPointerHover(object sender, DestinationMarkerEventArgs e)
    {
        // 可以在这里添加持续悬停时的逻辑
        // 例如：更新面板位置等
    }

    /// <summary>
    /// 处理检测到的物品
    /// 根据物品状态显示或隐藏信息面板
    /// </summary>
    /// <param name="item">检测到的物品组件，null表示没有检测到物品</param>
    private void HandleDetectedItem(ItemCollectionPickup item)
    {
        // 检查是否切换了物品
        if (currentDetectedItem != item)
        {
            currentDetectedItem = item;

            if (item != null)
            {
                // 检查是否在显示距离内
                float distance = Vector3.Distance(item.transform.position, Camera.main.transform.position);
                if (ItemInfoPanelView.Instance != null && distance <= maxDisplayDistance)
                {
                    // 显示物品信息面板
                    ItemInfoPanelView.Instance.ShowPanel(item);
                }
            }
            else
            {
                // 隐藏面板
                if (ItemInfoPanelView.Instance != null)
                {
                    ItemInfoPanelView.Instance.HidePanel();
                }
            }
        }
        else if (item != null)
        {
            // 物品没有变化，检查是否还在显示距离内
            float distance = Vector3.Distance(item.transform.position, Camera.main.transform.position);
            if (ItemInfoPanelView.Instance != null && distance > maxDisplayDistance)
            {
                // 距离过远，隐藏面板
                ItemInfoPanelView.Instance.HidePanel();
                currentDetectedItem = null;
            }
        }
    }
}