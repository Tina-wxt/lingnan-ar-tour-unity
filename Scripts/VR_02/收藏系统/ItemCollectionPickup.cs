using UnityEngine;
using Valve.VR.InteractionSystem;
using VRTK;

/// <summary>
/// 可收藏物品组件
/// 挂载到可收藏的物品上，支持事件响应和业务逻辑
/// 输入处理已移到CollectionInputController
/// 符合MVC架构中的Component层
/// </summary>
[RequireComponent(typeof(Interactable))]
public class ItemCollectionPickup : MonoBehaviour
{
    [Header("物品信息")]
    /// <summary>
    /// 物品唯一标识符，用于区分不同物品
    /// </summary>
    [Tooltip("物品ID，用于标识物品")]
    public string itemId;

    /// <summary>
    /// 物品显示名称，用于UI展示
    /// </summary>
    [Tooltip("物品名称，用于显示")]
    public string itemName;

    /// <summary>
    /// 物品描述信息，用于在物品信息面板中显示
    /// </summary>
    [Tooltip("物品描述，用于信息面板显示")]
    [TextArea(3, 5)]  // TextArea属性允许在Inspector中显示多行文本
    public string description;

    /// <summary>
    /// 物品预制体引用，用于后续重新生成物品
    /// </summary>
    [Tooltip("物品预制体，用于后续重新生成")]
    public GameObject itemPrefab;

    /// <summary>
    /// 该物品是否为工具（工具可以吸附到腰部挂载点）
    /// </summary>
    [Tooltip("该物品是否为工具")]
    public bool isTool = false;

    [Header("收藏设置")]
    /// <summary>
    /// 收藏时播放的音效（可选）
    /// </summary>
    [Tooltip("收藏时的音效（可选）")]
    public AudioClip collectSound;

    /// <summary>
    /// 是否启用调试日志（保留此字段以供运行时调试使用）
    /// </summary>
    [Tooltip("启用调试日志")]
    public bool enableDebugLog = false;

    [Header("抓取设置")]
    /// <summary>
    /// 物品被抓取后是否自动从收藏列表中移除
    /// </summary>
    [Tooltip("物品被抓取后是否自动取消收藏标记")]
    public bool unmarkOnPickup = true;

    /// <summary>
    /// SteamVR的Interactable组件引用（用于VR手柄交互）
    /// </summary>
    private Interactable interactable;

    /// <summary>
    /// VRTK的InteractableObject组件引用（用于VRTK系统）
    /// </summary>
    private VRTK_InteractableObject vrtkInteractable;

    /// <summary>
    /// 初始化物品组件
    /// 获取必要的组件引用，订阅VRTK事件
    /// </summary>
    private void Start()
    {
        // 获取SteamVR的Interactable组件（用于VR手柄交互）
        interactable = GetComponent<Interactable>();
        if (interactable == null)
        {
            return;
        }

        // 获取VRTK的InteractableObject组件（用于VRTK系统）
        vrtkInteractable = GetComponent<VRTK_InteractableObject>();
        if (vrtkInteractable != null)
        {
            // 订阅VRTK的抓取事件
            vrtkInteractable.InteractableObjectGrabbed += OnVRTKObjectGrabbed;
            // 订阅VRTK的释放事件
            vrtkInteractable.InteractableObjectUngrabbed += OnVRTKObjectUngrabbed;
        }

        // 自动获取预制体引用（如果未设置，使用自身作为预制体）
        // 这样在恢复物品时可以找到对应的预制体
        if (itemPrefab == null)
        {
            itemPrefab = gameObject;
        }
    }

    /// <summary>
    /// 销毁时取消订阅VRTK事件，防止内存泄漏
    /// </summary>
    private void OnDestroy()
    {
        if (vrtkInteractable != null)
        {
            vrtkInteractable.InteractableObjectGrabbed -= OnVRTKObjectGrabbed;
            vrtkInteractable.InteractableObjectUngrabbed -= OnVRTKObjectUngrabbed;
        }
    }

    /// <summary>
    /// 当物品被抓取到手上时调用（SteamVR事件）
    /// 自动取消收藏标记，从收藏列表中移除物品
    /// </summary>
    /// <param name="hand">抓取的手部对象</param>
    private void OnAttachedToHand(Hand hand)
    {
        // 检查是否启用了抓取后自动取消收藏标记
        if (!unmarkOnPickup)
        {
            return;
        }

        // 检查物品是否在收藏列表中
        if (ItemCollectionManager.Instance != null)
        {
            int index = ItemCollectionManager.Instance.FindCollectedItemIndex(itemId);

            if (index >= 0)
            {
                var itemData = ItemCollectionManager.Instance.GetCollectedItemData(index);

                if (itemData != null && itemData.isMarked)
                {
                    // 从收藏列表中移除物品
                    bool removed = ItemCollectionManager.Instance.RemoveCollectedItem(index);
                }
            }
        }
    }

    /// <summary>
    /// VRTK抓取事件处理
    /// 当物品被VRTK系统抓取时调用
    /// 自动取消收藏标记，从收藏列表中移除物品
    /// </summary>
    private void OnVRTKObjectGrabbed(object sender, InteractableObjectEventArgs e)
    {
        // 检查是否启用了抓取后自动取消收藏标记
        if (!unmarkOnPickup)
        {
            return;
        }

        // 检查物品是否在收藏列表中
        if (ItemCollectionManager.Instance != null)
        {
            int index = ItemCollectionManager.Instance.FindCollectedItemIndex(itemId);

            if (index >= 0)
            {
                var itemData = ItemCollectionManager.Instance.GetCollectedItemData(index);

                if (itemData != null && itemData.isMarked)
                {
                    // 从收藏列表中移除物品
                    bool removed = ItemCollectionManager.Instance.RemoveCollectedItem(index);
                }
            }
        }
    }

    /// <summary>
    /// VRTK释放事件处理
    /// 当物品从VRTK系统释放时调用
    /// 检查是否可以吸附到腰间挂载点
    /// </summary>
    private void OnVRTKObjectUngrabbed(object sender, InteractableObjectEventArgs e)
    {
        // 此方法保留为空，可用于后续扩展
        // 例如：检查是否可以吸附到腰部挂载点
    }

    /// <summary>
    /// 收藏物品的核心逻辑
    /// 将物品信息保存到ItemCollectionManager，并将物品移动到玩家脚下远处
    /// </summary>
    public void CollectItem()
    {
        // 检查收藏管理器是否存在
        if (ItemCollectionManager.Instance == null)
        {
            return;
        }

        // 调用收藏管理器收藏物品（记录物品信息）
        bool success = ItemCollectionManager.Instance.CollectItem(gameObject, itemId, itemName, itemPrefab);

        if (success)
        {
            // 播放收藏音效（增强用户体验）
            if (collectSound != null)
            {
                AudioSource.PlayClipAtPoint(collectSound, transform.position);
            }

            // 将物体移动到脚下指定距离处（而不是销毁）
            // 这样可以保留物体状态，方便后续恢复
            MoveToFeetDistance(10f);
        }
    }

    /// <summary>
    /// 将物体移动到脚下指定距离处
    /// 计算玩家脚下前方指定距离的位置，并移动物品到该位置
    /// 同时禁用物理、碰撞体和交互组件
    /// </summary>
    /// <param name="distance">距离玩家脚下的距离（米）</param>
    private void MoveToFeetDistance(float distance)
    {
        // 获取玩家位置（使用Camera.main作为玩家头部位置）
        if (Camera.main != null)
        {
            // 获取头部位置
            Vector3 headPosition = Camera.main.transform.position;

            // 计算脚下位置（假设玩家高度约1.7米，脚下约在头部下方1.5米）
            Vector3 feetPosition = headPosition - Vector3.up * 1.5f;

            // 计算脚下前方指定距离的位置
            Vector3 targetPosition = feetPosition + Camera.main.transform.forward * distance;

            // 移动物品到目标位置
            transform.position = targetPosition;

            // 禁用物体的物理（isKinematic=true表示不受物理引擎影响）
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
            }

            // 禁用所有碰撞体
            Collider[] colliders = GetComponents<Collider>();
            foreach (var col in colliders)
            {
                col.enabled = false;
            }

            // 禁用Interactable组件（禁止SteamVR手柄交互）
            Interactable interactable = GetComponent<Interactable>();
            if (interactable != null)
            {
                interactable.enabled = false;
            }
        }
    }

    /// <summary>
    /// 获取物品ID
    /// </summary>
    /// <returns>物品唯一标识符</returns>
    public string GetItemId()
    {
        return itemId;
    }

    /// <summary>
    /// 获取物品名称
    /// </summary>
    /// <returns>物品显示名称</returns>
    public string GetItemName()
    {
        return itemName;
    }

    /// <summary>
    /// 获取物品是否为工具
    /// </summary>
    /// <returns>true表示是工具，false表示不是工具</returns>
    public bool IsTool()
    {
        return isTool;
    }
}