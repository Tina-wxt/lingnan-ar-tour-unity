using UnityEngine;
using Valve.VR;
using Valve.VR.InteractionSystem;
using VRTK;

public class ItemInfoDebug : MonoBehaviour
{
    public bool enableDebug = true;
    public float maxDistance = 5f;
    
    void Update()
    {
        if (!enableDebug) return;
        
        // 每60帧（约1秒）输出基本信息
        if (Time.frameCount % 60 == 0)
        {
            Debug.Log("=== 物品描述系统状态 ===");
            Debug.Log($"ItemInfoController: {(ItemInfoController.Instance != null ? "✓" : "✗")}");
            Debug.Log($"ItemInfoPanelView: {(ItemInfoPanelView.Instance != null ? "✓" : "✗")}");
            
            if (ItemInfoPanelView.Instance != null)
            {
                Debug.Log($"面板状态: {(ItemInfoPanelView.Instance.infoPanel != null ? ItemInfoPanelView.Instance.infoPanel.activeSelf.ToString() : "null")}");
            }
            
            // 检查所有物品
            ItemCollectionPickup[] items = FindObjectsOfType<ItemCollectionPickup>();
            Debug.Log($"场景中物品数量: {items.Length}");
            
            foreach (var item in items)
            {
                float distance = Vector3.Distance(item.transform.position, Camera.main.transform.position);
                Debug.Log($"  物品: {item.itemName}, ID: {item.itemId}, 距离: {distance:F2}m");
            }
            
            Debug.Log("======================");
        }
        
        // 检测SteamVR触控板
        for (uint i = 0; i < OpenVR.k_unMaxTrackedDeviceCount; i++)
        {
            var device = SteamVR_Controller.Input((int)i);
            
            if (!device.valid)
                continue;
            
            if (i == OpenVR.k_unTrackedDeviceIndex_Hmd)
                continue;
            
            // 检测触控板是否按下
            bool touchpadPressed = device.GetPress(Valve.VR.EVRButtonId.k_EButton_SteamVR_Touchpad);
            
            if (touchpadPressed)
            {
                Debug.Log($"🔴 设备 {i} 触控板被按下");
                
                // 获取控制器位置和朝向
                var transform = device.transform;
                Vector3 origin = transform.pos;
                Vector3 direction = transform.rot * Vector3.forward;
                
                // 发射射线
                Ray ray = new Ray(origin, direction);
                RaycastHit hit;
                
                if (Physics.Raycast(ray, out hit, maxDistance))
                {
                    Debug.Log($"✅ 射线击中: {hit.collider.gameObject.name}, 距离: {hit.distance:F2}m");
                    
                    // 检查是否有ItemCollectionPickup组件
                    ItemCollectionPickup pickup = hit.collider.GetComponentInParent<ItemCollectionPickup>();
                    if (pickup != null)
                    {
                        Debug.Log($"✅✅ 找到ItemCollectionPickup: {pickup.itemName}");
                    }
                    else
                    {
                        Debug.Log($"⚠️ 物体没有ItemCollectionPickup组件");
                    }
                }
                else
                {
                    Debug.Log($"❌ 射线没有击中任何物体");
                }
            }
        }
    }
}