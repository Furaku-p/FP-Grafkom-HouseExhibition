using UnityEngine;
using UnityEngine.InputSystem;

public class LightingControlWall : MonoBehaviour
{
    [Header("Scene Lights")]
    [SerializeField] private Light directionalSunLight;
    [SerializeField] private Light shadowDemoSpotLight;
    [SerializeField] private Light[] livingRoomCeilingLights;

    [Header("Wall Controls")]
    [SerializeField] private LivingRoomLabButton roomAndSunToggleButton;
    [SerializeField] private LivingRoomLabButton shadowTypeButton;
    [SerializeField] private LivingRoomLabSlider sunAngleSlider;
    [SerializeField] private LivingRoomLabSlider shadowBiasSlider;
    [SerializeField] private LivingRoomLabButton resetButton;

    [Header("Defaults")]
    [SerializeField] private float defaultSunIntensity = 1.25f;
    [SerializeField] private float defaultSpotIntensity = 14f;
    [SerializeField] private float defaultCeilingIntensity = 2.4f;
    [SerializeField] private float defaultAmbientIntensity = 1.0f;

    private bool roomLightsOn = true;
    private LightShadows currentShadowType = LightShadows.Soft;
    private float currentSunAngle = 48f;
    private float currentShadowBias = 0.05f;

    private PlayerInteraction playerInteraction;
    private HandItemSystem handItemSystem;

    public bool RoomLightsOn => roomLightsOn;
    public LightShadows CurrentShadowType => currentShadowType;
    public float CurrentSunAngle => currentSunAngle;
    public float CurrentShadowBias => currentShadowBias;

    private void Awake()
    {
        playerInteraction = Object.FindAnyObjectByType<PlayerInteraction>();
        handItemSystem = Object.FindAnyObjectByType<HandItemSystem>();

        if (directionalSunLight == null)
        {
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (l.type == LightType.Directional)
                {
                    directionalSunLight = l;
                    break;
                }
            }
        }

        if (directionalSunLight != null)
        {
            defaultSunIntensity = directionalSunLight.intensity > 0.1f ? directionalSunLight.intensity : 1.25f;
        }
        defaultAmbientIntensity = RenderSettings.ambientIntensity;
    }

    private void OnEnable()
    {
        if (roomAndSunToggleButton != null) roomAndSunToggleButton.OnPressed += ToggleRoomAndSunlight;
        if (shadowTypeButton != null) shadowTypeButton.OnPressed += CycleShadowType;
        if (sunAngleSlider != null) sunAngleSlider.OnValueChanged += SetSunAngle;
        if (shadowBiasSlider != null) shadowBiasSlider.OnValueChanged += SetShadowBias;
        if (resetButton != null) resetButton.OnPressed += ResetToDefault;
        WeatherAndParticleManager.OnZoneTransition += HandleZoneTransition;
    }

    private void OnDisable()
    {
        if (roomAndSunToggleButton != null) roomAndSunToggleButton.OnPressed -= ToggleRoomAndSunlight;
        if (shadowTypeButton != null) shadowTypeButton.OnPressed -= CycleShadowType;
        if (sunAngleSlider != null) sunAngleSlider.OnValueChanged -= SetSunAngle;
        if (shadowBiasSlider != null) shadowBiasSlider.OnValueChanged -= SetShadowBias;
        if (resetButton != null) resetButton.OnPressed -= ResetToDefault;
        WeatherAndParticleManager.OnZoneTransition -= HandleZoneTransition;
    }

    private void Start()
    {
        ResetToDefault();
    }

    private void Update()
    {
        if (Cursor.lockState != CursorLockMode.Locked || playerInteraction == null) return;
        if (handItemSystem != null && handItemSystem.HasItem) return;

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.leftButton.isPressed && playerInteraction.CurrentInteractable is LivingRoomLabSlider slider &&
            (slider == sunAngleSlider || slider == shadowBiasSlider))
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Transform track = slider.TrackTransform;
            Plane p = new Plane(-track.forward, track.position);
            if (p.Raycast(ray, out float enter) && enter > 0f && enter < 5f)
            {
                Vector3 localHit = track.InverseTransformPoint(ray.GetPoint(enter));
                float t = Mathf.InverseLerp(-slider.TrackHalfWidth, slider.TrackHalfWidth, localHit.x);
                slider.SetNormalizedValue(t);
            }
        }
        else if (mouse.leftButton.wasPressedThisFrame && playerInteraction.CurrentInteractable is LivingRoomLabButton btn &&
            (btn == roomAndSunToggleButton || btn == shadowTypeButton || btn == resetButton))
        {
            btn.Interact();
        }
    }

    public void ToggleRoomAndSunlight()
    {
        SetRoomAndSunlight(!roomLightsOn);
    }

    public void SetRoomAndSunlight(bool brightOn)
    {
        roomLightsOn = brightOn;

        if (livingRoomCeilingLights != null)
        {
            for (int i = 0; i < livingRoomCeilingLights.Length; i++)
            {
                if (livingRoomCeilingLights[i] != null)
                {
                    livingRoomCeilingLights[i].enabled = brightOn;
                    livingRoomCeilingLights[i].intensity = defaultCeilingIntensity;
                }
            }
        }

        if (directionalSunLight != null)
        {
            directionalSunLight.intensity = brightOn ? defaultSunIntensity : 0.04f;
        }

        // Keep the indoor Shadow Demo Spot Light slightly brighter in Dark Lab mode so shadows & specular pop!
        if (shadowDemoSpotLight != null)
        {
            shadowDemoSpotLight.intensity = brightOn ? defaultSpotIntensity : defaultSpotIntensity * 1.45f;
        }

        RenderSettings.ambientIntensity = brightOn ? defaultAmbientIntensity : 0.14f;

        if (roomAndSunToggleButton != null)
        {
            roomAndSunToggleButton.SetVisualState(
                brightOn ? "<b>ROOM & SUN: DAYTIME</b>" : "<b>ROOM & SUN: DARK LAB</b>",
                brightOn ? "[E] Switch to Dark Lab Mode (Dim Room & Sun)" : "[E] Restore Bright Room & Sunlight",
                brightOn ? new Color(0.95f, 0.68f, 0.12f) : new Color(0.20f, 0.28f, 0.44f)
            );
        }
    }

    public void CycleShadowType()
    {
        LightShadows next = currentShadowType switch
        {
            LightShadows.None => LightShadows.Hard,
            LightShadows.Hard => LightShadows.Soft,
            _ => LightShadows.None
        };
        SetShadowType(next);
    }

    public void SetShadowType(LightShadows shadowType)
    {
        currentShadowType = shadowType;

        if (directionalSunLight != null) directionalSunLight.shadows = shadowType;
        if (shadowDemoSpotLight != null) shadowDemoSpotLight.shadows = shadowType;

        string label = shadowType switch
        {
            LightShadows.None => "NO SHADOWS",
            LightShadows.Hard => "HARD SHADOWS",
            _ => "SOFT SHADOWS"
        };

        if (shadowTypeButton != null)
        {
            shadowTypeButton.SetVisualState(
                $"<b>SHADOWS: {label}</b>",
                $"[E] Cycle Shadow Type (Current: {label})",
                shadowType == LightShadows.None
                    ? new Color(0.40f, 0.45f, 0.52f)
                    : shadowType == LightShadows.Hard
                        ? new Color(0.85f, 0.45f, 0.15f)
                        : new Color(0.16f, 0.65f, 0.88f)
            );
        }
    }

    public void SetSunAngle(float elevationDegrees)
    {
        currentSunAngle = Mathf.Clamp(elevationDegrees, 12f, 82f);

        if (directionalSunLight != null)
        {
            directionalSunLight.transform.rotation = Quaternion.Euler(currentSunAngle, -35f, 0f);
        }

        // Also swing the indoor shadow-caster demo Spot Light around the LivingRoom sculpture so shadows lengthen/shorten visibly indoors!
        if (shadowDemoSpotLight != null)
        {
            Vector3 pivot = new Vector3(3.2f, 0.9f, -2.6f);
            float rad = currentSunAngle * Mathf.Deg2Rad;
            float radius = 3.2f;
            float y = Mathf.Sin(rad) * radius + 0.9f;
            float horiz = Mathf.Cos(rad) * radius;
            shadowDemoSpotLight.transform.position = new Vector3(pivot.x + horiz * 0.85f, y, pivot.z - horiz * 0.52f);
            shadowDemoSpotLight.transform.LookAt(pivot);
        }
    }

    public void SetShadowBias(float bias)
    {
        currentShadowBias = Mathf.Clamp(bias, 0f, 0.25f);
        float normalBias = currentShadowBias <= 0.005f ? 0f : currentShadowBias * 0.4f;

        if (directionalSunLight != null)
        {
            directionalSunLight.shadowBias = currentShadowBias;
            directionalSunLight.shadowNormalBias = normalBias;
        }

        if (shadowDemoSpotLight != null)
        {
            shadowDemoSpotLight.shadowBias = currentShadowBias;
            shadowDemoSpotLight.shadowNormalBias = normalBias;
        }
    }

    public void ResetToDefault()
    {
        sunAngleSlider?.ResetToDefault(notify: false);
        shadowBiasSlider?.ResetToDefault(notify: false);

        SetRoomAndSunlight(true);
        SetShadowType(LightShadows.Soft);
        SetSunAngle(sunAngleSlider != null ? sunAngleSlider.DefaultValue : 48f);
        SetShadowBias(shadowBiasSlider != null ? shadowBiasSlider.DefaultValue : 0.05f);

        if (resetButton != null)
        {
            resetButton.SetVisualState(
                "<b>RESET LIGHTING LAB</b>",
                "[E] Reset Lighting, Sun Angle, Shadows & Bias to Default",
                new Color(0.85f, 0.25f, 0.25f)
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
