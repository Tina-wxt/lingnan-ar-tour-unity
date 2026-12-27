using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using VRTK;

/// <summary>
/// 当 RawImage 被手部射线接触时，在其右边生成放大图
/// </summary>
[RequireComponent(typeof(RawImage))]
[RequireComponent(typeof(BoxCollider))]
public class RawImageZoomOnPointer : MonoBehaviour
{
    [Header("放大设置")]
    [Tooltip("放大倍率")]
    [Range(1f, 5f)]
    public float zoomScale = 2f;

    [Tooltip("放大图与原图的距离（米）")]
    public float offsetDistance = -2f;

    [Header("样式设置")]
    [Tooltip("放大图背景颜色")]
    public Color backgroundColor = Color.gray;

    [Tooltip("是否显示边框")]
    public bool showBorder = true;

    [Header("调试")]
    [Tooltip("是否显示调试信息")]
    public bool showDebug = true;

    // 私有变量
    private RawImage rawImage;
    private GameObject zoomPanel;
    private bool isHovered = false;
    private Canvas parentCanvas;

    void Start()
    {
        rawImage = GetComponent<RawImage>();
        
        // 获取父级 Canvas
        parentCanvas = GetComponentInParent<Canvas>();
        
        // 设置 Collider
        SetupCollider();
        
        if (showDebug)
        {
            Debug.Log($"[RawImageZoomOnPointer] 初始化完成");
            Debug.Log($"  - RawImage: {rawImage.name}");
            Debug.Log($"  - Texture: {(rawImage.texture != null ? rawImage.texture.name : "NULL！")}");
            Debug.Log($"  - 原图大小: {GetComponent<RectTransform>().rect.size}");
            if (parentCanvas != null)
            {
                Debug.Log($"  - Canvas Scale: {parentCanvas.transform.localScale}");
            }
        }
    }

    void SetupCollider()
    {
        BoxCollider collider = GetComponent<BoxCollider>();
        RectTransform rect = GetComponent<RectTransform>();
        
        collider.size = new Vector3(rect.rect.width, rect.rect.height, 0.1f);
        collider.center = new Vector3(0, 0, 0);
    }

    void Update()
    {
        isHovered = CheckRaycast();

        if (isHovered && zoomPanel == null)
        {
            if (showDebug) Debug.Log("[RawImageZoomOnPointer] 射线接触，创建放大图");
            CreateZoomImage();
        }
        else if (!isHovered && zoomPanel != null)
        {
            if (showDebug) Debug.Log("[RawImageZoomOnPointer] 射线离开，销毁放大图");
            Destroy(zoomPanel);
            zoomPanel = null;
        }
    }

    bool CheckRaycast()
    {
        VRTK_Pointer[] pointers = FindObjectsOfType<VRTK_Pointer>();
        
        foreach (var pointer in pointers)
        {
            if (pointer.IsPointerActive() && pointer.pointerRenderer != null)
            {
                RaycastHit hit = pointer.pointerRenderer.GetDestinationHit();
                
                if (hit.collider != null && hit.collider == GetComponent<Collider>())
                {
                    if (showDebug) Debug.Log($"[RawImageZoomOnPointer] 检测到射线接触！Pointer: {pointer.name}");
                    return true;
                }
            }
        }
        return false;
    }

    void CreateZoomImage()
    {
        RectTransform originalRect = rawImage.GetComponent<RectTransform>();
        
        // 创建放大图面板
        zoomPanel = new GameObject("ZoomPanel");
        RectTransform zoomRect = zoomPanel.AddComponent<RectTransform>();
        zoomPanel.transform.SetParent(originalRect.parent, false);

        // 设置大小
        Vector2 originalSize = originalRect.rect.size;
        Vector2 zoomSize = originalSize * zoomScale;
        zoomRect.sizeDelta = zoomSize;

        // 获取 Canvas 的缩放
        Vector3 canvasScale = Vector3.one;
        if (parentCanvas != null)
        {
            canvasScale = parentCanvas.transform.localScale;
        }

        // 计算位置（在原图右边）
        // 考虑 Canvas 的缩放
        Vector3 pos = originalRect.position;
        float scaledOriginalWidth = originalSize.x * canvasScale.x;
        float scaledZoomWidth = zoomSize.x * canvasScale.x;
        pos.x += (scaledOriginalWidth + scaledZoomWidth) / 2f + offsetDistance;
        zoomRect.position = pos;

        // 添加背景（这样即使没有 Texture 也能看到）
        Image background = zoomPanel.AddComponent<Image>();
        background.color = backgroundColor;

        // 创建 RawImage 子对象
        GameObject imageObj = new GameObject("ZoomImage");
        RectTransform imageRect = imageObj.AddComponent<RectTransform>();
        imageObj.transform.SetParent(zoomPanel.transform, false);
        imageRect.anchorMin = Vector2.zero;
        imageRect.anchorMax = Vector2.one;
        imageRect.offsetMin = Vector2.zero;
        imageRect.offsetMax = Vector2.zero;

        // 添加 RawImage
        RawImage zoomRawImage = imageObj.AddComponent<RawImage>();
        zoomRawImage.texture = rawImage.texture;
        zoomRawImage.color = rawImage.color;

        // 创建边框
        if (showBorder)
        {
            CreateBorder(zoomRect.sizeDelta, canvasScale);
        }

        if (showDebug)
        {
            Debug.Log($"[RawImageZoomOnPointer] 放大图创建完成！");
            Debug.Log($"  - Canvas Scale: {canvasScale}");
            Debug.Log($"  - 原图大小: {originalSize}");
            Debug.Log($"  - 放大后大小: {zoomSize}");
            Debug.Log($"  - 缩放后原图宽度: {scaledOriginalWidth}");
            Debug.Log($"  - 缩放后放大图宽度: {scaledZoomWidth}");
            Debug.Log($"  - 原图位置: {originalRect.position}");
            Debug.Log($"  - 放大图位置: {zoomRect.position}");
            Debug.Log($"  - Texture: {(zoomRawImage.texture != null ? zoomRawImage.texture.name : "NULL")}");
        }
    }

    void CreateBorder(Vector2 size, Vector3 canvasScale)
    {
        float borderWidth = 0.005f;
        Color borderColor = Color.white;
        
        // 边框宽度也需要考虑 Canvas 缩放
        float scaledBorderWidth = borderWidth / canvasScale.x;
        
        CreateBorderPart("Top", new Vector2(size.x + scaledBorderWidth * 2, scaledBorderWidth), new Vector3(0, size.y / 2 + scaledBorderWidth / 2, 0), borderColor);
        CreateBorderPart("Bottom", new Vector2(size.x + scaledBorderWidth * 2, scaledBorderWidth), new Vector3(0, -size.y / 2 - scaledBorderWidth / 2, 0), borderColor);
        CreateBorderPart("Left", new Vector2(scaledBorderWidth, size.y), new Vector3(-size.x / 2 - scaledBorderWidth / 2, 0, 0), borderColor);
        CreateBorderPart("Right", new Vector2(scaledBorderWidth, size.y), new Vector3(size.x / 2 + scaledBorderWidth / 2, 0, 0), borderColor);
    }

    void CreateBorderPart(string name, Vector2 size, Vector3 position, Color color)
    {
        GameObject borderObj = new GameObject("Border_" + name);
        RectTransform borderRect = borderObj.AddComponent<RectTransform>();
        borderObj.transform.SetParent(zoomPanel.transform, false);
        borderRect.sizeDelta = size;
        borderRect.localPosition = position;
        borderRect.pivot = new Vector2(0.5f, 0.5f);

        Image borderImage = borderObj.AddComponent<Image>();
        borderImage.color = color;
    }

    void OnDestroy()
    {
        if (zoomPanel != null)
        {
            Destroy(zoomPanel);
        }
    }
}