using TMPro;
using UnityEngine;

/// <summary>
/// South-West StudyRoom RenderTarget Resolution &amp; Texture Filtering comparison lab:
/// renders the same spinning calibration object into a 64×64 Point-filtered RenderTexture
/// alongside a 512×512 Bilinear-filtered RenderTexture to highlight texel aliasing vs. smooth filtering.
/// </summary>
public class RenderQualityStation : ExhibitionStationBase
{
    [Header("Cameras & Subject")]
    [SerializeField] private Camera lowResCamera;
    [SerializeField] private Camera highResCamera;
    [SerializeField] private Transform rotatingSubjectPivot;
    [SerializeField] private Renderer lowResScreenRenderer;
    [SerializeField] private Renderer highResScreenRenderer;
    [SerializeField] private Material lowResLiveMaterial;
    [SerializeField] private Material highResLiveMaterial;
    [SerializeField] private Material powerOffScreenMaterial;

    [Header("Controls & Readout")]
    [SerializeField] private LivingRoomLabButton powerSwitchButton;
    [SerializeField] private LivingRoomLabButton inspectToggleButton;
    [SerializeField] private TMP_Text readoutText;

    private bool zoomedInspection = false;

    protected override string OwnerZoneName => "Study Room";
    public bool ZoomedInspection => zoomedInspection;
    public float CurrentFov => lowResCamera != null ? lowResCamera.fieldOfView : 48f;

    public void SetCamerasActive(bool active)
    {
        if (lowResCamera != null) lowResCamera.enabled = active;
        if (highResCamera != null) highResCamera.enabled = active;
    }

    public void TogglePower() => SetPowerState(!isPoweredOn);

    public override void SetPowerState(bool on)
    {
        base.SetPowerState(on);
        SetCamerasActive(on);
        if (lowResScreenRenderer != null)
        {
            lowResScreenRenderer.sharedMaterial = on ? lowResLiveMaterial : powerOffScreenMaterial;
        }
        if (highResScreenRenderer != null)
        {
            highResScreenRenderer.sharedMaterial = on ? highResLiveMaterial : powerOffScreenMaterial;
        }
        RefreshUI();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (powerSwitchButton != null) powerSwitchButton.OnPressed += TogglePower;
        if (inspectToggleButton != null) inspectToggleButton.OnPressed += ToggleZoomInspection;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (powerSwitchButton != null) powerSwitchButton.OnPressed -= TogglePower;
        if (inspectToggleButton != null) inspectToggleButton.OnPressed -= ToggleZoomInspection;
    }

    private void Start()
    {
        ResetToDefault();
        SetPowerState(false);
    }

    private void Update()
    {
        if (isPoweredOn && rotatingSubjectPivot != null)
        {
            rotatingSubjectPivot.Rotate(new Vector3(12f, 34f, 8f) * Time.deltaTime, Space.Self);
        }
    }

    public void ToggleZoomInspection()
    {
        SetZoomInspection(!zoomedInspection);
    }

    public void SetZoomInspection(bool zoomed)
    {
        zoomedInspection = zoomed;
        float fov = zoomedInspection ? 24f : 48f;

        if (lowResCamera != null) lowResCamera.fieldOfView = fov;
        if (highResCamera != null) highResCamera.fieldOfView = fov;

        RefreshUI();
    }

    private void RefreshUI()
    {
        if (inspectToggleButton != null)
        {
            inspectToggleButton.SetVisualState(
                zoomedInspection ? "<b>ZOOM: 2.0x TEXEL</b>" : "<b>ZOOM: 1.0x STANDARD</b>",
                zoomedInspection
                    ? "[E] Return to Standard 1.0x Framing"
                    : "[E] Zoom 2.0x to Magnify 64x64 Point Aliasing vs 512x512 Bilinear",
                zoomedInspection ? new Color(0.92f, 0.58f, 0.14f) : new Color(0.18f, 0.66f, 0.90f)
            );
        }

        if (powerSwitchButton != null)
        {
            powerSwitchButton.SetVisualState(
                isPoweredOn ? "<b>POWER: ON</b>" : "<b>POWER: OFF</b>",
                isPoweredOn ? "[E] Power OFF Resolution Lab (Standby Mode)" : "[E] Power ON Resolution Lab (Resume Live Monitors)",
                isPoweredOn ? new Color(0.14f, 0.82f, 0.48f) : new Color(0.76f, 0.20f, 0.22f)
            );
        }

        if (readoutText != null)
        {
            if (!isPoweredOn)
            {
                readoutText.text =
                    "<b>RENDERTEXTURE RESOLUTION & FILTERING</b>\n" +
                    "<color=#F87171><b>POWER OFF — STANDBY MODE</b></color>\n" +
                    "<size=78%>Press [E] on POWER switch to enable dual-resolution cameras</size>";
            }
            else
            {
                string mode = zoomedInspection
                    ? "<color=#FBBF24><b>2.0x MAGNIFIED — JAGGED TEXELS EXPOSED</b></color>"
                    : "<color=#38BDF8><b>1.0x SIDE-BY-SIDE COMPARISON</b></color>";
                readoutText.text =
                    "<b>RENDERTEXTURE RESOLUTION & FILTERING</b>\n" +
                    $"{mode}\n" +
                    "<size=78%>Left: 64×64 (Point / Nearest)  |  Right: 512×512 (Bilinear Smooth)</size>";
            }
        }
    }

    public override void ResetToDefault()
    {
        SetZoomInspection(false);
    }
}
