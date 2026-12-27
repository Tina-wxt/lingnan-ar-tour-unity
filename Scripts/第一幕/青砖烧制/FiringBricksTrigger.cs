using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random; // 添加UI命名空间

public class FiringBricksTrigger : MonoBehaviour
{
    [Tooltip("烧制进度面板")]
    public GameObject Panel;
    [Tooltip("进度条组件")]
    public Slider progressBar; // 进度条组件
    [Tooltip("青砖预制体")]
    public GameObject brickPrefab; // 青砖预制体
    [Tooltip("青砖生成的位置")]
    public Transform spawnPoint; // 青砖生成的位置
    [Tooltip("原料1")]
    public GameObject rawMaterial_1;// 原料1
    [Tooltip("原料2")]
    public GameObject rawMaterial_2;// 原料2
    [Tooltip("火焰粒子系统")]
    public GameObject fireParticleSystem;// 火焰粒子系统
    [Tooltip("生成多少个青砖")]
    public int brickCount = 3;
    [Tooltip("显示答题弹窗")]
    public GameObject questionsPanel;

    private bool isPutRawMaterial_1 = false;// 是否放置原料1
    private bool isPutRawMaterial_2 = false;// 是否放置原料2


    private void Update()
    {
        // 调试弹出青砖
        if (Input.GetKey(KeyCode.K))
        {
            SpawnBricks();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Raw Material"))
        {
            // 弹出弹窗，进度条 5秒钟
            // 5秒钟后，弹出烧制好的青砖
            print("原料进入青砖触发器："+other.name);
            if (other.name == rawMaterial_1.name)
            {
                print("放入原料1");
                rawMaterial_1 = other.gameObject;
                isPutRawMaterial_1 = true;
            }
            if (other.name == rawMaterial_2.name)
            {
                print("放入原料2");
                rawMaterial_2 = other.gameObject;
                isPutRawMaterial_2 = true;
            }

            if (isPutRawMaterial_1 && isPutRawMaterial_2)
            {
                // 显示面板并启动进度条
                showPanel();
                StartCoroutine(ShowProgressCoroutine());
            }
        }

        if (other.name == "火折子")
        {
            fireParticleSystem.SetActive(true);
        }
    }

    /// <summary>
    /// 显示进度条协程，5秒内从0到1
    /// </summary>
    private IEnumerator ShowProgressCoroutine()
    {
        float duration = 5f; // 5秒
        float currentTime = 0f;
        
        // 初始化进度条
        if (progressBar != null)
        {
            progressBar.value = 0f;
        }
        
        while (currentTime < duration)
        {
            currentTime += Time.deltaTime;
            float progress = Mathf.Clamp01(currentTime / duration);
            
            // 更新进度条
            if (progressBar != null)
            {
                progressBar.value = progress;
            }
            
            yield return null; // 等待下一帧
        }
        
        // 确保进度条到达1
        if (progressBar != null)
        {
            progressBar.value = 1f;
        }
        
        // 进度完成后，弹出青砖
        SpawnBricks();
        
        // 延迟隐藏面板（可选）
        yield return new WaitForSeconds(0.5f);
        hidePanel();
        questionsPanel.SetActive(true);// 显示答题面板
    }
    
    /// <summary>
    /// 弹出青砖并隐藏原料
    /// </summary>
    private void SpawnBricks()
    {
        if (brickPrefab != null)
        {
            Vector3 spawnPosition = spawnPoint != null ? spawnPoint.position : transform.position;
            
            // // 实例化青砖
            // GameObject brick = Instantiate(brickPrefab, spawnPosition, Quaternion.identity);
            //
            // // 添加向前弹出的效果（可选）
            // Rigidbody brickRb = brick.GetComponent<Rigidbody>();
            // if (brickRb != null)
            // {
            //     // brickRb.AddForce(Vector3.right * 3f, ForceMode.Impulse);
            //     float randomAngle = Random.Range(-30f, 30f);
            //     Vector3 randomDirection = Quaternion.Euler(0, randomAngle, 0) * Vector3.right;
            //     brickRb.AddForce(randomDirection * 3f, ForceMode.Impulse);
            // }
            
            for (int i = 0; i < brickCount; i++)
            {
                // 在生成点周围圆形分布
                float angle = (i * 360f / brickCount) * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(angle) * 0.15f, 0, Mathf.Sin(angle) * 0.15f);
                Vector3 brickSpawnPos = spawnPosition + offset;
            
                // 实例化青砖
                GameObject brick = Instantiate(brickPrefab, brickSpawnPos, Quaternion.identity);
            
                // 添加随机方向的力
                Rigidbody brickRb = brick.GetComponent<Rigidbody>();
                if (brickRb != null)
                {
                    float randomAngle = Random.Range(-30f, 30f);
                    Vector3 randomDirection = Quaternion.Euler(0, randomAngle, 0) * Vector3.right;
                    float randomForce = Random.Range(2.5f, 3.5f);
                    brickRb.AddForce(randomDirection * randomForce, ForceMode.Impulse);
                }
            }

            print("青砖已弹出！");

            // 隐藏原料
            rawMaterial_1.SetActive(false);
            rawMaterial_2.SetActive(false);
        }
        else
        {
            Debug.LogWarning("未设置青砖预制体！");
        }
    }
    

    /// <summary>
    /// 显示弹窗
    /// </summary>
    
    private void showPanel()
    {
        Panel.SetActive(true);
    }

    /// <summary>
    /// 隐藏弹窗
    /// </summary>
    private void hidePanel()
    {
        Panel.SetActive(false);
    }
}
