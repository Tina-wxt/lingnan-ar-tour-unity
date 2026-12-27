using UnityEngine;
using Valve.VR.InteractionSystem;

/// <summary>
/// 收藏系统调试视图
/// 只负责显示调试信息，不处理输入
/// 符合MVC架构中的View层
/// </summary>
public class CollectionDebuggerView : MonoBehaviour
{
    [Header("显示设置")]
    [Tooltip("启用调试界面")]
    public bool enableDebugUI = true;

    [Tooltip("调试界面位置X")]
    public float uiPositionX = 550f;

    [Tooltip("调试界面位置Y")]
    public float uiPositionY = 10f;

    [Tooltip("调试界面宽度")]
    public float uiWidth = 400f;

    [Tooltip("调试界面高度")]
    public float uiHeight = 400f;

    /// <summary>
    /// 绘制GUI调试界面
    /// </summary>
    private void OnGUI()
    {
        if (!enableDebugUI) return;

        // 绘制调试信息面板
        GUI.Box(new Rect(uiPositionX, uiPositionY, uiWidth, uiHeight), "收藏系统调试信息");

        // 开始绘制调试信息区域
        GUILayout.BeginArea(new Rect(uiPositionX + 10, uiPositionY + 30, uiWidth - 20, uiHeight - 40));

        // 显示收藏数量
        int totalCount = GetCollectionCount();
        int markedCount = GetMarkedCollectionCount();
        GUILayout.Label($"收藏总数: {totalCount}");
        GUILayout.Label($"已标记(isMarked=true): {markedCount}");
        GUILayout.Label($"未标记(isMarked=false): {totalCount - markedCount}");

        GUILayout.Space(10);

        // 显示管理器状态
        GUILayout.Label("=== 系统状态 ===");
        GUILayout.Label($"管理器存在: {ItemCollectionManager.Instance != null}");
        GUILayout.Label($"切换服务存在: {CollectedItemToggleService.Instance != null}");
        GUILayout.Label($"输入控制器存在: {CollectionInputController.Instance != null}");
        GUILayout.Label($"主摄像机存在: {Camera.main != null}");
        
        GUILayout.Space(10);

        // 显示切换服务状态
        if (CollectedItemToggleService.Instance != null)
        {
            GUILayout.Label($"物品已展开: {CollectedItemToggleService.Instance.IsExpanded()}");
            GUILayout.Label($"展开物品数量: {CollectedItemToggleService.Instance.GetCollectedItemsCount()}");
        }

        GUILayout.Space(10);

        // 显示鼠标位置
        GUILayout.Label("=== 鼠标信息 ===");
        GUILayout.Label("鼠标位置: " + Input.mousePosition);
        
        // 射线检测并显示当前鼠标指向的物体
        if (Camera.main != null)
        {
            // 从摄像机向鼠标位置发射射线
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            // 检测射线是否击中物体
            if (Physics.Raycast(ray, out hit))
            {
                GUILayout.Label($"检测到: {hit.collider.gameObject.name}");
                
                // 如果检测到的物体有收藏组件，显示详细信息
                var pickup = hit.collider.GetComponentInParent<ItemCollectionPickup>();
                if (pickup != null)
                {
                    GUILayout.Label($"   ItemId: {pickup.itemId}");
                    GUILayout.Label($"   ItemName: {pickup.itemName}");
                    GUILayout.Label($"   DebugLog: {pickup.enableDebugLog}");
                    GUILayout.Label($"   Prefab: {(pickup.itemPrefab != null ? "✓" : "✗")}");

                    // 检查该物品是否在收藏列表中
                    if (ItemCollectionManager.Instance != null)
                    {
                        int index = ItemCollectionManager.Instance.FindCollectedItemIndex(pickup.itemId);
                        if (index >= 0)
                        {
                            var itemData = ItemCollectionManager.Instance.GetCollectedItemData(index);
                            if (itemData != null)
                            {
                                GUILayout.Label($"   isMarked: {itemData.isMarked}");
                            }
                        }
                        else
                        {
                            GUILayout.Label($"   不在收藏列表中");
                        }
                    }
                }
            }
            else
            {
                GUILayout.Label("未检测到物体");
            }
        }
        
        GUILayout.Space(10);

        // 显示操作提示
        GUILayout.Label("=== 操作提示 ===");
        GUILayout.Label("按住右键抓取 + 按下左键收藏物品");
        GUILayout.Label("按 [1] 恢复物品到面前");
        GUILayout.Label("按 [E] 切换收藏物品显示");

        GUILayout.EndArea();
    }

    /// <summary>
    /// 获取收藏数量
    /// </summary>
    /// <returns>收藏数量，管理器不存在返回-1</returns>
    private int GetCollectionCount()
    {
        // 如果收藏管理器不存在，返回-1表示错误
        if (ItemCollectionManager.Instance == null)
        {
            return -1;
        }
        // 返回当前收藏的物品数量
        return ItemCollectionManager.Instance.GetCollectionCount();
    }

    /// <summary>
    /// 获取已标记的收藏物品数量（isMarked=true）
    /// </summary>
    /// <returns>已标记的收藏数量，管理器不存在返回-1</returns>
    private int GetMarkedCollectionCount()
    {
        // 如果收藏管理器不存在，返回-1表示错误
        if (ItemCollectionManager.Instance == null)
        {
            return -1;
        }

        // 获取所有收藏物品
        var items = ItemCollectionManager.Instance.GetAllCollectedItems();
        int markedCount = 0;

        // 统计已标记的物品
        foreach (var item in items)
        {
            if (item.isMarked)
            {
                markedCount++;
            }
        }

        return markedCount;
    }
}