using System.Collections;
using UnityEngine;

public class LoaderAudio : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip[] clips;
    
    private int currentIndex = 0;
    
    private void Start()
    {
        if (clips.Length > 0)
        {
            PlayAllClips();
        }
    }
    
    private void PlayAllClips()
    {
        StartCoroutine(PlayClipsSequentially());
    }
    
    private IEnumerator PlayClipsSequentially()
    {
        for (int i = 0; i < clips.Length; i++)
        {
            audioSource.clip = clips[i];
            audioSource.Play();
            
            Debug.Log($"正在播放: {clips[i].name} ({i + 1}/{clips.Length})");
            
            // 等待当前音频播放完成
            yield return new WaitForSeconds(clips[i].length);
        }
        
        Debug.Log("所有音频播放完成");
    }
}