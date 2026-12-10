using TMPro;
using UnityEngine;

/// <summary>
/// Central StudyRoom Camera &amp; Viewing Pipeline lab demonstrating Perspective vs. Orthographic projection,
/// FOV / Orthographic Size scaling, and Near/Far Clipping Plane slicing — paired with a dynamically
/// constructed 3D translucent viewing frustum pyramid (<c>tan(FOV / 2)</c> plane half-extents).
/// </summary>
public class ProjectionAndFrustumLab : ExhibitionStationBase
{
    [Header("Demo Camera & Frustum Visuals")]
    [SerializeField] private Camera demoCamera;
    [SerializeField] private MeshFilter frustumVolumeMeshFilter;
    [SerializeField] private LineRenderer nearPlaneLine;
    [SerializeField] private LineRenderer farPlaneLine;
    [SerializeField] private LineRenderer frustumRaysLine;
    [SerializeField] private Renderer monitorScreenRenderer;
    [SerializeField] private Material liveScreenMaterial;
    [SerializeField] private Material powerOffScreenMaterial;

    [Header("Interactive Controls")]
    [SerializeField] private LivingRoomLabButton powerSwitchButton;
    [SerializeField] private LivingRoomLabButton projectionToggleButton;
    [SerializeField] private LivingRoomLabSlider fovOrOrthoSlider;
    [SerializeField] private LivingRoomLabSlider nearClipSlider;
    [SerializeField] private LivingRoomLabSlider farClipSlider;
    [SerializeField] private LivingRoomLabButton resetButton;
    [SerializeField] private TMP_Text telemetryReadoutText;

    [Header("Default Camera Parameters")]
    [SerializeField] private float defaultFov = 58f;
    [SerializeField] private float defaultNearClip = 0.30f;
    [SerializeField] private float defaultFarClip = 9.0f;

    private Mesh runtimeFrustumMesh;
    private bool isOrthographic;
    private float currentFovOrOrthoNormalized;

    protected override string OwnerZoneName => "Study Room";
    public bool IsOrthographic => isOrthographic;
    public float FieldOfView => demoCamera != null ? demoCamera.fieldOfView : defaultFov;
    public float OrthographicSize => demoCamera != null ? demoCamera.orthographicSize : 1.8f;
    public float NearClipPlane => demoCamera != null ? demoCamera.nearClipPlane : defaultNearClip;
    public float FarClipPlane => demoCamera != null ? demoCamera.farClipPlane : defaultFarClip;
    public bool IsCrateSlicedOpen => NearClipPlane >= 1.6f;

    public void SetCamerasActive(bool active)
    {
        if (demoCamera != null) demoCamera.enabled = active;
    }

    public void TogglePower() => SetPowerState(!isPoweredOn);

    public override void SetPowerState(bool on)
    {
        base.SetPowerState(on);
        SetCamerasActive(on);

        if (frustumVolumeMeshFilter != null) frustumVolumeMeshFilter.gameObject.SetActive(on);
        if (nearPlaneLine != null) nearPlaneLine.enabled = on;
        if (farPlaneLine != null) farPlaneLine.enabled = on;
        if (frustumRaysLine != null) frustumRaysLine.enabled = on;

        if (monitorScreenRenderer != null)
        {
            monitorScreenRenderer.sharedMaterial = on ? liveScreenMaterial : powerOffScreenMaterial;
        }

        UpdateFrustumAndReadout();
    }

    protected override void Awake()
    {
        base.Awake();
        runtimeFrustumMesh = new Mesh { name = "DynamicViewingFrustumMesh" };
        if (frustumVolumeMeshFilter != null)
        {
            frustumVolumeMeshFilter.sharedMesh = runtimeFrustumMesh;
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (powerSwitchButton != null) powerSwitchButton.OnPressed += TogglePower;
        if (projectionToggleButton != null) projectionToggleButton.OnPressed += ToggleProjectionMode;
        if (fovOrOrthoSlider != null) fovOrOrthoSlider.OnValueChanged += HandleFovSliderChanged;
        if (nearClipSlider != null) nearClipSlider.OnValueChanged += HandleNearClipChanged;
        if (farClipSlider != null) farClipSlider.OnValueChanged += HandleFarClipChanged;
        if (resetButton != null) resetButton.OnPressed += ResetToDefault;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (powerSwitchButton != null) powerSwitchButton.OnPressed -= TogglePower;
        if (projectionToggleButton != null) projectionToggleButton.OnPressed -= ToggleProjectionMode;
        if (fovOrOrthoSlider != null) fovOrOrthoSlider.OnValueChanged -= HandleFovSliderChanged;
        if (nearClipSlider != null) nearClipSlider.OnValueChanged -= HandleNearClipChanged;
        if (farClipSlider != null) farClipSlider.OnValueChanged -= HandleFarClipChanged;
        if (resetButton != null) resetButton.OnPressed -= ResetToDefault;
    }

    private void Start()
    {
        ResetToDefault();
        SetPowerState(false);
    }

    private void Update()
    {
        ProcessSliderDragInput(fovOrOrthoSlider, nearClipSlider, farClipSlider);
    }

    public void ToggleProjectionMode()
    {
        SetOrthographic(!isOrthographic);
    }

    public void SetOrthographic(bool ortho)
    {
        isOrthographic = ortho;
        if (demoCamera != null)
        {
            demoCamera.orthographic = isOrthographic;
        }
        ApplyFovOrOrthoFromSlider(fovOrOrthoSlider != null ? fovOrOrthoSlider.CurrentValue : defaultFov);
        UpdateFrustumAndReadout();
    }

    public void SetNearClip(float value)
    {
        if (nearClipSlider != null) nearClipSlider.SetValue(value);
        else HandleNearClipChanged(value);
    }

    public void SetFarClip(float value)
    {
        if (farClipSlider != null) farClipSlider.SetValue(value);
        else HandleFarClipChanged(value);
    }

    public void SetFovSliderValue(float value)
    {
        if (fovOrOrthoSlider != null) fovOrOrthoSlider.SetValue(value);
        else HandleFovSliderChanged(value);
    }

    public override void ResetToDefault()
    {
        isOrthographic = false;
        if (demoCamera != null)
        {
            demoCamera.orthographic = false;
            demoCamera.fieldOfView = defaultFov;
            demoCamera.orthographicSize = 1.6f;
            demoCamera.nearClipPlane = defaultNearClip;
            demoCamera.farClipPlane = defaultFarClip;
        }

        if (fovOrOrthoSlider != null) fovOrOrthoSlider.ResetToDefault(notify: false);
        if (nearClipSlider != null) nearClipSlider.ResetToDefault(notify: false);
        if (farClipSlider != null) farClipSlider.ResetToDefault(notify: false);

        ApplyFovOrOrthoFromSlider(fovOrOrthoSlider != null ? fovOrOrthoSlider.CurrentValue : defaultFov);
        UpdateFrustumAndReadout();
    }

    private void HandleFovSliderChanged(float sliderDegrees)
    {
        ApplyFovOrOrthoFromSlider(sliderDegrees);
        UpdateFrustumAndReadout();
    }

    private void ApplyFovOrOrthoFromSlider(float sliderDegrees)
    {
        currentFovOrOrthoNormalized = Mathf.InverseLerp(20f, 110f, sliderDegrees);
        if (demoCamera == null) return;

        demoCamera.fieldOfView = Mathf.Clamp(sliderDegrees, 20f, 110f);
        demoCamera.orthographicSize = Mathf.Lerp(1.0f, 4.5f, currentFovOrOrthoNormalized);
    }

    private void HandleNearClipChanged(float value)
    {
        if (demoCamera == null) return;
        float clampedNear = Mathf.Clamp(value, 0.2f, Mathf.Min(4.0f, demoCamera.farClipPlane - 0.3f));
        demoCamera.nearClipPlane = clampedNear;
        UpdateFrustumAndReadout();
    }

    private void HandleFarClipChanged(float value)
    {
        if (demoCamera == null) return;
        float clampedFar = Mathf.Clamp(value, Mathf.Max(3.0f, demoCamera.nearClipPlane + 0.3f), 10.0f);
        demoCamera.farClipPlane = clampedFar;
        UpdateFrustumAndReadout();
    }

    private void UpdateFrustumAndReadout()
    {
        Update3DViewingFrustum();

        if (projectionToggleButton != null)
        {
            projectionToggleButton.SetVisualState(
                isOrthographic ? "<b>MODE: ORTHOGRAPHIC</b>" : "<b>MODE: PERSPECTIVE</b>",
                isOrthographic
                    ? "[E] Switch Demo Camera to Perspective Projection (Foreshortening)"
                    : "[E] Switch Demo Camera to Orthographic Projection (Parallel Rays)",
                isOrthographic ? new Color(0.14f, 0.82f, 0.62f) : new Color(0.20f, 0.62f, 0.96f)
            );
        }

        if (resetButton != null)
        {
            resetButton.SetVisualState(
                "<b>RESET LAB</b>",
                "[E] Reset Projection, FOV & Clipping Planes to Default",
                new Color(0.76f, 0.26f, 0.28f)
            );
        }

        if (powerSwitchButton != null)
        {
            powerSwitchButton.SetVisualState(
                isPoweredOn ? "<b>POWER: ON</b>" : "<b>POWER: OFF</b>",
                isPoweredOn ? "[E] Power OFF Projection Lab (Standby Mode)" : "[E] Power ON Projection Lab (Resume Live Camera & Frustum)",
                isPoweredOn ? new Color(0.14f, 0.82f, 0.48f) : new Color(0.76f, 0.20f, 0.22f)
            );
        }

        if (telemetryReadoutText != null && demoCamera != null)
        {
            if (!isPoweredOn)
            {
                telemetryReadoutText.text =
                    "<b>PROJECTION & FRUSTUM LAB</b>\n" +
                    "<color=#F87171><b>POWER OFF — STANDBY MODE</b></color>\n" +
                    "<size=78%>Press [E] on POWER switch to enable Demo Camera & 3D Frustum</size>";
            }
            else
            {
                string projLabel = isOrthographic
                    ? $"<color=#34D399><b>ORTHOGRAPHIC</b></color> (Size: {demoCamera.orthographicSize:F2}m)"
                    : $"<color=#38BDF8><b>PERSPECTIVE</b></color> (FOV: {demoCamera.fieldOfView:F0}°)";
                string crateStatus = IsCrateSlicedOpen
                    ? "<color=#FBBF24><b>NEAR PLANE SLICING CRATE!</b></color>"
                    : "Near Plane in front of crate";
                telemetryReadoutText.text =
                    $"<b>PROJECTION & FRUSTUM LAB</b>\n" +
                    $"{projLabel}\n" +
                    $"Near: <b>{demoCamera.nearClipPlane:F2}m</b>  |  Far: <b>{demoCamera.farClipPlane:F2}m</b>\n" +
                    $"<size=78%>{crateStatus}</size>";
            }
        }
    }

    /// <summary>
    /// Computes the 8 local-space corners of the camera's 3D Viewing Frustum at <c>nearClipPlane</c>
    /// and <c>farClipPlane</c> (using <c>halfHeight = d · tan(FOV / 2)</c> for Perspective or constant
    /// <c>orthographicSize</c> for Orthographic) and rebuilds both the wireframe edges and translucent side-wall mesh.
    /// </summary>
    private void Update3DViewingFrustum()
    {
        if (demoCamera == null) return;

        float aspect = demoCamera.aspect > 0.05f ? demoCamera.aspect : 1.5f;
        float n = Mathf.Max(0.15f, demoCamera.nearClipPlane);
        float f = Mathf.Max(n + 0.25f, demoCamera.farClipPlane);

        float nearHalfH, nearHalfW, farHalfH, farHalfW;
        if (demoCamera.orthographic)
        {
            nearHalfH = demoCamera.orthographicSize;
            nearHalfW = nearHalfH * aspect;
            farHalfH = nearHalfH;
            farHalfW = nearHalfW;
        }
        else
        {
            float tanHalf = Mathf.Tan(demoCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            nearHalfH = n * tanHalf;
            nearHalfW = nearHalfH * aspect;
            farHalfH = f * tanHalf;
            farHalfW = farHalfH * aspect;
        }

        // Keep 3D visual frustum neatly proportioned over the diorama bench without spilling into walkways
        float maxVisualH = 0.85f;
        float maxVisualW = 1.05f;
        if (farHalfH > maxVisualH || farHalfW > maxVisualW)
        {
            float scale = Mathf.Min(maxVisualH / Mathf.Max(0.01f, farHalfH), maxVisualW / Mathf.Max(0.01f, farHalfW));
            farHalfH *= scale;
            farHalfW *= scale;
        }
        if (nearHalfH > maxVisualH || nearHalfW > maxVisualW)
        {
            float scale = Mathf.Min(maxVisualH / Mathf.Max(0.01f, nearHalfH), maxVisualW / Mathf.Max(0.01f, nearHalfW));
            nearHalfH *= scale;
            nearHalfW *= scale;
        }

        // 8 frustum corners in DemoCamera local space (+Z forward)
        Vector3 nBL = new Vector3(-nearHalfW, -nearHalfH, n);
        Vector3 nTL = new Vector3(-nearHalfW,  nearHalfH, n);
        Vector3 nTR = new Vector3( nearHalfW,  nearHalfH, n);
        Vector3 nBR = new Vector3( nearHalfW, -nearHalfH, n);

        Vector3 fBL = new Vector3(-farHalfW, -farHalfH, f);
        Vector3 fTL = new Vector3(-farHalfW,  farHalfH, f);
        Vector3 fTR = new Vector3( farHalfW,  farHalfH, f);
        Vector3 fBR = new Vector3( farHalfW, -farHalfH, f);

        // Update LineRenderers (local space on demoCamera)
        if (nearPlaneLine != null)
        {
            nearPlaneLine.positionCount = 5;
            nearPlaneLine.SetPositions(new[] { nBL, nTL, nTR, nBR, nBL });
        }

        if (farPlaneLine != null)
        {
            farPlaneLine.positionCount = 5;
            farPlaneLine.SetPositions(new[] { fBL, fTL, fTR, fBR, fBL });
        }

        if (frustumRaysLine != null)
        {
            // Draw 4 connecting edges cleanly (with zero-width hops or continuous loop path)
            frustumRaysLine.positionCount = 9;
            frustumRaysLine.SetPositions(new[] { nBL, fBL, fTL, nTL, nTR, fTR, fBR, nBR, nBL });
        }

        // Update translucent frustum side walls mesh (double-sided 4 side quads)
        if (runtimeFrustumMesh != null)
        {
            Vector3[] verts = { nBL, nTL, nTR, nBR, fBL, fTL, fTR, fBR };
            int[] tris =
            {
                // Left
                0, 4, 5, 0, 5, 1,  0, 5, 4, 0, 1, 5,
                // Right
                3, 2, 6, 3, 6, 7,  3, 6, 2, 3, 7, 6,
                // Top
                1, 5, 6, 1, 6, 2,  1, 6, 5, 1, 2, 6,
                // Bottom
                0, 3, 7, 0, 7, 4,  0, 7, 3, 0, 4, 7
            };
            runtimeFrustumMesh.Clear();
            runtimeFrustumMesh.vertices = verts;
            runtimeFrustumMesh.triangles = tris;
            runtimeFrustumMesh.RecalculateNormals();
            runtimeFrustumMesh.RecalculateBounds();
        }
    }
}
