using UnityEngine;
using UnityEngine.InputSystem;

public class MaterialShowcaseStation : MonoBehaviour
{
    [Header("Showcase Sphere Renderers (Clay, NormalStone, BrushedSteel, Gold)")]
    [SerializeField] private Renderer matteClayRenderer;
    [SerializeField] private Renderer normalStoneRenderer;
    [SerializeField] private Renderer brushedSteelRenderer;
    [SerializeField] private Renderer polishedGoldRenderer;

    [Header("Wall Lab Controls")]
    [SerializeField] private LivingRoomLabSlider metallicSlider;
    [SerializeField] private LivingRoomLabSlider smoothnessSlider;
    [SerializeField] private LivingRoomLabButton normalMapToggleButton;
    [SerializeField] private LivingRoomLabButton resetButton;

    [Header("Normal Map Settings")]
    [SerializeField] private float normalMapStrength = 1.6f;

    private Material[] runtimeMaterials;
    private float[] defaultMetallics;
    private float[] defaultSmoothnesses;
    private bool normalMapEnabled = true;

    private PlayerInteraction playerInteraction;
    private HandItemSystem handItemSystem;

    public bool NormalMapEnabled => normalMapEnabled;
    public float CurrentMetallic => metallicSlider != null ? metallicSlider.CurrentValue : 0f;
    public float CurrentSmoothness => smoothnessSlider != null ? smoothnessSlider.CurrentValue : 0.5f;

    private void Awake()
    {
        playerInteraction = Object.FindAnyObjectByType<PlayerInteraction>();
        handItemSystem = Object.FindAnyObjectByType<HandItemSystem>();

        Renderer[] renderers = new[] { matteClayRenderer, normalStoneRenderer, brushedSteelRenderer, polishedGoldRenderer };
        runtimeMaterials = new Material[renderers.Length];
        defaultMetallics = new float[renderers.Length];
        defaultSmoothnesses = new float[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i].sharedMaterial != null)
            {
                // Clone per-instance runtime material so project .mat assets remain unmodified
                Material inst = new Material(renderers[i].sharedMaterial);
                renderers[i].sharedMaterial = inst;
                runtimeMaterials[i] = inst;
                defaultMetallics[i] = inst.GetFloat("_Metallic");
                defaultSmoothnesses[i] = inst.GetFloat("_Smoothness");
            }
        }
    }

    private void OnEnable()
    {
        if (metallicSlider != null) metallicSlider.OnValueChanged += ApplyMetallicOverride;
        if (smoothnessSlider != null) smoothnessSlider.OnValueChanged += ApplySmoothnessOverride;
        if (normalMapToggleButton != null) normalMapToggleButton.OnPressed += ToggleNormalMap;
        if (resetButton != null) resetButton.OnPressed += ResetToDefault;
        WeatherAndParticleManager.OnZoneTransition += HandleZoneTransition;
    }

    private void OnDisable()
    {
        if (metallicSlider != null) metallicSlider.OnValueChanged -= ApplyMetallicOverride;
        if (smoothnessSlider != null) smoothnessSlider.OnValueChanged -= ApplySmoothnessOverride;
        if (normalMapToggleButton != null) normalMapToggleButton.OnPressed -= ToggleNormalMap;
        if (resetButton != null) resetButton.OnPressed -= ResetToDefault;
        WeatherAndParticleManager.OnZoneTransition -= HandleZoneTransition;
    }

    private void Start()
    {
        ResetToDefault();
    }

    private void Update()
    {
        // Smooth Left-Click drag support for LivingRoom wall sliders
        if (Cursor.lockState != CursorLockMode.Locked || playerInteraction == null) return;
        if (handItemSystem != null && handItemSystem.HasItem) return;

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.leftButton.isPressed && playerInteraction.CurrentInteractable is LivingRoomLabSlider slider &&
            (slider == metallicSlider || slider == smoothnessSlider))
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
            (btn == normalMapToggleButton || btn == resetButton))
        {
            btn.Interact();
        }
    }

    public void ApplyMetallicOverride(float metallic)
    {
        if (runtimeMaterials == null) return;
        for (int i = 0; i < runtimeMaterials.Length; i++)
        {
            if (runtimeMaterials[i] != null)
            {
                runtimeMaterials[i].SetFloat("_Metallic", metallic);
            }
        }
    }

    public void ApplySmoothnessOverride(float smoothness)
    {
        if (runtimeMaterials == null) return;
        for (int i = 0; i < runtimeMaterials.Length; i++)
        {
            if (runtimeMaterials[i] != null)
            {
                runtimeMaterials[i].SetFloat("_Smoothness", smoothness);
            }
        }
    }

    public void ToggleNormalMap()
    {
        SetNormalMapEnabled(!normalMapEnabled);
    }

    public void SetNormalMapEnabled(bool enabled)
    {
        normalMapEnabled = enabled;
        if (runtimeMaterials != null)
        {
            for (int i = 0; i < runtimeMaterials.Length; i++)
            {
                Material m = runtimeMaterials[i];
                if (m == null) continue;
                if (m.GetTexture("_BumpMap") != null)
                {
                    m.SetFloat("_BumpScale", enabled ? normalMapStrength : 0f);
                    if (enabled) m.EnableKeyword("_NORMALMAP");
                    else m.DisableKeyword("_NORMALMAP");
                }
            }
        }

        if (normalMapToggleButton != null)
        {
            normalMapToggleButton.SetVisualState(
                enabled ? "<b>NORMAL MAP: ON</b>" : "<b>NORMAL MAP: OFF</b>",
                enabled ? "[E] Disable Normal Map (Flatten Surface)" : "[E] Enable Normal Map (Show Surface Relief)",
                enabled ? new Color(0.10f, 0.72f, 0.48f) : new Color(0.35f, 0.40f, 0.48f)
            );
        }
    }

    public void ResetToDefault()
    {
        metallicSlider?.ResetToDefault(notify: false);
        smoothnessSlider?.ResetToDefault(notify: false);

        if (runtimeMaterials != null)
        {
            for (int i = 0; i < runtimeMaterials.Length; i++)
            {
                if (runtimeMaterials[i] != null)
                {
                    runtimeMaterials[i].SetFloat("_Metallic", defaultMetallics[i]);
                    runtimeMaterials[i].SetFloat("_Smoothness", defaultSmoothnesses[i]);
                }
            }
        }

        SetNormalMapEnabled(true);

        if (resetButton != null)
        {
            resetButton.SetVisualState(
                "<b>RESET MATERIAL LAB</b>",
                "[E] Reset PBR Showcase Materials & Sliders to Default",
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
