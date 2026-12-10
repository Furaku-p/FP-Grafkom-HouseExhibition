using TMPro;
using UnityEngine;

public class WeatherPresetPedestal : MonoBehaviour, IInteractable
{
    [Header("Preset Configuration")]
    [SerializeField] private WeatherAndParticleManager.WeatherState presetState = WeatherAndParticleManager.WeatherState.ClearSky;
    [SerializeField] private string presetDisplayName = "Clear Sky";
    [SerializeField] private string presetShortHint = "Reset all weather";

    [Header("3D Topper Visuals")]
    [SerializeField] private Transform topperPivot;
    [SerializeField] private Light topperLight;
    [SerializeField] private TMP_Text nameplateText;
    [SerializeField] private Color activeLightColor = Color.white;
    [SerializeField] private float idleLightIntensity = 0.8f;
    [SerializeField] private float activeLightIntensity = 2.6f;
    [SerializeField] private float topperSpinSpeed = 28f;
    [SerializeField] private float topperBobAmplitude = 0.045f;

    private Vector3 topperBasePos;
    private bool isPresetActive;

    public WeatherAndParticleManager.WeatherState PresetState => presetState;
    public bool IsPresetActive => isPresetActive;

    private void Awake()
    {
        if (topperPivot != null)
        {
            topperBasePos = topperPivot.localPosition;
        }
    }

    private void Start()
    {
        if (WeatherAndParticleManager.Instance != null)
        {
            RefreshVisualState(WeatherAndParticleManager.Instance.CurrentWeatherState);
        }
        else
        {
            RefreshVisualState(WeatherAndParticleManager.WeatherState.ClearSky);
        }
    }

    private void Update()
    {
        if (topperPivot == null) return;

        float speedMult = isPresetActive ? 2.2f : 0.7f;
        float bob = Mathf.Sin(Time.time * 2.2f) * topperBobAmplitude;
        topperPivot.localPosition = topperBasePos + new Vector3(0f, bob, 0f);
        topperPivot.Rotate(Vector3.up, topperSpinSpeed * speedMult * Time.deltaTime, Space.Self);
    }

    public void Interact()
    {
        if (WeatherAndParticleManager.Instance != null)
        {
            WeatherAndParticleManager.Instance.ToggleWeatherState(presetState);
        }
    }

    public string GetPromptText()
    {
        if (presetState == WeatherAndParticleManager.WeatherState.ClearSky)
        {
            return isPresetActive
                ? $"[E] {presetDisplayName} (Active — All Weather Cleared)"
                : $"[E] Activate {presetDisplayName} ({presetShortHint})";
        }

        return isPresetActive
            ? $"[E] Stop {presetDisplayName} (Currently Active)"
            : $"[E] Toggle {presetDisplayName} ({presetShortHint})";
    }

    public void RefreshVisualState(WeatherAndParticleManager.WeatherState activeState)
    {
        isPresetActive = activeState == presetState;

        if (topperLight != null)
        {
            topperLight.color = activeLightColor;
            topperLight.intensity = isPresetActive ? activeLightIntensity : idleLightIntensity;
        }

        if (nameplateText != null)
        {
            string badge = isPresetActive ? "<color=#34D399>● ACTIVE</color>" : "<color=#94A3B8>○ STANDBY</color>";
            nameplateText.text = $"<b>{presetDisplayName.ToUpperInvariant()}</b>\n<size=78%>{badge}</size>";
        }
    }
}
