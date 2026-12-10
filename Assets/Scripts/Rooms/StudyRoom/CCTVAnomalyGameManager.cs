using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CCTVAnomalyGameManager : MonoBehaviour
{
    public enum ShiftPhase
    {
        BaselineObservation = 0,
        ActiveShift = 1,
        Victory = 2,
        Breach = 3
    }

    public enum AnomalyType
    {
        None = 0,
        ExtraObjectAppears = 1,
        ObjectDisappears = 2,
        ObjectMovedRotated = 3,
        ScaleDistortion = 4,
        MaterialColorShift = 5,
        LightingAnomaly = 6,
        AntiGravityLevitation = 7,
        GhostShadowIntruder = 8
    }

    [System.Serializable]
    public class SurveillanceRoomSlot
    {
        public string cameraLabel = "CAM 01: Main Gallery";
        public Camera roomCamera;
        public RenderTexture feedTexture;
        public Renderer monitorBezelRenderer;

        [Header("Curated Anomaly Targets (8 Categories)")]
        public GameObject extraAnomalyObject;
        public GameObject disappearTarget;
        public Transform moveRotateTarget;
        public Transform scaleTarget;
        public Renderer materialShiftTarget;
        public Light[] roomLights;
        public Transform levitationTarget;
        public GameObject ghostIntruderObject;

        [HideInInspector] public Vector3 origMovePos;
        [HideInInspector] public Quaternion origMoveRot;
        [HideInInspector] public Vector3 origScale;
        [HideInInspector] public Vector3 origLevPos;
        [HideInInspector] public Quaternion origLevRot;
        [HideInInspector] public Color[] origLightColors;
        [HideInInspector] public float[] origLightIntensities;
        [HideInInspector] public AnomalyType activeAnomaly;
    }

    public static CCTVAnomalyGameManager Instance { get; private set; }

    [Header("Surveillance Rooms (7 Cameras)")]
    [SerializeField] private SurveillanceRoomSlot[] rooms;

    [Header("Master Focus Screen & Console Buttons")]
    [SerializeField] private Renderer masterScreenRenderer;
    [SerializeField] private TMP_Text masterScreenLabelText;
    [SerializeField] private LivingRoomLabButton[] camSelectorButtons;
    [SerializeField] private LivingRoomLabButton startShiftConsoleButton;
    [SerializeField] private LivingRoomLabButton fullscreenConsoleButton;

    [Header("HUD & Overlays")]
    [SerializeField] private TMP_Text hudStatusText;
    [SerializeField] private TMP_Text feedbackBannerText;
    [SerializeField] private Button exitToStudyButton;
    [SerializeField] private CanvasGroup staticFlashOverlay;

    [Header("Locked Fullscreen CCTV Overlay")]
    [SerializeField] private GameObject fullscreenOverlayRoot;
    [SerializeField] private RawImage fullscreenFeedImage;
    [SerializeField] private TMP_Text fullscreenLabelText;
    [SerializeField] private Button fullscreenPrevButton;
    [SerializeField] private Button fullscreenNextButton;
    [SerializeField] private Button fullscreenReportButton;
    [SerializeField] private Button fullscreenExitButton;

    [Header("Victory End Screen Overlay")]
    [SerializeField] private GameObject victoryOverlayRoot;
    [SerializeField] private TMP_Text victoryStatsText;
    [SerializeField] private Button victoryReplayButton;
    [SerializeField] private Button victoryReturnButton;

    [Header("Gameplay Tuning")]
    [SerializeField] private int targetAnomaliesToWin = 5;
    [SerializeField] private int maxSimultaneousAnomalies = 4;
    [SerializeField] private float firstSpawnDelay = 3.0f;
    [SerializeField] private float spawnIntervalMin = 5.5f;
    [SerializeField] private float spawnIntervalMax = 7.5f;
    [SerializeField] private float falseAlarmCooldown = 2.5f;

    private ShiftPhase currentPhase = ShiftPhase.BaselineObservation;
    private int focusedCameraIndex = 0;
    private int anomaliesFixed = 0;
    private int falseAlarmCount = 0;
    private float shiftElapsedSeconds = 0f;
    private bool isFullscreen = false;
    private bool exitTriggered = false;

    private float nextSpawnTimer;
    private float cooldownTimer;
    private float staticFlashAlpha;
    private float animPhase;
    private string latestFeedback = "BASELINE OBSERVATION: Study all 7 rooms cleanly. Press [Space] / [Enter] or click START SHIFT when ready!";

    private PlayerController playerController;
    private MaterialPropertyBlock bezelBlock;
    private MaterialPropertyBlock shiftBlock;
    private Material masterScreenRuntimeMat;

    public ShiftPhase CurrentPhase => currentPhase;
    public int FocusedCameraIndex => focusedCameraIndex;
    public int RoomCount => rooms != null ? rooms.Length : 0;
    public string FocusedCameraName => (rooms != null && focusedCameraIndex < rooms.Length) ? rooms[focusedCameraIndex].cameraLabel : "CAM 01";
    public int AnomaliesFixed => anomaliesFixed;
    public int FalseAlarmCount => falseAlarmCount;
    public float ShiftElapsedSeconds => shiftElapsedSeconds;
    public int TargetAnomalies => targetAnomaliesToWin;
    public bool IsGameOver => currentPhase == ShiftPhase.Breach;
    public bool IsVictory => currentPhase == ShiftPhase.Victory;
    public bool IsBaselinePhase => currentPhase == ShiftPhase.BaselineObservation;
    public bool IsFullscreen => isFullscreen;
    public bool IsOnFalseAlarmCooldown => cooldownTimer > 0f;

    public int ActiveAnomalyCount
    {
        get
        {
            if (rooms == null) return 0;
            int c = 0;
            for (int i = 0; i < rooms.Length; i++)
                if (rooms[i] != null && rooms[i].activeAnomaly != AnomalyType.None) c++;
            return c;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        bezelBlock = new MaterialPropertyBlock();
        shiftBlock = new MaterialPropertyBlock();
        playerController = Object.FindAnyObjectByType<PlayerController>();

        if (masterScreenRenderer != null && masterScreenRenderer.sharedMaterial != null)
        {
            masterScreenRuntimeMat = new Material(masterScreenRenderer.sharedMaterial);
            masterScreenRenderer.sharedMaterial = masterScreenRuntimeMat;
        }

        CacheRoomBaselines();
    }

    private void OnEnable()
    {
        if (exitToStudyButton != null) exitToStudyButton.onClick.AddListener(ExitToStudyRoom);
        if (startShiftConsoleButton != null) startShiftConsoleButton.OnPressed += StartActiveShift;
        if (fullscreenConsoleButton != null) fullscreenConsoleButton.OnPressed += EnterFullscreenMode;
        if (fullscreenPrevButton != null) fullscreenPrevButton.onClick.AddListener(PreviousCamera);
        if (fullscreenNextButton != null) fullscreenNextButton.onClick.AddListener(NextCamera);
        if (fullscreenReportButton != null) fullscreenReportButton.onClick.AddListener(ReportFocusedCamera);
        if (fullscreenExitButton != null) fullscreenExitButton.onClick.AddListener(ExitFullscreenMode);
        if (victoryReplayButton != null) victoryReplayButton.onClick.AddListener(RestartDuty);
        if (victoryReturnButton != null) victoryReturnButton.onClick.AddListener(ExitToStudyRoom);

        if (camSelectorButtons != null)
        {
            for (int i = 0; i < camSelectorButtons.Length; i++)
            {
                int idx = i;
                if (camSelectorButtons[i] != null)
                {
                    camSelectorButtons[i].OnPressed += () => FocusCamera(idx);
                }
            }
        }
    }

    private void OnDisable()
    {
        if (exitToStudyButton != null) exitToStudyButton.onClick.RemoveListener(ExitToStudyRoom);
        if (startShiftConsoleButton != null) startShiftConsoleButton.OnPressed -= StartActiveShift;
        if (fullscreenConsoleButton != null) fullscreenConsoleButton.OnPressed -= EnterFullscreenMode;
        if (fullscreenPrevButton != null) fullscreenPrevButton.onClick.RemoveListener(PreviousCamera);
        if (fullscreenNextButton != null) fullscreenNextButton.onClick.RemoveListener(NextCamera);
        if (fullscreenReportButton != null) fullscreenReportButton.onClick.RemoveListener(ReportFocusedCamera);
        if (fullscreenExitButton != null) fullscreenExitButton.onClick.RemoveListener(ExitFullscreenMode);
        if (victoryReplayButton != null) victoryReplayButton.onClick.RemoveListener(RestartDuty);
        if (victoryReturnButton != null) victoryReturnButton.onClick.RemoveListener(ExitToStudyRoom);
    }

    private void Start()
    {
        if (playerController == null) playerController = Object.FindAnyObjectByType<PlayerController>();

        if (ExhibitionUIManager.Instance != null)
        {
            ExhibitionUIManager.Instance.SetActiveRoom(
                "CCTV Anomaly Observation Duty",
                "Multi-Camera RenderTextures & Real-Time Observation",
                "<b>Phase 1 — Baseline Observation</b>\n" +
                "Inspect all 7 brightly lit surveillance rooms with zero pressure. Press <b>[Space]</b> or <b>[Enter]</b> (or click START SHIFT) when you are ready.\n\n" +
                "<b>Locked Fullscreen CCTV Mode ([F])</b>\n" +
                "• <b>[A/D] or [Left/Right Arrow] or [1-7]:</b> Switch Camera\n" +
                "• <b>[LMB] or [E]:</b> Report Anomaly on viewed camera\n" +
                "• <b>[Esc] or [RMB]:</b> Exit Fullscreen back to Control Room\n\n" +
                "<b>Control Room Mode</b>\n" +
                "• <b>[Esc] or [X]:</b> Exit back to StudyRoom"
            );
        }

        RestartDuty();
    }

    private void Update()
    {
        if (exitTriggered) return;

        if (staticFlashAlpha > 0f)
        {
            staticFlashAlpha = Mathf.MoveTowards(staticFlashAlpha, 0f, Time.deltaTime * 2.8f);
            if (staticFlashOverlay != null) staticFlashOverlay.alpha = staticFlashAlpha;
        }

        if (cooldownTimer > 0f)
        {
            cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
            if (cooldownTimer <= 0f) RefreshHUD();
        }

        UpdateDynamicAnomalyAnimations();
        HandleInput();

        if (currentPhase == ShiftPhase.ActiveShift)
        {
            shiftElapsedSeconds += Time.deltaTime;
            nextSpawnTimer -= Time.deltaTime;
            if (nextSpawnTimer <= 0f)
            {
                SpawnRandomAnomaly();
                nextSpawnTimer = Random.Range(spawnIntervalMin, spawnIntervalMax);
            }
        }
    }

    private void HandleInput()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (kb == null) return;

        bool modalOpen = ExhibitionUIManager.Instance != null && ExhibitionUIManager.Instance.IsAnyPanelOpen;

        // 1. Victory End Screen hotkeys
        if (currentPhase == ShiftPhase.Victory)
        {
            if (kb.rKey.wasPressedThisFrame) RestartDuty();
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) ExitToStudyRoom();
            else if (kb.xKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) ExitToStudyRoom();
            return;
        }

        // 2. Locked Fullscreen CCTV Mode input (Esc/RMB exits Fullscreen ONLY, never leaves scene)
        if (isFullscreen)
        {
            if (kb.escapeKey.wasPressedThisFrame || (mouse != null && mouse.rightButton.wasPressedThisFrame))
            {
                ExitFullscreenMode();
                return;
            }

            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) PreviousCamera();
            else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) NextCamera();
            HandleDigitHotkeys(kb);

            if (currentPhase == ShiftPhase.BaselineObservation &&
                (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                StartActiveShift();
                return;
            }

            if (currentPhase == ShiftPhase.Breach && kb.rKey.wasPressedThisFrame)
            {
                RestartDuty();
                return;
            }

            bool clickedLmbOnFeed = mouse != null && mouse.leftButton.wasPressedThisFrame &&
                                    (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
            if (kb.eKey.wasPressedThisFrame || clickedLmbOnFeed)
            {
                ReportFocusedCamera();
            }
            return;
        }

        // 3. Control Room Mode input
        if (kb.xKey.wasPressedThisFrame || (!modalOpen && kb.escapeKey.wasPressedThisFrame))
        {
            ExitToStudyRoom();
            return;
        }

        if (modalOpen) return;

        if (currentPhase == ShiftPhase.BaselineObservation &&
            (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
        {
            StartActiveShift();
            return;
        }

        if (currentPhase == ShiftPhase.Breach && kb.rKey.wasPressedThisFrame)
        {
            RestartDuty();
            return;
        }

        HandleDigitHotkeys(kb);

        if (kb.fKey.wasPressedThisFrame)
        {
            EnterFullscreenMode();
        }
    }

    private void HandleDigitHotkeys(Keyboard kb)
    {
        if (kb.digit1Key.wasPressedThisFrame) FocusCamera(0);
        else if (kb.digit2Key.wasPressedThisFrame) FocusCamera(1);
        else if (kb.digit3Key.wasPressedThisFrame) FocusCamera(2);
        else if (kb.digit4Key.wasPressedThisFrame) FocusCamera(3);
        else if (kb.digit5Key.wasPressedThisFrame) FocusCamera(4);
        else if (kb.digit6Key.wasPressedThisFrame) FocusCamera(5);
        else if (kb.digit7Key.wasPressedThisFrame) FocusCamera(6);
    }

    public void RestartDuty()
    {
        currentPhase = ShiftPhase.BaselineObservation;
        anomaliesFixed = 0;
        falseAlarmCount = 0;
        shiftElapsedSeconds = 0f;
        cooldownTimer = 0f;
        nextSpawnTimer = firstSpawnDelay;
        latestFeedback = "<color=#38BDF8><b>BASELINE OBSERVATION:</b></color> Memorize all 7 rooms cleanly. Press <b>[Space] / [Enter]</b> or click <b>START SHIFT</b> when ready!";

        if (rooms != null)
        {
            for (int i = 0; i < rooms.Length; i++) RestoreRoomToNormal(i);
        }

        if (victoryOverlayRoot != null) victoryOverlayRoot.SetActive(false);
        ExitFullscreenMode();
        FocusCamera(0);
        RefreshHUD();
    }

    public void StartActiveShift()
    {
        if (currentPhase != ShiftPhase.BaselineObservation) return;

        currentPhase = ShiftPhase.ActiveShift;
        shiftElapsedSeconds = 0f;
        nextSpawnTimer = firstSpawnDelay;
        latestFeedback = "<color=#FBBF24><b>ACTIVE SHIFT BEGUN!</b></color> Watch all 7 feeds — press <b>[E]</b> (or <b>[LMB]</b> in Fullscreen) to report anomalies!";
        TriggerStaticFlash(0.28f);
        RefreshHUD();
    }

    public void EnterFullscreenMode()
    {
        if (currentPhase == ShiftPhase.Victory || isFullscreen) return;
        isFullscreen = true;
        if (fullscreenOverlayRoot != null) fullscreenOverlayRoot.SetActive(true);
        if (playerController != null) playerController.SetMovementEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        FocusCamera(focusedCameraIndex);
    }

    public void ExitFullscreenMode()
    {
        isFullscreen = false;
        if (fullscreenOverlayRoot != null) fullscreenOverlayRoot.SetActive(false);
        if (currentPhase != ShiftPhase.Victory && playerController != null)
        {
            playerController.SetMovementEnabled(true);
        }
        RefreshHUD();
    }

    public void PreviousCamera()
    {
        if (rooms == null || rooms.Length == 0) return;
        FocusCamera((focusedCameraIndex - 1 + rooms.Length) % rooms.Length);
    }

    public void NextCamera()
    {
        if (rooms == null || rooms.Length == 0) return;
        FocusCamera((focusedCameraIndex + 1) % rooms.Length);
    }

    public void FocusCamera(int camIndex)
    {
        if (rooms == null || rooms.Length == 0) return;
        focusedCameraIndex = Mathf.Clamp(camIndex, 0, rooms.Length - 1);

        var slot = rooms[focusedCameraIndex];
        if (masterScreenRuntimeMat != null && slot.feedTexture != null)
        {
            masterScreenRuntimeMat.SetTexture("_BaseMap", slot.feedTexture);
        }
        if (masterScreenLabelText != null)
        {
            masterScreenLabelText.text = $"<b>MASTER FOCUS — {slot.cameraLabel}</b>\n<size=76%>[E] Report Anomaly  |  [1-7] Switch  |  [F] Locked Fullscreen</size>";
        }
        if (fullscreenFeedImage != null && slot.feedTexture != null)
        {
            fullscreenFeedImage.texture = slot.feedTexture;
        }
        if (fullscreenLabelText != null)
        {
            string phaseHint = currentPhase == ShiftPhase.BaselineObservation
                ? "<color=#38BDF8>BASELINE OBSERVATION ([Space] Start Shift)</color>"
                : $"<color=#FBBF24>Fixed: {anomaliesFixed}/{targetAnomaliesToWin}  |  Threats: {ActiveAnomalyCount}/{maxSimultaneousAnomalies}</color>";
            fullscreenLabelText.text =
                $"<b>FULLSCREEN CCTV — {slot.cameraLabel}</b>  •  {phaseHint}\n" +
                "<size=76%>[A/D] or [Arrows] Cycle Cam  |  [LMB / E] Report Anomaly  |  [Esc / RMB] Exit Fullscreen</size>";
        }

        UpdateMonitorBezels();
        RefreshHUD();
    }

    public bool SpawnRandomAnomaly(int forcedRoomIdx = -1, AnomalyType forcedType = AnomalyType.None)
    {
        if (rooms == null || rooms.Length == 0 || currentPhase != ShiftPhase.ActiveShift) return false;

        List<int> cleanRooms = new List<int>();
        for (int i = 0; i < rooms.Length; i++)
        {
            if (rooms[i] != null && rooms[i].activeAnomaly == AnomalyType.None) cleanRooms.Add(i);
        }
        if (cleanRooms.Count == 0) return false;

        int roomIdx = (forcedRoomIdx >= 0 && forcedRoomIdx < rooms.Length && rooms[forcedRoomIdx].activeAnomaly == AnomalyType.None)
            ? forcedRoomIdx
            : cleanRooms[Random.Range(0, cleanRooms.Count)];

        AnomalyType chosenType = forcedType != AnomalyType.None
            ? forcedType
            : (AnomalyType)Random.Range(1, 9); // 1..8 inclusive (all 8 anomaly categories!)

        ApplyAnomalyToRoom(roomIdx, chosenType);
        TriggerStaticFlash(0.38f);

        if (ActiveAnomalyCount >= maxSimultaneousAnomalies)
        {
            currentPhase = ShiftPhase.Breach;
            latestFeedback = $"<color=#F87171><b>BREACH! {ActiveAnomalyCount} active anomalies overwhelmed security. Press [R] to Try Again!</b></color>";
        }

        RefreshHUD();
        return true;
    }

    public void ReportFocusedCamera()
    {
        ReportAnomalyOnCamera(focusedCameraIndex);
    }

    public bool ReportAnomalyOnCamera(int camIndex)
    {
        if (rooms == null || camIndex < 0 || camIndex >= rooms.Length) return false;

        if (currentPhase == ShiftPhase.BaselineObservation)
        {
            latestFeedback = "<color=#38BDF8>Still in BASELINE OBSERVATION (no anomalies active). Press [Space] or click START SHIFT to begin!</color>";
            RefreshHUD();
            return false;
        }

        if (currentPhase != ShiftPhase.ActiveShift) return false;

        if (cooldownTimer > 0f)
        {
            latestFeedback = $"<color=#FBBF24>False Alarm Cooldown ({cooldownTimer:F1}s)...</color>";
            RefreshHUD();
            return false;
        }

        var slot = rooms[camIndex];
        if (slot.activeAnomaly != AnomalyType.None)
        {
            AnomalyType fixedType = slot.activeAnomaly;
            RestoreRoomToNormal(camIndex);
            anomaliesFixed++;
            TriggerStaticFlash(0.50f);

            bool won = anomaliesFixed >= targetAnomaliesToWin;
            SceneTransitionManager.RecordCctvProgress(anomaliesFixed, targetAnomaliesToWin, won);

            if (won)
            {
                EnterVictoryPhase();
            }
            else
            {
                latestFeedback = $"<color=#34D399><b>CONFIRMED!</b> Fixed {FormatAnomalyName(fixedType)} on {slot.cameraLabel} ({anomaliesFixed}/{targetAnomaliesToWin})</color>";
                RefreshHUD();
            }
            return true;
        }
        else
        {
            falseAlarmCount++;
            cooldownTimer = falseAlarmCooldown;
            latestFeedback = $"<color=#F87171><b>False Alarm — Cooldown ({falseAlarmCooldown:F1}s)</b> (No anomaly on {slot.cameraLabel})</color>";
            RefreshHUD();
            return false;
        }
    }

    private void EnterVictoryPhase()
    {
        currentPhase = ShiftPhase.Victory;
        for (int i = 0; i < rooms.Length; i++) RestoreRoomToNormal(i);

        isFullscreen = false;
        if (fullscreenOverlayRoot != null) fullscreenOverlayRoot.SetActive(false);

        if (playerController != null) playerController.SetMovementEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        int mins = Mathf.FloorToInt(shiftElapsedSeconds / 60f);
        int secs = Mathf.FloorToInt(shiftElapsedSeconds % 60f);

        if (victoryStatsText != null)
        {
            victoryStatsText.text =
                $"Anomalies Neutralized: <color=#34D399><b>{anomaliesFixed} / {targetAnomaliesToWin}</b></color>\n" +
                $"Shift Duration: <b>{mins:00}:{secs:00}</b>\n" +
                $"False Alarms: <b>{falseAlarmCount}</b>\n\n" +
                "<size=82%>Progress saved to StudyRoom CCTV Terminal (SOLVED).</size>";
        }

        if (victoryOverlayRoot != null) victoryOverlayRoot.SetActive(true);
        latestFeedback = "<color=#34D399><b>SHIFT COMPLETE! 5 / 5 Anomalies Fixed!</b></color>";
        RefreshHUD();
    }

    public AnomalyType GetRoomAnomaly(int camIndex)
    {
        if (rooms == null || camIndex < 0 || camIndex >= rooms.Length) return AnomalyType.None;
        return rooms[camIndex].activeAnomaly;
    }

    public void ExitToStudyRoom()
    {
        if (exitTriggered) return;
        exitTriggered = true;
        isFullscreen = false;
        if (fullscreenOverlayRoot != null) fullscreenOverlayRoot.SetActive(false);
        if (victoryOverlayRoot != null) victoryOverlayRoot.SetActive(false);

        SceneTransitionManager.RecordCctvProgress(anomaliesFixed, targetAnomaliesToWin, currentPhase == ShiftPhase.Victory);
        SceneTransitionManager.LoadSceneWithLoading("SampleScene", returnToStudyRoom: true);
    }

    private void CacheRoomBaselines()
    {
        if (rooms == null) return;
        for (int i = 0; i < rooms.Length; i++)
        {
            var r = rooms[i];
            if (r == null) continue;
            if (r.moveRotateTarget != null) { r.origMovePos = r.moveRotateTarget.localPosition; r.origMoveRot = r.moveRotateTarget.localRotation; }
            if (r.scaleTarget != null) r.origScale = r.scaleTarget.localScale;
            if (r.levitationTarget != null) { r.origLevPos = r.levitationTarget.localPosition; r.origLevRot = r.levitationTarget.localRotation; }
            if (r.roomLights != null && r.roomLights.Length > 0)
            {
                r.origLightColors = new Color[r.roomLights.Length];
                r.origLightIntensities = new float[r.roomLights.Length];
                for (int l = 0; l < r.roomLights.Length; l++)
                {
                    if (r.roomLights[l] != null)
                    {
                        r.origLightColors[l] = r.roomLights[l].color;
                        r.origLightIntensities[l] = r.roomLights[l].intensity;
                    }
                }
            }
        }
    }

    private void ApplyAnomalyToRoom(int idx, AnomalyType type)
    {
        var r = rooms[idx];
        r.activeAnomaly = type;

        switch (type)
        {
            case AnomalyType.ExtraObjectAppears:
                if (r.extraAnomalyObject != null) r.extraAnomalyObject.SetActive(true);
                break;

            case AnomalyType.ObjectDisappears:
                if (r.disappearTarget != null) r.disappearTarget.SetActive(false);
                break;

            case AnomalyType.ObjectMovedRotated:
                if (r.moveRotateTarget != null)
                {
                    r.moveRotateTarget.localPosition = r.origMovePos + new Vector3(1.1f, 0.35f, -0.55f);
                    r.moveRotateTarget.localRotation = r.origMoveRot * Quaternion.Euler(0f, 45f, 180f);
                }
                break;

            case AnomalyType.ScaleDistortion:
                if (r.scaleTarget != null) r.scaleTarget.localScale = r.origScale * 2.2f;
                break;

            case AnomalyType.MaterialColorShift:
                if (r.materialShiftTarget != null && shiftBlock != null)
                {
                    Color neon = new Color(0.98f, 0.12f, 0.24f, 1f);
                    r.materialShiftTarget.GetPropertyBlock(shiftBlock);
                    shiftBlock.SetColor("_BaseColor", neon);
                    shiftBlock.SetColor("_EmissionColor", neon * 2.4f);
                    r.materialShiftTarget.SetPropertyBlock(shiftBlock);
                }
                break;

            case AnomalyType.LightingAnomaly:
                if (r.roomLights != null)
                {
                    for (int l = 0; l < r.roomLights.Length; l++)
                    {
                        if (r.roomLights[l] != null)
                        {
                            r.roomLights[l].color = new Color(1.0f, 0.08f, 0.10f);
                            r.roomLights[l].intensity = r.origLightIntensities[l] * 1.45f;
                        }
                    }
                }
                break;

            case AnomalyType.AntiGravityLevitation:
                if (r.levitationTarget != null)
                {
                    r.levitationTarget.localPosition = r.origLevPos + new Vector3(0f, 1.35f, 0f);
                }
                break;

            case AnomalyType.GhostShadowIntruder:
                if (r.ghostIntruderObject != null) r.ghostIntruderObject.SetActive(true);
                break;
        }
    }

    private void RestoreRoomToNormal(int idx)
    {
        var r = rooms[idx];
        if (r == null) return;
        r.activeAnomaly = AnomalyType.None;

        if (r.extraAnomalyObject != null) r.extraAnomalyObject.SetActive(false);
        if (r.ghostIntruderObject != null) r.ghostIntruderObject.SetActive(false);
        if (r.disappearTarget != null) r.disappearTarget.SetActive(true);
        if (r.moveRotateTarget != null) { r.moveRotateTarget.localPosition = r.origMovePos; r.moveRotateTarget.localRotation = r.origMoveRot; }
        if (r.scaleTarget != null) r.scaleTarget.localScale = r.origScale;
        if (r.levitationTarget != null) { r.levitationTarget.localPosition = r.origLevPos; r.levitationTarget.localRotation = r.origLevRot; }
        if (r.materialShiftTarget != null) r.materialShiftTarget.SetPropertyBlock(null);
        if (r.roomLights != null && r.origLightColors != null)
        {
            for (int l = 0; l < r.roomLights.Length; l++)
            {
                if (r.roomLights[l] != null)
                {
                    r.roomLights[l].color = r.origLightColors[l];
                    r.roomLights[l].intensity = r.origLightIntensities[l];
                }
            }
        }
    }

    private void UpdateDynamicAnomalyAnimations()
    {
        if (rooms == null) return;
        animPhase += Time.deltaTime;
        for (int i = 0; i < rooms.Length; i++)
        {
            var r = rooms[i];
            if (r == null) continue;

            if (r.activeAnomaly == AnomalyType.LightingAnomaly && r.roomLights != null)
            {
                float pulse = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(animPhase * 11f + i));
                for (int l = 0; l < r.roomLights.Length; l++)
                {
                    if (r.roomLights[l] != null && r.origLightIntensities != null && l < r.origLightIntensities.Length)
                        r.roomLights[l].intensity = r.origLightIntensities[l] * (0.3f + pulse * 1.35f);
                }
            }
            else if (r.activeAnomaly == AnomalyType.AntiGravityLevitation && r.levitationTarget != null)
            {
                float bob = Mathf.Sin(animPhase * 2.4f + i) * 0.22f;
                r.levitationTarget.localPosition = r.origLevPos + new Vector3(0f, 1.35f + bob, 0f);
                r.levitationTarget.Rotate(new Vector3(18f, 48f, 12f) * Time.deltaTime, Space.Self);
            }
        }
    }

    private void UpdateMonitorBezels()
    {
        if (rooms == null || bezelBlock == null) return;
        for (int i = 0; i < rooms.Length; i++)
        {
            var rend = rooms[i]?.monitorBezelRenderer;
            if (rend == null) continue;
            bool selected = i == focusedCameraIndex;
            Color c = selected ? new Color(0.16f, 0.86f, 0.98f) : new Color(0.18f, 0.21f, 0.27f);
            rend.GetPropertyBlock(bezelBlock);
            bezelBlock.SetColor("_BaseColor", c);
            bezelBlock.SetColor("_EmissionColor", selected ? c * 1.3f : Color.black);
            rend.SetPropertyBlock(bezelBlock);
        }

        if (camSelectorButtons != null)
        {
            for (int i = 0; i < camSelectorButtons.Length && i < rooms.Length; i++)
            {
                if (camSelectorButtons[i] == null) continue;
                bool sel = i == focusedCameraIndex;
                camSelectorButtons[i].SetVisualState(
                    $"<b>CAM 0{i + 1}</b>",
                    $"[E] Focus {rooms[i].cameraLabel} on Master Screen",
                    sel ? new Color(0.14f, 0.82f, 0.96f) : new Color(0.26f, 0.34f, 0.46f)
                );
            }
        }

        if (startShiftConsoleButton != null)
        {
            bool baseline = currentPhase == ShiftPhase.BaselineObservation;
            startShiftConsoleButton.SetVisualState(
                baseline ? "<b>START SHIFT</b>" : "<b>SHIFT ACTIVE</b>",
                baseline ? "[E] Begin Active Anomaly Shift (Spawns Anomalies)" : "Active Anomaly Shift in progress",
                baseline ? new Color(0.16f, 0.84f, 0.48f) : new Color(0.28f, 0.36f, 0.44f)
            );
        }

        if (fullscreenConsoleButton != null)
        {
            fullscreenConsoleButton.SetVisualState(
                "<b>FULLSCREEN [F]</b>",
                "[E] Enter Locked Fullscreen CCTV Mode ([Esc/RMB] to Exit)",
                new Color(0.88f, 0.56f, 0.14f)
            );
        }
    }

    private void TriggerStaticFlash(float intensity)
    {
        staticFlashAlpha = Mathf.Clamp01(intensity);
        if (staticFlashOverlay != null) staticFlashOverlay.alpha = staticFlashAlpha;
    }

    private void RefreshHUD()
    {
        if (hudStatusText != null)
        {
            if (currentPhase == ShiftPhase.BaselineObservation)
            {
                hudStatusText.text =
                    "<color=#38BDF8><b>PHASE: BASELINE OBSERVATION</b></color>\n" +
                    "<size=82%>Memorize all 7 rooms (0 anomalies spawning)</size>\n" +
                    "<size=78%><color=#34D399><b>[Space] / [Enter] Start Shift</b></color>  |  [F] Fullscreen  |  [Esc/X] Exit</size>";
            }
            else
            {
                string progColor = currentPhase == ShiftPhase.Victory ? "#34D399" : (currentPhase == ShiftPhase.Breach ? "#F87171" : "#FBBF24");
                string activeWarn = ActiveAnomalyCount >= maxSimultaneousAnomalies - 1 ? "#F87171" : "#94A3B8";
                hudStatusText.text =
                    $"<color={progColor}><b>Anomalies Fixed: {anomaliesFixed} / {targetAnomaliesToWin}</b></color>\n" +
                    $"<size=84%>Active Threats: <color={activeWarn}><b>{ActiveAnomalyCount} / {maxSimultaneousAnomalies}</b></color>  |  Focus: <b>CAM 0{focusedCameraIndex + 1}</b></size>\n" +
                    "<size=76%>[1-7] Switch  |  [F] Fullscreen  |  [E] Report  |  [Esc/X] Exit</size>";
            }
        }

        if (feedbackBannerText != null) feedbackBannerText.text = latestFeedback;

        if (isFullscreen && fullscreenLabelText != null && rooms != null && focusedCameraIndex < rooms.Length)
        {
            var slot = rooms[focusedCameraIndex];
            string phaseHint = currentPhase == ShiftPhase.BaselineObservation
                ? "<color=#38BDF8>BASELINE OBSERVATION ([Space] Start Shift)</color>"
                : $"<color=#FBBF24>Fixed: {anomaliesFixed}/{targetAnomaliesToWin}  |  Threats: {ActiveAnomalyCount}/{maxSimultaneousAnomalies}</color>";
            fullscreenLabelText.text =
                $"<b>FULLSCREEN CCTV — {slot.cameraLabel}</b>  •  {phaseHint}\n" +
                "<size=76%>[A/D] or [Arrows] Cycle Cam  |  [LMB / E] Report Anomaly  |  [Esc / RMB] Exit Fullscreen</size>";
        }
    }

    private static string FormatAnomalyName(AnomalyType t)
    {
        return t switch
        {
            AnomalyType.ExtraObjectAppears => "Extra Object Intrusion",
            AnomalyType.ObjectDisappears => "Missing Artifact",
            AnomalyType.ObjectMovedRotated => "Spatial Shift / Inversion",
            AnomalyType.ScaleDistortion => "Scale Distortion (2.2x)",
            AnomalyType.MaterialColorShift => "Material / Color Corruption",
            AnomalyType.LightingAnomaly => "Lighting Anomaly",
            AnomalyType.AntiGravityLevitation => "Anti-Gravity Levitation",
            AnomalyType.GhostShadowIntruder => "Ghost Shadow Intruder",
            _ => "Anomaly"
        };
    }
}
