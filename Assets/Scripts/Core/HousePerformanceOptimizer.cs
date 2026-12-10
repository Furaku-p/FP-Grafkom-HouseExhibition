using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central 3-tier zone-aware performance orchestrator for <c>SampleScene</c>.
/// Manages:
/// <list type="bullet">
///   <item><description><b>ActiveRoom (100%)</b>: Full particle emission and interactive station updates inside the player's current room.</description></item>
///   <item><description><b>CctvStandby (~22%)</b>: Low-cost remote ambience for LivingRoom &amp; Garden while the player is inside StudyRoom watching live CCTV feeds.</description></item>
///   <item><description><b>IdleOutside (0%)</b>: Disables distant emitters, Playroom animations, and all 5 StudyRoom off-screen RenderTexture stations outside their rooms.</description></item>
/// </list>
/// </summary>
public class HousePerformanceOptimizer : MonoBehaviour
{
    public enum ZoneLoadTier
    {
        IdleOutside = 0,
        CctvStandby = 1,
        ActiveRoom = 2
    }

    private struct AmbientEmitterRecord
    {
        public ParticleSystem ps;
        public string ownerZone;
        public float baseRate;
    }

    public static HousePerformanceOptimizer Instance { get; private set; }

    [Header("StudyRoom Stations (Power ON/OFF & Zone-Gated)")]
    [SerializeField] private CCTVSecurityStation cctvStation;
    [SerializeField] private ProjectionAndFrustumLab projectionLab;
    [SerializeField] private CameraCullingStation cullingStation;
    [SerializeField] private RenderQualityStation renderQualityStation;
    [SerializeField] private CameraClearFlagsStation clearFlagsStation;

    [Header("Playroom Stations (Zone-Gated Animations)")]
    [SerializeField] private RobotArmHierarchyStation robotArmStation;
    [SerializeField] private TrsMatrixAndOrreryStation trsOrreryStation;
    [SerializeField] private ProceduralMeshStation proceduralMeshStation;
    [SerializeField] private InterpolationRaceStation interpolationRaceStation;
    [SerializeField] private ExtrusionAndLatheStation extrusionLatheStation;
    [SerializeField] private TransformPuzzlePortal transformPuzzlePortal;

    [Header("Three-Tier Emission Multipliers")]
    [SerializeField] [Range(0.10f, 0.35f)] private float cctvStandbyMultiplier = 0.22f;

    private readonly List<AmbientEmitterRecord> ambientEmitters = new List<AmbientEmitterRecord>();
    private string currentZoneName = "Front Yard";
    private bool initialPostStartSyncDone;
    private bool initialPowerOffEnforced;

    public string CurrentZoneName => currentZoneName;
    public bool StudyRoomCamerasActive =>
        (cctvStation != null && cctvStation.IsPoweredOn) ||
        (projectionLab != null && projectionLab.IsPoweredOn) ||
        (cullingStation != null && cullingStation.IsPoweredOn) ||
        (renderQualityStation != null && renderQualityStation.IsPoweredOn) ||
        (clearFlagsStation != null && clearFlagsStation.IsPoweredOn);
    public float CctvStandbyMultiplier => cctvStandbyMultiplier;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (cctvStation == null) cctvStation = Object.FindAnyObjectByType<CCTVSecurityStation>();
        if (projectionLab == null) projectionLab = Object.FindAnyObjectByType<ProjectionAndFrustumLab>();
        if (cullingStation == null) cullingStation = Object.FindAnyObjectByType<CameraCullingStation>();
        if (renderQualityStation == null) renderQualityStation = Object.FindAnyObjectByType<RenderQualityStation>();
        if (clearFlagsStation == null) clearFlagsStation = Object.FindAnyObjectByType<CameraClearFlagsStation>();

        if (robotArmStation == null) robotArmStation = Object.FindAnyObjectByType<RobotArmHierarchyStation>();
        if (trsOrreryStation == null) trsOrreryStation = Object.FindAnyObjectByType<TrsMatrixAndOrreryStation>();
        if (proceduralMeshStation == null) proceduralMeshStation = Object.FindAnyObjectByType<ProceduralMeshStation>();
        if (interpolationRaceStation == null) interpolationRaceStation = Object.FindAnyObjectByType<InterpolationRaceStation>();
        if (extrusionLatheStation == null) extrusionLatheStation = Object.FindAnyObjectByType<ExtrusionAndLatheStation>();
        if (transformPuzzlePortal == null) transformPuzzlePortal = Object.FindAnyObjectByType<TransformPuzzlePortal>();
    }

    private void Start()
    {
        DiscoverAmbientEmitters();

        PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
        bool startsInStudy = pc != null && pc.transform.position.x <= -13.0f && Mathf.Abs(pc.transform.position.z) <= 7.5f;
        string initialZone = startsInStudy ? "Study Room" : "Front Yard";
        ApplyZonePerformancePolicy(initialZone);
    }

    private void LateUpdate()
    {
        if (!initialPostStartSyncDone)
        {
            initialPostStartSyncDone = true;
            // Re-apply once after every other MonoBehaviour.Start() finishes (e.g., PatioFountainAndOptimization.Start)
            ApplyZonePerformancePolicy(currentZoneName);
        }
    }

    private void DiscoverAmbientEmitters()
    {
        ambientEmitters.Clear();

        // 1. LivingRoom Fireplace embers & Ancient Relic Vase aura
        var fireplace = Object.FindAnyObjectByType<FireplaceController>();
        if (fireplace != null) RegisterChildParticles(fireplace.transform, "Living Room");

        var vase = Object.FindAnyObjectByType<AncientRelicVasePortal>();
        if (vase != null) RegisterChildParticles(vase.transform, "Living Room");

        // 2. Garden Fountain (essential CCTV-visible outdoor ambience) & Backyard Overdraw Demo (strictly off remotely!)
        var fountains = Object.FindObjectsByType<PatioFountainAndOptimization>(FindObjectsInactive.Include);
        for (int i = 0; i < fountains.Length; i++)
        {
            if (fountains[i] == null) continue;
            string n = fountains[i].name.ToLowerInvariant();
            string owner = (n.Contains("fountain") || n.Contains("mana")) ? "Garden Area" : "Backyard Outdoor";
            RegisterSingleParticle(fountains[i].FountainParticles, owner);
            RegisterChildParticles(fountains[i].transform, owner);
        }

        var torches = Object.FindObjectsByType<GardenTorchInteractable>(FindObjectsInactive.Include);
        for (int i = 0; i < torches.Length; i++)
        {
            if (torches[i] != null) RegisterChildParticles(torches[i].transform, "Garden Area");
        }
    }

    private void RegisterSingleParticle(ParticleSystem ps, string ownerZone)
    {
        if (ps == null) return;
        for (int k = 0; k < ambientEmitters.Count; k++)
        {
            if (ambientEmitters[k].ps == ps) return;
        }
        float rate = Mathf.Max(4f, ps.emission.rateOverTime.constant);
        ambientEmitters.Add(new AmbientEmitterRecord
        {
            ps = ps,
            ownerZone = ownerZone,
            baseRate = rate
        });
    }

    private void RegisterChildParticles(Transform root, string ownerZone)
    {
        var systems = root.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
        {
            RegisterSingleParticle(systems[i], ownerZone);
        }
    }

    public ZoneLoadTier GetZoneLoadTier(string targetZone)
    {
        if (string.Equals(currentZoneName, targetZone, System.StringComparison.Ordinal))
        {
            return ZoneLoadTier.ActiveRoom;
        }

        // Backyard & Garden share outdoor line-of-sight when player is in either outdoor area
        if ((currentZoneName == "Backyard Outdoor" && targetZone == "Garden Area") ||
            (currentZoneName == "Garden Area" && targetZone == "Backyard Outdoor"))
        {
            return ZoneLoadTier.ActiveRoom;
        }

        // When player is inside Study Room watching live CCTV feeds, remote monitored rooms enter low-load ~22% CCTV Standby!
        if (currentZoneName == "Study Room" &&
            (targetZone == "Living Room" || targetZone == "Garden Area"))
        {
            return ZoneLoadTier.CctvStandby;
        }

        return ZoneLoadTier.IdleOutside;
    }

    public void ApplyZoneCameraPolicy(string zoneName)
    {
        ApplyZonePerformancePolicy(zoneName);
    }

    public void ApplyZonePerformancePolicy(string zoneName)
    {
        string prevZone = currentZoneName;
        currentZoneName = string.IsNullOrEmpty(zoneName) ? "Front Yard" : zoneName;
        bool wasInStudy = string.Equals(prevZone, "Study Room", System.StringComparison.Ordinal);
        bool inStudy = string.Equals(currentZoneName, "Study Room", System.StringComparison.Ordinal);

        // 1. All 5 StudyRoom stations default to Power OFF at boot, upon entering Study Room, and upon exiting Study Room.
        //    Players manually flip ON whichever station(s) they want to inspect via each station's [E] Power ON/OFF switch.
        if (!initialPowerOffEnforced || !inStudy || !wasInStudy)
        {
            initialPowerOffEnforced = true;
            ApplyStudyRoomPowerState(false);
        }

        // 1b. Playroom stations only animate/update while the player is inside "Playroom" / "Play Room"
        bool inPlayroom = string.Equals(currentZoneName, "Playroom", System.StringComparison.Ordinal) ||
                          string.Equals(currentZoneName, "Play Room", System.StringComparison.Ordinal);
        ApplyPlayroomActiveState(inPlayroom);

        // 2. Apply 3-Tier ambient emission scaling across LivingRoom, Backyard, and Garden
        //    (CctvStandby ~22% stays active in Study Room so turning on the CCTV Wall immediately shows live remote rooms.)
        for (int i = 0; i < ambientEmitters.Count; i++)
        {
            var rec = ambientEmitters[i];
            if (rec.ps == null) continue;

            ZoneLoadTier tier = GetZoneLoadTier(rec.ownerZone);
            var em = rec.ps.emission;

            switch (tier)
            {
                case ZoneLoadTier.ActiveRoom:
                    em.enabled = true;
                    em.rateOverTime = rec.baseRate;
                    if (!rec.ps.isPlaying) rec.ps.Play(true);
                    break;

                case ZoneLoadTier.CctvStandby:
                    em.enabled = true;
                    em.rateOverTime = Mathf.Max(2f, rec.baseRate * cctvStandbyMultiplier);
                    if (!rec.ps.isPlaying) rec.ps.Play(true);
                    break;

                default: // IdleOutside
                    em.enabled = false;
                    rec.ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    break;
            }
        }
    }

    public void ApplyStudyRoomPowerState(bool poweredOn)
    {
        cctvStation?.SetPowerState(poweredOn);
        projectionLab?.SetPowerState(poweredOn);
        cullingStation?.SetPowerState(poweredOn);
        renderQualityStation?.SetPowerState(poweredOn);
        clearFlagsStation?.SetPowerState(poweredOn);
    }

    public void ApplyPlayroomActiveState(bool active)
    {
        robotArmStation?.SetStationActive(active);
        trsOrreryStation?.SetStationActive(active);
        proceduralMeshStation?.SetStationActive(active);
        interpolationRaceStation?.SetStationActive(active);
        extrusionLatheStation?.SetStationActive(active);
        transformPuzzlePortal?.SetStationActive(active);
    }

    public int CountEnabledOffscreenCameras()
    {
        int count = 0;
        Camera[] allCams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude);
        for (int i = 0; i < allCams.Length; i++)
        {
            if (allCams[i] != null && allCams[i].enabled && allCams[i].targetTexture != null)
            {
                count++;
            }
        }
        return count;
    }

    public int CountActiveAmbientEmittersForZone(string zoneName, out float avgRateRatio)
    {
        int active = 0;
        float ratioSum = 0f;
        for (int i = 0; i < ambientEmitters.Count; i++)
        {
            var rec = ambientEmitters[i];
            if (rec.ps == null || rec.ownerZone != zoneName) continue;
            if (rec.ps.emission.enabled)
            {
                active++;
                ratioSum += rec.ps.emission.rateOverTime.constant / Mathf.Max(1f, rec.baseRate);
            }
        }
        avgRateRatio = active > 0 ? ratioSum / active : 0f;
        return active;
    }

    public int CountShadowCastingLights()
    {
        int count = 0;
        Light[] allLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
        for (int i = 0; i < allLights.Length; i++)
        {
            if (allLights[i] != null && allLights[i].enabled && allLights[i].shadows != LightShadows.None)
            {
                count++;
            }
        }
        return count;
    }
}
