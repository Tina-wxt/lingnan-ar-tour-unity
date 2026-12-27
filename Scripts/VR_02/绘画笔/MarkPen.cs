using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 绘画笔脚本
/// 功能：在板子上绘制笔刷痕迹
/// 原理：通过射线检测笔头与板子的接触，使用RenderTexture和Shader实现绘画效果
/// </summary>
public class MarkPen : MonoBehaviour
{
    [Header("笔刷设置")]
    [Tooltip("笔刷大小")]
    public float brushSize = 0.01f;

    [Tooltip("笔刷颜色")]
    public Color brushCol = Color.red;

    [Header("对象引用")]
    [Tooltip("笔头Transform（用于发射射线检测板子）")]
    public Transform penHead;

    [Tooltip("板子Transform（用于获取渲染材质）")]
    public Transform board;

    private Texture tex;//板子原始纹理
    public RenderTexture cacheTex;//缓存上一帧的纹理
    RenderTexture currentTex;//当前帧的纹理
    private float brushMaxSize;//笔刷最大尺寸
    private Material effectMat;//绘制笔刷的材质
    private Material renderMat;//用于显示最终的绘制效果
    private Vector2 lastuv;//上一次笔头在板子上的UV坐标位置
    private bool isDown;//笔头是否按下

    void Start()
    {
        Initialized();//初始化
    }

    /// <summary>
    /// 每帧调用，检测笔头与板子的接触并绘制
    /// </summary>
    void Update()
    {
        // 从笔头位置发射射线，方向为笔头前方（取反，因为模型方向问题）
        Ray ray = new Ray(penHead.position, -penHead.forward);

        // 射线检测板子（检测距离1米，只检测Board层）
        if(Physics.Raycast(ray, out RaycastHit RaycastHit, 1, LayerMask.GetMask("Board")))
        {
            // 如果笔头距离板子小于0.1米（说明笔头接触到板子）
            if(RaycastHit.distance < 0.1f)
            {
                // 如果之前没有按下，现在开始绘画
                if (!isDown)
                {
                    isDown = true;
                    // 记录当前UV坐标作为起始点
                    lastuv = RaycastHit.textureCoord2;
                }

                // 根据距离动态调整笔刷大小（距离越近，笔刷越大）
                brushSize = Mathf.Clamp(0.05f / RaycastHit.distance * 0.001f, 0, brushMaxSize);

                // 将笔刷绘制到板子上
                RenderBrushToBoard(RaycastHit);

                // 更新上一次的UV坐标
                lastuv = RaycastHit.textureCoord2;
            }
            else
            {
                // 笔头离开板子，停止绘画
                isDown = false;
            }
        }
        else
        {
            // 没有检测到板子，停止绘画
            isDown = false;
        }
    }

    /// <summary>
    /// 将笔刷绘制到板子上
    /// 在上一次位置和当前位置之间进行插值，确保连续线条
    /// </summary>
    /// <param name="hit">射线检测结果，包含板子上的UV坐标</param>
    private void RenderBrushToBoard(RaycastHit hit)
    {
        // 计算当前UV坐标与上一次UV坐标的方向向量
        Vector2 dir = hit.textureCoord2 - lastuv;

        // 如果移动距离大于笔刷大小，需要进行插值绘制
        // 这样可以避免快速移动时出现断断续续的笔触
        if(Vector3.SqrMagnitude(dir) > brushSize * brushSize)
        {
            // 计算需要插值的次数
            int length = Mathf.CeilToInt(dir.magnitude / brushSize);

            // 在两点之间进行插值绘制
            for (int i = 0; i < length; i++)
            {
                // 从上一次位置开始，沿着方向逐步绘制
                RenderToMatTex(lastuv + dir.normalized * brushSize * i);
            }
        }

        // 绘制当前点
        RenderToMatTex(hit.textureCoord2);
    }

    /// <summary>
    /// 在指定UV坐标位置绘制笔刷
    /// 使用Shader进行纹理处理
    /// </summary>
    /// <param name="uv">板子上的UV坐标</param>
    private void RenderToMatTex(Vector2 uv)
    {
        // 设置Shader参数：笔刷位置（xy=当前位置，zw=上一次位置）
        effectMat.SetVector("_BrushPos", new Vector4(uv.x, uv.y, lastuv.x, lastuv.y));

        // 设置Shader参数：笔刷颜色
        effectMat.SetColor("_BrushColor", brushCol);

        // 设置Shader参数：笔刷大小
        effectMat.SetFloat("_BrushSize", brushSize);

        // 使用Shader将cacheTex渲染到currentTex（添加新的笔刷痕迹）
        Graphics.Blit(cacheTex, currentTex, effectMat);

        // 将currentTex设置为板子的主纹理
        renderMat.SetTexture("_MainTex", currentTex);

        // 将currentTex复制回cacheTex，为下一帧做准备
        Graphics.Blit(currentTex, cacheTex);
    }

    /// <summary>
    /// 初始化绘画笔系统
    /// 创建RenderTexture和材质，准备绘画
    /// </summary>
    private void Initialized()
    {
        // 保存笔刷最大尺寸
        brushMaxSize = brushSize;

        // 创建使用MarkPenEffect Shader的材质
        effectMat = new Material(Shader.Find("Brush/MarkPenEffect"));

        // 获取板子的材质
        Material boardMat = board.GetComponent<MeshRenderer>().material;

        // 保存板子原始纹理
        tex = boardMat.mainTexture;

        // 保存板子渲染材质引用
        renderMat = boardMat;

        // 创建缓存纹理（尺寸与原始纹理相同，格式为ARGB32）
        cacheTex = new RenderTexture(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);

        // 将原始纹理复制到缓存纹理
        Graphics.Blit(tex, cacheTex);

        // 将缓存纹理设置为板子的主纹理
        renderMat.SetTexture("_MainTex", cacheTex);

        // 创建当前帧纹理（用于渲染处理）
        currentTex = new RenderTexture(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
    }
}
