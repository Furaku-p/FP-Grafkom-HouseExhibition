using TMPro;
using UnityEngine;

/// <summary>
/// South-Wall Playroom 3-lane race track visually comparing keyframe interpolation curves:
/// Lane 1 Linear (<see cref="Vector3.Lerp"/>), Lane 2 Ease-In/Out (<see cref="Mathf.SmoothStep"/>),
/// and Lane 3 C¹-continuous cubic Catmull-Rom Spline with <see cref="Quaternion.Slerp"/> banking.
/// </summary>
public class InterpolationRaceStation : ExhibitionStationBase
{
    [Header("3 Shuttles (Linear, Smoothstep, Catmull-Rom + Slerp)")]
    [SerializeField] private Transform linearShuttle;
    [SerializeField] private Transform smoothstepShuttle;
    [SerializeField] private Transform splineShuttle;

    [Header("Track Visualization Lines")]
    [SerializeField] private LineRenderer linearPathLine;
    [SerializeField] private LineRenderer splinePathLine;

    [Header("Race Waypoints (Local Space per Lane)")]
    [SerializeField] private Vector3[] baseWaypoints =
    {
        new Vector3(-2.85f, 0.96f, 0.0f),
        new Vector3(-0.95f, 1.48f, 0.34f),
        new Vector3( 0.95f, 1.02f, -0.34f),
        new Vector3( 2.85f, 1.40f, 0.0f)
    };
    [SerializeField] private float laneSpacingZ = 0.56f;
    [SerializeField] private float raceDuration = 5.0f;

    [Header("Controls & Readout")]
    [SerializeField] private LivingRoomLabButton launchRaceButton;
    [SerializeField] private LivingRoomLabButton toggleCurvesButton;
    [SerializeField] private LivingRoomLabButton resetRaceButton;
    [SerializeField] private TMP_Text raceReadoutText;

    private bool isRacing = false;
    private bool showCurves = true;
    private float raceElapsed = 0f;

    protected override string OwnerZoneName => "Playroom";
    public bool IsRacing => isRacing;
    public bool ShowCurves => showCurves;
    public float NormalizedProgress => Mathf.Clamp01(raceElapsed / Mathf.Max(0.1f, raceDuration));

    protected override void OnEnable()
    {
        base.OnEnable();
        if (launchRaceButton != null) launchRaceButton.OnPressed += LaunchOrReplayRace;
        if (toggleCurvesButton != null) toggleCurvesButton.OnPressed += ToggleCurveVisualization;
        if (resetRaceButton != null) resetRaceButton.OnPressed += ResetToDefault;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (launchRaceButton != null) launchRaceButton.OnPressed -= LaunchOrReplayRace;
        if (toggleCurvesButton != null) toggleCurvesButton.OnPressed -= ToggleCurveVisualization;
        if (resetRaceButton != null) resetRaceButton.OnPressed -= ResetToDefault;
    }

    private void Start()
    {
        BuildPathVisuals();
        ResetToDefault();
    }

    private void Update()
    {
        if (!stationActive || !isRacing) return;

        raceElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(raceElapsed / Mathf.Max(0.1f, raceDuration));
        EvaluateShuttles(t);

        if (t >= 1f)
        {
            isRacing = false;
            RefreshUI();
        }
    }

    public void LaunchOrReplayRace()
    {
        raceElapsed = 0f;
        isRacing = true;
        EvaluateShuttles(0f);
        RefreshUI();
    }

    public void ToggleCurveVisualization()
    {
        showCurves = !showCurves;
        if (linearPathLine != null) linearPathLine.enabled = showCurves;
        if (splinePathLine != null) splinePathLine.enabled = showCurves;
        RefreshUI();
    }

    public override void ResetToDefault()
    {
        isRacing = false;
        raceElapsed = 0f;
        showCurves = true;
        if (linearPathLine != null) linearPathLine.enabled = true;
        if (splinePathLine != null) splinePathLine.enabled = true;
        EvaluateShuttles(0f);
        RefreshUI();
    }

    private void EvaluateShuttles(float globalT)
    {
        if (baseWaypoints == null || baseWaypoints.Length < 4) return;

        int segCount = baseWaypoints.Length - 1;
        float scaled = globalT * segCount;
        int seg = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, segCount - 1);
        float localT = Mathf.Clamp01(scaled - seg);

        // Lane 1 (+Z back): Linear Vector3.Lerp — sharp corners, constant speed
        Vector3 linPos = Vector3.Lerp(baseWaypoints[seg], baseWaypoints[seg + 1], localT) + new Vector3(0f, 0f, laneSpacingZ);
        Vector3 linDir = (baseWaypoints[seg + 1] - baseWaypoints[seg]).normalized;
        if (linearShuttle != null)
        {
            linearShuttle.localPosition = linPos;
            if (linDir.sqrMagnitude > 0.001f) linearShuttle.localRotation = Quaternion.LookRotation(linDir, Vector3.up);
        }

        // Lane 2 (Center): Smoothstep ease-in / ease-out per segment
        float smoothT = Mathf.SmoothStep(0f, 1f, localT);
        Vector3 smPos = Vector3.Lerp(baseWaypoints[seg], baseWaypoints[seg + 1], smoothT);
        if (smoothstepShuttle != null)
        {
            smoothstepShuttle.localPosition = smPos;
            if (linDir.sqrMagnitude > 0.001f) smoothstepShuttle.localRotation = Quaternion.LookRotation(linDir, Vector3.up);
        }

        // Lane 3 (-Z front): Catmull-Rom Spline + Quaternion.Slerp natural banking
        Vector3 spPos = SampleCatmullRom(globalT) + new Vector3(0f, 0f, -laneSpacingZ);
        Vector3 spAhead = SampleCatmullRom(Mathf.Clamp01(globalT + 0.02f)) + new Vector3(0f, 0f, -laneSpacingZ);
        Vector3 tangent = (spAhead - spPos);
        if (splineShuttle != null)
        {
            splineShuttle.localPosition = spPos;
            if (tangent.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(tangent.normalized, Vector3.up);
                float bank = Mathf.Sin(globalT * Mathf.PI * 2f) * 24f;
                targetRot *= Quaternion.Euler(0f, 0f, bank);
                splineShuttle.localRotation = globalT <= 0.001f
                    ? targetRot
                    : Quaternion.Slerp(splineShuttle.localRotation, targetRot, Mathf.Clamp01(Time.deltaTime * 10f + 0.15f));
            }
        }
    }

    private Vector3 SampleCatmullRom(float globalT)
    {
        int segCount = baseWaypoints.Length - 1;
        float scaled = Mathf.Clamp01(globalT) * segCount;
        int i1 = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, segCount - 1);
        float t = Mathf.Clamp01(scaled - i1);

        int i0 = Mathf.Max(0, i1 - 1);
        int i2 = Mathf.Min(baseWaypoints.Length - 1, i1 + 1);
        int i3 = Mathf.Min(baseWaypoints.Length - 1, i1 + 2);

        return CatmullRom(baseWaypoints[i0], baseWaypoints[i1], baseWaypoints[i2], baseWaypoints[i3], t);
    }

    /// <summary>
    /// Evaluates a C¹-continuous Centripetal/Uniform Cubic Catmull-Rom Spline between control points
    /// <paramref name="p1"/> and <paramref name="p2"/> using neighboring tangents from <paramref name="p0"/> and <paramref name="p3"/>:
    /// <c>P(t) = 0.5 · [(2P1) + (-P0 + P2)t + (2P0 - 5P1 + 4P2 - P3)t² + (-P0 + 3P1 - 3P2 + P3)t³]</c>.
    /// </summary>
    private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3
        );
    }

    private void BuildPathVisuals()
    {
        if (baseWaypoints == null || baseWaypoints.Length < 4) return;

        if (linearPathLine != null)
        {
            linearPathLine.useWorldSpace = false;
            linearPathLine.positionCount = baseWaypoints.Length;
            for (int i = 0; i < baseWaypoints.Length; i++)
            {
                linearPathLine.SetPosition(i, baseWaypoints[i] + new Vector3(0f, 0f, laneSpacingZ));
            }
        }

        if (splinePathLine != null)
        {
            int samples = 48;
            splinePathLine.useWorldSpace = false;
            splinePathLine.positionCount = samples;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / (samples - 1);
                splinePathLine.SetPosition(i, SampleCatmullRom(t) + new Vector3(0f, 0f, -laneSpacingZ));
            }
        }
    }

    private void RefreshUI()
    {
        if (launchRaceButton != null)
        {
            launchRaceButton.SetVisualState(
                isRacing ? "<b>REPLAY RACE</b>" : "<b>LAUNCH RACE</b>",
                "[E] Launch 3-Lane Keyframe & Spline Interpolation Race",
                isRacing ? new Color(0.95f, 0.58f, 0.14f) : new Color(0.16f, 0.84f, 0.52f)
            );
        }

        if (toggleCurvesButton != null)
        {
            toggleCurvesButton.SetVisualState(
                showCurves ? "<b>CURVES: VISIBLE</b>" : "<b>CURVES: HIDDEN</b>",
                showCurves ? "[E] Hide Linear & Catmull-Rom Trajectory Curves" : "[E] Show Trajectory Curves",
                showCurves ? new Color(0.18f, 0.70f, 0.94f) : new Color(0.36f, 0.40f, 0.48f)
            );
        }

        if (resetRaceButton != null)
        {
            resetRaceButton.SetVisualState("<b>RESET TRACK</b>", "[E] Reset Shuttles to Start Gate", new Color(0.76f, 0.24f, 0.26f));
        }

        if (raceReadoutText != null)
        {
            string status = isRacing
                ? "<color=#34D399><b>RACING...</b></color>"
                : (raceElapsed >= raceDuration ? "<color=#FBBF24><b>FINISHED — PRESS LAUNCH TO REPLAY</b></color>" : "<color=#38BDF8><b>READY AT START GATE</b></color>");
            raceReadoutText.text =
                "<b>KEYFRAME & SPLINE INTERPOLATION RACE</b>\n" +
                $"{status}\n" +
                "<size=78%><color=#F87171>L1: Linear Lerp</color>  •  <color=#FBBF24>L2: SmoothStep</color>  •  <color=#22D3EE>L3: Catmull-Rom + Slerp</color></size>";
        }
    }
}
