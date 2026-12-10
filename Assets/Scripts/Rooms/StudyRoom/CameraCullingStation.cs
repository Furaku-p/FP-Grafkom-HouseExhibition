using TMPro;
using UnityEngine;

/// <summary>
/// West-Wall StudyRoom Layer-Vision Scanner demonstrating <see cref="Camera.cullingMask"/> bitmasks
/// to selectively cull or isolate objects on the custom <c>HiddenOpticalLayer</c>.
/// </summary>
public class CameraCullingStation : ExhibitionStationBase
{
    public enum CullingMode
    {
        NormalVision = 0,
        OpticalXRayHiddenOnly = 1,
        GeometryLayerOverlay = 2
    }

    [Header("Scanner Camera & Hidden Objects")]
    [SerializeField] private Camera scannerCamera;
    [SerializeField] private string hiddenLayerName = "HiddenOpticalLayer";
    [SerializeField] private Transform hiddenRunePivot;
    [SerializeField] private Renderer monitorScreenRenderer;
    [SerializeField] private Material liveScreenMaterial;
    [SerializeField] private Material powerOffScreenMaterial;

    [Header("Interactive Controls & Readout")]
    [SerializeField] private LivingRoomLabButton powerSwitchButton;
    [SerializeField] private LivingRoomLabButton filterCycleButton;
    [SerializeField] private TMP_Text scannerStatusText;

    private CullingMode currentMode = CullingMode.NormalVision;
    private int hiddenLayerIndex = 9;

    protected override string OwnerZoneName => "Study Room";
    public CullingMode CurrentMode => currentMode;
    public bool IsXRayActive => currentMode == CullingMode.OpticalXRayHiddenOnly;
    public int HiddenLayerIndex => hiddenLayerIndex;

    public void SetCamerasActive(bool active)
    {
        if (scannerCamera != null) scannerCamera.enabled = active;
    }

    public void TogglePower() => SetPowerState(!isPoweredOn);

    public override void SetPowerState(bool on)
    {
        base.SetPowerState(on);
        SetCamerasActive(on);
        if (monitorScreenRenderer != null)
        {
            monitorScreenRenderer.sharedMaterial = on ? liveScreenMaterial : powerOffScreenMaterial;
        }
        UpdateReadout();
    }

    protected override void Awake()
    {
        base.Awake();
        int resolved = LayerMask.NameToLayer(hiddenLayerName);
        if (resolved >= 0) hiddenLayerIndex = resolved;

        // Exclude HiddenOpticalLayer from Player's Main Camera so the secret rune is invisible to naked eye
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.cullingMask &= ~(1 << hiddenLayerIndex);
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (powerSwitchButton != null) powerSwitchButton.OnPressed += TogglePower;
        if (filterCycleButton != null) filterCycleButton.OnPressed += CycleCullingMode;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (powerSwitchButton != null) powerSwitchButton.OnPressed -= TogglePower;
        if (filterCycleButton != null) filterCycleButton.OnPressed -= CycleCullingMode;
    }

    private void Start()
    {
        ResetToDefault();
        SetPowerState(false);
    }

    private void Update()
    {
        if (isPoweredOn && hiddenRunePivot != null)
        {
            hiddenRunePivot.Rotate(Vector3.up, 36f * Time.deltaTime, Space.Self);
        }
    }

    public void CycleCullingMode()
    {
        SetCullingMode((CullingMode)(((int)currentMode + 1) % 3));
    }

    public void SetCullingMode(CullingMode mode)
    {
        currentMode = mode;
        int hiddenBit = 1 << hiddenLayerIndex;

        if (scannerCamera != null)
        {
            switch (currentMode)
            {
                case CullingMode.NormalVision:
                    scannerCamera.cullingMask = ~hiddenBit;
                    scannerCamera.clearFlags = CameraClearFlags.SolidColor;
                    scannerCamera.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 1f);
                    break;
                case CullingMode.OpticalXRayHiddenOnly:
                    scannerCamera.cullingMask = hiddenBit;
                    scannerCamera.clearFlags = CameraClearFlags.SolidColor;
                    scannerCamera.backgroundColor = new Color(0.03f, 0.02f, 0.09f, 1f);
                    break;
                case CullingMode.GeometryLayerOverlay:
                    scannerCamera.cullingMask = (1 << 0) | hiddenBit;
                    scannerCamera.clearFlags = CameraClearFlags.SolidColor;
                    scannerCamera.backgroundColor = new Color(0.04f, 0.11f, 0.12f, 1f);
                    break;
            }
        }

        UpdateReadout();
    }

    public override void ResetToDefault()
    {
        SetCullingMode(CullingMode.NormalVision);
    }

    private void UpdateReadout()
    {
        string modeTitle;
        string maskDesc;
        Color btnColor;

        switch (currentMode)
        {
            case CullingMode.OpticalXRayHiddenOnly:
                modeTitle = "<color=#E879F9><b>OPTICAL X-RAY (Hidden Layer Only)</b></color>";
                maskDesc = $"cullingMask = (1 << {hiddenLayerIndex}) — Invisible Rune EXPOSED!";
                btnColor = new Color(0.84f, 0.22f, 0.92f);
                break;
            case CullingMode.GeometryLayerOverlay:
                modeTitle = "<color=#22D3EE><b>GEOMETRY OVERLAY (Default + Hidden)</b></color>";
                maskDesc = $"cullingMask = Default | {hiddenLayerName}";
                btnColor = new Color(0.14f, 0.74f, 0.84f);
                break;
            default:
                modeTitle = "<color=#94A3B8><b>NORMAL VISION (Default Layers)</b></color>";
                maskDesc = $"cullingMask = ~(1 << {hiddenLayerIndex}) — Hidden layer culled";
                btnColor = new Color(0.28f, 0.42f, 0.58f);
                break;
        }

        if (filterCycleButton != null)
        {
            filterCycleButton.SetVisualState(
                currentMode == CullingMode.OpticalXRayHiddenOnly
                    ? "<b>FILTER: X-RAY</b>"
                    : currentMode == CullingMode.GeometryLayerOverlay
                        ? "<b>FILTER: OVERLAY</b>"
                        : "<b>FILTER: NORMAL</b>",
                "[E] Cycle Scanner Camera.cullingMask Mode",
                btnColor
            );
        }

        if (powerSwitchButton != null)
        {
            powerSwitchButton.SetVisualState(
                isPoweredOn ? "<b>POWER: ON</b>" : "<b>POWER: OFF</b>",
                isPoweredOn ? "[E] Power OFF Culling Scanner (Standby Mode)" : "[E] Power ON Culling Scanner (Resume Live Feed)",
                isPoweredOn ? new Color(0.14f, 0.82f, 0.48f) : new Color(0.76f, 0.20f, 0.22f)
            );
        }

        if (scannerStatusText != null)
        {
            if (!isPoweredOn)
            {
                scannerStatusText.text =
                    "<b>LAYER-VISION CULLING SCANNER</b>\n" +
                    "<color=#F87171><b>POWER OFF — STANDBY MODE</b></color>\n" +
                    "<size=78%>Press [E] on POWER switch to activate scanner</size>";
            }
            else
            {
                scannerStatusText.text =
                    $"<b>LAYER-VISION CULLING SCANNER</b>\n" +
                    $"{modeTitle}\n" +
                    $"<size=78%>{maskDesc}</size>";
            }
        }
    }
}
