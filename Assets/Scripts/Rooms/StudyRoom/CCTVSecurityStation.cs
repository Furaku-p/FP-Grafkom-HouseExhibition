using TMPro;
using UnityEngine;

/// <summary>
/// North-Wall StudyRoom Multi-Camera CCTV &amp; Picture-in-Picture (<see cref="Camera.rect"/>) console.
/// Throttles 4 off-screen <see cref="RenderTexture"/> feeds to 30 Hz via manual <see cref="Camera.Render"/>,
/// supports Pan-Tilt-Zoom (PTZ) controls, physical Power ON/OFF standby switching, and launches the
/// standalone 7-room <c>CCTVAnomalyScene</c> minigame.
/// </summary>
public class CCTVSecurityStation : ExhibitionStationBase
{
    [System.Serializable]
    public class CameraFeedSlot
    {
        public string feedName = "CAM 01";
        public Camera feedCamera;
        public Renderer monitorFrameRenderer;
        public Renderer monitorScreenRenderer;
        public Material liveScreenMaterial;
        public Vector3 baseEulerAngles;
        public float baseFov = 60f;
    }

    [Header("CCTV Feeds & Monitors")]
    [SerializeField] private CameraFeedSlot[] feedSlots;
    [SerializeField] private Camera pipViewportCamera;
    [SerializeField] private TMP_Text consoleReadoutText;
    [SerializeField] private Material powerOffScreenMaterial;

    [Header("Interactive Console Buttons")]
    [SerializeField] private LivingRoomLabButton powerSwitchButton;
    [SerializeField] private LivingRoomLabButton cycleCameraButton;
    [SerializeField] private LivingRoomLabButton ptzPanButton;
    [SerializeField] private LivingRoomLabButton ptzZoomButton;
    [SerializeField] private LivingRoomLabButton pipToggleButton;

    [Header("CCTV Anomaly Duty Minigame Portal")]
    [SerializeField] private LivingRoomLabButton launchMinigameButton;
    [SerializeField] private TMP_Text minigameStatusText;
    [SerializeField] private Transform returnSpawnPoint;
    [SerializeField] private string minigameSceneName = "CCTVAnomalyScene";

    [Header("PTZ & PiP Settings")]
    [SerializeField] private float panAmplitude = 26f;
    [SerializeField] private float sweepSpeed = 0.85f;
    [SerializeField] private float zoomedFov = 32f;
    [SerializeField] private Rect pipViewportRect = new Rect(0.68f, 0.65f, 0.29f, 0.29f);
    [SerializeField] private float quadFeedRefreshHz = 30f;

    private int activeCameraIndex = 0;
    private int ptzPanMode = 0; // 0 = Center, 1 = Auto-Sweep, 2 = Pan Left, 3 = Pan Right
    private bool isZoomed = false;
    private bool isPipEnabled = false;
    private bool camerasActive = false;
    private float sweepPhase = 0f;
    private float renderTimer = 0f;
    private MaterialPropertyBlock frameBlock;

    protected override string OwnerZoneName => "Study Room";
    public int ActiveCameraIndex => activeCameraIndex;
    public int PtzPanMode => ptzPanMode;
    public bool IsZoomed => isZoomed;
    public bool IsPipEnabled => isPipEnabled;
    public bool CamerasActive => camerasActive;
    public override bool IsPoweredOn => camerasActive;
    public Rect PipViewportRect => pipViewportCamera != null ? pipViewportCamera.rect : pipViewportRect;
    public Transform ReturnSpawnPoint => returnSpawnPoint;

    protected override void Awake()
    {
        base.Awake();
        frameBlock = new MaterialPropertyBlock();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (powerSwitchButton != null) powerSwitchButton.OnPressed += TogglePower;
        if (cycleCameraButton != null) cycleCameraButton.OnPressed += CycleActiveCamera;
        if (ptzPanButton != null) ptzPanButton.OnPressed += CyclePtzPanMode;
        if (ptzZoomButton != null) ptzZoomButton.OnPressed += TogglePtzZoom;
        if (pipToggleButton != null) pipToggleButton.OnPressed += TogglePipViewport;
        if (launchMinigameButton != null) launchMinigameButton.OnPressed += LaunchCctvMinigame;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (powerSwitchButton != null) powerSwitchButton.OnPressed -= TogglePower;
        if (cycleCameraButton != null) cycleCameraButton.OnPressed -= CycleActiveCamera;
        if (ptzPanButton != null) ptzPanButton.OnPressed -= CyclePtzPanMode;
        if (ptzZoomButton != null) ptzZoomButton.OnPressed -= TogglePtzZoom;
        if (pipToggleButton != null) pipToggleButton.OnPressed -= TogglePipViewport;
        if (launchMinigameButton != null) launchMinigameButton.OnPressed -= LaunchCctvMinigame;
    }

    public void TogglePower() => SetPowerState(!camerasActive);

    public override void SetPowerState(bool on)
    {
        base.SetPowerState(on);
        SetCamerasActive(on);
        if (feedSlots != null)
        {
            for (int i = 0; i < feedSlots.Length; i++)
            {
                var slot = feedSlots[i];
                if (slot != null && slot.monitorScreenRenderer != null)
                {
                    slot.monitorScreenRenderer.sharedMaterial = on ? slot.liveScreenMaterial : powerOffScreenMaterial;
                }
            }
        }
        ApplyVisualState();
    }

    private void Start()
    {
        ResetToDefault();
        SetPowerState(false);
        RefreshMinigameStatus();
    }

    public void LaunchCctvMinigame()
    {
        SetPipEnabled(false);
        SceneTransitionManager.LoadSceneWithLoading(minigameSceneName);
    }

    public void RefreshMinigameStatus()
    {
        bool solved = SceneTransitionManager.cctvDutyCompleted;
        int best = SceneTransitionManager.bestCctvAnomaliesFixed;
        int target = Mathf.Max(1, SceneTransitionManager.bestCctvTarget);

        if (minigameStatusText != null)
        {
            string statusLine = MinigamePortalBase.FormatProgressStatus("CCTV Duty: ", solved, best, target, "Anomalies");
            minigameStatusText.text = $"<b>CCTV ANOMALY DUTY</b>\n{statusLine}";
        }

        if (launchMinigameButton != null)
        {
            launchMinigameButton.SetVisualState(
                solved ? "<b>REPLAY CCTV DUTY</b>" : "<b>LAUNCH CCTV DUTY</b>",
                solved
                    ? $"[E] Replay CCTV Anomaly Observation Minigame (Solved — {best}/{target} Anomalies)"
                    : "[E] Launch CCTV Anomaly Observation Minigame (6 Live Surveillance Feeds)",
                solved ? new Color(0.14f, 0.84f, 0.54f) : new Color(0.95f, 0.56f, 0.12f)
            );
        }
    }

    private void Update()
    {
        if (!camerasActive || feedSlots == null || feedSlots.Length == 0) return;

        var activeSlot = feedSlots[Mathf.Clamp(activeCameraIndex, 0, feedSlots.Length - 1)];
        if (activeSlot != null && activeSlot.feedCamera != null)
        {
            float panOffset = 0f;
            switch (ptzPanMode)
            {
                case 1:
                    sweepPhase += Time.deltaTime * sweepSpeed;
                    panOffset = Mathf.Sin(sweepPhase) * panAmplitude;
                    break;
                case 2:
                    panOffset = -panAmplitude;
                    break;
                case 3:
                    panOffset = panAmplitude;
                    break;
            }

            Vector3 eul = activeSlot.baseEulerAngles;
            activeSlot.feedCamera.transform.rotation = Quaternion.Euler(eul.x, eul.y + panOffset, eul.z);
            activeSlot.feedCamera.fieldOfView = isZoomed ? zoomedFov : activeSlot.baseFov;

            // Keep PiP viewport camera synchronized with active CCTV camera
            if (isPipEnabled && pipViewportCamera != null)
            {
                pipViewportCamera.transform.SetPositionAndRotation(
                    activeSlot.feedCamera.transform.position,
                    activeSlot.feedCamera.transform.rotation
                );
                pipViewportCamera.fieldOfView = activeSlot.feedCamera.fieldOfView;
                pipViewportCamera.rect = pipViewportRect;
            }
        }

        // Throttle quad-CCTV off-screen renders to 30 Hz via manual cam.Render() for smooth high FPS!
        float interval = 1f / Mathf.Max(1f, quadFeedRefreshHz);
        renderTimer += Time.deltaTime;
        if (renderTimer >= interval)
        {
            renderTimer = 0f;
            RenderQuadFeedsOnce();
        }
    }

    public void SetCamerasActive(bool active)
    {
        camerasActive = active;
        if (feedSlots != null)
        {
            for (int i = 0; i < feedSlots.Length; i++)
            {
                if (feedSlots[i] != null && feedSlots[i].feedCamera != null)
                {
                    // Always keep auto-rendering disabled; manual 30 Hz Render() runs ONLY while camerasActive == true!
                    feedSlots[i].feedCamera.enabled = false;
                }
            }
        }

        if (camerasActive)
        {
            renderTimer = 0f;
            RenderQuadFeedsOnce();
        }
        else if (isPipEnabled)
        {
            SetPipEnabled(false);
        }
    }

    public void RenderQuadFeedsOnce()
    {
        if (feedSlots == null) return;
        for (int i = 0; i < feedSlots.Length; i++)
        {
            var cam = feedSlots[i]?.feedCamera;
            if (cam != null && cam.targetTexture != null)
            {
                cam.Render();
            }
        }
    }

    public void CycleActiveCamera()
    {
        if (feedSlots == null || feedSlots.Length == 0) return;

        // Reset previous camera orientation/FOV cleanly when switching
        ResetSlotTransform(activeCameraIndex);
        activeCameraIndex = (activeCameraIndex + 1) % feedSlots.Length;
        sweepPhase = 0f;
        ApplyVisualState();
    }

    public void CyclePtzPanMode()
    {
        ptzPanMode = (ptzPanMode + 1) % 4;
        ApplyVisualState();
    }

    public void TogglePtzZoom()
    {
        isZoomed = !isZoomed;
        ApplyVisualState();
    }

    public void TogglePipViewport()
    {
        SetPipEnabled(!isPipEnabled);
    }

    public void SetPipEnabled(bool enabled)
    {
        isPipEnabled = enabled;
        if (pipViewportCamera != null)
        {
            pipViewportCamera.rect = pipViewportRect;
            pipViewportCamera.enabled = isPipEnabled;
            pipViewportCamera.gameObject.SetActive(isPipEnabled);
        }
        ApplyVisualState();
    }

    public override void ResetToDefault()
    {
        if (feedSlots != null)
        {
            for (int i = 0; i < feedSlots.Length; i++)
            {
                ResetSlotTransform(i);
            }
        }
        activeCameraIndex = 0;
        ptzPanMode = 0;
        isZoomed = false;
        sweepPhase = 0f;
        SetPipEnabled(false);
    }

    private void ResetSlotTransform(int idx)
    {
        if (feedSlots == null || idx < 0 || idx >= feedSlots.Length) return;
        var slot = feedSlots[idx];
        if (slot != null && slot.feedCamera != null)
        {
            slot.feedCamera.transform.rotation = Quaternion.Euler(slot.baseEulerAngles);
            slot.feedCamera.fieldOfView = slot.baseFov;
        }
    }

    private void ApplyVisualState()
    {
        // Highlight selected monitor bezel frame
        if (feedSlots != null && frameBlock != null)
        {
            for (int i = 0; i < feedSlots.Length; i++)
            {
                var r = feedSlots[i]?.monitorFrameRenderer;
                if (r == null) continue;
                bool selected = i == activeCameraIndex;
                Color c = selected ? new Color(0.16f, 0.84f, 0.96f) : new Color(0.18f, 0.21f, 0.27f);
                r.GetPropertyBlock(frameBlock);
                frameBlock.SetColor("_BaseColor", c);
                frameBlock.SetColor("_EmissionColor", selected ? c * 1.4f : Color.black);
                r.SetPropertyBlock(frameBlock);
            }
        }

        string camLabel = (feedSlots != null && activeCameraIndex < feedSlots.Length && feedSlots[activeCameraIndex] != null)
            ? feedSlots[activeCameraIndex].feedName
            : "CAM 01";

        string panLabel = ptzPanMode switch
        {
            1 => "AUTO-SWEEP",
            2 => "PAN LEFT",
            3 => "PAN RIGHT",
            _ => "CENTER"
        };

        if (cycleCameraButton != null)
        {
            cycleCameraButton.SetVisualState(
                $"<b>ACTIVE: {camLabel}</b>",
                $"[E] Cycle Active CCTV Feed (Current: {camLabel})",
                new Color(0.14f, 0.72f, 0.92f)
            );
        }

        if (ptzPanButton != null)
        {
            ptzPanButton.SetVisualState(
                $"<b>PTZ: {panLabel}</b>",
                $"[E] Cycle PTZ Pan Mode (Current: {panLabel})",
                ptzPanMode == 0 ? new Color(0.32f, 0.42f, 0.56f) : new Color(0.92f, 0.62f, 0.14f)
            );
        }

        if (ptzZoomButton != null)
        {
            ptzZoomButton.SetVisualState(
                isZoomed ? "<b>ZOOM: 2.0x TELE</b>" : "<b>ZOOM: 1.0x WIDE</b>",
                isZoomed ? "[E] Reset CCTV Optical Zoom (Wide 60°)" : "[E] Engage CCTV Telephoto Zoom (32° FOV)",
                isZoomed ? new Color(0.92f, 0.52f, 0.16f) : new Color(0.28f, 0.46f, 0.64f)
            );
        }

        if (pipToggleButton != null)
        {
            pipToggleButton.SetVisualState(
                isPipEnabled ? "<b>PiP VIEWPORT: ON</b>" : "<b>PiP VIEWPORT: OFF</b>",
                isPipEnabled ? "[E] Disable Picture-in-Picture Corner Viewport" : "[E] Enable Picture-in-Picture Viewport (Camera.rect)",
                isPipEnabled ? new Color(0.16f, 0.84f, 0.52f) : new Color(0.34f, 0.38f, 0.48f)
            );
        }

        if (powerSwitchButton != null)
        {
            powerSwitchButton.SetVisualState(
                camerasActive ? "<b>POWER: ON</b>" : "<b>POWER: OFF</b>",
                camerasActive ? "[E] Power OFF CCTV Wall (Standby Mode)" : "[E] Power ON CCTV Wall (Resume Live Feeds)",
                camerasActive ? new Color(0.14f, 0.82f, 0.48f) : new Color(0.76f, 0.20f, 0.22f)
            );
        }

        if (consoleReadoutText != null)
        {
            if (!camerasActive)
            {
                consoleReadoutText.text =
                    "<b>MULTI-CAMERA CCTV & VIEWPORT CONSOLE</b>\n" +
                    "<color=#F87171><b>POWER OFF — STANDBY MODE</b></color>\n" +
                    "<size=82%>Press [E] on POWER button to resume 30Hz RenderTexture feeds</size>";
            }
            else
            {
                string pipTag = isPipEnabled
                    ? "<color=#34D399>PiP ACTIVE (Rect 0.68, 0.65, 0.29, 0.29)</color>"
                    : "<color=#94A3B8>PiP OFF</color>";
                consoleReadoutText.text =
                    $"<b>MULTI-CAMERA CCTV & VIEWPORT CONSOLE</b>\n" +
                    $"Selected Feed: <color=#38BDF8><b>{camLabel}</b></color>  |  PTZ: <b>{panLabel}</b>  |  FOV: <b>{(isZoomed ? zoomedFov : 60f):F0}°</b>\n" +
                    $"<size=82%>Off-Screen RenderTextures (30Hz)  •  {pipTag}</size>";
            }
        }
    }
}
