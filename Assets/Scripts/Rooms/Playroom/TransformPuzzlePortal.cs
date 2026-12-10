using TMPro;
using UnityEngine;

/// <summary>
/// Interactive Hologram Arcade Portal in the North-West corner of the Playroom.
/// Inherits shared minigame status formatting and scene transition flow from <see cref="MinigamePortalBase"/>
/// to launch the standalone 24-variant 3D Spatial TRS Alignment Challenge (<c>TransformPuzzleScene</c>).
/// </summary>
public class TransformPuzzlePortal : MinigamePortalBase
{
    [Header("Portal References")]
    [SerializeField] private LivingRoomLabButton launchButton;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Transform hologramSpinPivot;
    [SerializeField] private Transform returnSpawnPoint;
    [SerializeField] private string minigameSceneName = "TransformPuzzleScene";

    private bool stationActive;

    public override Transform ReturnSpawnPoint => returnSpawnPoint;
    protected override string TargetSceneName => minigameSceneName;
    public bool IsStationActive => stationActive;

    private void OnEnable()
    {
        if (launchButton != null) launchButton.OnPressed += LaunchTrsChallenge;
    }

    private void OnDisable()
    {
        if (launchButton != null) launchButton.OnPressed -= LaunchTrsChallenge;
    }

    private void Start()
    {
        RefreshPortalStatus();
    }

    /// <summary>Zone-gates hologram showcase rotation when the player enters or leaves the Playroom.</summary>
    public void SetStationActive(bool active)
    {
        stationActive = active;
    }

    private void Update()
    {
        if (!stationActive || hologramSpinPivot == null) return;
        hologramSpinPivot.Rotate(new Vector3(16f, 42f, 10f) * Time.deltaTime, Space.Self);
    }

    /// <summary>Invoked by the physical arcade launch button to trigger the shared portal transition.</summary>
    public void LaunchTrsChallenge() => Interact();

    public override string GetPromptText()
    {
        int best = SceneTransitionManager.bestTrsStagesCleared;
        int target = Mathf.Max(1, SceneTransitionManager.bestTrsTarget);
        return SceneTransitionManager.trsPuzzleCompleted
            ? $"[E] Replay 3D Spatial TRS Alignment Challenge (Solved — {best}/{target} Stages)"
            : "[E] Enter 3D Spatial TRS Alignment Challenge (24 Randomized Variants)";
    }

    public override void RefreshPortalStatus()
    {
        bool solved = SceneTransitionManager.trsPuzzleCompleted;
        int best = SceneTransitionManager.bestTrsStagesCleared;
        int target = Mathf.Max(1, SceneTransitionManager.bestTrsTarget);

        if (statusText != null)
        {
            string statusLine = FormatProgressStatus("TRS Challenge: ", solved, best, target, "Stages");
            statusText.text = $"<b>3D TRS ALIGNMENT ARCADE</b>\n{statusLine}";
        }

        if (launchButton != null)
        {
            launchButton.SetVisualState(
                solved ? "<b>REPLAY TRS CHALLENGE</b>" : "<b>LAUNCH TRS CHALLENGE</b>",
                GetPromptText(),
                solved ? new Color(0.14f, 0.84f, 0.56f) : new Color(0.18f, 0.72f, 0.96f)
            );
        }
    }
}
