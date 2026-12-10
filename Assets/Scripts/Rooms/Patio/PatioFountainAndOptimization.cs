using TMPro;
using UnityEngine;

public class PatioFountainAndOptimization : MonoBehaviour, IInteractable
{
    [Header("Display Label")]
    [SerializeField] private string displayTitle = "MANA FOUNTAIN VFX";

    [Header("Fountain Particle References")]
    [SerializeField] private ParticleSystem fountainParticles;
    [SerializeField] private ParticleSystem splashSubEmitter;

    [Header("High-Density Overdraw Mode")]
    [SerializeField] private int highDensityMaxParticles = 3000;
    [SerializeField] private float highDensityEmissionRate = 240f;
    [SerializeField] private float highDensitySizeMin = 0.48f;
    [SerializeField] private float highDensitySizeMax = 0.88f;

    [Header("Optimized Mode")]
    [SerializeField] private int optimizedMaxParticles = 180;
    [SerializeField] private float optimizedEmissionRate = 45f;
    [SerializeField] private float optimizedSizeMin = 0.14f;
    [SerializeField] private float optimizedSizeMax = 0.26f;

    [Header("Switch & 3D Readout References")]
    [SerializeField] private TMP_Text readoutText;
    [SerializeField] private Renderer switchButtonRenderer;
    [SerializeField] private Light switchIndicatorLight;
    [SerializeField] private float readoutRefreshInterval = 0.1f;

    private bool isOptimizedMode = true;
    private float nextReadoutTime;
    private MaterialPropertyBlock switchBlock;

    public bool IsOptimizedMode => isOptimizedMode;
    public ParticleSystem FountainParticles => fountainParticles;
    public ParticleSystem SplashSubEmitter => splashSubEmitter;

    public int ActiveParticleCount
    {
        get
        {
            int count = fountainParticles != null ? fountainParticles.particleCount : 0;
            if (splashSubEmitter != null)
            {
                count += splashSubEmitter.particleCount;
            }
            return count;
        }
    }

    private void Awake()
    {
        switchBlock = new MaterialPropertyBlock();
    }

    private void Start()
    {
        ApplyMode(isOptimizedMode);
        UpdateReadout();
    }

    private void Update()
    {
        if (Time.time >= nextReadoutTime)
        {
            nextReadoutTime = Time.time + readoutRefreshInterval;
            UpdateReadout();
        }
    }

    public void Interact()
    {
        SetOptimizedMode(!isOptimizedMode);
    }

    public void SetOptimizedMode(bool optimized)
    {
        isOptimizedMode = optimized;
        ApplyMode(isOptimizedMode);
        UpdateReadout();
    }

    public string GetPromptText()
    {
        return isOptimizedMode
            ? $"[E] {displayTitle}: Optimized  →  Switch to High-Density (Overdraw Demo)"
            : $"[E] {displayTitle}: High-Density  →  Switch to Optimized (Capped + Pause Culling)";
    }

    private void ApplyMode(bool optimized)
    {
        if (fountainParticles != null)
        {
            var main = fountainParticles.main;
            var emission = fountainParticles.emission;

            if (optimized)
            {
                main.maxParticles = optimizedMaxParticles;
                main.startSize = new ParticleSystem.MinMaxCurve(optimizedSizeMin, optimizedSizeMax);
                main.cullingMode = ParticleSystemCullingMode.Pause;
                emission.rateOverTime = optimizedEmissionRate;
            }
            else
            {
                main.maxParticles = highDensityMaxParticles;
                main.startSize = new ParticleSystem.MinMaxCurve(highDensitySizeMin, highDensitySizeMax);
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                emission.rateOverTime = highDensityEmissionRate;
            }

            if (!fountainParticles.isPlaying)
            {
                fountainParticles.Play(true);
            }
        }

        if (splashSubEmitter != null)
        {
            var subMain = splashSubEmitter.main;
            subMain.maxParticles = optimized ? 120 : 1200;
            subMain.cullingMode = optimized ? ParticleSystemCullingMode.Pause : ParticleSystemCullingMode.AlwaysSimulate;
        }

        Color indicatorColor = optimized
            ? new Color(0.12f, 0.85f, 0.52f, 1f)
            : new Color(1.0f, 0.42f, 0.14f, 1f);

        if (switchIndicatorLight != null)
        {
            switchIndicatorLight.color = indicatorColor;
        }

        if (switchButtonRenderer != null && switchBlock != null)
        {
            switchButtonRenderer.GetPropertyBlock(switchBlock);
            switchBlock.SetColor("_BaseColor", indicatorColor);
            switchBlock.SetColor("_EmissionColor", indicatorColor * 2.0f);
            switchButtonRenderer.SetPropertyBlock(switchBlock);
        }
    }

    private void UpdateReadout()
    {
        if (readoutText == null) return;

        int liveCount = ActiveParticleCount;
        int cap = isOptimizedMode ? optimizedMaxParticles : highDensityMaxParticles;
        string modeHeader = isOptimizedMode
            ? "<color=#34D399>OPTIMIZED MODE</color>"
            : "<color=#FB923C>HIGH-DENSITY OVERDRAW</color>";
        string cullingLabel = isOptimizedMode ? "Pause (Off-Screen)" : "AlwaysSimulate";

        readoutText.text =
            $"<b>{displayTitle}</b>\n" +
            $"{modeHeader}\n" +
            $"Active Particles: <b>{liveCount}</b> / {cap}\n" +
            $"<size=78%>Culling: {cullingLabel}</size>";
    }
}
