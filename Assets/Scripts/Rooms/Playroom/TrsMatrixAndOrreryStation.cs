using TMPro;
using UnityEngine;

/// <summary>
/// Central Playroom dual-bay station combining:
/// 1) A nested hierarchical Solar Orrery (<c>Sun -> Earth -> Moon</c>), and
/// 2) An interactive 3D TRS Sandbox displaying the live 4×4 Homogeneous Transformation Matrix
/// (<c>M = T · R · S</c>) in real time as sliders adjust translation, rotation, and uniform/non-uniform scale.
/// </summary>
public class TrsMatrixAndOrreryStation : ExhibitionStationBase
{
    [Header("Hierarchical Solar Orrery")]
    [SerializeField] private Transform sunPivot;
    [SerializeField] private Transform earthOrbitPivot;
    [SerializeField] private Transform earthMesh;
    [SerializeField] private Transform moonOrbitPivot;
    [SerializeField] private LivingRoomLabButton orrerySpeedButton;

    [Header("Live TRS Matrix Cube")]
    [SerializeField] private Transform trsCubeTransform;
    [SerializeField] private Vector3 cubeHomeLocalPos = new Vector3(1.35f, 1.48f, 0f);
    [SerializeField] private LivingRoomLabSlider translateXSlider;
    [SerializeField] private LivingRoomLabSlider translateYSlider;
    [SerializeField] private LivingRoomLabSlider rotateYSlider;
    [SerializeField] private LivingRoomLabSlider rotateZSlider;
    [SerializeField] private LivingRoomLabSlider scaleSlider;
    [SerializeField] private LivingRoomLabButton scaleModeButton;
    [SerializeField] private LivingRoomLabButton resetTrsButton;
    [SerializeField] private TMP_Text matrixReadoutText;

    private int orrerySpeedMode = 1; // 0 = Paused, 1 = 1x Normal, 2 = 2.5x Fast
    private bool nonUniformScale = false;

    protected override string OwnerZoneName => "Playroom";
    public int OrrerySpeedMode => orrerySpeedMode;
    public bool NonUniformScale => nonUniformScale;
    public Matrix4x4 CurrentLocalMatrix { get; private set; } = Matrix4x4.identity;

    protected override void OnEnable()
    {
        base.OnEnable();
        if (orrerySpeedButton != null) orrerySpeedButton.OnPressed += CycleOrrerySpeed;
        if (translateXSlider != null) translateXSlider.OnValueChanged += HandleTrsChanged;
        if (translateYSlider != null) translateYSlider.OnValueChanged += HandleTrsChanged;
        if (rotateYSlider != null) rotateYSlider.OnValueChanged += HandleTrsChanged;
        if (rotateZSlider != null) rotateZSlider.OnValueChanged += HandleTrsChanged;
        if (scaleSlider != null) scaleSlider.OnValueChanged += HandleTrsChanged;
        if (scaleModeButton != null) scaleModeButton.OnPressed += ToggleScaleMode;
        if (resetTrsButton != null) resetTrsButton.OnPressed += ResetToDefault;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (orrerySpeedButton != null) orrerySpeedButton.OnPressed -= CycleOrrerySpeed;
        if (translateXSlider != null) translateXSlider.OnValueChanged -= HandleTrsChanged;
        if (translateYSlider != null) translateYSlider.OnValueChanged -= HandleTrsChanged;
        if (rotateYSlider != null) rotateYSlider.OnValueChanged -= HandleTrsChanged;
        if (rotateZSlider != null) rotateZSlider.OnValueChanged -= HandleTrsChanged;
        if (scaleSlider != null) scaleSlider.OnValueChanged -= HandleTrsChanged;
        if (scaleModeButton != null) scaleModeButton.OnPressed -= ToggleScaleMode;
        if (resetTrsButton != null) resetTrsButton.OnPressed -= ResetToDefault;
    }

    private void Start()
    {
        ResetToDefault();
    }

    private void Update()
    {
        if (!stationActive) return;

        ProcessSliderDragInput(translateXSlider, translateYSlider, rotateYSlider, rotateZSlider, scaleSlider);

        float speedMult = orrerySpeedMode == 0 ? 0f : (orrerySpeedMode == 2 ? 2.5f : 1f);
        if (speedMult > 0f)
        {
            float dt = Time.deltaTime * speedMult;
            if (sunPivot != null) sunPivot.Rotate(Vector3.up, 18f * dt, Space.Self);
            if (earthOrbitPivot != null) earthOrbitPivot.Rotate(Vector3.up, 34f * dt, Space.Self);
            if (earthMesh != null) earthMesh.Rotate(Vector3.up, 75f * dt, Space.Self);
            if (moonOrbitPivot != null) moonOrbitPivot.Rotate(Vector3.up, 115f * dt, Space.Self);
        }
    }

    public void CycleOrrerySpeed()
    {
        orrerySpeedMode = (orrerySpeedMode + 1) % 3;
        RefreshUI();
    }

    public void ToggleScaleMode()
    {
        nonUniformScale = !nonUniformScale;
        ApplyTrsCube();
        RefreshUI();
    }

    public void SetTrsValues(float tx, float ty, float ry, float rz, float sc)
    {
        if (translateXSlider != null) translateXSlider.SetValue(tx);
        if (translateYSlider != null) translateYSlider.SetValue(ty);
        if (rotateYSlider != null) rotateYSlider.SetValue(ry);
        if (rotateZSlider != null) rotateZSlider.SetValue(rz);
        if (scaleSlider != null) scaleSlider.SetValue(sc);
        ApplyTrsCube();
        RefreshUI();
    }

    public override void ResetToDefault()
    {
        orrerySpeedMode = 1;
        nonUniformScale = false;

        if (translateXSlider != null) translateXSlider.ResetToDefault(notify: false);
        if (translateYSlider != null) translateYSlider.ResetToDefault(notify: false);
        if (rotateYSlider != null) rotateYSlider.ResetToDefault(notify: false);
        if (rotateZSlider != null) rotateZSlider.ResetToDefault(notify: false);
        if (scaleSlider != null) scaleSlider.ResetToDefault(notify: false);

        ApplyTrsCube();
        RefreshUI();
    }

    private void HandleTrsChanged(float _)
    {
        ApplyTrsCube();
        RefreshUI();
    }

    private void ApplyTrsCube()
    {
        float tx = translateXSlider != null ? translateXSlider.CurrentValue : 0f;
        float ty = translateYSlider != null ? translateYSlider.CurrentValue : 0f;
        float ry = rotateYSlider != null ? rotateYSlider.CurrentValue : 0f;
        float rz = rotateZSlider != null ? rotateZSlider.CurrentValue : 0f;
        float sc = scaleSlider != null ? scaleSlider.CurrentValue : 1f;

        Vector3 offset = new Vector3(tx, ty, 0f);
        Quaternion rot = Quaternion.Euler(0f, ry, rz);
        Vector3 scl = nonUniformScale
            ? new Vector3(sc * 1.35f, Mathf.Max(0.35f, sc * 0.68f), sc)
            : new Vector3(sc, sc, sc);

        CurrentLocalMatrix = Matrix4x4.TRS(offset, rot, scl);

        if (trsCubeTransform != null)
        {
            trsCubeTransform.localPosition = cubeHomeLocalPos + offset;
            trsCubeTransform.localRotation = rot;
            trsCubeTransform.localScale = scl * 0.42f;
        }
    }

    private void RefreshUI()
    {
        if (orrerySpeedButton != null)
        {
            string label = orrerySpeedMode == 0 ? "<b>ORRERY: PAUSED</b>" : (orrerySpeedMode == 2 ? "<b>ORRERY: 2.5x FAST</b>" : "<b>ORRERY: 1.0x ORBIT</b>");
            Color col = orrerySpeedMode == 0 ? new Color(0.62f, 0.34f, 0.24f) : (orrerySpeedMode == 2 ? new Color(0.95f, 0.60f, 0.12f) : new Color(0.18f, 0.72f, 0.94f));
            orrerySpeedButton.SetVisualState(label, "[E] Cycle Solar Orrery Speed (1x / 2.5x / Pause)", col);
        }

        if (scaleModeButton != null)
        {
            scaleModeButton.SetVisualState(
                nonUniformScale ? "<b>SCALE: NON-UNIFORM</b>" : "<b>SCALE: UNIFORM</b>",
                nonUniformScale ? "[E] Switch to Uniform Scaling (Sx=Sy=Sz)" : "[E] Switch to Non-Uniform Scaling (Shear/Stretch)",
                nonUniformScale ? new Color(0.86f, 0.34f, 0.74f) : new Color(0.18f, 0.80f, 0.56f)
            );
        }

        if (resetTrsButton != null)
        {
            resetTrsButton.SetVisualState("<b>RESET TRS</b>", "[E] Reset TRS Matrix & Orrery to Identity", new Color(0.76f, 0.24f, 0.26f));
        }

        if (matrixReadoutText != null)
        {
            Matrix4x4 m = CurrentLocalMatrix;
            matrixReadoutText.text =
                "<b>4×4 HOMOGENEOUS TRS MATRIX  (M = T · R · S)</b>\n" +
                $"<mspace=0.58em>[ {m.m00,6:F2}  {m.m01,6:F2}  {m.m02,6:F2}  <color=#38BDF8>{m.m03,6:F2}</color> ]\n" +
                $"[ {m.m10,6:F2}  {m.m11,6:F2}  {m.m12,6:F2}  <color=#38BDF8>{m.m13,6:F2}</color> ]\n" +
                $"[ {m.m20,6:F2}  {m.m21,6:F2}  {m.m22,6:F2}  <color=#38BDF8>{m.m23,6:F2}</color> ]\n" +
                $"[ {m.m30,6:F2}  {m.m31,6:F2}  {m.m32,6:F2}  {m.m33,6:F2} ]</mspace>";
        }
    }
}
