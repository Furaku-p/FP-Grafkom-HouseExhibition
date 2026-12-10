using System;
using TMPro;
using UnityEngine;

public class WallParameterSlider : MonoBehaviour, IInteractable
{
    public enum ParameterType
    {
        EmissionRate = 0,
        ParticleSize = 1,
        FallSpeed = 2,
        FogDensity = 3
    }

    [Header("Slider Config")]
    [SerializeField] private ParameterType parameterType = ParameterType.EmissionRate;
    [SerializeField] private string label = "Emission Rate";
    [SerializeField] private float minValue = 0.1f;
    [SerializeField] private float maxValue = 2.0f;
    [SerializeField] private float defaultValue = 1.0f;
    [SerializeField] private int stepCount = 5;
    [SerializeField] private string valueFormat = "P0";

    [Header("Visual Track & Knob")]
    [SerializeField] private Transform trackTransform;
    [SerializeField] private Transform knobTransform;
    [SerializeField] private float trackHalfWidth = 0.42f;
    [SerializeField] private TMP_Text valueReadoutText;

    private float currentValue;
    private WeatherWallControlPanel ownerPanel;

    public ParameterType Type => parameterType;
    public float CurrentValue => currentValue;
    public float MinValue => minValue;
    public float MaxValue => maxValue;
    public float DefaultValue => defaultValue;
    public Transform TrackTransform => trackTransform != null ? trackTransform : transform;
    public float TrackHalfWidth => trackHalfWidth;

    private void Awake()
    {
        ownerPanel = GetComponentInParent<WeatherWallControlPanel>();
        currentValue = defaultValue;
        UpdateVisuals();
    }

    public void Initialize(WeatherWallControlPanel panel)
    {
        ownerPanel = panel;
        ResetToDefault();
    }

    public void Interact()
    {
        // Step smoothly through discrete increments on [E], wrapping from max back to min
        float t = Mathf.InverseLerp(minValue, maxValue, currentValue);
        float step = 1f / Mathf.Max(1, stepCount - 1);
        float nextT = t + step;
        if (nextT > 1.01f)
        {
            nextT = 0f;
        }
        SetNormalizedValue(Mathf.Clamp01(nextT));
    }

    public string GetPromptText()
    {
        return $"[E] Step / [Hold LMB] Slide — {label}: {FormatValue(currentValue)}";
    }

    public void SetNormalizedValue(float normalizedT)
    {
        float clampedT = Mathf.Clamp01(normalizedT);
        SetValue(Mathf.Lerp(minValue, maxValue, clampedT));
    }

    public void SetValue(float value)
    {
        currentValue = Mathf.Clamp(value, minValue, maxValue);
        UpdateVisuals();

        if (ownerPanel == null)
        {
            ownerPanel = GetComponentInParent<WeatherWallControlPanel>();
        }
        ownerPanel?.NotifyParameterChanged(parameterType, currentValue);
    }

    public void ResetToDefault()
    {
        currentValue = Mathf.Clamp(defaultValue, minValue, maxValue);
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        float t = Mathf.InverseLerp(minValue, maxValue, currentValue);

        if (knobTransform != null)
        {
            float localX = Mathf.Lerp(-trackHalfWidth, trackHalfWidth, t);
            Vector3 p = knobTransform.localPosition;
            knobTransform.localPosition = new Vector3(localX, p.y, p.z);
        }

        if (valueReadoutText != null)
        {
            valueReadoutText.text = $"{label}: <color=#FBBF24><b>{FormatValue(currentValue)}</b></color>";
        }
    }

    private string FormatValue(float val)
    {
        if (valueFormat == "P0") return $"{Mathf.RoundToInt(val * 100f)}%";
        if (valueFormat == "X1") return $"{val:F1}x";
        return val.ToString("F2");
    }
}
