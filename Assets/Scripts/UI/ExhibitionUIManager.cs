using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class ExhibitionUIManager : MonoBehaviour
{
    public static ExhibitionUIManager Instance { get; private set; }

    [Header("Player References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerInteraction playerInteraction;

    [Header("HUD Elements")]
    [SerializeField] private GameObject crosshairObject;
    [SerializeField] private GameObject interactionPromptRoot;
    [SerializeField] private TMP_Text interactionPromptText;
    [SerializeField] private TMP_Text currentRoomBadgeText;
    [SerializeField] private TMP_Text cornerHintText;

    [Header("Lecture Notes Panel (Tab)")]
    [SerializeField] private GameObject lectureNotesPanel;
    [SerializeField] private TMP_Text lectureRoomNameText;
    [SerializeField] private TMP_Text lectureTopicTitleText;
    [SerializeField] private TMP_Text lectureNotesBodyText;
    [SerializeField] private UnityEngine.UI.Button closeLectureButton;

    [Header("Controls Help Panel (H)")]
    [SerializeField] private GameObject controlsHelpPanel;
    [SerializeField] private TMP_Text controlsHelpBodyText;
    [SerializeField] private UnityEngine.UI.Button closeControlsButton;

    private string activeRoomName = "Living Room";
    private string activeTopicTitle = "Lighting, Materials & Shading";
    private string activeLectureNotes = "Walk into any room to inspect its Computer Graphics concepts.";
    private string cachedPromptText = string.Empty;

    private bool isLectureNotesOpen;
    private bool isControlsHelpOpen;

    public bool IsAnyPanelOpen => isLectureNotesOpen || isControlsHelpOpen;
    public string ActiveRoomName => activeRoomName;
    public string ActiveTopicTitle => activeTopicTitle;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (playerController == null)
        {
            playerController = Object.FindAnyObjectByType<PlayerController>();
        }

        if (playerInteraction == null)
        {
            playerInteraction = Object.FindAnyObjectByType<PlayerInteraction>();
        }
    }

    private void OnEnable()
    {
        if (playerInteraction != null)
        {
            playerInteraction.OnPromptChanged += HandlePromptChanged;
        }

        if (closeLectureButton != null)
        {
            closeLectureButton.onClick.AddListener(CloseAllPanels);
        }

        if (closeControlsButton != null)
        {
            closeControlsButton.onClick.AddListener(CloseAllPanels);
        }
    }

    private void OnDisable()
    {
        if (playerInteraction != null)
        {
            playerInteraction.OnPromptChanged -= HandlePromptChanged;
        }

        if (closeLectureButton != null)
        {
            closeLectureButton.onClick.RemoveListener(CloseAllPanels);
        }

        if (closeControlsButton != null)
        {
            closeControlsButton.onClick.RemoveListener(CloseAllPanels);
        }
    }

    private void Start()
    {
        if (cornerHintText != null)
        {
            cornerHintText.text = "[Tab] Lecture Notes  |  [H] Controls Help";
        }

        if (controlsHelpBodyText != null && string.IsNullOrWhiteSpace(controlsHelpBodyText.text))
        {
            controlsHelpBodyText.text = GetDefaultControlsText();
        }

        RefreshRoomDisplay();
        SetPanelsState(false, false);

        if (playerInteraction != null)
        {
            HandlePromptChanged(playerInteraction.CurrentPromptText);
        }
        else
        {
            HandlePromptChanged(string.Empty);
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.tabKey.wasPressedThisFrame)
        {
            ToggleLectureNotes();
        }
        else if (keyboard.hKey.wasPressedThisFrame)
        {
            ToggleControlsHelp();
        }
        else if (IsAnyPanelOpen && keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseAllPanels();
        }
    }

    public void SetActiveRoom(string roomName, string cgTopicTitle, string lectureNotes)
    {
        activeRoomName = string.IsNullOrWhiteSpace(roomName) ? "Exhibition Room" : roomName;
        activeTopicTitle = string.IsNullOrWhiteSpace(cgTopicTitle) ? "Computer Graphics" : cgTopicTitle;
        activeLectureNotes = lectureNotes ?? string.Empty;

        RefreshRoomDisplay();
    }

    public void ToggleLectureNotes()
    {
        bool openNext = !isLectureNotesOpen;
        SetPanelsState(openNext, false);
    }

    public void ToggleControlsHelp()
    {
        bool openNext = !isControlsHelpOpen;
        SetPanelsState(false, openNext);
    }

    public void CloseAllPanels()
    {
        SetPanelsState(false, false);
    }

    private void SetPanelsState(bool lectureOpen, bool controlsOpen)
    {
        isLectureNotesOpen = lectureOpen;
        isControlsHelpOpen = controlsOpen;

        if (lectureNotesPanel != null)
        {
            lectureNotesPanel.SetActive(isLectureNotesOpen);
        }

        if (controlsHelpPanel != null)
        {
            controlsHelpPanel.SetActive(isControlsHelpOpen);
        }

        bool modalOpen = IsAnyPanelOpen;

        if (playerController != null)
        {
            playerController.SetMovementEnabled(!modalOpen);
        }

        Cursor.lockState = modalOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = modalOpen;

        if (crosshairObject != null)
        {
            crosshairObject.SetActive(!modalOpen);
        }

        UpdatePromptVisibility();
    }

    private void HandlePromptChanged(string promptText)
    {
        cachedPromptText = promptText ?? string.Empty;
        if (interactionPromptText != null)
        {
            interactionPromptText.text = cachedPromptText;
        }
        UpdatePromptVisibility();
    }

    private void UpdatePromptVisibility()
    {
        if (interactionPromptRoot != null)
        {
            bool showPrompt = !IsAnyPanelOpen && !string.IsNullOrEmpty(cachedPromptText);
            interactionPromptRoot.SetActive(showPrompt);
        }
    }

    private void RefreshRoomDisplay()
    {
        if (currentRoomBadgeText != null)
        {
            currentRoomBadgeText.text = $"{activeRoomName.ToUpperInvariant()}  •  {activeTopicTitle}";
        }

        if (lectureRoomNameText != null)
        {
            lectureRoomNameText.text = activeRoomName.ToUpperInvariant();
        }

        if (lectureTopicTitleText != null)
        {
            lectureTopicTitleText.text = activeTopicTitle;
        }

        if (lectureNotesBodyText != null)
        {
            lectureNotesBodyText.text = activeLectureNotes;
        }
    }

    public static string GetDefaultControlsText()
    {
        return
            "<b>MOVEMENT & NAVIGATION</b>\n" +
            "<color=#F59E0B>WASD</color>  —  Move\n" +
            "<color=#F59E0B>Left Shift</color>  —  Sprint\n" +
            "<color=#F59E0B>Space</color>  —  Jump\n" +
            "<color=#F59E0B>F1 – F5</color>  —  Quick Room Teleport\n\n" +
            "<b>INTERACTION & HAND ITEMS</b>\n" +
            "<color=#F59E0B>E</color>  —  Interact / Pick Up\n" +
            "<color=#F59E0B>Left Click</color>  —  Use Held Item\n" +
            "<color=#F59E0B>G</color>  —  Drop Held Item\n\n" +
            "<b>EXHIBITION OVERLAYS & TOOLS</b>\n" +
            "<color=#F59E0B>Tab</color>  —  Toggle Lecture Notes\n" +
            "<color=#F59E0B>H</color>  —  Toggle Controls Help\n" +
            "<color=#F59E0B>F12</color>  —  Profiler";
    }
}
