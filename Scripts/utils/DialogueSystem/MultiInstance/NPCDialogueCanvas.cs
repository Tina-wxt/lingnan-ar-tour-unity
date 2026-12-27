using UnityEngine;
using UnityEngine.Events;

namespace DialogueSystem
{
    /// <summary>
    /// NPC对话Canvas控制器
    /// 使Canvas跟随NPC移动并始终面朝向玩家
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class NPCDialogueCanvas : MonoBehaviour
    {
        [Header("跟随设置")]
        [Tooltip("跟随的目标NPC")]
        public Transform targetNPC;
        [Tooltip("相对NPC的位置偏移")]
        public Vector3 offsetPosition = new Vector3(0, 2f, 1f);
        [Tooltip("跟随速度（0=直接跟随，1=平滑跟随）")]
        [Range(0, 1)] public float followSpeed = 0.5f;
        [Tooltip("旋转速度")]
        [Range(0, 1)] public float rotateSpeed = 0.5f;

        [Header("显示设置")]
        [Tooltip("最大显示距离")]
        public float maxDistance = 10f;
        [Tooltip("最小显示距离")]
        public float minDistance = 1f;
        [Tooltip("是否使用视锥体检测")]
        public bool useFrustumCheck = false;
        [Tooltip("不在视野内是否自动隐藏")]
        public bool hideWhenNotVisible = true;

        [Header("VR设置")]
        [Tooltip("是否使用VR相机")]
        public bool useVR = false;
        [Tooltip("VR相机Rig")]
        public Transform vrCameraRig;

        [Header("事件")]
        public UnityEvent OnCanvasShow;
        public UnityEvent OnCanvasHide;
        public UnityEvent OnPlayerInRange;
        public UnityEvent OnPlayerOutOfRange;

        // 私有变量
        private Canvas canvas;
        private Transform playerTransform;
        private Camera playerCamera;
        private bool isVisible = true;
        private bool wasInRange = false;

        // 公共属性
        public bool IsVisible => isVisible;
        public bool IsPlayerInRange { get; private set; }

        #region 生命周期

        private void Awake()
        {
            canvas = GetComponent<Canvas>();
            // 确保是World Space模式
            canvas.renderMode = RenderMode.WorldSpace;
        }

        private void Start()
        {
            FindPlayer();
            
            // 如果未设置targetNPC，尝试使用父对象
            if (targetNPC == null && transform.parent != null)
            {
                targetNPC = transform.parent;
            }
        }

        private void Update()
        {
            if (targetNPC == null || playerTransform == null) return;

            UpdatePosition();
            UpdateRotation();
            CheckVisibility();
        }

        #endregion

        #region 核心功能

        /// <summary>
        /// 更新位置跟随NPC
        /// </summary>
        private void UpdatePosition()
        {
            Vector3 targetPosition = targetNPC.position + offsetPosition;

            if (followSpeed <= 0)
            {
                // 直接跟随
                transform.position = targetPosition;
            }
            else
            {
                // 平滑跟随
                transform.position = Vector3.Lerp(
                    transform.position,
                    targetPosition,
                    followSpeed * Time.deltaTime * 10f
                );
            }
        }

        /// <summary>
        /// 更新旋转面朝向玩家
        /// </summary>
        private void UpdateRotation()
        {
            Vector3 direction = playerTransform.position - transform.position;

            if (rotateSpeed <= 0)
            {
                // 直接朝向
                transform.rotation = Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(0, 180, 0);
                
            }
            else
            {
                // 平滑旋转
                Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(0, 180, 0);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    rotateSpeed * Time.deltaTime * 10f
                );
            }
        }

        /// <summary>
        /// 检查可见性和距离
        /// </summary>
        private void CheckVisibility()
        {
            float distance = Vector3.Distance(transform.position, playerTransform.position);
            bool inRange = distance >= minDistance && distance <= maxDistance;
            bool inFrustum = true;

            // 视锥体检测
            if (useFrustumCheck && playerCamera != null)
            {
                inFrustum = IsInCameraFrustum();
            }

            bool shouldBeVisible = inRange && (!hideWhenNotVisible || inFrustum);

            // 更新范围状态
            if (inRange != wasInRange)
            {
                wasInRange = inRange;
                IsPlayerInRange = inRange;

                if (inRange)
                    OnPlayerInRange?.Invoke();
                else
                    OnPlayerOutOfRange?.Invoke();
            }

            // 更新可见性
            if (shouldBeVisible != isVisible)
            {
                isVisible = shouldBeVisible;
                SetCanvasVisible(isVisible);

                if (isVisible)
                    OnCanvasShow?.Invoke();
                else
                    OnCanvasHide?.Invoke();
            }
        }

        /// <summary>
        /// 检查是否在相机视锥体内
        /// </summary>
        private bool IsInCameraFrustum()
        {
            if (playerCamera == null) return true;

            Vector3 screenPoint = playerCamera.WorldToViewportPoint(transform.position);
            return screenPoint.z > 0 &&
                   screenPoint.x > 0 && screenPoint.x < 1 &&
                   screenPoint.y > 0 && screenPoint.y < 1;
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 设置目标NPC
        /// </summary>
        public void SetTargetNPC(Transform target)
        {
            targetNPC = target;
        }

        /// <summary>
        /// 设置位置偏移
        /// </summary>
        public void SetOffset(Vector3 offset)
        {
            offsetPosition = offset;
        }

        /// <summary>
        /// 手动设置可见性
        /// </summary>
        public void SetVisible(bool visible)
        {
            if (isVisible != visible)
            {
                isVisible = visible;
                SetCanvasVisible(visible);

                if (visible)
                    OnCanvasShow?.Invoke();
                else
                    OnCanvasHide?.Invoke();
            }
        }

        /// <summary>
        /// 强制更新位置
        /// </summary>
        public void ForceUpdatePosition()
        {
            if (targetNPC != null)
            {
                transform.position = targetNPC.position + offsetPosition;
            }
        }

        /// <summary>
        /// 强制更新旋转
        /// </summary>
        public void ForceUpdateRotation()
        {
            if (playerTransform != null)
            {
                Vector3 direction = playerTransform.position - transform.position;
                transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }
        }

        /// <summary>
        /// 获取与玩家的距离
        /// </summary>
        public float GetDistanceToPlayer()
        {
            if (playerTransform != null)
            {
                return Vector3.Distance(transform.position, playerTransform.position);
            }
            return float.MaxValue;
        }

        #endregion

        #region 内部方法

        /// <summary>
        /// 查找玩家
        /// </summary>
        private void FindPlayer()
        {
            if (useVR)
            {
                // VR模式：查找VR相机
                if (vrCameraRig != null)
                {
                    playerTransform = vrCameraRig;
                    playerCamera = vrCameraRig.GetComponentInChildren<Camera>();
                }
                else
                {
                    Debug.LogWarning("[NPCDialogueCanvas] VR模式已启用，但未设置VR Camera Rig");
                }
            }
            else
            {
                // 普通模式：查找带Player标签的对象
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    playerTransform = player.transform;
                    playerCamera = player.GetComponentInChildren<Camera>();
                }
                else
                {
                    // 备用方案：查找主相机
                    playerCamera = Camera.main;
                    if (playerCamera != null)
                    {
                        playerTransform = playerCamera.transform;
                    }
                }
            }

            if (playerTransform == null)
            {
                Debug.LogWarning("[NPCDialogueCanvas] 未找到玩家或相机");
            }
        }

        /// <summary>
        /// 设置Canvas可见性
        /// </summary>
        private void SetCanvasVisible(bool visible)
        {
            if (canvas != null)
            {
                canvas.enabled = visible;
            }
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmosSelected()
        {
            if (targetNPC != null)
            {
                // 绘制目标位置
                Vector3 targetPosition = targetNPC.position + offsetPosition;
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(targetPosition, 0.2f);
                Gizmos.DrawLine(transform.position, targetPosition);

                // 绘制距离范围
                Gizmos.color = new Color(1, 1, 0, 0.3f);
                Gizmos.DrawWireSphere(transform.position, maxDistance);

                Gizmos.color = new Color(1, 0, 0, 0.3f);
                Gizmos.DrawWireSphere(transform.position, minDistance);
            }
        }

        #endregion
    }
}