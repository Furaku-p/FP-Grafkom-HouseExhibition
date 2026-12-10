using UnityEngine;

public class ShadingComparisonStation : MonoBehaviour
{
    [Header("Orbiting Inspection Light")]
    [SerializeField] private Transform spotlightOrbitPivot;
    [SerializeField] private float orbitSpeed = 42f;
    [SerializeField] private LivingRoomLabButton orbitControlButton;

    private bool autoOrbit = true;
    private int manualStepIndex = 0;

    public bool AutoOrbit => autoOrbit;
    public int ManualStepIndex => manualStepIndex;

    private void OnEnable()
    {
        if (orbitControlButton != null) orbitControlButton.OnPressed += CycleLightMode;
        WeatherAndParticleManager.OnZoneTransition += HandleZoneTransition;
    }

    private void OnDisable()
    {
        if (orbitControlButton != null) orbitControlButton.OnPressed -= CycleLightMode;
        WeatherAndParticleManager.OnZoneTransition -= HandleZoneTransition;
    }

    private void Start()
    {
        ResetToDefault();
    }

    private void Update()
    {
        if (autoOrbit && spotlightOrbitPivot != null)
        {
            spotlightOrbitPivot.Rotate(Vector3.up, orbitSpeed * Time.deltaTime, Space.Self);
        }
    }

    public void CycleLightMode()
    {
        if (autoOrbit)
        {
            autoOrbit = false;
            manualStepIndex = 0;
            ApplyManualAngle();
        }
        else
        {
            manualStepIndex++;
            if (manualStepIndex >= 4)
            {
                autoOrbit = true;
                manualStepIndex = 0;
            }
            else
            {
                ApplyManualAngle();
            }
        }
        UpdateButtonVisual();
    }

    public void ResetToDefault()
    {
        autoOrbit = true;
        manualStepIndex = 0;
        if (spotlightOrbitPivot != null)
        {
            spotlightOrbitPivot.localRotation = Quaternion.identity;
        }
        UpdateButtonVisual();
    }

    private void ApplyManualAngle()
    {
        if (spotlightOrbitPivot == null) return;
        float[] angles = new[] { 0f, 55f, 135f, 230f };
        float yaw = angles[manualStepIndex % angles.Length];
        spotlightOrbitPivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private void UpdateButtonVisual()
    {
        if (orbitControlButton == null) return;

        if (autoOrbit)
        {
            orbitControlButton.SetVisualState(
                "<b>LIGHT: AUTO-ORBIT</b>",
                "[E] Pause Orbit & Step Inspection Spotlight Angle",
                new Color(0.14f, 0.72f, 0.88f)
            );
        }
        else
        {
            orbitControlButton.SetVisualState(
                $"<b>LIGHT ANGLE: STEP {manualStepIndex + 1}/4</b>",
                "[E] Step Spotlight Angle (or resume Auto-Orbit)",
                new Color(0.92f, 0.60f, 0.14f)
            );
        }
    }

    private void HandleZoneTransition(string previousZone, string newZone)
    {
        if (previousZone == "Living Room" && newZone != "Living Room")
        {
            ResetToDefault();
        }
    }
}
