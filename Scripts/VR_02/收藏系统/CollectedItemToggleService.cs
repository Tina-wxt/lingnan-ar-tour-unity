using System.Collections.Generic;
using UnityEngine;
using Valve.VR.InteractionSystem;
using System.Collections;

/// <summary>
/// 收藏物品切换服务
/// 负责物品展开/收起的业务逻辑
/// 符合MVC架构中的Service层
/// </summary>
public class CollectedItemToggleService : MonoBehaviour
{
    /// <summary>
    /// 单例实例，提供全局唯一访问点
    /// </summary>
    public static CollectedItemToggleService Instance { get; private set; }

    [Header("切换设置")]
    /// <summary>
    /// 物品展开时在玩家前方的最小距离（米）
    /// </summary>
    [Tooltip("物品展开时在玩家前方的最小距离")]
    public float minFrontDistance = 1.0f;

    /// <summary>
    /// 物品展开时在玩家前方的最大距离（米）
    /// </summary>
    [Tooltip("物品展开时在玩家前方的最大距离")]
    public float maxFrontDistance = 2.0f;

    /// <summary>
    /// 物品展开时在玩家左右方向的随机范围（米）
    /// </summary>
    [Tooltip("物品展开时在玩家左右方向的随机范围")]
    public float horizontalSpread = 1.0f;

    /// <summary>
    /// 物品展开时在玩家上下方向的随机范围（米）
    /// </summary>
    [Tooltip("物品展开时在玩家上下方向的随机范围")]
    public float verticalSpread = 0.5f;

    /// <summary>
    /// 物品收起时在玩家脚下的距离（米）
    /// </summary>
    [Tooltip("物品收起时在玩家脚下的距离")]
    public float storageDistance = 10f;

    /// <summary>
    /// 是否启用调试日志（保留此字段以供运行时调试使用）
    /// </summary>
    [Tooltip("启用调试日志")]
    public bool enableDebugLog = true;

    /// <summary>
    /// 切换状态：true=展开状态（物品在面前），false=收起状态（物品在脚下）
    /// </summary>
    private bool isExpanded = false;

    /// <summary>
    /// 所有被收藏物品的引用列表，存储当前需要切换显示的物品
    /// </summary>
    private List<ItemCollectionPickup> collectedItems = new List<ItemCollectionPickup>();

    /// <summary>
    /// 单例初始化
    /// 确保全局只有一个实例，并在场景切换时不被销毁
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 切换收藏物品的显示状态
    /// 在展开和收起状态之间切换：
    /// - 展开：将物品移动到玩家面前，启用物理和交互
    /// - 收起：将物品移动到玩家脚下远处，禁用物理和交互
    /// </summary>
    public void ToggleCollectedItems()
    {
        // 刷新收藏物品列表，从ItemCollectionManager获取最新的收藏数据
        RefreshCollectedItemsList();

        if (collectedItems.Count == 0)
        {
            // 没有收藏物品，直接返回
            return;
        }

        if (isExpanded)
        {
            // 当前是展开状态，执行收起操作：将物品移回脚下，禁用交互
            CollapseItems();
        }
        else
        {
            // 当前是收起状态，执行展开操作：将物品移到玩家面前，启用交互
            ExpandItems();
        }

        // 切换状态标志
        isExpanded = !isExpanded;
    }

    /// <summary>
    /// 刷新收藏物品列表
    /// 从ItemCollectionManager中获取所有收藏的物品数据，并在场景中查找对应的物品实例
    /// 只处理被标记为isMarked=true的物品
    /// </summary>
    public void RefreshCollectedItemsList()
    {
        // 清空现有列表
        collectedItems.Clear();

        // 用于去重的HashSet，防止同一个GameObject被重复添加
        HashSet<GameObject> addedObjects = new HashSet<GameObject>();

        // 检查ItemCollectionManager中收藏的物品
        if (ItemCollectionManager.Instance != null)
        {
            var allCollectedItems = ItemCollectionManager.Instance.GetAllCollectedItems();

            // 遍历收藏列表中的每个物品数据
            foreach (var itemData in allCollectedItems)
            {
                // 只处理被标记的物品（isMarked=true表示该物品需要切换显示）
                if (!itemData.isMarked)
                {
                    continue;
                }

                // 在场景中查找对应的物品实例，通过itemId匹配
                ItemCollectionPickup[] allPickups = FindObjectsOfType<ItemCollectionPickup>();
                ItemCollectionPickup matchedPickup = null;

                foreach (var pickup in allPickups)
                {
                    // 通过itemId匹配物品
                    if (pickup.itemId == itemData.itemId)
                    {
                        // 检查该GameObject是否已被添加过（去重）
                        if (!addedObjects.Contains(pickup.gameObject))
                        {
                            matchedPickup = pickup;
                            addedObjects.Add(pickup.gameObject);
                            break; // 找到第一个匹配的物品后跳出
                        }
                    }
                }

                // 添加到收藏物品列表
                if (matchedPickup != null)
                {
                    collectedItems.Add(matchedPickup);
                }
            }
        }
    }

    /// <summary>
    /// 展开物品：将物品移到玩家面前，启用交互
    /// 为每个物品生成随机位置，启用物理、碰撞体和交互组件
    /// </summary>
    private void ExpandItems()
    {
        // 获取玩家头部位置和朝向
        Vector3 playerPosition = GetPlayerPosition();
        Vector3 playerForward = GetPlayerForward();

        // 遍历所有收藏物品
        foreach (var pickup in collectedItems)
        {
            if (pickup == null) continue;

            // 计算随机位置（在玩家前方）
            Vector3 randomOffset = new Vector3(
                Random.Range(-horizontalSpread, horizontalSpread),
                Random.Range(-verticalSpread, verticalSpread),
                Random.Range(minFrontDistance, maxFrontDistance)
            );

            // 将随机偏移转换为相对于玩家朝向的方向
            // 使用Cross计算左右方向，Vector3.up表示上下方向
            Vector3 targetPosition = playerPosition +
                                   playerForward * randomOffset.z +
                                   Vector3.Cross(playerForward, Vector3.up) * randomOffset.x +
                                   Vector3.up * randomOffset.y;

            // 移动物品到目标位置
            pickup.transform.position = targetPosition;

            // 启用物理（isKinematic=false表示受物理引擎影响）
            Rigidbody rb = pickup.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
            }

            // 启用所有碰撞体
            Collider[] colliders = pickup.GetComponents<Collider>();
            foreach (var col in colliders)
            {
                col.enabled = true;
            }

            // 启用Interactable组件（允许SteamVR手柄交互）
            Interactable interactable = pickup.GetComponent<Interactable>();
            if (interactable != null)
            {
                interactable.enabled = true;
            }
        }
    }

    /// <summary>
    /// 收起物品：将物品移回脚下远处，禁用交互
    /// 将所有物品移动到玩家脚下前方指定距离的位置，并禁用物理、碰撞体和交互组件
    /// </summary>
    private void CollapseItems()
    {
        // 获取玩家位置和朝向
        Vector3 playerPosition = GetPlayerPosition();
        Vector3 playerForward = GetPlayerForward();

        // 计算脚下位置（假设玩家高度约1.7米，脚下约在头部下方1.5米）
        Vector3 feetPosition = playerPosition - Vector3.up * 1.5f;

        // 计算脚下前方指定距离的位置（用于存储物品）
        Vector3 storagePosition = feetPosition + playerForward * storageDistance;

        // 遍历所有收藏物品
        foreach (var pickup in collectedItems)
        {
            if (pickup == null) continue;

            // 移动物品到存储位置
            pickup.transform.position = storagePosition;

            // 禁用物理（isKinematic=true表示不受物理引擎影响）
            Rigidbody rb = pickup.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
            }

            // 禁用所有碰撞体
            Collider[] colliders = pickup.GetComponents<Collider>();
            foreach (var col in colliders)
            {
                col.enabled = false;
            }

            // 禁用Interactable组件（禁止SteamVR手柄交互）
            Interactable interactable = pickup.GetComponent<Interactable>();
            if (interactable != null)
            {
                interactable.enabled = false;
            }
        }
    }

    /// <summary>
    /// 获取玩家位置
    /// 优先使用SteamVR的HMD位置，备用方案使用主摄像机位置
    /// </summary>
    /// <returns>玩家的世界坐标位置</returns>
    private Vector3 GetPlayerPosition()
    {
        // 优先使用SteamVR的Player.instance获取HMD（头显）位置
        if (Player.instance != null && Player.instance.hmdTransform != null)
        {
            return Player.instance.hmdTransform.position;
        }

        // 备用方案：使用主摄像机位置（非VR环境或SteamVR未初始化时）
        if (Camera.main != null)
        {
            return Camera.main.transform.position;
        }

        // 如果都获取失败，返回零向量
        return Vector3.zero;
    }

    /// <summary>
    /// 获取玩家朝向
    /// 优先使用SteamVR的HMD朝向，备用方案使用主摄像机朝向
    /// </summary>
    /// <returns>玩家的前方方向向量</returns>
    private Vector3 GetPlayerForward()
    {
        // 优先使用SteamVR的Player.instance获取HMD（头显）朝向
        if (Player.instance != null && Player.instance.hmdTransform != null)
        {
            return Player.instance.hmdTransform.forward;
        }

        // 备用方案：使用主摄像机朝向（非VR环境或SteamVR未初始化时）
        if (Camera.main != null)
        {
            return Camera.main.transform.forward;
        }

        // 如果都获取失败，返回默认前方方向
        return Vector3.forward;
    }

    /// <summary>
    /// 获取当前展开状态
    /// </summary>
    /// <returns>true=已展开（物品在玩家面前），false=已收起（物品在脚下）</returns>
    public bool IsExpanded()
    {
        return isExpanded;
    }

    /// <summary>
    /// 获取当前收藏物品数量
    /// </summary>
    /// <returns>当前需要切换显示的收藏物品数量</returns>
    public int GetCollectedItemsCount()
    {
        return collectedItems.Count;
    }
}