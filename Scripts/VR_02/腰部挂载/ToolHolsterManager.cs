using UnityEngine;
using VRTK;
using System.Collections.Generic;

/// <summary>
/// 工具挂载管理器（单例模式）
/// 负责管理右腰部的工具吸附点
/// 直接检测物品状态，结合VRTK事件实现工具吸附功能
/// </summary>
public class ToolHolsterManager : MonoBehaviour
{
    /// <summary>
    /// 单例实例，提供全局唯一访问点
    /// </summary>
    public static ToolHolsterManager Instance { get; private set; }

    [Header("吸附设置")]
    /// <summary>
    /// VRTK吸附区域组件，用于物品吸附
    /// </summary>
    [Tooltip("VRTK吸附区域组件")]
    public VRTK_SnapDropZone snapDropZone;

    [Header("发光设置")]
    /// <summary>
    /// 吸附点高光对象Renderer，用于显示发光效果
    /// </summary>
    [Tooltip("吸附点高光对象（用于显示发光效果）")]
    public Renderer highlightRenderer;

    /// <summary>
    /// 默认颜色（物品未进入吸附区域时）
    /// </summary>
    [Tooltip("默认颜色（物品未进入时）")]
    public Color defaultColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);

    /// <summary>
    /// 激活颜色（工具进入吸附区域但未吸附时）
    /// </summary>
    [Tooltip("激活颜色（物品进入时）")]
    public Color activeColor = new Color(0, 1, 0, 0.8f);

    /// <summary>
    /// 吸附颜色（工具已吸附到挂载点时）
    /// </summary>
    [Tooltip("吸附颜色（物品已吸附时）")]
    public Color snappedColor = new Color(0, 0.5f, 1, 0.8f);

    /// <summary>
    /// 是否启用调试日志（保留此字段以供运行时调试使用）
    /// </summary>
    [Tooltip("启用调试日志")]
    public bool enableDebugLog = true;

    /// <summary>
    /// 当前吸附到挂载点的工具物品
    /// </summary>
    private GameObject currentSnappedTool;

    /// <summary>
    /// 当前在吸附区域内的工具物品（未吸附）
    /// </summary>
    private GameObject currentToolInZone;

    /// <summary>
    /// 检测间隔（秒），限制检测频率以优化性能
    /// </summary>
    private float checkInterval = 0.1f;

    /// <summary>
    /// 上次检测时间
    /// </summary>
    private float lastCheckTime;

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
    /// 获取VRTK_SnapDropZone和Renderer组件，订阅VRTK吸附事件
    /// </summary>
    private void Start()
    {
        // 获取VRTK_SnapDropZone组件
        if (snapDropZone == null)
        {
            snapDropZone = GetComponent<VRTK_SnapDropZone>();
        }
        
        if (snapDropZone != null)
        {
            // 订阅VRTK吸附事件
            snapDropZone.ObjectSnappedToDropZone += OnObjectSnapped;
            snapDropZone.ObjectUnsnappedFromDropZone += OnObjectUnsnapped;
        }

        // 查找Renderer组件
        if (highlightRenderer == null)
        {
            highlightRenderer = GetComponent<Renderer>();
            if (highlightRenderer == null)
            {
                highlightRenderer = GetComponentInChildren<Renderer>();
            }
        }

        // 更新初始高光颜色
        UpdateHighlightColor();
        
    }

    /// <summary>
    /// 销毁时取消订阅VRTK事件
    /// </summary>
    private void OnDestroy()
    {
        if (snapDropZone != null)
        {
            snapDropZone.ObjectSnappedToDropZone -= OnObjectSnapped;
            snapDropZone.ObjectUnsnappedFromDropZone -= OnObjectUnsnapped;
        }
    }

    /// <summary>
    /// 碰撞检测：物品进入吸附区域
    /// 检测进入的物品是否为工具，如果是则记录并更新高光颜色
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        // 检查碰撞体是否属于VRTK_InteractableObject
        VRTK_InteractableObject interactableObject = other.GetComponentInParent<VRTK_InteractableObject>();
        if (interactableObject == null)
        {
            return;
        }

        GameObject itemObject = interactableObject.gameObject;

        // 检查是否为工具（只有工具才能吸附）
        if (!IsTool(itemObject))
        {
            return;
        }

        // 记录当前在区域内的工具
        currentToolInZone = itemObject;
        
        // 更新高光颜色为激活状态（绿色）
        UpdateHighlightColor();
    }

    /// <summary>
    /// 碰撞检测：物品离开吸附区域
    /// 检测离开的物品是否是当前记录的工具
    /// </summary>
    private void OnTriggerExit(Collider other)
    {
        // 检查是否是当前工具离开
        VRTK_InteractableObject interactableObject = other.GetComponentInParent<VRTK_InteractableObject>();
        if (interactableObject != null && interactableObject.gameObject == currentToolInZone)
        {
            currentToolInZone = null;

            // 更新高光颜色为默认状态
            UpdateHighlightColor();
        }
    }

    /// <summary>
    /// 每帧检测物品状态，尝试吸附
    /// 定期检测区域内的工具是否被释放，如果释放则自动吸附
    /// </summary>
    private void Update()
    {
        // 限制检测频率，每0.1秒检测一次
        if (Time.time - lastCheckTime < checkInterval)
        {
            return;
        }

        lastCheckTime = Time.time;

        // 如果已经有物品吸附，跳过检测
        if (currentSnappedTool != null)
        {
            return;
        }

        // 如果没有工具在区域内，跳过检测
        if (currentToolInZone == null)
        {
            return;
        }

        // 获取VRTK_InteractableObject组件
        VRTK_InteractableObject interactableObject = currentToolInZone.GetComponent<VRTK_InteractableObject>();
        if (interactableObject == null)
        {
            // 物品失去VRTK_InteractableObject组件，清空记录
            currentToolInZone = null;
            UpdateHighlightColor();
            return;
        }

        // 检查物品是否被释放（不再被抓取）
        if (!interactableObject.IsGrabbed())
        {
            // 强制吸附工具到挂载点
            if (snapDropZone != null)
            {
                snapDropZone.ForceSnap(currentToolInZone);
                
                // 清空当前工具，防止重复吸附
                currentToolInZone = null;
            }
        }
    }

    /// <summary>
    /// VRTK事件：物品已吸附
    /// 当物品成功吸附到挂载点时触发
    /// </summary>
    private void OnObjectSnapped(object sender, SnapDropZoneEventArgs e)
    {
        currentSnappedTool = e.snappedObject;
        currentToolInZone = null;

        // 更新高光颜色为吸附状态（蓝色）
        UpdateHighlightColor();
    }

    /// <summary>
    /// VRTK事件：物品脱离吸附
    /// 当物品从挂载点脱离时触发
    /// </summary>
    private void OnObjectUnsnapped(object sender, SnapDropZoneEventArgs e)
    {
        currentSnappedTool = null;

        // 更新高光颜色为默认状态
        UpdateHighlightColor();
    }

    /// <summary>
    /// 更新高光颜色
    /// 根据当前状态更新吸附点的颜色：
    /// - 默认：灰色
    /// - 激活（工具在区域内）：绿色
    /// - 吸附（工具已吸附）：蓝色
    /// </summary>
    private void UpdateHighlightColor()
    {
        if (highlightRenderer == null)
        {
            return;
        }

        Color targetColor;

        if (currentSnappedTool != null)
        {
            // 已吸附，显示蓝色
            targetColor = snappedColor;
        }
        else if (currentToolInZone != null)
        {
            // 工具在区域内，显示绿色
            targetColor = activeColor;
        }
        else
        {
            // 默认状态，显示灰色
            targetColor = defaultColor;
        }

        // 更新材质颜色
        if (highlightRenderer.material != null)
        {
            highlightRenderer.material.color = targetColor;

            // 如果材质有自发光属性，同时更新自发光颜色
            if (highlightRenderer.material.HasProperty("_EmissionColor"))
            {
                highlightRenderer.material.SetColor("_EmissionColor", targetColor);
            }
        }
    }

    /// <summary>
    /// 检查物品是否为工具
    /// 通过检查ItemCollectionPickup组件的isTool属性判断
    /// </summary>
    /// <param name="itemObject">要检查的物品GameObject</param>
    /// <returns>true表示是工具，false表示不是工具或参数无效</returns>
    private bool IsTool(GameObject itemObject)
    {
        if (itemObject == null)
        {
            return false;
        }

        ItemCollectionPickup itemPickup = itemObject.GetComponent<ItemCollectionPickup>();
        return itemPickup != null && itemPickup.isTool;
    }
    
    
}