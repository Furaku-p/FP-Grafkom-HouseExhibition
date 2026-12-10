using TMPro;
using UnityEngine;

/// <summary>
/// Interactive LivingRoom portal housed inside the glowing Ancient Relic Vase exhibition pedestal.
/// Launches the standalone <c>RelicMazeScene</c> (Lighting, Shadows &amp; PBR Specular Inspection)
/// and displays persistent relic-hunt completion status.
/// </summary>
public class AncientRelicVasePortal : MinigamePortalBase
{
    [Header("Portal Settings")]
    [SerializeField] private string targetSceneName = "RelicMazeScene";
    [SerializeField] private Transform returnSpawnPoint;

    [Header("Visuals & Trophy Status")]
    [SerializeField] private Transform vaseVisualPivot;
    [SerializeField] private Light portalGlowLight;
    [SerializeField] private ParticleSystem trophyAuraParticles;
    [SerializeField] private TMP_Text statusSignText;

    private Vector3 vaseBasePos;

    public override Transform ReturnSpawnPoint => returnSpawnPoint;
    protected override string TargetSceneName => targetSceneName;

    private void Awake()
    {
        if (vaseVisualPivot != null) vaseBasePos = vaseVisualPivot.localPosition;
    }

    private void Start()
    {
        RefreshPortalStatus();
    }

    private void Update()
    {
        // Gentle sinusoidal hover & Y-axis showcase rotation for the floating relic vase
        if (vaseVisualPivot != null)
        {
            float bob = Mathf.Sin(Time.time * 1.8f) * 0.03f;
            vaseVisualPivot.localPosition = vaseBasePos + new Vector3(0f, bob, 0f);
            vaseVisualPivot.Rotate(Vector3.up, 22f * Time.deltaTime, Space.Self);
        }
    }

    public override string GetPromptText()
    {
        int best = SceneTransitionManager.bestRelicsFound;
        int target = Mathf.Max(1, SceneTransitionManager.bestRelicsTarget);
        return SceneTransitionManager.mazeCompleted
            ? $"[E] Re-enter The Dark Relic Maze (Solved — {best}/{target} Relics)"
            : "[E] Enter The Dark Relic Maze Minigame (Flashlight & PBR Relic Hunt)";
    }

    /// <summary>Backward-compatible alias called by <see cref="SceneTransitionManager"/> on return.</summary>
    public void RefreshTrophyDisplay() => RefreshPortalStatus();

    public override void RefreshPortalStatus()
    {
        bool solved = SceneTransitionManager.mazeCompleted;
        int relics = SceneTransitionManager.bestRelicsFound;
        int target = Mathf.Max(1, SceneTransitionManager.bestRelicsTarget);

        if (statusSignText != null)
        {
            string statusLine = FormatProgressStatus("Dark Relic Maze: ", solved, relics, target, "Relics");
            string hint = solved
                ? "<size=78%>[E] Replay Dark Relic Maze (Random Map)</size>"
                : "<size=78%>[E] Enter Dark Relic Maze</size>";
            statusSignText.text = $"<b>ANCIENT RELIC VASE</b>\n{statusLine}\n{hint}";
        }

        // Shift ambient pedestal glow and particle aura from amber to emerald upon completion
        if (portalGlowLight != null)
        {
            portalGlowLight.color = solved ? new Color(0.22f, 0.95f, 0.62f) : new Color(1.0f, 0.72f, 0.22f);
            portalGlowLight.intensity = solved ? 3.4f : 2.2f;
        }

        if (trophyAuraParticles != null)
        {
            var m = trophyAuraParticles.main;
            m.startColor = solved ? new Color(0.25f, 0.95f, 0.65f) : new Color(1.0f, 0.75f, 0.25f);
            if (!trophyAuraParticles.isPlaying) trophyAuraParticles.Play(true);
        }
    }
}
