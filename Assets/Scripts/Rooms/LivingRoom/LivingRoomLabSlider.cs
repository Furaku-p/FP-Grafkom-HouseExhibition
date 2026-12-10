using System;
using TMPro;
using UnityEngine;

public class LivingRoomLabSlider : MonoBehaviour, IInteractable
{
    [Header("Slider Config")]
    [SerializeField] private string label = "Parameter";
    [SerializeField] private float minValue = 0f;
    [SerializeField] private float maxValue = 1f;
    [SerializeField] private float defaultValue = 0.5f;
    [SerializeField] private int stepCount = 6;
    [SerializeField] private string valueFormat = "F2";
    [SerializeField] private string suffix = "";

    [Header("Visual Track & Knob")]
    [SerializeField] private Transform trackTransform;
    [SerializeField] private Transform knobTransform;
    [SerializeField] private float trackHalfWidth = 0.42f;
    [SerializeField] private TMP_Text valueReadoutText;

    private float currentValue;

    public event Action<float> OnValueChanged;

    public float CurrentValue => currentValue;
    public float DefaultValue => defaultValue;
    public Transform TrackTransform => trackTransform != null ? trackTransform : transform;
    public float TrackHalfWidth => trackHalfWidth;

    private void Awake()
    {
        currentValue = Mathf.Clamp(defaultValue, minValue, maxValue);
        UpdateVisuals();
    }

    public void Interact()
    {
        float t = Mathf.InverseLerp(minValue, maxValue, currentValue);
        float step = 1f / Mathf.Max(1, stepCount - 1);
        float nextT = t + step;
        if (nextT > 1.01f) nextT = 0f;
        SetNormalizedValue(Mathf.Clamp01(nextT));
    }

    public string GetPromptText()
    {
        return $"[E] Step / [Hold LMB] Slide — {label}: {currentValue.ToString(valueFormat)}{suffix}";
    }

    public void SetNormalizedValue(float normalizedT)
    {
        SetValue(Mathf.Lerp(minValue, maxValue, Mathf.Clamp01(normalizedT)));
    }

    public void SetValue(float value)
    {
        currentValue = Mathf.Clamp(value, minValue, maxValue);
        UpdateVisuals();
        OnValueChanged?.Invoke(currentValue);
    }

    public void ResetToDefault(bool notify = true)
    {
        currentValue = Mathf.Clamp(defaultValue, minValue, maxValue);
        UpdateVisuals();
        if (notify) OnValueChanged?.Invoke(currentValue);
    }

    private void UpdateVisuals()
    {
        float t = Mathf.InverseLerp(minValue, maxValue, currentValue);
        if (knobTransform != null)
        {
            Vector3 p = knobTransform.localPosition;
            knobTransform.localPosition = new Vector3(Mathf.Lerp(-trackHalfWidth, trackHalfWidth, t), p.y, p.z);
        }

        if (valueReadoutText != null)
        {
            valueReadoutText.text = $"{label}: <color=#FBBF24><b>{currentValue.ToString(valueFormat)}{suffix}</b></color>";
        }
    }
}
