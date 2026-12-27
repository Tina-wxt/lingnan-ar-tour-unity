using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DialogueSystem
{
    /// <summary>
    /// 对话UI实例控制器
    /// 负责显示对话界面、文本、选项等
    /// 支持绑定到不同的Canvas（包括3D World Space Canvas）
    /// </summary>
    public class DialogueInstanceUI : MonoBehaviour
    {
        [Header("UI面板")]
        [Tooltip("对话面板")]
        [SerializeField] private GameObject dialoguePanel;
        [Tooltip("对话面板动画控制器")]
        [SerializeField] private Animator panelAnimator;

        [Header("对话内容")]
        [Tooltip("对话NPC的名称")]
        [SerializeField] private Text speakerNameText;
        [Tooltip("对话文本")]
        [SerializeField] private Text dialogueText;
        [Tooltip("对话NPC的头像")]
        [SerializeField] private Image speakerAvatar;
        [Tooltip("显示继续按钮")]
        [SerializeField] private GameObject continueIndicator;

        [Header("选项按钮")]
        [Tooltip("选项按钮面板")]
        [SerializeField] private GameObject optionsPanel;
        [Tooltip("选项按钮预制体")]
        [SerializeField] private GameObject optionButtonPrefab;
        [Tooltip("选项按钮容器")]
        [SerializeField] private Transform optionsContainer;

        [Header("好感度显示")]
        [Tooltip("好感度面板")]
        [SerializeField] private GameObject affectionPanel;
        [Tooltip("好感度文本")]
        [SerializeField] private Text affectionText;
        [Tooltip("好感度进度条")]
        [SerializeField] private Slider affectionSlider;
        [Tooltip("好感度进度条填充")]
        [SerializeField] private Image affectionFill;

        [Header("动画设置")]
        [Tooltip("是否使用动画")]
        [SerializeField] private bool useAnimations = true;
        [Tooltip("显示动画名称")]
        [SerializeField] private string showAnimation = "Show";
        [Tooltip("隐藏动画名称")]
        [SerializeField] private string hideAnimation = "Hide";

        [Header("字体设置")]
        [Tooltip("对话字体")]
        [SerializeField] private Font dialogueFont;
        [Tooltip("选项字体")]
        [SerializeField] private Font optionFont;
        [Tooltip("对话NPC名称字体")]
        [SerializeField] private Font speakerNameFont;

        [Header("外观设置")]
        [Tooltip("默认对话NPC名称颜色")]
        [SerializeField] private Color defaultSpeakerColor = Color.white;
        [Tooltip("选项按钮正常颜色")]
        [SerializeField] private Color optionNormalColor = Color.white;
        [Tooltip("选项按钮高亮颜色")]
        [SerializeField] private Color optionHighlightColor = Color.yellow;

        // 当前显示的选项按钮列表
        private List<GameObject> _currentOptionButtons = new List<GameObject>();

        // 角色头像字典
        private Dictionary<string, Sprite> _characterAvatars = new Dictionary<string, Sprite>();

        // 当前对话实例
        private DialogueInstance _dialogueInstance;

        #region 生命周期

        private void Awake()
        {
            InitializeUI();
        }

        private void Start()
        {
            // 初始隐藏
            HideDialoguePanel();
        }

        private void OnDestroy()
        {
            // 清理选项按钮
            ClearOptions();
        }

        #endregion

        #region 初始化

        /// <summary>
        /// 初始化UI
        /// </summary>
        private void InitializeUI()
        {
            // 自动查找UI元素
            AutoFindUIElements();

            // 设置字体
            ApplyFonts();

            // 初始隐藏选项面板
            if (optionsPanel != null)
            {
                optionsPanel.SetActive(false);
            }

            // 初始隐藏继续提示
            if (continueIndicator != null)
            {
                continueIndicator.SetActive(false);
            }
        }

        /// <summary>
        /// 自动查找UI元素
        /// </summary>
        private void AutoFindUIElements()
        {
            // 查找对话面板
            if (dialoguePanel == null)
            {
                dialoguePanel = transform.Find("DialoguePanel")?.gameObject;
            }

            // 查找对话内容元素
            if (dialoguePanel != null)
            {
                if (speakerNameText == null)
                {
                    speakerNameText = dialoguePanel.transform.Find("SpeakerName")?.GetComponent<Text>();
                }

                if (dialogueText == null)
                {
                    dialogueText = dialoguePanel.transform.Find("DialogueText")?.GetComponent<Text>();
                }

                if (speakerAvatar == null)
                {
                    speakerAvatar = dialoguePanel.transform.Find("SpeakerAvatar")?.GetComponent<Image>();
                }

                if (continueIndicator == null)
                {
                    continueIndicator = dialoguePanel.transform.Find("ContinueIndicator")?.gameObject;
                }

                if (optionsPanel == null)
                {
                    optionsPanel = dialoguePanel.transform.Find("OptionsPanel")?.gameObject;
                }

                if (affectionPanel == null)
                {
                    affectionPanel = dialoguePanel.transform.Find("AffectionPanel")?.gameObject;
                }
            }

            // 查找选项容器
            if (optionsContainer == null && optionsPanel != null)
            {
                optionsContainer = optionsPanel.transform.Find("OptionsContainer");
            }

            // 查找好感度元素
            if (affectionPanel != null)
            {
                if (affectionText == null)
                {
                    affectionText = affectionPanel.transform.Find("AffectionText")?.GetComponent<Text>();
                }

                if (affectionSlider == null)
                {
                    affectionSlider = affectionPanel.transform.Find("AffectionSlider")?.GetComponent<Slider>();
                }

                if (affectionFill == null && affectionSlider != null)
                {
                    affectionFill = affectionSlider.fillRect?.GetComponent<Image>();
                }
            }

            // 查找动画控制器
            if (panelAnimator == null && dialoguePanel != null)
            {
                panelAnimator = dialoguePanel.GetComponent<Animator>();
            }
        }

        /// <summary>
        /// 应用字体
        /// </summary>
        private void ApplyFonts()
        {
            if (dialogueFont != null && dialogueText != null)
            {
                dialogueText.font = dialogueFont;
            }

            if (speakerNameFont != null && speakerNameText != null)
            {
                speakerNameText.font = speakerNameFont;
            }
        }

        #endregion

        #region 对话显示

        /// <summary>
        /// 对话开始
        /// </summary>
        public void OnDialogueStart(DialogueData dialogueData)
        {
            ShowDialoguePanel();// 显示对话面板
            UpdateSpeakerInfo(dialogueData);// 更新说话者信息
            UpdateAffectionDisplay(dialogueData.speaker);// 更新好感度显示
            HideOptions();// 隐藏选项面板
            HideContinueIndicator();// 隐藏继续按钮
        }

        /// <summary>
        /// 对话更新
        /// </summary>
        public void OnDialogueUpdate(DialogueData dialogueData)
        {
            // 对话文本更新通过UpdateDialogueText方法处理
        }

        /// <summary>
        /// 对话结束
        /// </summary>
        public void OnDialogueEnd(DialogueData dialogueData)
        {
            // 对话结束时的处理
        }

        /// <summary>
        /// 对话全部完成
        /// </summary>
        public void OnDialogueComplete()
        {
            HideDialoguePanel();
            ClearOptions();
        }

        #endregion

        #region UI更新

        /// <summary>
        /// 更新说话者信息
        /// </summary>
        private void UpdateSpeakerInfo(DialogueData dialogueData)
        {
            if (speakerNameText != null)
            {
                speakerNameText.text = dialogueData.speaker;
                speakerNameText.color = defaultSpeakerColor;
            }

            if (speakerAvatar != null)
            {
                if (_characterAvatars.TryGetValue(dialogueData.speaker, out var avatar))
                {
                    speakerAvatar.sprite = avatar;
                    speakerAvatar.enabled = true;
                }
                else
                {
                    speakerAvatar.enabled = false;
                }
            }
        }

        /// <summary>
        /// 更新对话文本
        /// </summary>
        public void UpdateDialogueText(string text)
        {
            if (dialogueText != null)
            {
                dialogueText.text = text;
            }
        }

        /// <summary>
        /// 清空对话文本
        /// </summary>
        public void ClearDialogueText()
        {
            if (dialogueText != null)
            {
                dialogueText.text = "";
            }
        }

        /// <summary>
        /// 显示选项
        /// </summary>
        public void ShowOptions(List<DialogueOption> options, DialogueInstance dialogueInstance)
        {
            

            Debug.Log("========== [ShowOptions] 开始 ==========");
            Debug.Log($"[ShowOptions] 传入的选项数量: {options?.Count ?? 0}");
            Debug.Log($"[ShowOptions] dialogueInstance: {(dialogueInstance != null ? "已设置" : "为空")}");
    
            _dialogueInstance = dialogueInstance;
            ClearOptions();

            Debug.Log($"[ShowOptions] optionsPanel: {(optionsPanel != null ? optionsPanel.name : "为空")}");
            Debug.Log($"[ShowOptions] optionsContainer: {(optionsContainer != null ? optionsContainer.name : "为空")}");
            Debug.Log($"[ShowOptions] optionButtonPrefab: {(optionButtonPrefab != null ? optionButtonPrefab.name : "为空")}");

            if (optionsPanel != null)
            {
                optionsPanel.SetActive(true);
                Debug.Log($"[ShowOptions] optionsPanel 已激活");
            }
            else
            {
                Debug.LogError("[ShowOptions] ❌ optionsPanel 为空！请检查UI层级结构");
            }

            if (optionsContainer != null && optionButtonPrefab != null)
            {
                Debug.Log($"[ShowOptions] 开始创建 {options.Count} 个选项按钮");
                for (int i = 0; i < options.Count; i++)
                {
                    Debug.Log($"[ShowOptions] 创建选项 {i}: {options[i].optionText}");
                    CreateOptionButton(options[i], i);
                }
                Debug.Log($"[ShowOptions] 选项按钮创建完成，当前按钮数量: {_currentOptionButtons.Count}");
            }
            else
            {
                if (optionsContainer == null)
                {
                    Debug.LogError("[ShowOptions] ❌ optionsContainer 为空！请检查UI层级结构");
                }
                if (optionButtonPrefab == null)
                {
                    Debug.LogError("[ShowOptions] ❌ optionButtonPrefab 为空！请在Inspector中设置预制体");
                }
            }

            HideContinueIndicator();
            Debug.Log("========== [ShowOptions] 结束 ==========");

        }

        /// <summary>
        /// 创建选项按钮
        /// </summary>
        private void CreateOptionButton(DialogueOption option, int index)
        {
            GameObject optionButton = Instantiate(optionButtonPrefab, optionsContainer);
            _currentOptionButtons.Add(optionButton);

            // 获取按钮组件
            Button button = optionButton.GetComponent<Button>();
    
            // 获取文本组件（必须设置文本）
            Text buttonText = button.GetComponentInChildren<Text>();
            if (buttonText != null)
            {
                // 设置文本（无论optionFont是否为空都要设置）
                buttonText.text = option.optionText;
        
                // 设置字体（如果有指定字体）
                if (optionFont != null)
                {
                    buttonText.font = optionFont;
                }
        
                Debug.Log($"[CreateOptionButton] 已设置选项文本: {option.optionText}");
            }
            else
            {
                Debug.LogError("[CreateOptionButton] ❌ 未找到Text组件！请确保Button预制体下有Text子物体");
            }

            // 添加点击事件
            if (button != null)
            {
                int optionIndex = index;
                button.onClick.AddListener(() => {
                    if (_dialogueInstance != null)
                    {
                        _dialogueInstance.SelectOption(optionIndex);
                        Debug.Log($"[CreateOptionButton] 点击了选项 {optionIndex}");
                    }
                });

                // 设置颜色
                ColorBlock colors = button.colors;
                colors.normalColor = optionNormalColor;
                colors.highlightedColor = optionHighlightColor;
                button.colors = colors;
            }
        }

        /// <summary>
        /// 隐藏选项
        /// </summary>
        public void HideOptions()
        {
            ClearOptions();

            if (optionsPanel != null)
            {
                optionsPanel.SetActive(false);
            }
        }

        /// <summary>
        /// 清理选项按钮
        /// </summary>
        private void ClearOptions()
        {
            foreach (var button in _currentOptionButtons)
            {
                if (button != null)
                {
                    Destroy(button);
                }
            }
            _currentOptionButtons.Clear();
        }

        /// <summary>
        /// 显示继续提示
        /// </summary>
        public void ShowContinueIndicator()
        {
            if (continueIndicator != null)
            {
                continueIndicator.SetActive(true);
            }
        }

        /// <summary>
        /// 隐藏继续提示
        /// </summary>
        public void HideContinueIndicator()
        {
            if (continueIndicator != null)
            {
                continueIndicator.SetActive(false);
            }
        }

        /// <summary>
        /// 更新好感度显示
        /// </summary>
        private void UpdateAffectionDisplay(string characterName)
        {
            if (affectionPanel == null || GameDataManager.Instance == null)
            {
                return;
            }

            int affection = GameDataManager.Instance.GetAffection(characterName);
            var affectionData = GameDataManager.Instance.GetCharacterAffection(characterName);

            if (affectionData != null)
            {
                if (affectionText != null)
                {
                    affectionText.text = $"{affection}/{affectionData.maxAffection}";
                }

                if (affectionSlider != null)
                {
                    affectionSlider.maxValue = affectionData.maxAffection;
                    affectionSlider.value = affection;
                }

                if (affectionFill != null)
                {
                    affectionFill.fillAmount = affectionData.GetAffectionPercentage();
                }

                affectionPanel.SetActive(true);
            }
            else
            {
                affectionPanel.SetActive(false);
            }
        }

        #endregion

        #region 面板显示/隐藏

        /// <summary>
        /// 显示对话面板
        /// </summary>
        public void ShowDialoguePanel()
        {
            if (dialoguePanel == null) return;

            dialoguePanel.SetActive(true);

            if (useAnimations && panelAnimator != null)
            {
                panelAnimator.Play(showAnimation);
            }
        }

        /// <summary>
        /// 隐藏对话面板
        /// </summary>
        public void HideDialoguePanel()
        {
            if (dialoguePanel == null) return;

            if (useAnimations && panelAnimator != null)
            {
                panelAnimator.Play(hideAnimation);
            }
            else
            {
                dialoguePanel.SetActive(false);
            }
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 注册角色头像
        /// </summary>
        public void RegisterCharacterAvatar(string characterName, Sprite avatar)
        {
            if (!_characterAvatars.ContainsKey(characterName))
            {
                _characterAvatars[characterName] = avatar;
            }
        }

        /// <summary>
        /// 设置说话者颜色
        /// </summary>
        public void SetSpeakerColor(Color color)
        {
            defaultSpeakerColor = color;
        }

        /// <summary>
        /// 设置选项颜色
        /// </summary>
        public void SetOptionColors(Color normalColor, Color highlightColor)
        {
            optionNormalColor = normalColor;
            optionHighlightColor = highlightColor;
        }

        /// <summary>
        /// 设置好感度面板可见性
        /// </summary>
        public void SetAffectionPanelVisible(bool visible)
        {
            if (affectionPanel != null)
            {
                affectionPanel.SetActive(visible);
            }
        }

        /// <summary>
        /// 设置对话面板
        /// </summary>
        public void SetDialoguePanel(GameObject panel)
        {
            dialoguePanel = panel;
            AutoFindUIElements();
        }

        /// <summary>
        /// 设置选项按钮预制体
        /// </summary>
        public void SetOptionButtonPrefab(GameObject prefab)
        {
            optionButtonPrefab = prefab;
        }

        /// <summary>
        /// 设置对话实例
        /// </summary>
        public void SetDialogueInstance(DialogueInstance instance)
        {
            _dialogueInstance = instance;
        }

        #endregion
    }
}