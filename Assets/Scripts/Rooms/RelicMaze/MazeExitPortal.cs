using TMPro;
using UnityEngine;

public class MazeExitPortal : MonoBehaviour, IInteractable
{
    [Header("Portal Config")]
    [SerializeField] private bool requireAllRelics = true;
    [SerializeField] private string returnSceneName = "SampleScene";
    [SerializeField] private string portalTitle = "Maze Exit Portal";

    [Header("Visual References")]
    [SerializeField] private Renderer portalCoreRenderer;
    [SerializeField] private Light portalLight;
    [SerializeField] private ParticleSystem portalParticles;
    [SerializeField] private TMP_Text signText;

    private bool isUnlocked;
    private MaterialPropertyBlock block;

    public bool IsUnlocked => !requireAllRelics || isUnlocked;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
    }

    private void Start()
    {
        int total = RelicMazeManager.Instance != null ? RelicMazeManager.Instance.TotalRelics : 4;
        if (!requireAllRelics)
        {
            RefreshPortalState(true, 0, total);
        }
        else
        {
            RefreshPortalState(false, 0, total);
        }
    }

    public void RefreshPortalState(bool unlocked, int found, int total)
    {
        isUnlocked = !requireAllRelics || unlocked;

        Color glow = !requireAllRelics
            ? new Color(0.28f, 0.72f, 1.0f)
            : (isUnlocked ? new Color(0.18f, 0.95f, 0.56f) : new Color(0.88f, 0.22f, 0.22f));

        if (portalLight != null)
        {
            portalLight.color = glow;
            portalLight.intensity = isUnlocked ? 3.5f : 1.4f;
        }

        if (portalCoreRenderer != null && block != null)
        {
            portalCoreRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", glow);
            block.SetColor("_EmissionColor", glow * (isUnlocked ? 2.6f : 1.0f));
            portalCoreRenderer.SetPropertyBlock(block);
        }

        if (portalParticles != null)
        {
            if (isUnlocked && !portalParticles.isPlaying) portalParticles.Play(true);
            else if (!isUnlocked) portalParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (signText != null)
        {
            if (!requireAllRelics)
            {
                signText.text = "<b>EARLY EXIT RETURN</b>\n<color=#38BDF8>[E] Return to Living Room</color>";
            }
            else if (isUnlocked)
            {
                signText.text = $"<b>{portalTitle.ToUpperInvariant()}</b>\n<color=#34D399>UNLOCKED ({found}/{total} Relics)</color>\n<size=80%>[E] Return to Living Room</size>";
            }
            else
            {
                signText.text = $"<b>{portalTitle.ToUpperInvariant()}</b>\n<color=#F87171>LOCKED ({found}/{total} Relics)</color>\n<size=78%>Collect all {total} relics to unlock</size>";
            }
        }
    }

    public string GetPromptText()
    {
        if (!requireAllRelics)
        {
            return "[E] Return Early to Living Room (SampleScene)";
        }

        if (IsUnlocked)
        {
            return "[E] Enter Exit Portal — Complete Dark Relic Maze & Return to Living Room";
        }

        int found = RelicMazeManager.Instance != null ? RelicMazeManager.Instance.RelicsCollected : 0;
        int total = RelicMazeManager.Instance != null ? RelicMazeManager.Instance.TotalRelics : 4;
        return $"Maze Exit Locked — Find all Ancient Relics ({found} / {total})";
    }

    public void Interact()
    {
        if (!IsUnlocked) return;

        if (requireAllRelics)
        {
            int found = RelicMazeManager.Instance != null ? RelicMazeManager.Instance.RelicsCollected : 4;
            int total = RelicMazeManager.Instance != null ? RelicMazeManager.Instance.TotalRelics : 4;
            SceneTransitionManager.RecordMazeProgress(found, total, completed: true);
        }

        SceneTransitionManager.LoadSceneWithLoading(returnSceneName, returnToLivingRoomVase: true);
    }
}
