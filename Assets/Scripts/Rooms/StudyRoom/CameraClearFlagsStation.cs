using TMPro;
using UnityEngine;

/// <summary>
/// South-East StudyRoom Framebuffer Clear Flags demo comparing <see cref="CameraClearFlags.Skybox"/>,
/// <see cref="CameraClearFlags.SolidColor"/>, and <see cref="CameraClearFlags.Depth"/> (which preserves
/// previous color-buffer pixels while clearing the Z-buffer to produce classic hall-of-mirrors motion trails).
/// </summary>
public class CameraClearFlagsStation : ExhibitionStationBase
{
    public enum ClearMode
    {
        Skybox = 0,
        SolidColor = 1,
        DepthOnlyTrail = 2
    }

    [Header("Camera & Moving Subject")]
    [SerializeField] private Camera clearFlagsCamera;
    [SerializeField] private Transform orbitingSubject;
    [SerializeField] private Vector3 subjectCenterLocalPos = new Vector3(0f, 1.38f, 0f);
    [SerializeField] private float orbitRadius = 0.24f;
    [SerializeField] private float orbitSpeed = 2.4f;
    [SerializeField] private Renderer monitorScreenRenderer;
    [SerializeField] private Material liveScreenMaterial;
    [SerializeField] private Material powerOffScreenMaterial;

    [Header("Controls & Readout")]
    [SerializeField] private LivingRoomLabButton powerSwitchButton;
    [SerializeField] private LivingRoomLabButton cycleClearFlagsButton;
    [SerializeField] private TMP_Text readoutText;

    private ClearMode currentMode = ClearMode.Skybox;
    private float orbitPhase;

    protected override string OwnerZoneName => "Study Room";
    public ClearMode CurrentMode => currentMode;

    public void SetCamerasActive(bool active)
    {
        if (clearFlagsCamera != null) clearFlagsCamera.enabled = active;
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
        UpdateUI();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (powerSwitchButton != null) powerSwitchButton.OnPressed += TogglePower;
        if (cycleClearFlagsButton != null) cycleClearFlagsButton.OnPressed += CycleClearMode;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (powerSwitchButton != null) powerSwitchButton.OnPressed -= TogglePower;
        if (cycleClearFlagsButton != null) cycleClearFlagsButton.OnPressed -= CycleClearMode;
    }

    private void Start()
    {
        ResetToDefault();
        SetPowerState(false);
    }

    private void Update()
    {
        if (isPoweredOn && orbitingSubject != null)
        {
            orbitPhase += Time.deltaTime * orbitSpeed;
            float x = Mathf.Cos(orbitPhase) * orbitRadius;
            float y = Mathf.Sin(orbitPhase * 1.6f) * (orbitRadius * 0.65f);
            orbitingSubject.localPosition = subjectCenterLocalPos + new Vector3(x, y, 0f);
            orbitingSubject.Rotate(new Vector3(40f, 65f, 25f) * Time.deltaTime, Space.Self);
        }
    }

    public void CycleClearMode()
    {
        SetClearMode((ClearMode)(((int)currentMode + 1) % 3));
    }

    public void SetClearMode(ClearMode mode)
    {
        currentMode = mode;

        if (clearFlagsCamera != null)
        {
            switch (currentMode)
            {
                case ClearMode.Skybox:
                    clearFlagsCamera.clearFlags = CameraClearFlags.Skybox;
                    break;
                case ClearMode.SolidColor:
                    clearFlagsCamera.clearFlags = CameraClearFlags.SolidColor;
                    clearFlagsCamera.backgroundColor = new Color(0.05f, 0.22f, 0.28f, 1f);
                    break;
                case ClearMode.DepthOnlyTrail:
                    // DepthOnly preserves previous color buffer pixels while clearing Z-buffer -> classic motion smear!
                    clearFlagsCamera.clearFlags = CameraClearFlags.Depth;
                    break;
            }
        }

        UpdateUI();
    }

    public override void ResetToDefault()
    {
        orbitPhase = 0f;
        SetClearMode(ClearMode.Skybox);
    }

    private void UpdateUI()
    {
        string modeTitle;
        string desc;
        Color btnColor;

        switch (currentMode)
        {
            case ClearMode.SolidColor:
                modeTitle = "<color=#22D3EE><b>SOLID COLOR</b></color>";
                desc = "Clears color buffer to constant teal + clears Depth";
                btnColor = new Color(0.14f, 0.72f, 0.80f);
                break;
            case ClearMode.DepthOnlyTrail:
                modeTitle = "<color=#F472B6><b>DEPTH ONLY (SMEAR TRAIL)</b></color>";
                desc = "Clears Z-Buffer only — previous frame color persists!";
                btnColor = new Color(0.86f, 0.28f, 0.62f);
                break;
            default:
                modeTitle = "<color=#FBBF24><b>SKYBOX</b></color>";
                desc = "Draws Skybox into color buffer + clears Depth each frame";
                btnColor = new Color(0.24f, 0.54f, 0.88f);
                break;
        }

        if (cycleClearFlagsButton != null)
        {
            cycleClearFlagsButton.SetVisualState(
                currentMode == ClearMode.Skybox
                    ? "<b>CLEAR: SKYBOX</b>"
                    : currentMode == ClearMode.SolidColor
                        ? "<b>CLEAR: SOLID COLOR</b>"
                        : "<b>CLEAR: DEPTH ONLY</b>",
                "[E] Cycle CameraClearFlags (Skybox / SolidColor / DepthOnly Trail)",
                btnColor
            );
        }

        if (powerSwitchButton != null)
        {
            powerSwitchButton.SetVisualState(
                isPoweredOn ? "<b>POWER: ON</b>" : "<b>POWER: OFF</b>",
                isPoweredOn ? "[E] Power OFF Clear Flags Station (Standby Mode)" : "[E] Power ON Clear Flags Station (Resume Live Feed)",
                isPoweredOn ? new Color(0.14f, 0.82f, 0.48f) : new Color(0.76f, 0.20f, 0.22f)
            );
        }

        if (readoutText != null)
        {
            if (!isPoweredOn)
            {
                readoutText.text =
                    "<b>CAMERA CLEAR FLAGS DEMO</b>\n" +
                    "<color=#F87171><b>POWER OFF — STANDBY MODE</b></color>\n" +
                    "<size=78%>Press [E] on POWER switch to enable Clear Flags camera</size>";
            }
            else
            {
                readoutText.text =
                    "<b>CAMERA CLEAR FLAGS DEMO</b>\n" +
                    $"Mode: {modeTitle}\n" +
                    $"<size=78%>{desc}</size>";
            }
        }
    }
}
