using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 物品信息面板视图
/// 负责显示物品名称和描述的UI面板
/// 支持淡入淡出效果，面板跟随物品移动并始终朝向摄像机
/// </summary>
public class ItemInfoPanelView : MonoBehaviour
{
    /// <summary>
    /// 单例实例，提供全局唯一访问点
    /// </summary>
    public static ItemInfoPanelView Instance { get; private set; }

    [Header("UI组件引用")]
    /// <summary>
    /// 物品信息面板GameObject
    /// </summary>
    [Tooltip("物品信息面板")]
    public GameObject infoPanel;

    /// <summary>
    /// 物品名称文本组件
    /// </summary>
    [Tooltip("物品名称文本")]
    public Text itemNameText;

    /// <summary>
    /// 物品描述文本组件
    /// </summary>
    [Tooltip("物品描述文本")]
    public Text descriptionText;

    [Header("显示设置")]
    /// <summary>
    /// 面板相对于物品位置的偏移量
    /// </summary>
    [Tooltip("面板偏移量（相对于物品位置）")]
    public Vector3 panelOffset = new Vector3(0, 0.5f, 0);

    /// <summary>
    /// 面板最大显示距离（米），超过此距离不显示
    /// </summary>
    [Tooltip("面板最大距离（超过此距离不显示）")]
    public float maxDisplayDistance = 5f;

    /// <summary>
    /// 面板淡入时间（秒）
    /// </summary>
    [Tooltip("面板淡入时间")]
    public float fadeInTime = 0.3f;

    /// <summary>
    /// 面板淡出时间（秒）
    /// </summary>
    [Tooltip("面板淡出时间")]
    public float fadeOutTime = 0.2f;

    /// <summary>
    /// 是否启用调试日志（保留此字段以供运行时调试使用）
    /// </summary>
    [Tooltip("启用调试日志")]
    public bool enableDebugLog = false;

    /// <summary>
    /// CanvasGroup组件，用于淡入淡出效果
    /// </summary>
    private CanvasGroup canvasGroup;

    /// <summary>
    /// 当前运行的淡入淡出协程
    /// </summary>
    private Coroutine fadeCoroutine;

    /// <summary>
    /// 当前显示的物品
    /// </summary>
    private ItemCollectionPickup currentItem;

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
    /// 获取或添加CanvasGroup组件，初始隐藏面板
    /// </summary>
    private void Start()
    {
        // 获取或添加CanvasGroup组件（用于淡入淡出效果）
        canvasGroup = infoPanel.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = infoPanel.AddComponent<CanvasGroup>();
        }

        // 初始隐藏面板
        HidePanel();
    }

    /// <summary>
    /// 显示物品信息面板
    /// 更新文本内容，设置面板位置，并播放淡入动画
    /// </summary>
    /// <param name="item">物品组件</param>
    public void ShowPanel(ItemCollectionPickup item)
    {
        if (item == null)
        {
            return;
        }

        currentItem = item;

        // 更新文本内容
        itemNameText.text = item.itemName;
        descriptionText.text = item.description;

        // 更新面板位置
        UpdatePanelPosition(item.transform.position);

        // 显示面板（淡入）
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        fadeCoroutine = StartCoroutine(FadeIn());
    }

    /// <summary>
    /// 隐藏物品信息面板
    /// 播放淡出动画并隐藏面板
    /// </summary>
    public void HidePanel()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        fadeCoroutine = StartCoroutine(FadeOut());
        currentItem = null;
    }

    /// <summary>
    /// 更新面板位置（每帧调用）
    /// 如果有当前物品，则更新面板位置到物品上方
    /// </summary>
    public void UpdatePanelPosition()
    {
        if (currentItem != null)
        {
            UpdatePanelPosition(currentItem.transform.position);
        }
    }

    /// <summary>
    /// 更新面板位置
    /// 将面板移动到目标位置上方，并确保面板朝向摄像机
    /// </summary>
    /// <param name="targetPosition">目标位置（物品位置）</param>
    private void UpdatePanelPosition(Vector3 targetPosition)
    {
        // 将面板移动到物品上方
        infoPanel.transform.position = targetPosition + panelOffset;

        // 确保面板始终朝向摄像机
        if (Camera.main != null)
        {
            infoPanel.transform.rotation = Camera.main.transform.rotation;
        }
    }

    /// <summary>
    /// 淡入效果
    /// 逐渐增加面板的透明度，从0到1
    /// </summary>
    private System.Collections.IEnumerator FadeIn()
    {
        infoPanel.SetActive(true);
        canvasGroup.alpha = 0f;

        float elapsedTime = 0f;
        while (elapsedTime < fadeInTime)
        {
            elapsedTime += Time.deltaTime;
            canvasGroup.alpha = Mathf.Clamp01(elapsedTime / fadeInTime);
            yield return null;
        }

        canvasGroup.alpha = 1f;
    }

    /// <summary>
    /// 淡出效果
    /// 逐渐减少面板的透明度，从1到0，最后隐藏面板
    /// </summary>
    private System.Collections.IEnumerator FadeOut()
    {
        float elapsedTime = 0f;
        while (elapsedTime < fadeOutTime)
        {
            elapsedTime += Time.deltaTime;
            canvasGroup.alpha = 1f - Mathf.Clamp01(elapsedTime / fadeOutTime);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        infoPanel.SetActive(false);
    }

    /// <summary>
    /// 检查物品是否在最大显示距离内
    /// </summary>
    /// <param name="item">物品组件</param>
    /// <returns>true表示在显示距离内，false表示超出距离或参数无效</returns>
    public bool IsWithinDisplayDistance(ItemCollectionPickup item)
    {
        if (item == null || Camera.main == null)
        {
            return false;
        }

        float distance = Vector3.Distance(item.transform.position, Camera.main.transform.position);
        return distance <= maxDisplayDistance;
    }
}