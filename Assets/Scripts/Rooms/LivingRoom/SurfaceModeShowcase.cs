using TMPro;
using UnityEngine;

public class SurfaceModeShowcase : MonoBehaviour, IInteractable
{
    [Header("Emissive Crystal References (No Real-Time Light Component)")]
    [SerializeField] private Renderer emissiveCrystalRenderer;
    [SerializeField] private Transform emissiveCrystalTransform;
    [SerializeField] private TMP_Text emissiveLabelText;

    [Header("HDR Emission Pulse Settings")]
    [SerializeField] private Color emissiveBaseColor = new Color(0.18f, 0.92f, 0.82f, 1f);
    [SerializeField] private float minHdrIntensity = 0.5f;
    [SerializeField] private float maxHdrIntensity = 4.5f;
    [SerializeField] private float pulseSpeed = 3.2f;

    private bool isPulsing = false;
    private Material runtimeEmissiveMat;

    public bool IsPulsing => isPulsing;

    private void Awake()
    {
        if (emissiveCrystalRenderer != null && emissiveCrystalRenderer.sharedMaterial != null)
        {
            runtimeEmissiveMat = new Material(emissiveCrystalRenderer.sharedMaterial);
            emissiveCrystalRenderer.sharedMaterial = runtimeEmissiveMat;
        }
    }

    private void OnEnable()
    {
        WeatherAndParticleManager.OnZoneTransition += HandleZoneTransition;
    }

    private void OnDisable()
    {
        WeatherAndParticleManager.OnZoneTransition -= HandleZoneTransition;
    }

    private void Start()
    {
        ResetToDefault();
    }

    private void Update()
    {
        if (emissiveCrystalTransform != null)
        {
            emissiveCrystalTransform.Rotate(Vector3.up, (isPulsing ? 55f : 18f) * Time.deltaTime, Space.Self);
        }

        if (runtimeEmissiveMat != null)
        {
            float intensity = isPulsing
                ? Mathf.Lerp(minHdrIntensity, maxHdrIntensity, 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed))
                : 1.4f;
            runtimeEmissiveMat.EnableKeyword("_EMISSION");
            runtimeEmissiveMat.SetColor("_EmissionColor", emissiveBaseColor * intensity);
        }
    }

    public void Interact()
    {
        SetPulsing(!isPulsing);
    }

    public void SetPulsing(bool pulsing)
    {
        isPulsing = pulsing;
        if (emissiveLabelText != null)
        {
            string tag = isPulsing ? "<color=#34D399>HDR PULSE: ON</color>" : "<color=#94A3B8>STEADY EMISSION</color>";
            emissiveLabelText.text = $"<b>EMISSIVE</b>\n(Self-Lit, No Light)\n<size=78%>{tag}</size>";
        }
    }

    public string GetPromptText()
    {
        return isPulsing
            ? "[E] Stop HDR Emission Pulse (Return to Steady Self-Illumination)"
            : "[E] Pulse HDR Emissive Crystal (Self-Illuminated Without Light Component)";
    }

    public void ResetToDefault()
    {
        SetPulsing(false);
    }

    private void HandleZoneTransition(string previousZone, string newZone)
    {
        if (previousZone == "Living Room" && newZone != "Living Room")
        {
            ResetToDefault();
        }
    }
}
