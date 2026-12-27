using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DialogueSystem
{
    /// <summary>
    /// 对话UI控制器 - 单例
    /// 负责显示对话界面、文本、选项等
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        public static DialogueUI Instance { get; private set; }

        [Header("UI面板")]
        [Tooltip("对话面板，空对象")]
        [SerializeField] private GameObject dialoguePanel;
        [Tooltip("对话面板动画控制器")]
        [SerializeField] private Animator panelAnimator;

        [Header("对话内容")] 
        [Tooltip("对话NPC的名称")] [SerializeField]
        private Text speakerNameText;
        [Tooltip("对话文本")]
        [SerializeField] private Text dialogueText;
        [Tooltip("对话NPC的头像")]
        [SerializeField] private Image speakerAvatar;
        [Tooltip("显示继续按钮")]
        [SerializeField] private GameObject continueIndicator;

        [Header("选项按钮")]
        [Tooltip("选项按钮面板，空对象")]
        [SerializeField] private GameObject optionsPanel;
        [Tooltip("选项按钮预制体")]
        [SerializeField] private GameObject optionButtonPrefab;
        [Tooltip("选项按钮容器")]
        [SerializeField] private Transform optionsContainer;

        [Header("好感度显示")]
        [Tooltip("好感度面板，空对象")]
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

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeUI();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            // 订阅对话管理器事件
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.OnDialogueStart.AddListener(OnDialogueStart);
                DialogueManager.Instance.OnDialogueUpdate.AddListener(OnDialogueUpdate);
                DialogueManager.Instance.OnDialogueEnd.AddListener(OnDialogueEnd);
                DialogueManager.Instance.OnOptionsShow.AddListener(OnOptionsShow);
                DialogueManager.Instance.OnDialogueComplete.AddListener(OnDialogueComplete);
            }

            // 订阅好感度变化事件
            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.OnAffectionChanged += OnAffectionChanged;
            }

            // 初始隐藏
            HideDialoguePanel();
        }

        private void OnDestroy()
        {
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.OnDialogueStart.RemoveListener(OnDialogueStart);
                DialogueManager.Instance.OnDialogueUpdate.RemoveListener(OnDialogueUpdate);
                DialogueManager.Instance.OnDialogueEnd.RemoveListener(OnDialogueEnd);
                DialogueManager.Instance.OnOptionsShow.RemoveListener(OnOptionsShow);
                DialogueManager.Instance.OnDialogueComplete.RemoveListener(OnDialogueComplete);
            }

            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.OnAffectionChanged -= OnAffectionChanged;
            }
        }

        private void InitializeUI()
        {
            // 确保UI元素存在
            if (dialoguePanel == null)
            {
                dialoguePanel = transform.Find("DialoguePanel")?.gameObject;
            }

            if (speakerNameText == null && dialoguePanel != null)
            {
                speakerNameText = dialoguePanel.transform.Find("SpeakerName")?.GetComponent<Text>();
            }

            if (dialogueText == null && dialoguePanel != null)
            {
                dialogueText = dialoguePanel.transform.Find("DialogueText")?.GetComponent<Text>();
            }

            if (speakerAvatar == null && dialoguePanel != null)
            {
                speakerAvatar = dialoguePanel.transform.Find("SpeakerAvatar")?.GetComponent<Image>();
            }

            if (continueIndicator == null && dialoguePanel != null)
            {
                continueIndicator = dialoguePanel.transform.Find("ContinueIndicator")?.gameObject;
            }

            if (optionsPanel == null && dialoguePanel != null)
            {
                optionsPanel = dialoguePanel.transform.Find("OptionsPanel")?.gameObject;
            }

            if (optionsContainer == null && optionsPanel != null)
            {
                optionsContainer = optionsPanel.transform.Find("OptionsContainer");
            }

            if (affectionPanel == null && dialoguePanel != null)
            {
                affectionPanel = dialoguePanel.transform.Find("AffectionPanel")?.gameObject;
            }

            if (affectionText == null && affectionPanel != null)
            {
                affectionText = affectionPanel.transform.Find("AffectionText")?.GetComponent<Text>();
            }

            if (affectionSlider == null && affectionPanel != null)
            {
                affectionSlider = affectionPanel.transform.Find("AffectionSlider")?.GetComponent<Slider>();
            }

            if (panelAnimator == null && dialoguePanel != null)
            {
                panelAnimator = dialoguePanel.GetComponent<Animator>();
            }

            // 设置中文字体
            ApplyChineseFonts();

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
        /// 应用中文字体到所有Text组件
        /// </summary>
        private void ApplyChineseFonts()
        {
            // 如果没有指定字体，尝试自动加载中文字体
            if (dialogueFont == null)
            {
                dialogueFont = Resources.Load<Font>("Fonts/STLITI");
                if (dialogueFont == null)
                {
                    dialogueFont = Resources.Load<Font>("Fonts/HPSIMPLIFIEDHANS-REGULAR");
                }
                if (dialogueFont == null)
                {
                    dialogueFont = Resources.Load<Font>("Fonts/HPSIMPLIFIEDHANS-LIGHT");
                }
                Debug.Log($"[DialogueUI] 自动加载对话字体: {(dialogueFont != null ? dialogueFont.name : "未找到")}");
            }

            if (optionFont == null)
            {
                optionFont = dialogueFont; // 默认使用对话字体
            }

            if (speakerNameFont == null)
            {
                speakerNameFont = dialogueFont; // 默认使用对话字体
            }

            // 应用字体到对话文本
            if (dialogueText != null && dialogueFont != null)
            {
                dialogueText.font = dialogueFont;
                Debug.Log("[DialogueUI] 已设置对话文本字体");
            }

            // 应用字体到说话者名称
            if (speakerNameText != null && speakerNameFont != null)
            {
                speakerNameText.font = speakerNameFont;
                Debug.Log("[DialogueUI] 已设置说话者名称字体");
            }

            // 应用字体到好感度文本
            if (affectionText != null && dialogueFont != null)
            {
                affectionText.font = dialogueFont;
            }
        }

        #region 事件处理

        private void OnDialogueStart(DialogueData dialogue)
        {
            Debug.Log($"[DialogueUI] 接收到对话开始事件: ID={dialogue.dialogueId}, 说话者={dialogue.speaker}, 内容={dialogue.content}");

            ShowDialoguePanel();

            // 设置说话者名称
            if (speakerNameText != null)
            {
                speakerNameText.text = dialogue.speaker;
                speakerNameText.color = defaultSpeakerColor;
                Debug.Log($"[DialogueUI] 已设置说话者名称: {dialogue.speaker}");
            }

            // 设置头像
            if (speakerAvatar != null)
            {
                if (_characterAvatars.TryGetValue(dialogue.speaker, out Sprite avatar))
                {
                    speakerAvatar.sprite = avatar;
                    speakerAvatar.enabled = true;
                }
                else
                {
                    speakerAvatar.enabled = false;
                }
            }

            // 更新好感度显示
            UpdateAffectionDisplay(dialogue.speaker);

            // 隐藏选项面板
            HideOptions();
        }

        private void OnDialogueUpdate(DialogueData dialogue)
        {
            // 对话文字已通过 UpdateDialogueText 更新
            // 这里可以处理其他更新逻辑
        }

        private void OnDialogueEnd(DialogueData dialogue)
        {
            if (continueIndicator != null)
            {
                continueIndicator.SetActive(false);
            }
        }

        private void OnOptionsShow(List<DialogueOption> options)
        {
            Debug.Log($"[DialogueUI] 接收到选项显示事件，共{options.Count}个选项");
            for (int i = 0; i < options.Count; i++)
            {
                Debug.Log($"[DialogueUI] 选项{i}: {options[i].optionText}");
            }
            ShowOptions(options);
        }

        private void OnDialogueComplete()
        {
            HideDialoguePanel();
        }

        private void OnAffectionChanged(string characterId, int oldValue, int newValue)
        {
            UpdateAffectionDisplay(characterId);
        }

        #endregion

        #region UI显示控制

        /// <summary>
        /// 显示对话面板
        /// </summary>
        public void ShowDialoguePanel()
        {
            if (dialoguePanel == null) return;

            dialoguePanel.SetActive(true);

            if (useAnimations && panelAnimator != null)
            {
                panelAnimator.Play(showAnimation, 0, 0);
            }
        }

        /// <summary>
        /// 隐藏对话面板
        /// </summary>
        public void HideDialoguePanel()
        {
            if (dialoguePanel == null) return;

            // 隐藏选项
            HideOptions();

            if (useAnimations && panelAnimator != null)
            {
                panelAnimator.Play(hideAnimation, 0, 0);
            }
            else
            {
                dialoguePanel.SetActive(false);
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
        /// 清除对话文本
        /// </summary>
        public void ClearDialogueText()
        {
            if (dialogueText != null)
            {
                dialogueText.text = "";
            }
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

        #endregion

        #region 选项显示

        /// <summary>
        /// 显示选项
        /// </summary>
        private void ShowOptions(List<DialogueOption> options)
        {
            if (optionsPanel == null || optionsContainer == null)
            {
                Debug.LogWarning("选项面板或容器未设置");
                return;
            }

            // 清除之前的选项
            ClearOptions();

            // 显示选项面板
            optionsPanel.SetActive(true);

            // 创建选项按钮
            for (int i = 0; i < options.Count; i++)
            {
                CreateOptionButton(options[i], i);
            }

            // 显示继续提示
            ShowContinueIndicator();
        }

        /// <summary>
        /// 创建选项按钮
        /// </summary>
        private void CreateOptionButton(DialogueOption option, int index)
        {
            if (optionButtonPrefab == null)
            {
                Debug.LogError("选项按钮预制体未设置");
                return;
            }

            GameObject buttonObj = Instantiate(optionButtonPrefab, optionsContainer);
            _currentOptionButtons.Add(buttonObj);

            // 获取按钮组件
            Button button = buttonObj.GetComponent<Button>();
            if (button == null)
            {
                button = buttonObj.AddComponent<Button>();
            }

            // 设置按钮文本
            Text buttonText = buttonObj.GetComponentInChildren<Text>();
            if (buttonText == null)
            {
                buttonText = buttonObj.AddComponent<Text>();
            }
            buttonText.text = option.optionText;

            // 应用中文字体
            if (optionFont != null)
            {
                buttonText.font = optionFont;
            }

            // 设置按钮点击事件
            int optionIndex = index;
            button.onClick.AddListener(() => OnOptionSelected(optionIndex));

            // 设置按钮颜色
            ColorBlock colors = button.colors;
            colors.normalColor = optionNormalColor;
            colors.highlightedColor = optionHighlightColor;
            button.colors = colors;
        }

        /// <summary>
        /// 选项被选择
        /// </summary>
        private void OnOptionSelected(int optionIndex)
        {
            // 通知对话管理器
            DialogueManager.Instance?.SelectOption(optionIndex);

            // 隐藏选项
            HideOptions();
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
        /// 清除选项按钮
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

        #endregion

        #region 好感度显示

        /// <summary>
        /// 更新好感度显示
        /// </summary>
        private void UpdateAffectionDisplay(string characterId)
        {
            if (GameDataManager.Instance == null) return;

            var affection = GameDataManager.Instance.GetCharacterAffection(characterId);
            if (affection == null) return;

            // 更新文本
            if (affectionText != null)
            {
                affectionText.text = $"{affection.characterName}: {affection.currentAffection}/{affection.maxAffection}";
            }

            // 更新滑块
            if (affectionSlider != null)
            {
                affectionSlider.maxValue = affection.maxAffection;
                affectionSlider.value = affection.currentAffection;
            }

            // 更新填充颜色（根据好感度改变颜色）
            if (affectionFill != null)
            {
                affectionFill.color = GetAffectionColor(affection.GetAffectionPercentage());
            }
        }

        /// <summary>
        /// 根据好感度百分比获取颜色
        /// </summary>
        private Color GetAffectionColor(float percentage)
        {
            if (percentage < 0.3f)
            {
                return Color.red;
            }
            else if (percentage < 0.6f)
            {
                return Color.yellow;
            }
            else
            {
                return Color.green;
            }
        }

        /// <summary>
        /// 显示/隐藏好感度面板
        /// </summary>
        public void SetAffectionPanelVisible(bool visible)
        {
            if (affectionPanel != null)
            {
                affectionPanel.SetActive(visible);
            }
        }

        #endregion

        #region 角色头像

        /// <summary>
        /// 注册角色头像
        /// </summary>
        public void RegisterCharacterAvatar(string characterId, Sprite avatar)
        {
            if (!string.IsNullOrEmpty(characterId) && avatar != null)
            {
                _characterAvatars[characterId] = avatar;
            }
        }

        /// <summary>
        /// 获取角色头像
        /// </summary>
        public Sprite GetCharacterAvatar(string characterId)
        {
            if (_characterAvatars.TryGetValue(characterId, out Sprite avatar))
            {
                return avatar;
            }
            return null;
        }

        /// <summary>
        /// 清除所有角色头像
        /// </summary>
        public void ClearCharacterAvatars()
        {
            _characterAvatars.Clear();
        }

        #endregion

        #region 外观设置

        /// <summary>
        /// 设置说话者名称颜色
        /// </summary>
        public void SetSpeakerColor(Color color)
        {
            defaultSpeakerColor = color;
            if (speakerNameText != null)
            {
                speakerNameText.color = color;
            }
        }

        /// <summary>
        /// 设置选项颜色
        /// </summary>
        public void SetOptionColors(Color normalColor, Color highlightColor)
        {
            optionNormalColor = normalColor;
            optionHighlightColor = highlightColor;
        }

        #endregion

        #region 输入处理

        private void Update()
        {
            // 检查鼠标点击或空格键
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
            {
                HandleInput();
            }
        }

        /// <summary>
        /// 处理输入
        /// </summary>
        private void HandleInput()
        {
            if (DialogueManager.Instance == null) return;

            // 如果对话未激活，不处理
            if (!DialogueManager.Instance.IsDialogueActive()) return;

            // 如果正在打字，完成打字
            if (DialogueManager.Instance.IsTyping())
            {
                // 打字效果由对话管理器处理
                return;
            }

            // 如果有选项，不处理（通过点击选项按钮选择）
            if (DialogueManager.Instance.GetCurrentDialogue()?.HasOptions() == true)
            {
                return;
            }

            // 进入下一条对话
            DialogueManager.Instance.NextDialogue();
        }

        #endregion
    }
}