using UnityEngine;
using System.Collections.Generic;

namespace utils.PerformanceOptimization
{
    /// <summary>
    /// 相机视野优化器：只显示相机视野范围内的物体，隐藏视野外的物体
    /// </summary>
    public class CameraVisibilityOptimizer : MonoBehaviour
    {
        [Header("相机设置")]
        [Tooltip("需要优化的相机（如果为空则使用当前物体的Camera）")]
        [SerializeField] private Camera targetCamera;
        
        [Header("检测设置")]
        [Tooltip("检测间隔（秒），0表示每帧检测")]
        [Range(0f, 1f)]
        [SerializeField] private float checkInterval = 0.1f;
        
        [Tooltip("最大可视距离")]
        [SerializeField] private float maxDistance = 100f;
        
        [Tooltip("是否启用距离限制")]
        [SerializeField] private bool enableDistanceCheck = true;
        
        [Header("遮挡检测")]
        [Tooltip("是否启用射线遮挡检测（性能消耗较大）")]
        [SerializeField] private bool enableOcclusionCheck = false;
        
        [Tooltip("遮挡检测的采样点数量")]
        [Range(1, 10)]
        [SerializeField] private int occlusionSampleCount = 3;
        
        [Tooltip("遮挡检测的层级")]
        [SerializeField] private LayerMask occlusionLayerMask = -1;
        
        [Header("控制模式")]
        [Tooltip("禁用Renderer（推荐：保持碰撞器和脚本工作）")]
        [SerializeField] private bool disableRenderer = true;
        
        [Tooltip("完全禁用GameObject")]
        [SerializeField] private bool disableGameObject = false;
        
        [Header("需要优化的物体")]
        [SerializeField] private List<GameObject> targetObjects = new List<GameObject>();
        
        [Header("调试")]
        [Tooltip("显示调试信息")]
        [SerializeField] private bool showDebugInfo = false;
        
        [Tooltip("显示视锥体范围")]
        [SerializeField] private bool showFrustumGizmo = false;
        
        // 缓存数据
        private Dictionary<GameObject, OptimizedObjectData> objectDataCache = new Dictionary<GameObject, OptimizedObjectData>();
        private Plane[] frustumPlanes = new Plane[6];
        private float nextCheckTime;
        
        // 物体数据缓存结构
        private class OptimizedObjectData
        {
            public Renderer renderer;
            public Bounds bounds;
            public bool isVisible;
            public float lastCheckTime;
        }
        
        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = GetComponent<Camera>();
            }
            
            if (targetCamera == null)
            {
                Debug.LogError("CameraVisibilityOptimizer: 未找到相机组件！");
                enabled = false;
                return;
            }
            
            CacheObjectData();
        }
        
        /// <summary>
        /// 缓存所有目标物体的数据
        /// </summary>
        private void CacheObjectData()
        {
            objectDataCache.Clear();
            
            foreach (var obj in targetObjects)
            {
                if (obj != null)
                {
                    CacheSingleObject(obj);
                }
            }
        }
        
        /// <summary>
        /// 缓存单个物体的数据
        /// </summary>
        private void CacheSingleObject(GameObject obj)
        {
            var renderer = obj.GetComponent<Renderer>();
            if (renderer != null)
            {
                var data = new OptimizedObjectData
                {
                    renderer = renderer,
                    bounds = renderer.bounds,
                    isVisible = renderer.enabled
                };
                objectDataCache[obj] = data;
            }
        }
        
        private void Update()
        {
            if (Time.time < nextCheckTime) return;
            
            nextCheckTime = Time.time + checkInterval;
            
            UpdateVisibility();
        }
        
        /// <summary>
        /// 更新所有物体的可见性
        /// </summary>
        private void UpdateVisibility()
        {
            // 获取相机的视锥体平面
            frustumPlanes = GeometryUtility.CalculateFrustumPlanes(targetCamera);
            int visibleCount = 0;
            int hiddenCount = 0;
            
            foreach (var kvp in objectDataCache)
            {
                var obj = kvp.Key;
                var data = kvp.Value;
                
                if (obj == null || data.renderer == null) continue;
                
                bool shouldBeVisible = IsObjectVisible(obj, data);
                
                // 只在状态改变时更新
                if (shouldBeVisible != data.isVisible)
                {
                    SetObjectVisibility(obj, data, shouldBeVisible);
                }
                
                if (shouldBeVisible) visibleCount++;
                else hiddenCount++;
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"[CameraVisibilityOptimizer] 可见: {visibleCount}, 隐藏: {hiddenCount}");
            }
        }
        
        /// <summary>
        /// 判断物体是否可见
        /// </summary>
        private bool IsObjectVisible(GameObject obj, OptimizedObjectData data)
        {
            // 1. 视锥体检测
            if (!GeometryUtility.TestPlanesAABB(frustumPlanes, data.bounds))
            {
                return false;
            }
            
            // 2. 距离检测
            if (enableDistanceCheck)
            {
                float distance = Vector3.Distance(targetCamera.transform.position, obj.transform.position);
                if (distance > maxDistance)
                {
                    return false;
                }
            }
            
            // 3. 遮挡检测（可选）
            if (enableOcclusionCheck)
            {
                return !IsObjectOccluded(obj, data);
            }
            
            return true;
        }
        
        /// <summary>
        /// 检测物体是否被遮挡
        /// </summary>
        private bool IsObjectOccluded(GameObject obj, OptimizedObjectData data)
        {
            Vector3 cameraPos = targetCamera.transform.position;
            Vector3 objectPos = obj.transform.position;
            Vector3 direction = (objectPos - cameraPos).normalized;
            float distance = Vector3.Distance(cameraPos, objectPos);
            
            // 从物体的多个采样点发射射线
            for (int i = 0; i < occlusionSampleCount; i++)
            {
                Vector3 samplePoint = GetSamplePoint(data.bounds, i);
                Vector3 rayOrigin = cameraPos;
                Vector3 rayDirection = (samplePoint - cameraPos).normalized;
                
                if (Physics.Raycast(rayOrigin, rayDirection, out RaycastHit hit, distance, occlusionLayerMask))
                {
                    // 如果射线击中的不是目标物体，说明被遮挡
                    if (hit.collider.gameObject != obj)
                    {
                        return true;
                    }
                }
            }
            
            return false;
        }
        
        /// <summary>
        /// 获取物体包围盒的采样点
        /// </summary>
        private Vector3 GetSamplePoint(Bounds bounds, int index)
        {
            Vector3 center = bounds.center;
            Vector3 size = bounds.size;
            
            // 中心点
            if (index == 0) return center;
            
            // 8个角点（根据采样数量选择）
            Vector3[] corners = new Vector3[8];
            corners[0] = center + new Vector3(-size.x, -size.y, -size.z) * 0.5f;
            corners[1] = center + new Vector3(size.x, -size.y, -size.z) * 0.5f;
            corners[2] = center + new Vector3(-size.x, size.y, -size.z) * 0.5f;
            corners[3] = center + new Vector3(size.x, size.y, -size.z) * 0.5f;
            corners[4] = center + new Vector3(-size.x, -size.y, size.z) * 0.5f;
            corners[5] = center + new Vector3(size.x, -size.y, size.z) * 0.5f;
            corners[6] = center + new Vector3(-size.x, size.y, size.z) * 0.5f;
            corners[7] = center + new Vector3(size.x, size.y, size.z) * 0.5f;
            
            return corners[Mathf.Min(index, corners.Length - 1)];
        }
        
        /// <summary>
        /// 设置物体的可见性
        /// </summary>
        private void SetObjectVisibility(GameObject obj, OptimizedObjectData data, bool visible)
        {
            if (disableGameObject)
            {
                obj.SetActive(visible);
            }
            else if (disableRenderer)
            {
                data.renderer.enabled = visible;
            }
            
            data.isVisible = visible;
        }
        
        private void OnValidate()
        {
            // 确保只有一种禁用模式
            if (disableGameObject)
            {
                disableRenderer = false;
            }
        }
        
        private void OnDrawGizmos()
        {
            if (!showFrustumGizmo || targetCamera == null) return;
            
            // 绘制视锥体
            Gizmos.color = Color.cyan;
            Matrix4x4 temp = Gizmos.matrix;
            
            Gizmos.matrix = Matrix4x4.TRS(targetCamera.transform.position, targetCamera.transform.rotation, Vector3.one);
            Gizmos.DrawFrustum(Vector3.zero, targetCamera.fieldOfView, targetCamera.farClipPlane, targetCamera.nearClipPlane, targetCamera.aspect);
            
            Gizmos.matrix = temp;
            
            // 绘制最大可视距离
            if (enableDistanceCheck)
            {
                Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
                Gizmos.DrawWireSphere(targetCamera.transform.position, maxDistance);
            }
        }
        
        #region 公共API
        
        /// <summary>
        /// 运行时添加需要优化的物体
        /// </summary>
        public void AddTargetObject(GameObject obj)
        {
            if (obj != null && !targetObjects.Contains(obj))
            {
                targetObjects.Add(obj);
                CacheSingleObject(obj);
            }
        }
        
        /// <summary>
        /// 运行时移除需要优化的物体
        /// </summary>
        public void RemoveTargetObject(GameObject obj)
        {
            if (targetObjects.Contains(obj))
            {
                targetObjects.Remove(obj);
                objectDataCache.Remove(obj);
            }
        }
        
        /// <summary>
        /// 清空所有目标物体
        /// </summary>
        public void ClearTargetObjects()
        {
            targetObjects.Clear();
            objectDataCache.Clear();
        }
        
        /// <summary>
        /// 手动触发一次可见性更新
        /// </summary>
        public void ForceUpdateVisibility()
        {
            nextCheckTime = 0f;
            UpdateVisibility();
        }
        
        /// <summary>
        /// 获取当前可见的物体数量
        /// </summary>
        public int GetVisibleObjectCount()
        {
            int count = 0;
            foreach (var data in objectDataCache.Values)
            {
                if (data.isVisible) count++;
            }
            return count;
        }
        
        /// <summary>
        /// 获取当前隐藏的物体数量
        /// </summary>
        public int GetHiddenObjectCount()
        {
            int count = 0;
            foreach (var data in objectDataCache.Values)
            {
                if (!data.isVisible) count++;
            }
            return count;
        }
        
        #endregion
    }
}