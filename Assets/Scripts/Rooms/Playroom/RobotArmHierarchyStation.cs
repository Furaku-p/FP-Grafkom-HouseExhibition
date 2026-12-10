using TMPro;
using UnityEngine;

/// <summary>
/// Interactive North-Wall Playroom lab demonstrating Scene Graph Parent-Child Transform Inheritance
/// (<c>M_world = M_parent · M_local</c>) via a 4-joint articulated robot arm and toggleable
/// Local vs. World RGB coordinate axes (<see cref="LineRenderer"/>).
/// </summary>
public class RobotArmHierarchyStation : ExhibitionStationBase
{
    [Header("Articulated Joint Hierarchy")]
    [SerializeField] private Transform baseYawJoint;
    [SerializeField] private Transform shoulderPitchJoint;
    [SerializeField] private Transform elbowPitchJoint;
    [SerializeField] private Transform gripperClawJoint;

    [Header("Joint Coordinate Axes (3 Lines per Joint: X, Y, Z)")]
    [SerializeField] private Transform[] axisJointTargets;
    [SerializeField] private float axisLength = 0.42f;
    [SerializeField] private Material axisMaterial;

    [Header("Interactive Controls")]
    [SerializeField] private LivingRoomLabSlider baseYawSlider;
    [SerializeField] private LivingRoomLabSlider shoulderPitchSlider;
    [SerializeField] private LivingRoomLabSlider elbowPitchSlider;
    [SerializeField] private LivingRoomLabButton axisSpaceToggleButton;
    [SerializeField] private LivingRoomLabButton gripperToggleButton;
    [SerializeField] private LivingRoomLabButton resetPoseButton;
    [SerializeField] private TMP_Text readoutText;

    private LineRenderer[,] jointAxisLines;
    private bool showLocalAxes = true;
    private bool gripperClosed = false;
    private float gripperPulsePhase;

    protected override string OwnerZoneName => "Playroom";
    public bool ShowLocalAxes => showLocalAxes;
    public float BaseYawAngle => baseYawSlider != null ? baseYawSlider.CurrentValue : 0f;
    public float ShoulderPitchAngle => shoulderPitchSlider != null ? shoulderPitchSlider.CurrentValue : 15f;
    public float ElbowPitchAngle => elbowPitchSlider != null ? elbowPitchSlider.CurrentValue : -30f;

    protected override void Awake()
    {
        base.Awake();
        BuildAxisRenderers();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (baseYawSlider != null) baseYawSlider.OnValueChanged += HandleJointSliderChanged;
        if (shoulderPitchSlider != null) shoulderPitchSlider.OnValueChanged += HandleJointSliderChanged;
        if (elbowPitchSlider != null) elbowPitchSlider.OnValueChanged += HandleJointSliderChanged;
        if (axisSpaceToggleButton != null) axisSpaceToggleButton.OnPressed += ToggleAxisSpace;
        if (gripperToggleButton != null) gripperToggleButton.OnPressed += ToggleGripper;
        if (resetPoseButton != null) resetPoseButton.OnPressed += ResetToDefault;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (baseYawSlider != null) baseYawSlider.OnValueChanged -= HandleJointSliderChanged;
        if (shoulderPitchSlider != null) shoulderPitchSlider.OnValueChanged -= HandleJointSliderChanged;
        if (elbowPitchSlider != null) elbowPitchSlider.OnValueChanged -= HandleJointSliderChanged;
        if (axisSpaceToggleButton != null) axisSpaceToggleButton.OnPressed -= ToggleAxisSpace;
        if (gripperToggleButton != null) gripperToggleButton.OnPressed -= ToggleGripper;
        if (resetPoseButton != null) resetPoseButton.OnPressed -= ResetToDefault;
    }

    private void Start()
    {
        ResetToDefault();
    }

    public override void SetStationActive(bool active)
    {
        base.SetStationActive(active);
        UpdateAxesPositions();
    }

    private void Update()
    {
        if (!stationActive) return;

        ProcessSliderDragInput(baseYawSlider, shoulderPitchSlider, elbowPitchSlider);

        if (gripperClawJoint != null)
        {
            gripperPulsePhase += Time.deltaTime * 2.2f;
            float roll = gripperClosed ? 45f : Mathf.Sin(gripperPulsePhase) * 14f;
            gripperClawJoint.localRotation = Quaternion.Euler(0f, 0f, roll);
        }

        UpdateAxesPositions();
    }

    public void ToggleAxisSpace()
    {
        showLocalAxes = !showLocalAxes;
        UpdateAxesPositions();
        RefreshUI();
    }

    public void ToggleGripper()
    {
        gripperClosed = !gripperClosed;
        ApplyGripperScale();
        RefreshUI();
    }

    public void SetJointAngles(float baseYaw, float shoulderPitch, float elbowPitch)
    {
        if (baseYawSlider != null) baseYawSlider.SetValue(baseYaw);
        if (shoulderPitchSlider != null) shoulderPitchSlider.SetValue(shoulderPitch);
        if (elbowPitchSlider != null) elbowPitchSlider.SetValue(elbowPitch);
        ApplyJointPose();
    }

    public override void ResetToDefault()
    {
        showLocalAxes = true;
        gripperClosed = false;
        gripperPulsePhase = 0f;

        if (baseYawSlider != null) baseYawSlider.ResetToDefault(notify: false);
        if (shoulderPitchSlider != null) shoulderPitchSlider.ResetToDefault(notify: false);
        if (elbowPitchSlider != null) elbowPitchSlider.ResetToDefault(notify: false);

        ApplyJointPose();
        ApplyGripperScale();
        UpdateAxesPositions();
        RefreshUI();
    }

    private void HandleJointSliderChanged(float _)
    {
        ApplyJointPose();
        UpdateAxesPositions();
        RefreshUI();
    }

    private void ApplyJointPose()
    {
        if (baseYawJoint != null)
            baseYawJoint.localRotation = Quaternion.Euler(0f, BaseYawAngle, 0f);
        if (shoulderPitchJoint != null)
            shoulderPitchJoint.localRotation = Quaternion.Euler(ShoulderPitchAngle, 0f, 0f);
        if (elbowPitchJoint != null)
            elbowPitchJoint.localRotation = Quaternion.Euler(ElbowPitchAngle, 0f, 0f);
    }

    private void ApplyGripperScale()
    {
        if (gripperClawJoint == null) return;
        Transform fingerL = gripperClawJoint.Find("FingerL");
        Transform fingerR = gripperClawJoint.Find("FingerR");
        float offset = gripperClosed ? 0.055f : 0.115f;
        if (fingerL != null) fingerL.localPosition = new Vector3(-offset, 0.14f, 0f);
        if (fingerR != null) fingerR.localPosition = new Vector3(offset, 0.14f, 0f);
    }

    private void BuildAxisRenderers()
    {
        if (axisJointTargets == null || axisJointTargets.Length == 0) return;

        jointAxisLines = new LineRenderer[axisJointTargets.Length, 3];
        Color[] axisColors = { new Color(1f, 0.22f, 0.22f), new Color(0.22f, 0.95f, 0.35f), new Color(0.24f, 0.56f, 1f) };
        string[] axisNames = { "AxisX", "AxisY", "AxisZ" };

        Material mat = axisMaterial != null ? axisMaterial : new Material(Shader.Find("Universal Render Pipeline/Unlit"));

        for (int i = 0; i < axisJointTargets.Length; i++)
        {
            if (axisJointTargets[i] == null) continue;
            for (int a = 0; a < 3; a++)
            {
                GameObject lineGo = new GameObject($"Joint{i}_{axisNames[a]}");
                lineGo.transform.SetParent(transform, false);
                var lr = lineGo.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.startWidth = 0.020f;
                lr.endWidth = 0.008f;
                lr.material = mat;
                lr.startColor = axisColors[a];
                lr.endColor = axisColors[a];
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                jointAxisLines[i, a] = lr;
            }
        }
    }

    private void UpdateAxesPositions()
    {
        if (jointAxisLines == null || axisJointTargets == null) return;

        for (int i = 0; i < axisJointTargets.Length; i++)
        {
            Transform joint = axisJointTargets[i];
            if (joint == null) continue;

            Vector3 origin = joint.position;
            Vector3 dirX = showLocalAxes ? joint.right : Vector3.right;
            Vector3 dirY = showLocalAxes ? joint.up : Vector3.up;
            Vector3 dirZ = showLocalAxes ? joint.forward : Vector3.forward;

            SetAxisLine(jointAxisLines[i, 0], origin, origin + dirX * axisLength);
            SetAxisLine(jointAxisLines[i, 1], origin, origin + dirY * axisLength);
            SetAxisLine(jointAxisLines[i, 2], origin, origin + dirZ * axisLength);
        }
    }

    private static void SetAxisLine(LineRenderer lr, Vector3 start, Vector3 end)
    {
        if (lr == null) return;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
    }

    private void RefreshUI()
    {
        if (axisSpaceToggleButton != null)
        {
            axisSpaceToggleButton.SetVisualState(
                showLocalAxes ? "<b>AXES: LOCAL SPACE</b>" : "<b>AXES: WORLD SPACE</b>",
                showLocalAxes
                    ? "[E] Switch Joint Coordinate Gizmos to World Space (Fixed XYZ)"
                    : "[E] Switch Joint Coordinate Gizmos to Local Space (Parent-Inherited XYZ)",
                showLocalAxes ? new Color(0.16f, 0.78f, 0.94f) : new Color(0.92f, 0.58f, 0.14f)
            );
        }

        if (gripperToggleButton != null)
        {
            gripperToggleButton.SetVisualState(
                gripperClosed ? "<b>CLAW: CLOSED</b>" : "<b>CLAW: OPEN</b>",
                gripperClosed ? "[E] Open Robot Gripper Claw" : "[E] Close Robot Gripper Claw",
                gripperClosed ? new Color(0.86f, 0.34f, 0.68f) : new Color(0.18f, 0.80f, 0.54f)
            );
        }

        if (resetPoseButton != null)
        {
            resetPoseButton.SetVisualState(
                "<b>RESET POSE</b>",
                "[E] Reset Robot Arm Hierarchy to Home Pose",
                new Color(0.76f, 0.24f, 0.26f)
            );
        }

        if (readoutText != null)
        {
            Vector3 tipWorld = gripperClawJoint != null ? gripperClawJoint.position : transform.position;
            string spaceBadge = showLocalAxes
                ? "<color=#38BDF8><b>LOCAL AXES</b></color> (Rotate with Parent)"
                : "<color=#FBBF24><b>WORLD AXES</b></color> (Global Fixed XYZ)";
            readoutText.text =
                "<b>ROBOT ARM — SCENE GRAPH HIERARCHY</b>\n" +
                $"Base: <b>{BaseYawAngle:F0}°</b>  |  Shoulder: <b>{ShoulderPitchAngle:F0}°</b>  |  Elbow: <b>{ElbowPitchAngle:F0}°</b>\n" +
                $"Mode: {spaceBadge}\n" +
                $"<size=78%>End-Effector World Pos: ({tipWorld.x:F2}, {tipWorld.y:F2}, {tipWorld.z:F2})</size>";
        }
    }
}
