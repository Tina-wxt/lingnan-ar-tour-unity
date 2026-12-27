using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VRTK;

public class LaunchBallControll : MonoBehaviour
{
    [Header("子弹发射设置")]
    [Tooltip("子弹/小球预制体")]
    public GameObject bulletPrefab;

    [Tooltip("发射速度")]
    public float launchSpeed = 15f;

    [Tooltip("发射位置偏移（相对手柄）")]
    public Vector3 spawnOffset = new Vector3(0, 0, 0.3f);

    [Tooltip("发射音效")]
    public AudioClip fireSound;

    private AudioSource audioSource;
    
    private VRTK_ControllerEvents controller;
    
    
    // 在 Start() 方法中初始化（如果没有Start方法就添加）
    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
    }
    
    private void Awake()
    {
        // 找控制事件的组件
        controller = GetComponent<VRTK_ControllerEvents>();
    }

    private void OnEnable()
    {
        // 注册触发器按下事件
        controller.TriggerPressed += OnTriggerPress;
    }

    private void OnDisable()
    {
        // 取消注册触发器按下事件
        controller.TriggerPressed -= OnTriggerPress;
    }
    
    // 按下扳机键时执行
// ReSharper disable Unity.PerformanceAnalysis
    private void OnTriggerPress(object sender, ControllerInteractionEventArgs e)
    {
        // e.touchpadAngle 触摸角度
        Debug.LogFormat("{0}--{1}", sender, e.touchpadAngle);
        
    
        // 检查是否有子弹预制体
        if (bulletPrefab == null)
        {
            Debug.LogWarning("未设置子弹预制体！");
            return;
        }
    
        // 计算发射位置（手柄前方偏移）
        Vector3 spawnPosition = transform.position + transform.TransformDirection(spawnOffset);
    
        // 生成子弹
        GameObject bullet = Instantiate(bulletPrefab, spawnPosition, transform.rotation);
    
        // 添加物理效果
        Rigidbody rb = bullet.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = bullet.AddComponent<Rigidbody>();
        }
    
        // 设置发射速度（向前发射）
        rb.velocity = transform.forward * launchSpeed;
    
        // 播放发射音效
        if (fireSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(fireSound);
        }
    
        // 调试日志
        Debug.Log($"发射子弹 - 位置: {spawnPosition}, 速度: {launchSpeed}");
    
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
