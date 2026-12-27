using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ButtonStartGame : MonoBehaviour
{
    public Button button;
    public SceneLoader sceneLoader;
    
    [Header("跳转场景")]
    [Tooltip("填写需要跳转的场景名称")]
    public string sceneName = "";
    
    void Start()
    {
        // 自动获取组件
        button = GetComponent<Button>();
        sceneLoader = FindObjectOfType<SceneLoader>();
        
        button.onClick.AddListener(StartGame);
        
    }
    
    
    public void StartGame()
    {
        print("开始游戏");
        sceneLoader.LoadSceneAsync(sceneName);
    }
    
    
    
}
