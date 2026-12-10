using UnityEngine;

/// <summary>
/// Abstract OOP base class for exhibition minigame portals (LivingRoom Dark Relic Maze,
/// Playroom 3D TRS Alignment Arcade, and Garden Arcane Wand Target Range).
/// Implements the Template Method pattern for precondition gating (e.g., equipped wand check),
/// consistent rich-text status formatting, and async scene loading via <see cref="SceneTransitionManager"/>.
/// </summary>
public abstract class MinigamePortalBase : MonoBehaviour, IInteractable
{
    /// <summary>Transform where the player is placed upon returning from this minigame scene.</summary>
    public abstract Transform ReturnSpawnPoint { get; }

    /// <summary>Build Settings scene name launched when interacting with this portal.</summary>
    protected abstract string TargetSceneName { get; }

    /// <summary>
    /// Returns the dynamic crosshair prompt text shown when the player aims at this portal.
    /// </summary>
    public abstract string GetPromptText();

    /// <summary>
    /// Refreshes the portal's 3D world-space status board using persistent completion state.
    /// </summary>
    public abstract void RefreshPortalStatus();

    /// <summary>
    /// Optional precondition gate checked before launching the minigame scene.
    /// Override to enforce requirements (e.g., holding a Magic Wand).
    /// </summary>
    protected virtual bool CanEnterMinigame(out string blockReason)
    {
        blockReason = string.Empty;
        return true;
    }

    /// <summary>Invoked when <see cref="CanEnterMinigame"/> denies entry.</summary>
    protected virtual void OnEntryBlocked(string reason) { }

    /// <summary>Invoked immediately before async scene loading begins.</summary>
    protected virtual void OnBeforeLaunch() { }

    /// <summary>
    /// Executes the shared portal interaction pipeline: validate preconditions,
    /// run pre-launch hooks, and transition asynchronously to <see cref="TargetSceneName"/>.
    /// </summary>
    public virtual void Interact()
    {
        if (!CanEnterMinigame(out string reason))
        {
            OnEntryBlocked(reason);
            return;
        }

        OnBeforeLaunch();
        SceneTransitionManager.LoadSceneWithLoading(TargetSceneName);
    }

    /// <summary>
    /// Formats a consistent, color-coded rich-text completion status string shared across all 4 minigames.
    /// </summary>
    public static string FormatProgressStatus(string prefix, bool solved, int best, int target, string unit)
    {
        int safeTarget = Mathf.Max(1, target);
        if (solved)
        {
            return $"<color=#34D399><b>{prefix}SOLVED ({best}/{safeTarget} {unit})</b></color>";
        }

        if (best > 0)
        {
            return $"<color=#FBBF24><b>{prefix}UNSOLVED ({best}/{safeTarget} {unit})</b></color>";
        }

        return $"<color=#FBBF24><b>{prefix}UNSOLVED</b></color>";
    }
}
