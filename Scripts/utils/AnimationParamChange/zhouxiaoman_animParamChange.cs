using System;
using System.Collections;
using DialogueSystem;
using UnityEngine;

namespace utils.AnimationParamChange
{
    public class zhouxiaoman_animParamChange:MonoBehaviour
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

        public void PlayerEnter_True()
        {
            animator.SetBool("PlayerEnter",true);
        }
        
        public void PlayerEnter_false()
        {
            animator.SetBool("PlayerEnter",false);
        }

        public void DialogueOver_true()
        {
            animator.SetBool("DialogueOver",true);
        }
        
        public void DialogueOver_false()
        {
            animator.SetBool("DialogueOver",false);
        }

        public void IsFixed_true()
        {
            animator.SetBool("IsFixed",true);
        }
        
        public void IsFixed_false()
        {
            animator.SetBool("IsFixed",false);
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
}