using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MySimpleQuestion : MonoBehaviour
{
    public List<J_myQuestionSystem.cQuestion> m_myQuestion;

    private void OnEnable()
    {
        J_myQuestionSystem.Inst.J_ShowQuestions(m_myQuestion);
    }
}
