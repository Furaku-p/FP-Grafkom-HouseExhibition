using UnityEngine;

/// <summary>
/// Interactive LivingRoom fireplace demonstrating procedural 1D/2D <see cref="Mathf.PerlinNoise"/>
/// firelight animation: smoothly modulates both point-light intensity and subtle 3D flame-position
/// jitter without discontinuous random jumps, while toggling ember glow particles via <c>[E]</c>.
/// </summary>
public class FireplaceController : MonoBehaviour, IInteractable
{
    [Header("Fireplace References")]
    [SerializeField] private Light fireplaceLight;
    [SerializeField] private ParticleSystem emberParticles;
    [SerializeField] private Renderer emberMeshRenderer;

    [Header("Perlin Noise Flicker")]
    [SerializeField] private float baseIntensity = 3.2f;
    [SerializeField] private float intensityAmplitude = 1.1f;
    [SerializeField] private float flickerSpeed = 6.5f;
    [SerializeField] private float positionJitterRadius = 0.035f;
    [SerializeField] private bool startLit = true;

    private bool isLit;
    private Vector3 lightBaseLocalPos;
    private MaterialPropertyBlock emberBlock;

    public bool IsLit => isLit;

    private void Awake()
    {
        emberBlock = new MaterialPropertyBlock();
        if (fireplaceLight != null)
        {
            lightBaseLocalPos = fireplaceLight.transform.localPosition;
        }
        SetLit(startLit, immediate: true);
    }

    private void OnEnable()
    {
        WeatherAndParticleManager.OnZoneTransition += HandleZoneTransition;
    }

    private void OnDisable()
    {
        WeatherAndParticleManager.OnZoneTransition -= HandleZoneTransition;
    }

    private void Update()
    {
        if (!isLit || fireplaceLight == null) return;

        float t = Time.time * flickerSpeed;
        float nIntensity = Mathf.PerlinNoise(11.3f, t);
        float nX = Mathf.PerlinNoise(27.1f, t * 0.85f) - 0.5f;
        float nY = Mathf.PerlinNoise(43.7f, t * 0.95f) - 0.5f;
        float nZ = Mathf.PerlinNoise(61.9f, t * 0.80f) - 0.5f;

        fireplaceLight.intensity = Mathf.Max(0.4f, baseIntensity + (nIntensity - 0.5f) * 2f * intensityAmplitude);
        fireplaceLight.transform.localPosition = lightBaseLocalPos + new Vector3(nX, nY, nZ) * (positionJitterRadius * 2f);
    }

    public void Interact()
    {
        SetLit(!isLit, immediate: false);
    }

    public string GetPromptText()
    {
        return isLit
            ? "[E] Extinguish Perlin-Noise Fireplace"
            : "[E] Light Perlin-Noise Fireplace";
    }

    public void SetLit(bool lit, bool immediate = false)
    {
        isLit = lit;

        if (fireplaceLight != null)
        {
            fireplaceLight.enabled = lit;
            fireplaceLight.intensity = baseIntensity;
            fireplaceLight.transform.localPosition = lightBaseLocalPos;
        }

        if (emberParticles != null)
        {
            if (lit) emberParticles.Play(true);
            else emberParticles.Stop(true, immediate ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting);
        }

        if (emberMeshRenderer != null && emberBlock != null)
        {
            emberMeshRenderer.GetPropertyBlock(emberBlock);
            emberBlock.SetColor("_EmissionColor", lit ? new Color(1f, 0.42f, 0.1f) * 2.4f : Color.black);
            emberMeshRenderer.SetPropertyBlock(emberBlock);
        }
    }

    public void ResetToDefault()
    {
        SetLit(startLit, immediate: false);
    }

    private void HandleZoneTransition(string previousZone, string newZone)
    {
        if (previousZone == "Living Room" && newZone != "Living Room")
        {
            ResetToDefault();
        }
    }
}
