using UnityEngine;

namespace 主世界
{
    public class SkyboxManager : MonoBehaviour
    {
        [Header("天空盒设置")]
        [Tooltip("要应用的天空盒材质")]
        public Material skyboxMaterial;

        [Header("自动切换天空盒")]
        [Tooltip("是否启用自动切换天空盒材质")]
        public bool enableAutoChange;

        [Tooltip("天空盒材质列表")]
        public Material[] skyboxMaterials;

        [Tooltip("自动切换间隔时间（秒）")]
        public float changeInterval = 30f;

        [Header("动态天空盒")]
        [Tooltip("是否在运行时动态渲染天空盒")]
        public bool isDynamicSkybox = true;

        [Tooltip("天空盒材质旋转速度")]
        public float rotationSpeed = 0.1f;

        private static readonly int RotationPropertyId = Shader.PropertyToID("_Rotation");

        private Camera _mainCamera;
        private Material _currentSkyboxMaterial;
        private int _currentSkyboxIndex;
        private float _changeTimer;

    // Start is called before the first frame update
        void Start()
        {
            // 获取主摄像机
            _mainCamera = Camera.main;

            if (_mainCamera == null)
            {
                _mainCamera = FindObjectOfType<Camera>();
            }

            // 应用天空盒材质
            ApplySkyboxMaterial();
        }

        // Update is called once per frame
        void Update()
        {
            // 自动切换天空盒材质
            if (enableAutoChange && skyboxMaterials != null && skyboxMaterials.Length > 0)
            {
                _changeTimer += Time.deltaTime;

                if (_changeTimer >= changeInterval)
                {
                    _changeTimer = 0f;
                    _currentSkyboxIndex = (_currentSkyboxIndex + 1) % skyboxMaterials.Length;
                    ChangeSkyboxMaterial(skyboxMaterials[_currentSkyboxIndex]);
                    Debug.Log($"切换到天空盒材质 {_currentSkyboxIndex + 1}/{skyboxMaterials.Length}");
                }
            }

            // 动态旋转天空盒
            if (isDynamicSkybox && _currentSkyboxMaterial != null)
            {
                float rotationOffset = Time.time * rotationSpeed;
                _currentSkyboxMaterial.SetFloat(RotationPropertyId, rotationOffset);
            }
        }

        /// <summary>
        /// 应用天空盒材质到摄像机
        /// </summary>
        public void ApplySkyboxMaterial()
        {
            if (_mainCamera == null)
            {
                Debug.LogWarning("未找到摄像机对象！");
                return;
            }

            if (skyboxMaterial == null)
            {
                Debug.LogWarning("未设置天空盒材质！");
                return;
            }

            // 设置摄像机的天空盒
            _mainCamera.GetComponent<Skybox>().material = skyboxMaterial;
            _currentSkyboxMaterial = skyboxMaterial;

            Debug.Log("天空盒材质已应用！");
        }

    /// <summary>
    /// 更换天空盒材质
    /// </summary>
    /// <param name="newMaterial">新的天空盒材质</param>
    public void ChangeSkyboxMaterial(Material newMaterial)
    {
        if (newMaterial == null)
        {
            Debug.LogWarning("新材质不能为空！");
            return;
        }

        skyboxMaterial = newMaterial;
        ApplySkyboxMaterial();
    }

    /// <summary>
    /// 设置天空盒旋转速度
    /// </summary>
    /// <param name="speed">旋转速度</param>
    public void SetRotationSpeed(float speed)
    {
        rotationSpeed = speed;
    }

    /// <summary>
    /// 切换动态天空盒状态
    /// </summary>
    public void ToggleDynamicSkybox()
    {
        isDynamicSkybox = !isDynamicSkybox;
    }
    }
}
