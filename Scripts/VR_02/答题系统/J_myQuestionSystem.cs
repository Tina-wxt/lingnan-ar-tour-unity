using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class J_myQuestionSystem : MonoBehaviour
{
    public static J_myQuestionSystem Inst;

    public GameObject m_originalPanel;//选择题弹窗
    public Text m_txtQuestion;//问题
    public List<ItemQuestionSelection> m_listSelection;//选项
    public Button m_btnConfirm;//确定按钮
    public Button m_btnNext;//下一题按钮
    public AudioSource m_audioCorrect;//正确音效
    public AudioSource m_audioWrong;//错误音效



    [System.Serializable]
    public class cQuestion
    {
        public string question;//问题
        public List<string> selection;//选项
        public int correctSelectionIndex;//正确选项索引
    }

    private void Awake()
    {
        Inst = this;

        m_originalPanel.SetActive(false);
        m_btnConfirm.onClick.AddListener(onClickConfirm);//确定按钮点击事件
        m_btnNext.onClick.AddListener(onClickNext);
    }

    /// <summary>
    /// 下一题按钮点击事件
    /// </summary>
    private void onClickNext()
    {
        m_curQuestionIndex++;
        if (m_curQuestionIndex > m_curQuestion.Count - 1)//答题打完了结束
        {
            m_originalPanel.SetActive(false);//隐藏选择题弹窗
            return;
        }
        showQuestion(m_curQuestionIndex);//显示下一题
    }

    /// <summary>
    /// 确定按钮点击事件
    /// </summary>
    private void onClickConfirm()
    {
        m_btnConfirm.gameObject.SetActive(false);//默认不显示确定按钮
        m_btnNext.gameObject.SetActive(true);////显示下一题按钮

        var curQuestionDate = m_curQuestion[m_curQuestionIndex];//获取当前问题数据
        bool isCorrect = m_listSelection[curQuestionDate.correctSelectionIndex].m_myToggle.isOn;//判断当前选项是否被选中
        if (isCorrect)
        {
            //播放正确音效
            m_audioCorrect.Play();
        }
        else
        {
            //播放错误音效
            m_audioWrong.Play();
        }
        m_listSelection[curQuestionDate.correctSelectionIndex].m_tipCorrect.SetActive(true);//显示正确选项
        for (int i = 0; i < m_listSelection.Count; i++)
        {
            if(m_listSelection[i].m_myToggle.isOn == true && i != curQuestionDate.correctSelectionIndex)//判断当前选项是否被选中且索引不等于正确选项索引
            {
                m_listSelection[i].m_tipWrong.SetActive(true);//显示错误选项
            }
            m_listSelection[i].m_myToggle.interactable = false;//禁用选项交互
        }
    }

    private List<cQuestion> m_curQuestion;

    /// <summary>
    /// 开启选择题
    /// </summary>
    /// <param name="questions"></param>
    public void J_ShowQuestions(List<cQuestion> questions)
    {
        m_curQuestion = questions;        
        showQuestion(0);
    }
    private int m_curQuestionIndex;//当前问题索引
    private void showQuestion(int questionInsex)
    {
        m_curQuestionIndex = questionInsex;
        m_originalPanel.SetActive(true);//显示选择题弹窗
        var questionData = m_curQuestion[questionInsex];//获取当前问题数据

        m_txtQuestion.text = questionData.question;//设置问题文本
        for (int i = 0; i < m_listSelection.Count; i++)
        {
            m_listSelection[i].m_myToggle.interactable = true;//默认可交互
            m_listSelection[i].m_myToggle.isOn = false;//默认不选中

            var item = m_listSelection[i];
            item.m_myText.text = questionData.selection[i];//设置选项文本
            item.m_tipCorrect.SetActive(false);//默认不显示正确提示
            item.m_tipWrong.SetActive(false);//默认不显示错误提示
        }
        m_btnConfirm.gameObject.SetActive(true);//默认显示确定按钮
        m_btnNext.gameObject.SetActive(false);//默认不显示下一题按钮
    }
}
