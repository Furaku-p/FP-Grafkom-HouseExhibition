using System.Collections.Generic;
using UnityEngine;

public class WeatherAndParticleManager : MonoBehaviour
{
    public enum WeatherState
    {
        ClearSky = 0,
        HeavyRain = 1,
        TurbulentSnowfall = 2,
        DenseMysticalFog = 3
    }

    public static WeatherAndParticleManager Instance { get; private set; }
    public static event System.Action<string, string> OnZoneTransition;

    [Header("Weather Particle Systems")]
    [SerializeField] private ParticleSystem rainParticles;
    [SerializeField] private ParticleSystem snowParticles;
    [SerializeField] private ParticleSystem groundMistParticles;

    [Header("Fog Settings")]
    [SerializeField] private float mysticalFogDensity = 0.06f;
    [SerializeField] private float fogLerpSpeed = 1.8f;
    [SerializeField] private Color mysticalFogColor = new Color(0.52f, 0.62f, 0.68f, 1f);

    [Header("Zone Exit Reset References")]
    [SerializeField] private string backyardZoneName = "Backyard Outdoor";
    [SerializeField] private string gardenZoneName = "Garden Area";
    [SerializeField] private WeatherWallControlPanel wallControlPanel;
    [SerializeField] private WeatherPresetPedestal[] weatherPedestals;
    [SerializeField] private PatioFountainAndOptimization[] optimizationSwitches;
    [SerializeField] private MagicWandItem[] gardenWands;
    [SerializeField] private MagicTarget[] gardenTargets;
    [SerializeField] private CrystalResonancePillar[] gardenPillars;
    [SerializeField] private GardenTorchInteractable[] gardenTorches;
    [SerializeField] private GardenParticleDemoStation[] gardenDemoStations;

    private readonly List<ParticleSystem> transientParticleSystems = new List<ParticleSystem>();
    private readonly List<GameObject> transientObjects = new List<GameObject>();

    private WeatherState currentWeatherState = WeatherState.ClearSky;
    private float targetFogDensity;
    private float currentFogDensity;
    private bool isPlayerIndoors;
    private string currentZoneName = string.Empty;

    // Base weather parameters cached in Awake so live wall slider multipliers never drift
    private float baseRainRate = 420f;
    private float baseSnowRate = 180f;
    private float baseMistRate = 26f;

    private float emissionMultiplier = 1f;
    private float sizeMultiplier = 1f;
    private float speedMultiplier = 1f;

    public WeatherState CurrentWeatherState => currentWeatherState;
    public bool IsPlayerIndoors => isPlayerIndoors;
    public string CurrentZoneName => currentZoneName;
    public float EmissionMultiplier => emissionMultiplier;
    public float SizeMultiplier => sizeMultiplier;
    public float SpeedMultiplier => speedMultiplier;
    public float ConfiguredFogDensity => mysticalFogDensity;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (rainParticles != null) baseRainRate = Mathf.Max(1f, rainParticles.emission.rateOverTime.constant);
        if (snowParticles != null) baseSnowRate = Mathf.Max(1f, snowParticles.emission.rateOverTime.constant);
        if (groundMistParticles != null) baseMistRate = Mathf.Max(1f, groundMistParticles.emission.rateOverTime.constant);
    }

    private void Start()
    {
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = mysticalFogColor;
        currentFogDensity = 0f;
        targetFogDensity = 0f;
        RenderSettings.fogDensity = 0f;
        RenderSettings.fog = false;

        ApplyLiveMultipliers();
        SetWeatherState(WeatherState.ClearSky, immediate: true);
    }

    private void Update()
    {
        if (!Mathf.Approximately(currentFogDensity, targetFogDensity))
        {
            float step = Mathf.Max(0.01f, fogLerpSpeed * Mathf.Max(0.04f, mysticalFogDensity));
            currentFogDensity = Mathf.MoveTowards(currentFogDensity, targetFogDensity, Time.deltaTime * step);
            RenderSettings.fogDensity = currentFogDensity;
            RenderSettings.fogColor = mysticalFogColor;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fog = currentFogDensity > 0.0005f;
        }
    }

    // --- Live Wall Control Panel Parameter Setters ---
    public void SetEmissionMultiplier(float mult)
    {
        emissionMultiplier = Mathf.Clamp(mult, 0.1f, 2.0f);
        ApplyLiveMultipliers();
    }

    public void SetSizeMultiplier(float mult)
    {
        sizeMultiplier = Mathf.Clamp(mult, 0.5f, 2.5f);
        ApplyLiveMultipliers();
    }

    public void SetSpeedMultiplier(float mult)
    {
        speedMultiplier = Mathf.Clamp(mult, 0.3f, 2.0f);
        ApplyLiveMultipliers();
    }

    public void SetFogDensitySetting(float density)
    {
        mysticalFogDensity = Mathf.Clamp(density, 0.01f, 0.10f);
        if (currentWeatherState == WeatherState.DenseMysticalFog)
        {
            targetFogDensity = mysticalFogDensity;
        }
    }

    private void ApplyLiveMultipliers()
    {
        ApplyMultiplierToSystem(rainParticles, baseRainRate, 1f);
        ApplyMultiplierToSystem(snowParticles, baseSnowRate, 1f);
        ApplyMultiplierToSystem(groundMistParticles, baseMistRate, 1f);
    }

    private void ApplyMultiplierToSystem(ParticleSystem ps, float baseRate, float baseGravity)
    {
        if (ps == null) return;

        var em = ps.emission;
        em.rateOverTime = baseRate * emissionMultiplier;

        var main = ps.main;
        main.startSizeMultiplier = sizeMultiplier;
        main.startSpeedMultiplier = speedMultiplier;
        if (main.gravityModifierMultiplier > 0.001f)
        {
            main.gravityModifierMultiplier = baseGravity * speedMultiplier;
        }
    }

    public void SetWeatherState(WeatherState state, bool immediate = false)
    {
        currentWeatherState = state;
        targetFogDensity = state == WeatherState.DenseMysticalFog ? mysticalFogDensity : 0f;

        if (immediate)
        {
            currentFogDensity = targetFogDensity;
            RenderSettings.fogDensity = currentFogDensity;
            RenderSettings.fog = currentFogDensity > 0.0005f;
        }

        ApplyWeatherEmissionPolicy(immediate);
        RefreshPedestalVisuals();
    }

    public void ToggleWeatherState(WeatherState state)
    {
        if (state == WeatherState.ClearSky)
        {
            SetWeatherState(WeatherState.ClearSky);
            return;
        }

        WeatherState next = currentWeatherState == state ? WeatherState.ClearSky : state;
        SetWeatherState(next);
    }

    public void RegisterTransientEffect(GameObject effectRoot)
    {
        if (effectRoot == null) return;

        if (!transientObjects.Contains(effectRoot))
        {
            transientObjects.Add(effectRoot);
        }

        ParticleSystem[] systems = effectRoot.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
        {
            if (systems[i] != null && !transientParticleSystems.Contains(systems[i]))
            {
                transientParticleSystems.Add(systems[i]);
            }
        }
    }

    public void OnPlayerZoneChanged(string roomName, bool isOutdoorZone)
    {
        string previousZone = currentZoneName;
        bool zoneActuallyChanged = !string.Equals(previousZone, roomName, System.StringComparison.Ordinal);

        currentZoneName = roomName ?? string.Empty;
        isPlayerIndoors = !isOutdoorZone;

        if (zoneActuallyChanged)
        {
            ClearTransientParticles();
            OnZoneTransition?.Invoke(previousZone, currentZoneName);

            if (string.Equals(previousZone, backyardZoneName, System.StringComparison.Ordinal) &&
                !string.Equals(currentZoneName, backyardZoneName, System.StringComparison.Ordinal))
            {
                ResetBackyardOutdoor();
            }

            if (string.Equals(previousZone, gardenZoneName, System.StringComparison.Ordinal) &&
                !string.Equals(currentZoneName, gardenZoneName, System.StringComparison.Ordinal))
            {
                ResetGardenArea();
            }
        }

        ApplyWeatherEmissionPolicy(immediate: false);

        // Apply 3-tier zone performance & StudyRoom power policy LAST so it cleanly overrides any room-reset re-enables
        HousePerformanceOptimizer.Instance?.ApplyZonePerformancePolicy(currentZoneName);
    }

    public void ResetBackyardOutdoor()
    {
        if (wallControlPanel == null)
        {
            wallControlPanel = Object.FindAnyObjectByType<WeatherWallControlPanel>();
        }
        wallControlPanel?.ResetAllToDefault();

        SetWeatherState(WeatherState.ClearSky, immediate: isPlayerIndoors);

        PatioFountainAndOptimization[] switches = (optimizationSwitches != null && optimizationSwitches.Length > 0)
            ? optimizationSwitches
            : Object.FindObjectsByType<PatioFountainAndOptimization>(FindObjectsInactive.Include);

        for (int i = 0; i < switches.Length; i++)
        {
            if (switches[i] != null)
            {
                switches[i].SetOptimizedMode(true);
            }
        }
    }

    public void ResetGardenArea()
    {
        ClearTransientParticles();

        MagicWandItem[] wands = (gardenWands != null && gardenWands.Length > 0)
            ? gardenWands
            : Object.FindObjectsByType<MagicWandItem>(FindObjectsInactive.Include);
        for (int i = 0; i < wands.Length; i++)
        {
            if (wands[i] != null) wands[i].ReturnToRack();
        }

        GardenParticleDemoStation[] demos = (gardenDemoStations != null && gardenDemoStations.Length > 0)
            ? gardenDemoStations
            : Object.FindObjectsByType<GardenParticleDemoStation>(FindObjectsInactive.Include);
        for (int i = 0; i < demos.Length; i++)
        {
            if (demos[i] != null) demos[i].ResetDemo();
        }

        MagicTarget[] targets = (gardenTargets != null && gardenTargets.Length > 0)
            ? gardenTargets
            : Object.FindObjectsByType<MagicTarget>(FindObjectsInactive.Include);
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null) targets[i].Extinguish();
        }

        CrystalResonancePillar[] pillars = (gardenPillars != null && gardenPillars.Length > 0)
            ? gardenPillars
            : Object.FindObjectsByType<CrystalResonancePillar>(FindObjectsInactive.Include);
        for (int i = 0; i < pillars.Length; i++)
        {
            if (pillars[i] != null) pillars[i].ResetPillar();
        }

        GardenTorchInteractable[] torches = (gardenTorches != null && gardenTorches.Length > 0)
            ? gardenTorches
            : Object.FindObjectsByType<GardenTorchInteractable>(FindObjectsInactive.Include);
        for (int i = 0; i < torches.Length; i++)
        {
            if (torches[i] != null) torches[i].ResetTorch();
        }
    }

    public void ClearTransientParticles()
    {
        for (int i = transientParticleSystems.Count - 1; i >= 0; i--)
        {
            ParticleSystem ps = transientParticleSystems[i];
            if (ps != null)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Clear(true);
            }
            transientParticleSystems.RemoveAt(i);
        }

        for (int i = transientObjects.Count - 1; i >= 0; i--)
        {
            GameObject obj = transientObjects[i];
            if (obj != null) Destroy(obj);
            transientObjects.RemoveAt(i);
        }

        FireballProjectile[] activeProjectiles = Object.FindObjectsByType<FireballProjectile>(FindObjectsInactive.Include);
        for (int i = 0; i < activeProjectiles.Length; i++)
        {
            if (activeProjectiles[i] != null)
            {
                ParticleSystem[] psList = activeProjectiles[i].GetComponentsInChildren<ParticleSystem>(true);
                for (int j = 0; j < psList.Length; j++)
                {
                    if (psList[j] != null)
                    {
                        psList[j].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        psList[j].Clear(true);
                    }
                }
                Destroy(activeProjectiles[i].gameObject);
            }
        }
    }

    public void ApplyWeatherEmissionPolicy(bool immediate = false)
    {
        bool allowOutdoorWeather = !isPlayerIndoors;
        ParticleSystemStopBehavior stopBehavior = immediate
            ? ParticleSystemStopBehavior.StopEmittingAndClear
            : ParticleSystemStopBehavior.StopEmitting;

        SetOutdoorEmitterState(rainParticles, allowOutdoorWeather && currentWeatherState == WeatherState.HeavyRain, stopBehavior);
        SetOutdoorEmitterState(snowParticles, allowOutdoorWeather && currentWeatherState == WeatherState.TurbulentSnowfall, stopBehavior);
        SetOutdoorEmitterState(groundMistParticles, allowOutdoorWeather && currentWeatherState == WeatherState.DenseMysticalFog, stopBehavior);
    }

    private void RefreshPedestalVisuals()
    {
        if (weatherPedestals == null) return;
        for (int i = 0; i < weatherPedestals.Length; i++)
        {
            if (weatherPedestals[i] != null)
            {
                weatherPedestals[i].RefreshVisualState(currentWeatherState);
            }
        }
    }

    private static void SetOutdoorEmitterState(ParticleSystem ps, bool shouldEmit, ParticleSystemStopBehavior stopBehavior)
    {
        if (ps == null) return;

        var emission = ps.emission;
        emission.enabled = shouldEmit;

        if (shouldEmit)
        {
            if (!ps.isPlaying) ps.Play(true);
        }
        else
        {
            ps.Stop(true, stopBehavior);
        }
    }
}
