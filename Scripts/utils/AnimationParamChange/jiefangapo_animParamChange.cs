using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class jiefangapo_animParamChange : MonoBehaviour
{
    [Header("动画组件")]
    [SerializeField]private Animator animator;

    private void Start()
    {
        if (animator == null)
        {
            Debug.LogError("AnimationParamChange:"+"Animator 为 null！请检查 Inspector 中是否已赋值。");
            return;
        }
            
            
    }
    
    
    public void IsDialogue_True()
    {
        animator.SetBool("IsDialogue",true);
    }
        
    public void IsDialogue_false()
    {
        animator.SetBool("IsDialogue",false);
    }
}
