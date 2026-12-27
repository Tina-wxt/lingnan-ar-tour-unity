using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 切割平面方向枚举
/// 
/// 说明：
/// 定义切割平面的三种可能方向
/// 根据凿子的朝向选择切割平面法线方向
/// </summary>
public enum CutPlaneDirection
{
    Right,   // YZ面，法线为Right方向（X轴），最常用
    Up,      // XZ面，法线为Up方向（Y轴）
    Forward  // XY面，法线为Forward方向（Z轴）
}

/// <summary>
/// 切割结果类
/// 
/// 说明：
/// 封装Mesh切割的结果
/// 包含切割后的两部分Mesh
/// </summary>
public class MultipleCutResult
{
    public bool success;//切割是否成功
    
    public Mesh topMesh;//上半部分Mesh
    
    public Mesh bottomMesh;//下半部分Mesh
}

/// <summary>
/// Mesh切割核心算法（静态工具类）
/// 
/// 功能说明：
/// 1. 提供Mesh切割的核心算法
/// 2. 支持任意形状的Mesh切割
/// 3. 自动生成切割面（封口）
/// 4. 处理各种边界情况（包括竖直切割）
/// 
/// 使用方法：
/// MultipleCutResult result = MeshCutter.CutMesh(
///     originalMesh,      // 原始Mesh
///     objectTransform,   // 物体变换
///     planePosition,     // 切割平面位置
///     planeNormal,       // 切割平面法线
///     slicable           // SlicableObject引用（用于参数）
/// );
/// 
/// 算法流程：
/// 1. 遍历所有三角形
/// 2. 计算每个顶点到切割平面的距离
/// 3. 判断三角形是否被切割
/// 4. 如果被切割，计算交点并分割三角形
/// 5. 收集切割面顶点
/// 6. 去重切割面顶点
/// 7. 创建切割面（三角剖分）
/// 8. 生成两部分Mesh
/// 
/// 注意：
/// - 这是一个静态类，不需要实例化
/// - 不需要挂载到任何物体上
/// - 可以被任何物体调用
/// </summary>
public static class MeshCutter
{
    /// <summary>
    /// 切割Mesh - 主入口方法
    /// 
    /// 功能：
    /// 1. 验证输入Mesh是否有效
    /// 2. 创建切割平面
    /// 3. 遍历所有三角形并切割
    /// 4. 创建切割面（封口）
    /// 5. 生成两部分Mesh
    /// 
    /// 参数：
    /// - originalMesh: 原始Mesh（要切割的Mesh）
    /// - objectTransform: 物体的Transform（用于坐标转换）
    /// - planePositionWorld: 切割平面位置（世界坐标）
    /// - planeNormalWorld: 切割平面法线（世界坐标）
    /// - slicable: SlicableObject引用（用于获取配置参数）
    /// 
    /// 返回：
    /// - MultipleCutResult: 切割结果，包含两部分Mesh
    /// </summary>
    public static MultipleCutResult CutMesh(Mesh originalMesh, Transform objectTransform, 
        Vector3 planePositionWorld, Vector3 planeNormalWorld, SlicableObject slicable)
    {
        // 验证输入Mesh是否有效
        if (originalMesh == null || originalMesh.vertices.Length == 0)
        {
            Debug.LogError("[MeshCutter] 原始Mesh为空！");
            return null;
        }

        // ========================================
        // 获取原始Mesh数据
        // ========================================
        Vector3[] vertices = originalMesh.vertices;      // 顶点位置
        int[] triangles = originalMesh.triangles;      // 三角形索引（每3个索引代表一个三角形）
        Vector3[] normals = originalMesh.normals;        // 顶点法线
        Vector2[] uv = originalMesh.uv;                // 顶点UV坐标

        // ========================================
        // 创建切割平面（局部坐标系）
        // ========================================
        // 为什么使用局部坐标系？
        // - 简化计算
        // - 避免坐标转换的累积误差
        // - 提高计算精度
        
        Plane cutPlane = new Plane();
        
        // 将世界坐标转换为局部坐标
        Vector3 planePositionLocal = objectTransform.InverseTransformPoint(planePositionWorld);
        Vector3 planeNormalLocal = objectTransform.InverseTransformDirection(planeNormalWorld).normalized;
        
        // 设置切割平面（局部坐标系）
        cutPlane.SetNormalAndPosition(planeNormalLocal, planePositionLocal);

        Debug.Log($"[MeshCutter] 切割平面（局部）- 法线: {planeNormalLocal}, 位置: {planePositionLocal}");

        // ========================================
        // 存储切割后的两部分数据
        // ========================================
        
        // 上半部分数据（在切割平面上方）
        List<Vector3> topVertices = new List<Vector3>();
        List<int> topTriangles = new List<int>();
        List<Vector3> topNormals = new List<Vector3>();
        List<Vector2> topUV = new List<Vector2>();

        // 下半部分数据（在切割平面下方）
        List<Vector3> bottomVertices = new List<Vector3>();
        List<int> bottomTriangles = new List<int>();
        List<Vector3> bottomNormals = new List<Vector3>();
        List<Vector2> bottomUV = new List<Vector2>();

        // ========================================
        // 关键修复：使用共享的切割面顶点列表
        // ========================================
        // 修复说明：
        // 之前使用两个独立的列表 cutFaceVerticesTop 和 cutFaceVerticesBottom
        // 由于顶点添加顺序不同，导致去重后的顶点顺序不一致
        // 这使得 Drop Bottom 时封口顶点顺序错误，导致封口"炸开"
        // 
        // 解决方案：使用一个共享的切割面顶点列表
        // 这样可以确保上下两部分使用相同的顶点和相同的顺序
        // ========================================
        List<Vector3> cutFaceVertices = new List<Vector3>();

        // ========================================
        // 遍历所有三角形并切割
        // ========================================
        for (int i = 0; i < triangles.Length; i += 3)
        {
            // 获取三角形的三个顶点索引
            int i0 = triangles[i];
            int i1 = triangles[i + 1];
            int i2 = triangles[i + 2];

            // 获取三角形的三个顶点位置
            Vector3 v0 = vertices[i0];
            Vector3 v1 = vertices[i1];
            Vector3 v2 = vertices[i2];

            // 获取三角形的三个顶点法线
            Vector3 n0 = normals[i0];
            Vector3 n1 = normals[i1];
            Vector3 n2 = normals[i2];

            // 获取三角形的三个顶点UV坐标
            Vector2 uv0 = uv[i0];
            Vector2 uv1 = uv[i1];
            Vector2 uv2 = uv[i2];

            // 计算三个顶点到切割平面的距离
            // 距离 > 0: 顶点在平面上方
            // 距离 < 0: 顶点在平面下方
            // 距离 = 0: 顶点在平面上
            float d0 = cutPlane.GetDistanceToPoint(v0);
            float d1 = cutPlane.GetDistanceToPoint(v1);
            float d2 = cutPlane.GetDistanceToPoint(v2);

            // 切割三角形
            CutTriangle(
                cutPlane,
                topVertices, topTriangles, topNormals, topUV,
                bottomVertices, bottomTriangles, bottomNormals, bottomUV,
                cutFaceVertices,
                v0, v1, v2,
                n0, n1, n2,
                uv0, uv1, uv2,
                d0, d1, d2
            );
        }

        // ========================================
        // 关键修复：只去重一次（共享列表）
        // ========================================
        cutFaceVertices = RemoveDuplicateVertices(cutFaceVertices, slicable.vertexDuplicateThreshold);

        Debug.Log($"[MeshCutter] 切割面顶点数（去重后）: {cutFaceVertices.Count}");

        // ========================================
        // 创建切割面（封口）
        // ========================================
        
        // 上部切割面：法线应该朝向平面法线的反方向
        if (cutFaceVertices.Count >= 3)
        {
            Vector3 topFaceNormal = planeNormalLocal * slicable.cutFaceNormalMultiplier;
            CreateCutFaceImproved(topVertices, topTriangles, topNormals, topUV, 
                cutFaceVertices, topFaceNormal, objectTransform.position, slicable);
        }
        else
        {
            Debug.LogWarning($"[MeshCutter] 切割面顶点不足（{cutFaceVertices.Count}），无法创建封口！");
        }

        // 下部切割面：法线应该朝向平面法线的正方向
        if (cutFaceVertices.Count >= 3)
        {
            Vector3 bottomFaceNormal = -planeNormalLocal * slicable.cutFaceNormalMultiplier;
            CreateCutFaceImproved(bottomVertices, bottomTriangles, bottomNormals, bottomUV, 
                cutFaceVertices, bottomFaceNormal, objectTransform.position, slicable);
        }

        // 生成Mesh
        Mesh topMesh = CreateMesh(topVertices, topTriangles, topNormals, topUV);
        Mesh bottomMesh = CreateMesh(bottomVertices, bottomTriangles, bottomNormals, bottomUV);

        // 返回结果
        MultipleCutResult result = new MultipleCutResult();
        result.success = true;
        result.topMesh = topMesh;
        result.bottomMesh = bottomMesh;

        return result;
    }

    /// <summary>
    /// 切割三角形
    /// </summary>
    private static void CutTriangle(
        Plane cutPlane,
        List<Vector3> topVertices, List<int> topTriangles, List<Vector3> topNormals, List<Vector2> topUV,
        List<Vector3> bottomVertices, List<int> bottomTriangles, List<Vector3> bottomNormals, List<Vector2> bottomUV,
        List<Vector3> cutFaceVertices,
        Vector3 v0, Vector3 v1, Vector3 v2,
        Vector3 n0, Vector3 n1, Vector3 n2,
        Vector2 uv0, Vector2 uv1, Vector2 uv2,
        float d0, float d1, float d2)
    {
        // 存储切割后的顶点
        List<Vector3> topVerts = new List<Vector3>();
        List<Vector3> bottomVerts = new List<Vector3>();
        List<Vector3> topNorms = new List<Vector3>();
        List<Vector3> bottomNorms = new List<Vector3>();
        List<Vector2> topUVs = new List<Vector2>();
        List<Vector2> bottomUVs = new List<Vector2>();

        // 检查每条边是否与平面相交
        CheckEdge(cutPlane, v0, v1, n0, n1, uv0, uv1, d0, d1, 
                  topVerts, bottomVerts, topNorms, bottomNorms, topUVs, bottomUVs, 
                  cutFaceVertices);
        CheckEdge(cutPlane, v1, v2, n1, n2, uv1, uv2, d1, d2, 
                  topVerts, bottomVerts, topNorms, bottomNorms, topUVs, bottomUVs, 
                  cutFaceVertices);
        CheckEdge(cutPlane, v2, v0, n2, n0, uv2, uv0, d2, d0, 
                  topVerts, bottomVerts, topNorms, bottomNorms, topUVs, bottomUVs, 
                  cutFaceVertices);

        // 生成新的三角形
        if (topVerts.Count >= 3)
        {
            AddTrianglesFromVertices(topVertices, topTriangles, topNormals, topUV, topVerts, topNorms, topUVs);
        }

        if (bottomVerts.Count >= 3)
        {
            AddTrianglesFromVertices(bottomVertices, bottomTriangles, bottomNormals, bottomUV, bottomVerts, bottomNorms, bottomUVs);
        }
    }

    /// <summary>
    /// 检查边是否与平面相交
    /// </summary>
    private static void CheckEdge(
        Plane cutPlane,
        Vector3 v0, Vector3 v1,
        Vector3 n0, Vector3 n1,
        Vector2 uv0, Vector2 uv1,
        float d0, float d1,
        List<Vector3> topVerts, List<Vector3> bottomVerts,
        List<Vector3> topNorms, List<Vector3> bottomNorms,
        List<Vector2> topUVs, List<Vector2> bottomUVs,
        List<Vector3> cutFaceVertices)
    {
        // 如果边与平面相交（d0和d1符号相反）
        if (d0 * d1 < 0)
        {
            float denominator = (d0 - d1);
            if (Mathf.Abs(denominator) < 0.0001f) return;

            float t = d0 / denominator;

            // 计算交点
            Vector3 intersection = Vector3.Lerp(v0, v1, t);
            Vector3 normal = Vector3.Lerp(n0, n1, t).normalized;
            Vector2 uv = Vector3.Lerp(uv0, uv1, t);

            // ========================================
            // 关键修复：只添加到共享的切割面顶点列表
            // ========================================
            cutFaceVertices.Add(intersection);

            // 根据顶点位置分配到上下两部分
            if (d0 > 0)
            {
                // v0在平面上方
                topVerts.Add(v0);
                topNorms.Add(n0);
                topUVs.Add(uv0);

                // 交点分配到下方
                bottomVerts.Add(intersection);
                bottomNorms.Add(normal);
                bottomUVs.Add(uv);

                // 交点也分配到上方
                topVerts.Add(intersection);
                topNorms.Add(normal);
                topUVs.Add(uv);
            }
            else
            {
                // v0在平面下方
                bottomVerts.Add(v0);
                bottomNorms.Add(n0);
                bottomUVs.Add(uv0);

                // 交点分配到上方
                topVerts.Add(intersection);
                topNorms.Add(normal);
                topUVs.Add(uv);

                // 交点也分配到下方
                bottomVerts.Add(intersection);
                bottomNorms.Add(normal);
                bottomUVs.Add(uv);
            }
        }
        else
        {
            // 边不与平面相交
            if (d0 > 0)
            {
                topVerts.Add(v0);
                topNorms.Add(n0);
                topUVs.Add(uv0);
            }
            else if (d0 < 0)
            {
                bottomVerts.Add(v0);
                bottomNorms.Add(n0);
                bottomUVs.Add(uv0);
            }
            // d0 == 0 的情况忽略，避免重复添加
        }
    }

    /// <summary>
    /// 从顶点列表生成三角形
    /// </summary>
    private static void AddTrianglesFromVertices(
        List<Vector3> vertices, List<int> triangles, List<Vector3> normals, List<Vector2> uv,
        List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs)
    {
        if (verts.Count < 3) return;

        // 简化处理：使用前三个顶点
        AddTriangle(vertices, triangles, normals, uv,
                   verts[0], verts[1], verts[2],
                   norms[0], norms[1], norms[2],
                   uvs[0], uvs[1], uvs[2]);

        // 如果有第四个顶点，生成第二个三角形（四边形）
        if (verts.Count >= 4)
        {
            AddTriangle(vertices, triangles, normals, uv,
                       verts[0], verts[2], verts[3],
                       norms[0], norms[2], norms[3],
                       uvs[0], uvs[2], uvs[3]);
        }
    }

    /// <summary>
    /// 添加三角形到列表
    /// </summary>
    private static void AddTriangle(
        List<Vector3> vertices, List<int> triangles, List<Vector3> normals, List<Vector2> uv,
        Vector3 v0, Vector3 v1, Vector3 v2,
        Vector3 n0, Vector3 n1, Vector3 n2,
        Vector2 uv0, Vector2 uv1, Vector2 uv2)
    {
        int index = vertices.Count;
        vertices.Add(v0);
        vertices.Add(v1);
        vertices.Add(v2);
        triangles.Add(index);
        triangles.Add(index + 1);
        triangles.Add(index + 2);
        normals.Add(n0);
        normals.Add(n1);
        normals.Add(n2);
        uv.Add(uv0);
        uv.Add(uv1);
        uv.Add(uv2);
    }

    /// <summary>
    /// 去重顶点列表
    /// </summary>
    private static List<Vector3> RemoveDuplicateVertices(List<Vector3> vertices, float threshold)
    {
        List<Vector3> uniqueVertices = new List<Vector3>();

        foreach (Vector3 v in vertices)
        {
            bool isDuplicate = false;
            foreach (Vector3 existing in uniqueVertices)
            {
                if (Vector3.Distance(v, existing) < threshold)
                {
                    isDuplicate = true;
                    break;
                }
            }
            if (!isDuplicate)
            {
                uniqueVertices.Add(v);
            }
        }

        return uniqueVertices;
    }

    /// <summary>
    /// 创建改进的切割面（封口）- 使用鲁棒的三角剖分算法
    /// ========================================
    /// 关键修复：改进切向量计算，处理各种边界情况
    /// ========================================
    /// </summary>
    private static void CreateCutFaceImproved(
        List<Vector3> vertices, List<int> triangles, List<Vector3> normals, List<Vector2> uv,
        List<Vector3> cutFaceVertices, Vector3 faceNormal, Vector3 objectWorldPosition, SlicableObject slicable)
    {
        if (cutFaceVertices.Count < 3) return;

        Debug.Log($"[MeshCutter] 开始创建切割面 - 顶点数: {cutFaceVertices.Count}, 法线: {faceNormal}");

        // 计算切割面的中心点
        Vector3 center = Vector3.zero;
        foreach (Vector3 v in cutFaceVertices)
        {
            center += v;
        }
        center /= cutFaceVertices.Count;

        // ========================================
        // 关键修复：改进切向量计算
        // ========================================
        Vector3 tangent1;
        Vector3 tangent2;

        // 尝试使用Vector3.up作为第一个参考向量
        Vector3 up = Vector3.up;
        float dotUp = Mathf.Abs(Vector3.Dot(faceNormal, up));
        
        // 如果法线与up接近平行（夹角小于10度），使用Vector3.forward作为参考向量
        if (dotUp > 0.9848f)  // cos(10°) ≈ 0.9848
        {
            up = Vector3.forward;
            Debug.Log($"[MeshCutter] 法线与Vector3.up平行，改用Vector3.forward作为参考向量");
        }
        
        // 计算第一个切向量
        tangent1 = Vector3.Cross(faceNormal, up).normalized;
        
        // 如果仍然太小，尝试其他向量
        if (tangent1.magnitude < 0.01f)
        {
            tangent1 = Vector3.Cross(faceNormal, Vector3.right).normalized;
            Debug.Log($"[MeshCutter] 第一个切向量太小，使用Vector3.right作为参考向量");
        }
        
        // 计算第二个切向量
        tangent2 = Vector3.Cross(faceNormal, tangent1).normalized;

        Debug.Log($"[MeshCutter] 切向量 - Tangent1: {tangent1}, Tangent2: {tangent2}");

        // 将所有顶点投影到平面上，并计算相对于中心点的角度
        List<MeshCutVertex> sortedVertices = new List<MeshCutVertex>();
        for (int i = 0; i < cutFaceVertices.Count; i++)
        {
            Vector3 v = cutFaceVertices[i];
            Vector3 toVertex = v - center;
            
            // 投影到平面上并计算角度
            float x = Vector3.Dot(toVertex, tangent1);
            float y = Vector3.Dot(toVertex, tangent2);
            float angle = Mathf.Atan2(y, x);
            
            sortedVertices.Add(new MeshCutVertex(v, angle));

            // 调试：显示顶点位置
            if (slicable.showCutFaceVertices)
            {
                Vector3 worldCenter = objectWorldPosition + center;
                Vector3 worldVertex = objectWorldPosition + v;
                Debug.DrawLine(worldCenter, worldVertex, Color.yellow, 5f);
            }
        }

        // 按角度排序
        sortedVertices.Sort((a, b) => a.angle.CompareTo(b.angle));

        Debug.Log($"[MeshCutter] 顶点排序完成 - 第一个顶点角度: {sortedVertices[0].angle}, 最后一个顶点角度: {sortedVertices[sortedVertices.Count - 1].angle}");

        // ========================================
        // 关键修复：使用正确的顶点顺序
        // ========================================
        int triangleCount = 0;
        for (int i = 0; i < sortedVertices.Count; i++)
        {
            int next = (i + 1) % sortedVertices.Count;
            
            // 使用标准的逆时针顺序：current -> next -> center
            AddTriangle(vertices, triangles, normals, uv,
                       sortedVertices[i].position, sortedVertices[next].position, center,
                       faceNormal, faceNormal, faceNormal,
                       Vector2.zero, Vector2.zero, Vector2.zero);

            triangleCount++;

            // 调试：显示三角形
            if (slicable.showCutFaceTriangles)
            {
                Vector3 worldCenter = objectWorldPosition + center;
                Vector3 worldV1 = objectWorldPosition + sortedVertices[i].position;
                Vector3 worldV2 = objectWorldPosition + sortedVertices[next].position;
                Debug.DrawLine(worldCenter, worldV1, Color.cyan, 5f);
                Debug.DrawLine(worldV1, worldV2, Color.cyan, 5f);
                Debug.DrawLine(worldV2, worldCenter, Color.cyan, 5f);
            }
        }

        Debug.Log($"[MeshCutter] 切割面创建完成 - 生成了 {triangleCount} 个三角形");
    }

    /// <summary>
    /// 创建Mesh
    /// </summary>
    private static Mesh CreateMesh(
        List<Vector3> vertices, List<int> triangles,
        List<Vector3> normals, List<Vector2> uv)
    {
        if (vertices.Count == 0) return null;

        Mesh mesh = new Mesh();
        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.normals = normals.ToArray();
        mesh.uv = uv.ToArray();
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();

        Debug.Log($"[MeshCutter] 创建Mesh - 顶点数: {vertices.Count}, 三角形数: {triangles.Count / 3}");

        return mesh;
    }

    /// <summary>
    /// 切割面顶点（用于排序）
    /// </summary>
    private class MeshCutVertex
    {
    public Vector3 position;
        public float angle;

        public MeshCutVertex(Vector3 position, float angle)
        {
            this.position = position;
            this.angle = angle;
        }
    }
}