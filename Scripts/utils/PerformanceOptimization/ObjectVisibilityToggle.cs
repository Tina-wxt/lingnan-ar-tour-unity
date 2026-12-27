using UnityEngine;
using System.Collections.Generic;

namespace utils.PerformanceOptimization
{
    /// <summary>
    /// 玩家进入触发器时隐藏/禁用物体，用于性能优化
    /// </summary>
    public class ObjectVisibilityToggle : MonoBehaviour
    {
        [Header("控制模式")]
        [Tooltip("禁用Renderer（推荐：保持碰撞器和脚本工作）")]
        [SerializeField] private bool disableRenderer = true;
        
        [Tooltip("完全禁用GameObject")]
        [SerializeField] private bool disableGameObject = false;
        
        [Header("需要控制的物体")]
        [SerializeField] private List<GameObject> targetObjects = new List<GameObject>();
        
        [Header("触发器设置")]
        [Tooltip("进入时隐藏")]
        [SerializeField] private bool hideOnEnter = true;
        
        [Tooltip("离开时显示")]
        [SerializeField] private bool showOnExit = true;
        
        [Tooltip("延迟隐藏时间（秒），用于避免频繁切换")]
        [SerializeField] private float hideDelay = 0f;
        
        [Tooltip("Player标签名称")]
        [SerializeField] private string playerTag = "Player";
        
        // 缓存Renderer组件，避免每帧GetComponent
        private Dictionary<GameObject, Renderer> rendererCache = new Dictionary<GameObject, Renderer>();
        private Dictionary<GameObject, bool> originalStates = new Dictionary<GameObject, bool>();
        
        private void Awake()
        {
            CacheRenderers();
        }
        
        /// <summary>
        /// 缓存所有目标物体的Renderer组件
        /// </summary>
        private void CacheRenderers()
        {
            rendererCache.Clear();
            
            foreach (var obj in targetObjects)
            {
                if (obj != null)
                {
                    var renderer = obj.GetComponent<Renderer>();
                    if (renderer != null)
                    {
                        rendererCache[obj] = renderer;
                        originalStates[obj] = renderer.enabled;
                    }
                }
            }
        }
        
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(playerTag))
            {
                print("玩家进入触发器区域，隐藏物体");
                if (hideOnEnter)
                {
                    if (hideDelay > 0)
                    {
                        CancelInvoke(nameof(HideObjects));
                        Invoke(nameof(HideObjects), hideDelay);
                    }
                    else
                    {
                        HideObjects();
                    }
                }
                else
                {
                    ShowObjects();
                }
            }
        }
        
        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag(playerTag))
            {
                CancelInvoke(nameof(HideObjects));
                
                if (showOnExit)
                {
                    ShowObjects();
                }
                else
                {
                    HideObjects();
                }
            }
        }
        
        private void HideObjects()
        {
            foreach (var obj in targetObjects)
            {
                if (obj == null) continue;
                
                if (disableGameObject)
                {
                    obj.SetActive(false);
                }
                else if (disableRenderer && rendererCache.ContainsKey(obj))
                {
                    rendererCache[obj].enabled = false;
                }
            }
        }
        
        private void ShowObjects()
        {
            foreach (var obj in targetObjects)
            {
                if (obj == null) continue;
                
                if (disableGameObject)
                {
                    obj.SetActive(true);
                }
                else if (disableRenderer && rendererCache.ContainsKey(obj))
                {
                    rendererCache[obj].enabled = true;
                }
            }
        }
        
        private void OnValidate()
        {
            // 确保只有一种禁用模式
            if (disableGameObject)
            {
                disableRenderer = false;
            }
        }
        
        /// <summary>
        /// 运行时添加需要控制的物体
        /// </summary>
        public void AddTargetObject(GameObject obj)
        {
            if (obj != null && !targetObjects.Contains(obj))
            {
                targetObjects.Add(obj);
                var renderer = obj.GetComponent<Renderer>();
                if (renderer != null)
                {
                    rendererCache[obj] = renderer;
                    originalStates[obj] = renderer.enabled;
                }
            }
        }
        
        /// <summary>
        /// 运行时移除需要控制的物体
        /// </summary>
        public void RemoveTargetObject(GameObject obj)
        {
            if (targetObjects.Contains(obj))
            {
                targetObjects.Remove(obj);
                rendererCache.Remove(obj);
                originalStates.Remove(obj);
            }
        }
    }
}