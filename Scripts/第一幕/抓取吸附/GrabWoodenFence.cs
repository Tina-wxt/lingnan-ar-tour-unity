using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using VRTK;

namespace Test2
{
    public class GrabWoodenFence : MonoBehaviour
    {
        [Header("高亮设置")]
        [Tooltip("提示颜色")]
        public Color highlightColor = Color.green;
        [Tooltip("高亮强度")]
        public float highlightIntensity = 2f;
        
        [FormerlySerializedAs("TargetTranform")]
        [Header("目标对齐位置")]
        [Tooltip("木栅需要进行对齐的位置，通过检查抓取对象与目标位置之间的距离，来确定是否需要高亮颜色显示")]
        public Transform targetPosition;
        

        private Material woodenFenceMaterial;// 木栅材质
        private Color initialColor;// 木栅初始颜色
        private bool isCalculateDistance = false;
        public float grabHighLightDistance = 0.5f;// 木栅与对齐位置的高亮距离
        private bool isHighLight = false;// 是否高亮
        private Rigidbody rigidbody;// 刚体
        

        private void Start()
        {
            GetWoodenFenceMaterial();// 获取材质
            SaveInitialColor();// 保存初始颜色
            rigidbody = GetComponent<Rigidbody>();
        }

        private void OnEnable()
        {
            // 订阅 VRTK 事件，当可交互对象被抓取和停止抓取时触发
            GetComponent<VRTK_InteractableObject>().InteractableObjectGrabbed += OnGrab;
            GetComponent<VRTK_InteractableObject>().InteractableObjectUngrabbed += OnUngrab;
        }
    
        private void OnGrab(object sender, InteractableObjectEventArgs e)
        {
            StartCoroutine(SetWoodenFenceControlStatus());// 开启协程，延迟执行启动WoodenFenceControl脚本
            // 是否计算与目标位置的距离
            isCalculateDistance = true;
        }

        // ReSharper disable Unity.PerformanceAnalysis
        private void OnUngrab(object sender, InteractableObjectEventArgs e)
        {
            RestoreInitialColor();// 恢复到初始颜色
            print("停止WoodenFenceControl脚本："+Time.frameCount);
            GetComponent<WoodenFenceControl>().enabled = false;// 停止WoodenFenceControl脚本
        }

        /// <summary>
        /// 恢复初始颜色
        /// </summary>
        private void RestoreInitialColor()
        {
            woodenFenceMaterial.color = initialColor;
        }
    
        /// <summary>
        /// 保存初始颜色
        /// </summary>
        private void SaveInitialColor()
        {
            if (woodenFenceMaterial != null)
            {
                initialColor = woodenFenceMaterial.color;
            }
        }

        /// <summary>
        /// 改变木栅材质颜色
        /// </summary>
        private void ChangeMaterialColor()
        {
            // 设置材质颜色
            woodenFenceMaterial.color = highlightColor;
            // GetComponent<Renderer>().material = newMaterial; // 替换材质

        }
    
        /// <summary>
        /// 获取木栅材质
        /// </summary>
        private void GetWoodenFenceMaterial()
        {
            // 获取第一个材质
            woodenFenceMaterial = GetComponent<Renderer>().material;
        }
    
        
        // ReSharper disable Unity.PerformanceAnalysis
        /// <summary>
        /// 启动WoodenFenceControl脚本
        /// </summary>
        private IEnumerator SetWoodenFenceControlStatus()
        {
            yield return new WaitForSeconds(0.1f); 
            print("启动WoodenFenceControl脚本："+Time.frameCount);
            GetComponent<WoodenFenceControl>().enabled = true;//启动WoodenFenceControl脚本
        }

        /// <summary>
        /// 计算与目标位置的距离
        /// </summary>
        private void CalculateDistance()
        {
            
            float distance = Vector3.Distance(transform.position, targetPosition.position);
            if (distance <= grabHighLightDistance)
            {
                ChangeMaterialColor();// 改变材质颜色
                isHighLight = true;
                // 自动磁吸,位置与旋转保持一致，平滑插值
                transform.position = Vector3.Lerp(transform.position, targetPosition.position,  Time.deltaTime * 20F);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetPosition.rotation, Time.deltaTime * 20F);
                rigidbody.constraints |= RigidbodyConstraints.FreezePosition | RigidbodyConstraints.FreezeRotation;
            }
            else
            {
                RestoreInitialColor();// 恢复初始颜色
                rigidbody.constraints = RigidbodyConstraints.None;
            }
        }

        private void OnDisable()
        {
            GetComponent<VRTK_InteractableObject>().InteractableObjectGrabbed -= OnGrab;
            GetComponent<VRTK_InteractableObject>().InteractableObjectUngrabbed -= OnUngrab;
        }

        private void Update()
        {
            if (isCalculateDistance)
            {
                CalculateDistance();
            }
        }
    }
}
