using TMPro;
using UnityEngine;

public class ColorTemperatureStation : MonoBehaviour
{
    public enum KelvinPreset
    {
        Candle1800K = 0,
        Tungsten3200K = 1,
        Daylight5500K = 2,
        CoolSky9000K = 3
    }

    [Header("Light & Visual References")]
    [SerializeField] private Light lampPointLight;
    [SerializeField] private Renderer crystalColumnRenderer;
    [SerializeField] private TMP_Text readoutText;

    [Header("Interactive Buttons")]
    [SerializeField] private LivingRoomLabButton kelvinCycleButton;
    [SerializeField] private LivingRoomLabButton attenuationToggleButton;

    [Header("Attenuation Settings")]
    [SerializeField] private float lowFalloffRange = 4.0f;
    [SerializeField] private float wideRange = 12.0f;

    private KelvinPreset currentPreset = KelvinPreset.Daylight5500K;
    private bool wideRangeActive = true;
    private MaterialPropertyBlock columnBlock;

    public KelvinPreset CurrentPreset => currentPreset;
    public bool WideRangeActive => wideRangeActive;
    public float CurrentRange => wideRangeActive ? wideRange : lowFalloffRange;

    private void Awake()
    {
        columnBlock = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        if (kelvinCycleButton != null) kelvinCycleButton.OnPressed += CycleKelvinPreset;
        if (attenuationToggleButton != null) attenuationToggleButton.OnPressed += ToggleAttenuationRange;
        WeatherAndParticleManager.OnZoneTransition += HandleZoneTransition;
    }

    private void OnDisable()
    {
        if (kelvinCycleButton != null) kelvinCycleButton.OnPressed -= CycleKelvinPreset;
        if (attenuationToggleButton != null) attenuationToggleButton.OnPressed -= ToggleAttenuationRange;
        WeatherAndParticleManager.OnZoneTransition -= HandleZoneTransition;
    }

    private void Start()
    {
        ResetToDefault();
    }

    public void CycleKelvinPreset()
    {
        currentPreset = (KelvinPreset)(((int)currentPreset + 1) % 4);
        ApplyLighting();
    }

    public void ToggleAttenuationRange()
    {
        wideRangeActive = !wideRangeActive;
        ApplyLighting();
    }

    public void ResetToDefault()
    {
        currentPreset = KelvinPreset.Daylight5500K;
        wideRangeActive = true;
        ApplyLighting();
    }

    private void ApplyLighting()
    {
        GetPresetData(currentPreset, out int kelvin, out string label, out Color rgb);
        float range = wideRangeActive ? wideRange : lowFalloffRange;
        float intensity = wideRangeActive ? 6.5f : 3.2f;

        if (lampPointLight != null)
        {
            lampPointLight.color = rgb;
            lampPointLight.range = range;
            lampPointLight.intensity = intensity;
        }

        if (crystalColumnRenderer != null && columnBlock != null)
        {
            crystalColumnRenderer.GetPropertyBlock(columnBlock);
            columnBlock.SetColor("_BaseColor", rgb);
            columnBlock.SetColor("_EmissionColor", rgb * (wideRangeActive ? 2.8f : 1.6f));
            crystalColumnRenderer.SetPropertyBlock(columnBlock);
        }

        if (readoutText != null)
        {
            string hex = ColorUtility.ToHtmlStringRGB(rgb);
            readoutText.text =
                $"<b>COLOR TEMP & ATTENUATION</b>\n" +
                $"<color=#{hex}><b>{kelvin}K — {label}</b></color>\n" +
                $"<size=80%>RGB: ({rgb.r:F2}, {rgb.g:F2}, {rgb.b:F2})\n" +
                $"Range: <b>{range:F0}m</b> ({(wideRangeActive ? "Wide" : "Low Falloff")})</size>";
        }

        if (kelvinCycleButton != null)
        {
            kelvinCycleButton.SetVisualState(
                $"<b>KELVIN: {kelvin}K</b>",
                $"[E] Cycle Color Temperature (Current: {kelvin}K {label})",
                rgb
            );
        }

        if (attenuationToggleButton != null)
        {
            attenuationToggleButton.SetVisualState(
                wideRangeActive ? "<b>RANGE: 12m WIDE</b>" : "<b>RANGE: 4m FALLOFF</b>",
                wideRangeActive ? "[E] Switch to Low Falloff (4m Range)" : "[E] Switch to Wide Attenuation (12m Range)",
                wideRangeActive ? new Color(0.14f, 0.78f, 0.56f) : new Color(0.88f, 0.52f, 0.16f)
            );
        }
    }

    private static void GetPresetData(KelvinPreset preset, out int kelvin, out string label, out Color rgb)
    {
        switch (preset)
        {
            case KelvinPreset.Candle1800K:
                kelvin = 1800; label = "Candlelight"; rgb = new Color(1.00f, 0.54f, 0.16f); break;
            case KelvinPreset.Tungsten3200K:
                kelvin = 3200; label = "Warm Tungsten"; rgb = new Color(1.00f, 0.78f, 0.48f); break;
            case KelvinPreset.Daylight5500K:
                kelvin = 5500; label = "Daylight"; rgb = new Color(1.00f, 0.97f, 0.93f); break;
            default:
                kelvin = 9000; label = "Cool Sky Blue"; rgb = new Color(0.68f, 0.84f, 1.00f); break;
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
