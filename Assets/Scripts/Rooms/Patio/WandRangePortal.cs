using TMPro;
using UnityEngine;

/// <summary>
/// Wand-gated Teleport Control Pedestal at the center rear of <c>Garden_Area</c>.
/// Inherits from <see cref="MinigamePortalBase"/> and overrides <see cref="CanEnterMinigame"/>
/// so the player must hold one of the 4 Garden Magic Wands before teleporting into <c>WandRangeScene</c>.
/// </summary>
public class WandRangePortal : MinigamePortalBase
{
    [Header("Portal References")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Transform buttonCap;
    [SerializeField] private Renderer buttonCapRenderer;
    [SerializeField] private Transform portalRingSpinPivot;
    [SerializeField] private Transform returnSpawnPoint;
    [SerializeField] private string rangeSceneName = "WandRangeScene";

    private float warningBannerTimer;
    private string warningMessage = string.Empty;
    private bool lastEntryBlocked;
    private float pressAnim;
    private Vector3 buttonRestLocalPos;
    private MaterialPropertyBlock capBlock;

    public override Transform ReturnSpawnPoint => returnSpawnPoint;
    protected override string TargetSceneName => rangeSceneName;
    public bool LastEntryBlocked => lastEntryBlocked;
    public string ActiveWarningMessage => warningBannerTimer > 0f ? warningMessage : string.Empty;

    private void Awake()
    {
        capBlock = new MaterialPropertyBlock();
        if (buttonCap != null) buttonRestLocalPos = buttonCap.localPosition;
    }

    private void Start()
    {
        RefreshPortalStatus();
    }

    private void Update()
    {
        if (portalRingSpinPivot != null)
        {
            portalRingSpinPivot.Rotate(Vector3.up, 38f * Time.deltaTime, Space.Self);
        }

        // Smooth physical push-button depression spring animation
        if (pressAnim > 0f && buttonCap != null)
        {
            pressAnim = Mathf.MoveTowards(pressAnim, 0f, Time.deltaTime * 4f);
            buttonCap.localPosition = buttonRestLocalPos + new Vector3(0f, -pressAnim * 0.035f, 0f);
        }

        if (warningBannerTimer > 0f)
        {
            warningBannerTimer -= Time.deltaTime;
            if (warningBannerTimer <= 0f) RefreshPortalStatus();
        }
        else
        {
            UpdateButtonGlow();
        }
    }

    /// <summary>Inspects <see cref="HandItemSystem"/> to check whether the player holds a Magic Wand.</summary>
    public MagicWandItem GetEquippedGardenWand()
    {
        HandItemSystem hand = Object.FindAnyObjectByType<HandItemSystem>();
        if (hand != null && hand.CurrentItemObject != null)
        {
            return hand.CurrentItemObject.GetComponent<MagicWandItem>()
                ?? hand.CurrentItemObject.GetComponentInChildren<MagicWandItem>();
        }
        return null;
    }

    public override string GetPromptText()
    {
        MagicWandItem wand = GetEquippedGardenWand();
        return wand == null
            ? "[E] Teleport Button — Equip a Magic Wand from the Garden rack first!"
            : $"[E] Press Teleport Button — Enter Arcane Target Range ({wand.WandDisplayName})";
    }

    protected override bool CanEnterMinigame(out string blockReason)
    {
        pressAnim = 1f;
        if (GetEquippedGardenWand() == null)
        {
            blockReason = "Equip a Magic Wand from the Garden rack first!";
            return false;
        }
        blockReason = string.Empty;
        return true;
    }

    protected override void OnEntryBlocked(string reason)
    {
        lastEntryBlocked = true;
        warningMessage = reason;
        warningBannerTimer = 3.2f;
        SetButtonCapColor(new Color(0.92f, 0.20f, 0.22f), 2.2f);
        if (statusText != null)
        {
            statusText.text = $"<color=#F87171><b>Status: LOCKED — {reason}</b></color>";
        }
    }

    protected override void OnBeforeLaunch()
    {
        lastEntryBlocked = false;
        warningBannerTimer = 0f;
        SetButtonCapColor(new Color(0.18f, 0.96f, 0.56f), 2.6f);
        MagicWandItem wand = GetEquippedGardenWand();
        if (wand != null)
        {
            SceneTransitionManager.equippedGardenWandName = wand.WandDisplayName;
        }
    }

    public override void RefreshPortalStatus()
    {
        bool solved = SceneTransitionManager.gardenRangeCompleted;
        int best = SceneTransitionManager.bestTargetsCleared;
        int total = Mathf.Max(1, SceneTransitionManager.bestTargetsTotal);

        if (statusText != null)
        {
            statusText.text = FormatProgressStatus("Status: ", solved, best, total, "Targets");
        }

        UpdateButtonGlow();
    }

    private void UpdateButtonGlow()
    {
        if (buttonCapRenderer == null) return;
        bool hasWand = GetEquippedGardenWand() != null;
        bool solved = SceneTransitionManager.gardenRangeCompleted;
        Color col = hasWand
            ? (solved ? new Color(0.16f, 0.92f, 0.56f) : new Color(0.16f, 0.84f, 1.0f))
            : new Color(0.95f, 0.62f, 0.14f);
        SetButtonCapColor(col, hasWand ? 2.0f : 1.1f);
    }

    private void SetButtonCapColor(Color c, float emissionBoost)
    {
        if (buttonCapRenderer == null || capBlock == null) return;
        buttonCapRenderer.GetPropertyBlock(capBlock);
        capBlock.SetColor("_BaseColor", c);
        capBlock.SetColor("_EmissionColor", c * emissionBoost);
        buttonCapRenderer.SetPropertyBlock(capBlock);
    }

    private void OnGUI()
    {
        if (warningBannerTimer <= 0f || string.IsNullOrEmpty(warningMessage)) return;
        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        style.normal.textColor = new Color(1f, 0.45f, 0.42f);
        float w = 580f, h = 46f;
        GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height * 0.22f, w, h), warningMessage, style);
    }
}
