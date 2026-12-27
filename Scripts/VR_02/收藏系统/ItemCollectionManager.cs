using System.Collections.Generic;
using UnityEngine;
using Valve.VR.InteractionSystem;

/// <summary>
/// 物品收藏管理器（单例模式）
/// 负责记录和管理所有被收藏的物品信息
/// 提供物品的添加、删除、查询和恢复功能
/// </summary>
public class ItemCollectionManager : MonoBehaviour
{
    /// <summary>
    /// 单例实例，提供全局唯一访问点
    /// </summary>
    public static ItemCollectionManager Instance { get; private set; }

    /// <summary>
    /// 收藏物品数据结构
    /// 存储收藏物品的所有必要信息，用于后续恢复和管理
    /// </summary>
    [System.Serializable]
    public class CollectedItemData
    {
        /// <summary>
        /// 物品唯一标识符，用于区分不同物品
        /// </summary>
        public string itemId;

        /// <summary>
        /// 物品显示名称，用于UI展示
        /// </summary>
        public string itemName;

        /// <summary>
        /// 物品预制体引用，用于后续重新生成物品
        /// </summary>
        public GameObject prefab;

        /// <summary>
        /// 物品收藏时的世界坐标位置
        /// </summary>
        public Vector3 position;

        /// <summary>
        /// 物品收藏时的旋转角度
        /// </summary>
        public Quaternion rotation;

        /// <summary>
        /// 物品是否被标记（true表示需要切换显示，false表示已处理或不需要切换）
        /// 收藏时自动设置为true，恢复后设置为false
        /// </summary>
        public bool isMarked;
    }

    [Header("收藏设置")]
    /// <summary>
    /// 最大收藏物品数量限制
    /// </summary>
    [Tooltip("最大收藏物品数量")]
    public int maxCollectionSize = 10;

    /// <summary>
    /// 收藏的物品列表，存储所有已收藏物品的数据
    /// </summary>
    private List<CollectedItemData> collectedItems = new List<CollectedItemData>();

    /// <summary>
    /// 单例初始化
    /// 确保全局只有一个实例，避免重复创建
    /// </summary>
    private void Awake()
    {
        // 单例模式：确保全局只有一个实例
        if (Instance == null)
        {
            Instance = this; // 设置当前实例为单例
        }
        else
        {
            Destroy(gameObject); // 如果已存在实例，销毁当前对象
        }
    }

    /// <summary>
    /// 收藏物品
    /// 将物品信息保存到收藏列表中，记录物品的位置、旋转等信息
    /// </summary>
    /// <param name="itemObj">要收藏的物品GameObject</param>
    /// <param name="itemId">物品唯一ID</param>
    /// <param name="itemName">物品显示名称</param>
    /// <param name="prefab">物品预制体引用</param>
    /// <returns>是否收藏成功</returns>
    public bool CollectItem(GameObject itemObj, string itemId, string itemName, GameObject prefab)
    {
        // 参数验证：物品对象不能为空
        if (itemObj == null)
        {
            return false;
        }

        // 参数验证：物品ID不能为空
        if (string.IsNullOrEmpty(itemId))
        {
            return false;
        }

        // 检查收藏是否已满
        if (collectedItems.Count >= maxCollectionSize)
        {
            return false;
        }

        // 创建收藏数据（保存物品的变换信息）
        CollectedItemData itemData = new CollectedItemData
        {
            itemId = itemId,
            itemName = itemName ?? itemId, // 如果名称为空，使用ID作为名称
            prefab = prefab,
            position = itemObj.transform.position,
            rotation = itemObj.transform.rotation,
            isMarked = true, // 收藏时自动标记为true（表示需要切换显示）
        };

        // 添加到收藏列表
        collectedItems.Add(itemData);

        return true;
    }

    /// <summary>
    /// 移除收藏的物品
    /// 根据索引从收藏列表中移除指定物品
    /// </summary>
    /// <param name="index">收藏索引</param>
    /// <returns>是否移除成功</returns>
    public bool RemoveCollectedItem(int index)
    {
        // 索引范围检查
        if (index < 0 || index >= collectedItems.Count)
        {
            return false;
        }

        // 获取要移除的物品数据并从列表中删除
        CollectedItemData itemData = collectedItems[index];
        collectedItems.RemoveAt(index);

        return true;
    }

    /// <summary>
    /// 获取收藏物品数量
    /// </summary>
    /// <returns>当前收藏的物品数量</returns>
    public int GetCollectionCount()
    {
        return collectedItems.Count;
    }

    /// <summary>
    /// 获取收藏物品数据
    /// 根据索引获取指定物品的完整数据
    /// </summary>
    /// <param name="index">收藏索引</param>
    /// <returns>物品数据，索引无效返回null</returns>
    public CollectedItemData GetCollectedItemData(int index)
    {
        // 索引范围检查
        if (index < 0 || index >= collectedItems.Count)
        {
            return null;
        }
        return collectedItems[index];
    }

    /// <summary>
    /// 获取所有收藏物品数据（只读副本）
    /// 返回列表的副本，防止外部直接修改内部数据
    /// </summary>
    /// <returns>收藏物品列表的副本</returns>
    public List<CollectedItemData> GetAllCollectedItems()
    {
        // 返回新列表副本，防止外部修改内部数据
        return new List<CollectedItemData>(collectedItems);
    }

    /// <summary>
    /// 根据物品ID查找收藏索引
    /// 遍历收藏列表，查找指定ID的物品
    /// </summary>
    /// <param name="itemId">物品唯一ID</param>
    /// <returns>索引，未找到返回-1</returns>
    public int FindCollectedItemIndex(string itemId)
    {
        // 遍历收藏列表，查找匹配的物品ID
        for (int i = 0; i < collectedItems.Count; i++)
        {
            if (collectedItems[i].itemId == itemId)
            {
                return i; // 返回找到的索引
            }
        }
        return -1; // 未找到返回-1
    }

    /// <summary>
    /// 恢复收藏的物品到玩家面前
    /// 注意：此方法会将物品从收藏列表中永久移除，并设置isMarked为false
    /// 如果只是想临时查看物品，请使用CollectedItemToggleController的E键切换功能
    /// </summary>
    /// <param name="index">收藏索引</param>
    /// <returns>是否恢复成功</returns>
    public bool RestoreCollectedItemToFront(int index)
    {
        // 索引范围检查
        if (index < 0 || index >= collectedItems.Count)
        {
            return false;
        }

        CollectedItemData itemData = collectedItems[index];

        // 检查物品是否被标记（如果未标记，说明已经被RestoreCollectedItemToFront处理过，或已从Toggle中移除）
        if (!itemData.isMarked)
        {
            return false;
        }

        // 获取玩家前方位置
        if (Camera.main != null)
        {
            Vector3 headPosition = Camera.main.transform.position;
            Vector3 frontPosition = headPosition + Camera.main.transform.forward * 2f; // 前方2米

            // 找到场景中被移动到脚下的物体（通过itemId匹配）
            ItemCollectionPickup[] allPickups = FindObjectsOfType<ItemCollectionPickup>();
            foreach (var pickup in allPickups)
            {
                if (pickup.itemId == itemData.itemId)
                {
                    // 恢复物体到玩家面前
                    pickup.transform.position = frontPosition;
                    pickup.transform.rotation = itemData.rotation;

                    // 重新启用物理（isKinematic=false表示受物理引擎影响）
                    Rigidbody rb = pickup.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.isKinematic = false;
                    }

                    // 重新启用碰撞体
                    Collider[] colliders = pickup.GetComponents<Collider>();
                    foreach (var col in colliders)
                    {
                        col.enabled = true;
                    }

                    // 重新启用Interactable组件（允许玩家再次交互）
                    Interactable interactable = pickup.GetComponent<Interactable>();
                    if (interactable != null)
                    {
                        interactable.enabled = true;
                    }

                    // 将标记设置为false（表示该物品已被RestoreCollectedItemToFront处理过）
                    itemData.isMarked = false;

                    // 从收藏列表中移除该物品（实现"收藏一个，只能生成一个"）
                    collectedItems.RemoveAt(index);

                    return true;
                }
            }

            return false;
        }
        else
        {
            return false;
        }
    }
}