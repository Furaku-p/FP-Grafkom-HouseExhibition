using UnityEngine;
using UnityEngine.InputSystem;

public class WallPanelResetButton : MonoBehaviour, IInteractable
{
    [SerializeField] private WeatherWallControlPanel ownerPanel;
    [SerializeField] private Transform buttonCap;

    private Vector3 capRestPos;
    private float pressTimer;

    private void Awake()
    {
        if (ownerPanel == null) ownerPanel = GetComponentInParent<WeatherWallControlPanel>();
        if (buttonCap != null) capRestPos = buttonCap.localPosition;
    }

    private void Update()
    {
        if (pressTimer > 0f && buttonCap != null)
        {
            pressTimer = Mathf.MoveTowards(pressTimer, 0f, Time.deltaTime * 4f);
            buttonCap.localPosition = capRestPos + new Vector3(0f, 0f, pressTimer * 0.04f);
        }
    }

    public void Interact()
    {
        pressTimer = 1f;
        if (ownerPanel == null) ownerPanel = GetComponentInParent<WeatherWallControlPanel>();
        ownerPanel?.ResetAllToDefault();
    }

    public string GetPromptText()
    {
        return "[E] Reset All Weather & Particle Sliders to Default";
    }
}

public class WeatherWallControlPanel : MonoBehaviour
{
    [Header("Sliders")]
    [SerializeField] private WallParameterSlider emissionSlider;
    [SerializeField] private WallParameterSlider sizeSlider;
    [SerializeField] private WallParameterSlider speedSlider;
    [SerializeField] private WallParameterSlider fogDensitySlider;

    [Header("References")]
    [SerializeField] private PlayerInteraction playerInteraction;
    [SerializeField] private HandItemSystem handItemSystem;

    private void Awake()
    {
        if (playerInteraction == null) playerInteraction = Object.FindAnyObjectByType<PlayerInteraction>();
        if (handItemSystem == null) handItemSystem = Object.FindAnyObjectByType<HandItemSystem>();
    }

    private void Start()
    {
        emissionSlider?.Initialize(this);
        sizeSlider?.Initialize(this);
        speedSlider?.Initialize(this);
        fogDensitySlider?.Initialize(this);
        PushAllParametersToManager();
    }

    private void Update()
    {
        // Support smooth Left-Click dragging along any aimed 3D slider track when cursor is locked and hands are free
        if (Cursor.lockState != CursorLockMode.Locked || playerInteraction == null)
        {
            return;
        }

        if (handItemSystem != null && handItemSystem.HasItem)
        {
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.leftButton.isPressed && playerInteraction.CurrentInteractable is WallParameterSlider activeSlider)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Transform track = activeSlider.TrackTransform;
            Plane sliderPlane = new Plane(-track.forward, track.position);

            if (sliderPlane.Raycast(ray, out float enter) && enter > 0f && enter < 5f)
            {
                Vector3 hitWorld = ray.GetPoint(enter);
                Vector3 localHit = track.InverseTransformPoint(hitWorld);
                float halfW = Mathf.Max(0.05f, activeSlider.TrackHalfWidth);
                float t = Mathf.InverseLerp(-halfW, halfW, localHit.x);
                activeSlider.SetNormalizedValue(t);
            }
        }
        else if (mouse.leftButton.wasPressedThisFrame && playerInteraction.CurrentInteractable is WallPanelResetButton resetBtn)
        {
            resetBtn.Interact();
        }
    }

    public void NotifyParameterChanged(WallParameterSlider.ParameterType type, float value)
    {
        WeatherAndParticleManager mgr = WeatherAndParticleManager.Instance;
        if (mgr == null) return;

        switch (type)
        {
            case WallParameterSlider.ParameterType.EmissionRate:
                mgr.SetEmissionMultiplier(value);
                break;
            case WallParameterSlider.ParameterType.ParticleSize:
                mgr.SetSizeMultiplier(value);
                break;
            case WallParameterSlider.ParameterType.FallSpeed:
                mgr.SetSpeedMultiplier(value);
                break;
            case WallParameterSlider.ParameterType.FogDensity:
                mgr.SetFogDensitySetting(value);
                break;
        }
    }

    public void ResetAllToDefault()
    {
        emissionSlider?.ResetToDefault();
        sizeSlider?.ResetToDefault();
        speedSlider?.ResetToDefault();
        fogDensitySlider?.ResetToDefault();
        PushAllParametersToManager();
    }

    private void PushAllParametersToManager()
    {
        WeatherAndParticleManager mgr = WeatherAndParticleManager.Instance;
        if (mgr == null) return;

        if (emissionSlider != null) mgr.SetEmissionMultiplier(emissionSlider.CurrentValue);
        if (sizeSlider != null) mgr.SetSizeMultiplier(sizeSlider.CurrentValue);
        if (speedSlider != null) mgr.SetSpeedMultiplier(speedSlider.CurrentValue);
        if (fogDensitySlider != null) mgr.SetFogDensitySetting(fogDensitySlider.CurrentValue);
    }
}
