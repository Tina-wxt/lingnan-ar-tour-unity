using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 切割后掉落部分模式
/// </summary>
public enum DropPartMode
{
    [Tooltip("上半部分掉落，下半部分保留")] DropTop, // 上半部分掉落，下半部分保留（最常用）

    [Tooltip("下半部分掉落，上半部分保留")] DropBottom, // 下半部分掉落，上半部分保留

    [Tooltip("两部分都掉落")] DropBoth, // 两部分都掉落

    [Tooltip("两部分都不掉落（都保留在墙上）")] DropNone // 两部分都不掉落
}

/// <summary>
/// 可切割物体标记
/// 挂载到需要支持切割的物体上
/// 切割后的物体也会自动添加此组件，支持多次切割
/// </summary>
public class SlicableObject : MonoBehaviour
{
    [Header("切割设置")] 
    [Tooltip("榫卯凿的标签")] public string chiselTag = "Chisel";
    [Tooltip("最小切割速度")] public float minCutSpeed = 0.3f;
    [Tooltip("切割后生成的子物体是否多次切割")] public bool isRepeatedlySliceObject;
    

    [Header("切割平面方向")] 
    [Tooltip("切割平面方向（YZ面 = Right方向）")] public CutPlaneDirection cutPlaneDirection = CutPlaneDirection.Right;

    [Header("切割后设置")] 
    [Tooltip("切割后哪部分掉落")] public DropPartMode dropPartMode = DropPartMode.DropTop;

    [Header("物理设置 - 刚体")]
    [Tooltip("掉落物体的质量")] public float dropMass = 5.0f;
    [Tooltip("掉落物体的阻力（线性）")] public float dropDrag = 1.0f;
    [Tooltip("掉落物体的角阻力（旋转）")] public float dropAngularDrag = 0.5f;
    [Tooltip("是否使用重力")] public bool useGravity = true;
    [Tooltip("刚体是否受爆炸力影响")] public bool isKinematic = false;
    
    [Header("物理设置 - 材质")] 
    [Tooltip("动态摩擦力（0-1）")] public float dynamicFriction = 0.8f;
    [Tooltip("静态摩擦力（0-1）")] public float staticFriction = 0.8f;
    [Tooltip("弹力/反弹系数（0-1）")] public float bounciness = 0.1f;
    [Tooltip("摩擦力组合模式")] public PhysicMaterialCombine frictionCombine = PhysicMaterialCombine.Maximum;
    [Tooltip("反弹组合模式")] public PhysicMaterialCombine bounceCombine = PhysicMaterialCombine.Minimum;

    [Header("物理设置 - 碰撞")] [Tooltip("碰撞检测模式")]
    public CollisionDetectionMode collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

    [Tooltip("是否连续碰撞检测（防止高速穿透）")] public bool useContinuousCollisionDetection = true;

    [Header("物理设置 - 初始力")] [Tooltip("是否添加随机初始力")]
    public bool addRandomForce = false;

    [Tooltip("随机力的最小值")] public float randomForceMin = 1f;

    [Tooltip("随机力的最大值")] public float randomForceMax = 5f;

    [Tooltip("是否添加随机旋转")] public bool addRandomTorque = false;

    [Tooltip("随机旋转的最小值")] public float randomTorqueMin = 1f;

    [Tooltip("随机旋转的最大值")] public float randomTorqueMax = 5f;

    [Header("效果")] [Tooltip("切割音效")] public AudioClip cutSound;

    [Tooltip("切割粒子效果")] public ParticleSystem cutParticles;

    [Header("调试")] [Tooltip("是否显示切割平面")] public bool showCutPlane = false;

    [Tooltip("是否显示切割面顶点")] public bool showCutFaceVertices = false;

    [Tooltip("是否显示切割面三角形")] public bool showCutFaceTriangles = false;

    [Tooltip("切割平面可视化大小")] public float cutPlaneVisualSize = 0.5f;

    [Tooltip("是否显示物理调试信息")] public bool showPhysicsDebug = false;

    [Header("封口设置")] [Tooltip("顶点去重阈值")] public float vertexDuplicateThreshold = 0.001f;

    [Tooltip("切割面是否使用双面渲染（解决法线方向问题）")] public bool useDoubleSidedCutFace = true;

    [Tooltip("切割面法线反转（1=正常, -1=反转）")] public int cutFaceNormalMultiplier = -1;

    [Header("销毁设置")] [Tooltip("掉落物体是否在3秒后自动销毁")]
    public bool enableAutoDestroy = true;

    [Tooltip("销毁时播放的粒子效果（可选）")] public ParticleSystem destroyParticles;

    [Tooltip("销毁音效（可选）")] public AudioClip destroySound;

    // 物理材质缓存
    private PhysicMaterial physicsMaterial;

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private Rigidbody rb;
    private bool isCut = false;
    private int cutCount = 0;

    // 销毁相关
    private bool isDropped = false;
    private bool isDestroying = false;

    // 固定的销毁延迟时间（秒）
    private const float DestroyDelay = 3f;

    void Start()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        rb = GetComponent<Rigidbody>();

        // 确保有Collider和触发器设置
        SetupCollider();

        if (meshFilter == null || meshFilter.mesh == null)
        {
            Debug.LogError($"[SlicableObject] {gameObject.name} 缺少MeshFilter或Mesh！");
        }

        // 创建物理材质
        CreatePhysicsMaterial();

        if (showPhysicsDebug)
        {
            Debug.Log($"[SlicableObject] 物理设置 - Mass: {dropMass}, Drag: {dropDrag}, UseGravity: {useGravity}");
        }
    }

    void Update()
    {
        // Update 方法已清空（移除了距离销毁检查）
    }

    /// <summary>
    /// 创建物理材质
    /// </summary>
    private void CreatePhysicsMaterial()
    {
        physicsMaterial = new PhysicMaterial("CutPartMaterial");
        physicsMaterial.dynamicFriction = dynamicFriction;
        physicsMaterial.staticFriction = staticFriction;
        physicsMaterial.bounciness = bounciness;
        physicsMaterial.frictionCombine = frictionCombine;
        physicsMaterial.bounceCombine = bounceCombine;
    }

    /// <summary>
    /// 设置Collider
    /// </summary>
    private void SetupCollider()
    {
        MeshCollider meshCol = GetComponent<MeshCollider>();

        if (meshCol == null)
        {
            meshCol = gameObject.AddComponent<MeshCollider>();
        }

        // 确保是凸包Collider（物理需要）
        meshCol.convex = true;

        // 设置为触发器以检测碰撞
        meshCol.isTrigger = true;

        // 添加物理材质
        if (physicsMaterial != null)
        {
            meshCol.material = physicsMaterial;
        }
    }

    /// <summary>
    /// 触发器碰撞检测（用于没有Rigidbody的物体）
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (showPhysicsDebug)
        {
            Debug.Log($"[SlicableObject] OnTriggerEnter - {gameObject.name} 与 {other.name}");
        }

        CheckCollisionAndCut(other);
    }

    /// <summary>
    /// 碰撞检测（用于有Rigidbody的物体）
    /// ========================================
    /// 关键修复：添加 OnCollisionEnter 支持有Rigidbody的物体
    /// ========================================
    /// </summary>
    private void OnCollisionEnter(Collision collision)
    {
        if (showPhysicsDebug)
        {
            Debug.Log($"[SlicableObject] OnCollisionEnter - {gameObject.name} 与 {collision.collider.name}");
        }

        CheckCollisionAndCut(collision.collider);
    }

    /// <summary>
    /// 检查碰撞并执行切割
    /// </summary>
    private void CheckCollisionAndCut(Collider other)
    {
        if (isCut) return;

        if (other.CompareTag(chiselTag))
        {
            ChiselBlade blade = other.GetComponent<ChiselBlade>();

            if (blade != null && blade.GetSpeed() >= minCutSpeed)
            {
                ExecuteCut(blade.transform, other);
            }
        }
    }

    private void ExecuteCut(Transform chisel, Collider chiselCollider)
    {
        isCut = true;
        cutCount++;

        // 播放音效
        if (cutSound != null)
        {
            AudioSource.PlayClipAtPoint(cutSound, transform.position);
        }

        // 播放粒子效果
        if (cutParticles != null)
        {
            ParticleSystem particles = Instantiate(cutParticles, transform.position, Quaternion.identity);
            Destroy(particles.gameObject, 2f);
        }

        // ========================================
        // 确定切割平面
        // ========================================

        Vector3 planeNormalWorld;
        Vector3 planePositionWorld;

        // 根据选择的切割平面方向设置法线
        switch (cutPlaneDirection)
        {
            case CutPlaneDirection.Right:
                planeNormalWorld = chisel.right;
                break;
            case CutPlaneDirection.Up:
                planeNormalWorld = chisel.up;
                break;
            case CutPlaneDirection.Forward:
                planeNormalWorld = chisel.forward;
                break;
            default:
                planeNormalWorld = chisel.right;
                break;
        }

        // 切割平面位置 = 凿头位置
        planePositionWorld = chisel.position;

        Debug.Log(
            $"[SlicableObject] 切割 #{cutCount} - 方向: {cutPlaneDirection}, 法线: {planeNormalWorld}, 位置: {planePositionWorld}");

        // 显示切割平面（调试用）
        if (showCutPlane)
        {
            DrawCutPlane(planePositionWorld, planeNormalWorld, cutPlaneVisualSize, Color.red, 3f);
        }

        // 执行Mesh切割
        MultipleCutResult result =
            MeshCutter.CutMesh(meshFilter.mesh, transform, planePositionWorld, planeNormalWorld, this);

        // 创建切割后的两部分
        if (result != null && result.success)
        {
            CreateCutParts(result);
        }
        else
        {
            Debug.LogWarning("[SlicableObject] 切割失败！");
            isCut = false; // 切割失败，重置状态
            return;
        }

        // 销毁原始物体
        Destroy(gameObject);

        Debug.Log($"[SlicableObject] 物体 {gameObject.name} 切割完成！总切割次数: {cutCount}");
    }

    /// <summary>
    /// 创建切割后的两部分物体
    /// </summary>
    private void CreateCutParts(MultipleCutResult result)
    {
        // 根据掉落模式决定哪部分掉落
        bool topPartShouldDrop = false;
        bool bottomPartShouldDrop = false;

        switch (dropPartMode)
        {
            case DropPartMode.DropTop:
                topPartShouldDrop = true;
                bottomPartShouldDrop = false;
                break;
            case DropPartMode.DropBottom:
                topPartShouldDrop = false;
                bottomPartShouldDrop = true;
                break;
            case DropPartMode.DropBoth:
                topPartShouldDrop = true;
                bottomPartShouldDrop = true;
                break;
            case DropPartMode.DropNone:
                topPartShouldDrop = false;
                bottomPartShouldDrop = false;
                break;
        }

        // 创建上半部分
        if (result.topMesh != null)
        {
            CreateCutPart(result.topMesh, "TopPart", topPartShouldDrop);
        }

        // 创建下半部分
        if (result.bottomMesh != null)
        {
            CreateCutPart(result.bottomMesh, "BottomPart", bottomPartShouldDrop);
        }
    }

    /// <summary>
    /// 创建切割后的一部分物体
    /// </summary>
    private void CreateCutPart(Mesh mesh, string partName, bool shouldDrop)
    {
        if (mesh == null || mesh.vertexCount == 0)
        {
            Debug.LogWarning($"[SlicableObject] {partName} Mesh为空，跳过创建！");
            return;
        }

        // 创建新物体
        GameObject partObject = new GameObject($"{gameObject.name}_{partName}_{cutCount}");
        partObject.transform.SetParent(transform.parent);
        partObject.transform.position = transform.position;
        partObject.transform.rotation = transform.rotation;
        partObject.transform.localScale = transform.localScale;

        // ========================================
        // 修复：先添加Rigidbody，再添加Collider
        // ========================================
        Rigidbody rigidbody = null;
        bool isDroppedPart = false;

        if (shouldDrop)
        {
            // 先添加Rigidbody
            rigidbody = partObject.AddComponent<Rigidbody>();
            rigidbody.mass = dropMass;
            rigidbody.drag = dropDrag;
            rigidbody.angularDrag = dropAngularDrag;
            rigidbody.useGravity = useGravity;
            rigidbody.isKinematic = isKinematic;

            // 使用连续碰撞检测（防止高速穿透）
            rigidbody.collisionDetectionMode = useContinuousCollisionDetection
                ? CollisionDetectionMode.ContinuousDynamic
                : collisionDetectionMode;

            // 关键修复：添加约束，防止物体旋转过快导致穿透
            rigidbody.constraints = RigidbodyConstraints.None; // 可以根据需要限制某些轴

            isDroppedPart = true;

            if (showPhysicsDebug)
            {
                Debug.Log(
                    $"[SlicableObject] {partName} 添加Rigidbody - Mass: {rigidbody.mass}, Gravity: {rigidbody.useGravity}, CollisionMode: {rigidbody.collisionDetectionMode}");
            }
        }

        // 添加Mesh组件
        MeshFilter meshFilter = partObject.AddComponent<MeshFilter>();
        meshFilter.mesh = mesh;

        // 添加MeshRenderer
        MeshRenderer meshRenderer = partObject.AddComponent<MeshRenderer>();
        if (this.meshRenderer != null && this.meshRenderer.material != null)
        {
            meshRenderer.material = this.meshRenderer.material;
        }
        else
        {
            meshRenderer.material = new Material(Shader.Find("Standard"));
        }

        // 设置双面渲染
        if (useDoubleSidedCutFace)
        {
            SetDoubleSidedMaterial(meshRenderer);
        }

        // ========================================
        // 添加Collider（在Rigidbody之后）
        // ========================================
        MeshCollider meshCollider = partObject.AddComponent<MeshCollider>();
        meshCollider.convex = true;
        meshCollider.sharedMesh = mesh;
        
        // 添加Box Collider 
        BoxCollider boxCollider = partObject.AddComponent<BoxCollider>();
        
        

        // 设置物理材质
        if (physicsMaterial != null)
        {
            meshCollider.material = physicsMaterial;
        }

        // 关键：只有需要掉落的物体才关闭isTrigger
        if (shouldDrop)
        {
            meshCollider.isTrigger = false;

            if (showPhysicsDebug)
            {
                Debug.Log(
                    $"[SlicableObject] {partName} Collider设置 - isTrigger: {meshCollider.isTrigger}, convex: {meshCollider.convex}, 顶点数: {mesh.vertexCount}");
            }
        }
        else
        {
            // 保留部分：保持为触发器
            meshCollider.isTrigger = true;
        }

        // 添加随机初始力
        if (shouldDrop && addRandomForce)
        {
            Vector3 randomForce = new Vector3(
                Random.Range(-1f, 1f),
                Random.Range(-1f, 1f),
                Random.Range(-1f, 1f)
            ).normalized * Random.Range(randomForceMin, randomForceMax);
            rigidbody.AddForce(randomForce, ForceMode.Impulse);
        }

        // 添加随机旋转
        if (shouldDrop && addRandomTorque)
        {
            Vector3 randomTorque = new Vector3(
                Random.Range(-1f, 1f),
                Random.Range(-1f, 1f),
                Random.Range(-1f, 1f)
            ).normalized * Random.Range(randomTorqueMin, randomTorqueMax);
            rigidbody.AddTorque(randomTorque, ForceMode.Impulse);
        }

        // ========================================
        // 关键修复：添加SlicableObject组件，支持多次切割
        // ========================================
        if (isRepeatedlySliceObject)
        {
            SlicableObject slicable = partObject.AddComponent<SlicableObject>();
             // 复制所有设置
            slicable.chiselTag = chiselTag;
            slicable.minCutSpeed = minCutSpeed;
            slicable.cutPlaneDirection = cutPlaneDirection;
            slicable.dropPartMode = dropPartMode;

            // 复制刚体设置
            slicable.dropMass = dropMass;
            slicable.dropDrag = dropDrag;
            slicable.dropAngularDrag = dropAngularDrag;
            slicable.useGravity = useGravity;
            slicable.isKinematic = isKinematic;

            // 复制物理材质设置
            slicable.dynamicFriction = dynamicFriction;
            slicable.staticFriction = staticFriction;
            slicable.bounciness = bounciness;
            slicable.frictionCombine = frictionCombine;
            slicable.bounceCombine = bounceCombine;

            // 复制碰撞检测设置
            slicable.collisionDetectionMode = collisionDetectionMode;
            slicable.useContinuousCollisionDetection = useContinuousCollisionDetection;

            // 复制初始力设置
            slicable.addRandomForce = addRandomForce;
            slicable.randomForceMin = randomForceMin;
            slicable.randomForceMax = randomForceMax;
            slicable.addRandomTorque = addRandomTorque;
            slicable.randomTorqueMin = randomTorqueMin;
            slicable.randomTorqueMax = randomTorqueMax;

            // 复制效果设置
            slicable.cutSound = cutSound;
            slicable.cutParticles = cutParticles;

            // 复制调试设置
            slicable.showCutPlane = showCutPlane;
            slicable.showCutFaceVertices = showCutFaceVertices;
            slicable.showCutFaceTriangles = showCutFaceTriangles;
            slicable.cutPlaneVisualSize = cutPlaneVisualSize;
            slicable.showPhysicsDebug = showPhysicsDebug;

            // 复制封口设置
            slicable.vertexDuplicateThreshold = vertexDuplicateThreshold;
            slicable.useDoubleSidedCutFace = useDoubleSidedCutFace;
            slicable.cutFaceNormalMultiplier = cutFaceNormalMultiplier;

            // 复制销毁设置
            slicable.enableAutoDestroy = enableAutoDestroy;
            slicable.destroyParticles = destroyParticles;
            slicable.destroySound = destroySound;

            // 继承切割次数
            slicable.cutCount = cutCount;

            // 设置掉落状态
            slicable.isDropped = isDroppedPart;

            // 处理自动销毁（固定3秒后销毁）
            if (enableAutoDestroy && isDroppedPart)
            {
                slicable.StartCoroutine(DestroyAfterDelay(partObject));
            }
            Debug.Log(
                $"[SlicableObject] 创建 {partName} - 顶点数: {mesh.vertexCount}, 三角形数: {mesh.triangles.Length / 3}, 有Rigidbody: {rigidbody != null}, 有SlicableObject: {slicable != null}");
        }
       
    }

    /// <summary>
    /// 延迟销毁协程（固定3秒）
    /// </summary>
    private System.Collections.IEnumerator DestroyAfterDelay(GameObject obj)
    {
        yield return new WaitForSeconds(DestroyDelay);

        // 直接销毁对象，而不是调用DestroyObject()
        if (obj != null)
        {
            // 播放销毁效果（如果存在）
            if (destroyParticles != null)
            {
                ParticleSystem particles = Instantiate(destroyParticles, obj.transform.position, Quaternion.identity);
                Destroy(particles.gameObject, 3f);
            }

            // 播放销毁音效（如果存在）
            if (destroySound != null)
            {
                AudioSource.PlayClipAtPoint(destroySound, obj.transform.position);
            }

            // 销毁物体
            Destroy(obj);
        }
    }

    /// <summary>
    /// 销毁物体（这个方法现在主要用于立即销毁的场景）
    /// </summary>
    private void DestroyObject()
    {
        // 检查对象是否已经被销毁
        if (this == null || gameObject == null) return;

        // 防止重复销毁
        if (isDestroying) return;
        isDestroying = true;

        Debug.Log($"[SlicableObject] 销毁物体 {gameObject.name}");

        // 播放销毁效果
        if (destroyParticles != null)
        {
            ParticleSystem particles = Instantiate(destroyParticles, transform.position, Quaternion.identity);
            Destroy(particles.gameObject, 3f);
        }

        // 播放销毁音效
        if (destroySound != null)
        {
            AudioSource.PlayClipAtPoint(destroySound, transform.position);
        }

        // 销毁物体
        Destroy(gameObject);
    }

    /// <summary>
    /// 设置双面渲染材质
    /// </summary>
    private void SetDoubleSidedMaterial(MeshRenderer renderer)
    {
        Material mat = renderer.material;

        // 启用双面渲染
        mat.SetFloat("_Cull", 0); // 0 = 双面, 1 = 正面, 2 = 背面

        // 或者使用标准的双面渲染方法
        mat.SetInt("_CullMode", 0);
    }

    /// <summary>
    /// 绘制切割平面（调试用）
    /// </summary>
    private void DrawCutPlane(Vector3 position, Vector3 normal, float size, Color color, float duration)
    {
        // 计算平面的两个切向量
        Vector3 tangent1 = Vector3.Cross(normal, Vector3.up).normalized;
        if (tangent1.magnitude < 0.01f)
        {
            tangent1 = Vector3.Cross(normal, Vector3.forward).normalized;
        }

        Vector3 tangent2 = Vector3.Cross(normal, tangent1).normalized;

        // 创建一个正方形表示切割平面
        Vector3[] corners = new Vector3[4];
        corners[0] = position + (-tangent1 - tangent2) * size;
        corners[1] = position + (tangent1 - tangent2) * size;
        corners[2] = position + (tangent1 + tangent2) * size;
        corners[3] = position + (-tangent1 + tangent2) * size;

        // 绘制边框
        Debug.DrawLine(corners[0], corners[1], color, duration);
        Debug.DrawLine(corners[1], corners[2], color, duration);
        Debug.DrawLine(corners[2], corners[3], color, duration);
        Debug.DrawLine(corners[3], corners[0], color, duration);

        // 绘制对角线
        Debug.DrawLine(corners[0], corners[2], color * 0.5f, duration);
        Debug.DrawLine(corners[1], corners[3], color * 0.5f, duration);

        // 绘制法线
        Debug.DrawLine(position, position + normal * size * 0.5f, Color.green, duration);
    }
}