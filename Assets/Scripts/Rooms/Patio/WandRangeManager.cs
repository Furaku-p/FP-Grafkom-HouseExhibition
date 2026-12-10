using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Standalone minigame controller for <c>WandRangeScene</c> (Arcane Wand Target Range).
/// Auto-equips the carried Garden Magic Wand, spawns randomized waves of 6–9 <see cref="MagicTargetEntity"/>
/// targets across 10 spatial slots with 6 randomized movement/scale behaviors, and tracks victory state.
/// </summary>
public class WandRangeManager : MonoBehaviour
{
    [Header("Range Anchors (10 Spatial Slots)")]
    [SerializeField] private Transform[] targetAnchorSlots;

    [Header("4 Equipped-Ready Magic Wands")]
    [SerializeField] private MagicWandItem[] availableWands;

    [Header("Target Visual Materials")]
    [SerializeField] private Material targetRingMaterial;
    [SerializeField] private Material targetCoreMaterial;
    [SerializeField] private Material targetFrameMaterial;

    private readonly List<MagicTargetEntity> activeTargets = new List<MagicTargetEntity>();
    private int totalTargetsInWave;
    private int targetsShattered;
    private float waveElapsed;
    private bool victoryReached;
    private int activeWandIndex;

    // Runtime uGUI HUD & Victory Overlay
    private Canvas hudCanvas;
    private TMP_Text hudStatusText;
    private TMP_Text hudWandText;
    private GameObject victoryPanel;
    private TMP_Text victoryStatsText;

    public int TotalTargetsInWave => totalTargetsInWave;
    public int TargetsShattered => targetsShattered;
    public bool VictoryReached => victoryReached;
    public int ActiveWandIndex => activeWandIndex;
    public string ActiveWandName => (availableWands != null && activeWandIndex >= 0 && activeWandIndex < availableWands.Length && availableWands[activeWandIndex] != null)
        ? availableWands[activeWandIndex].WandDisplayName
        : SceneTransitionManager.equippedGardenWandName;
    public IReadOnlyList<MagicTargetEntity> ActiveTargets => activeTargets;

    private void Awake()
    {
        BuildHudUI();
    }

    private void Start()
    {
        AutoEquipCarriedWand();
        StartNewWave();
    }

    private void Update()
    {
        if (!victoryReached)
        {
            waveElapsed += Time.deltaTime;
        }

        HandleShortcuts();
    }

    public void AutoEquipCarriedWand()
    {
        if (availableWands == null || availableWands.Length == 0) return;

        string targetName = SceneTransitionManager.equippedGardenWandName ?? "Inferno Wand";
        int foundIdx = 0;
        for (int i = 0; i < availableWands.Length; i++)
        {
            if (availableWands[i] != null &&
                string.Equals(availableWands[i].WandDisplayName, targetName, System.StringComparison.OrdinalIgnoreCase))
            {
                foundIdx = i;
                break;
            }
        }
        EquipWandByIndex(foundIdx);
    }

    public void EquipWandByIndex(int index)
    {
        if (availableWands == null || availableWands.Length == 0) return;
        activeWandIndex = Mathf.Clamp(index, 0, availableWands.Length - 1);

        HandItemSystem hand = Object.FindAnyObjectByType<HandItemSystem>();
        if (hand != null && hand.HasItem)
        {
            hand.DropCurrentItem();
        }

        for (int i = 0; i < availableWands.Length; i++)
        {
            if (availableWands[i] == null) continue;
            availableWands[i].gameObject.SetActive(i == activeWandIndex);
        }

        if (hand != null && availableWands[activeWandIndex] != null)
        {
            hand.EquipItem(availableWands[activeWandIndex].gameObject);
            SceneTransitionManager.equippedGardenWandName = availableWands[activeWandIndex].WandDisplayName;
        }

        UpdateHud();
    }

    public void StartNewWave()
    {
        // Clear any leftover targets
        for (int i = activeTargets.Count - 1; i >= 0; i--)
        {
            if (activeTargets[i] != null) Destroy(activeTargets[i].gameObject);
        }
        activeTargets.Clear();

        victoryReached = false;
        targetsShattered = 0;
        waveElapsed = 0f;
        if (victoryPanel != null) victoryPanel.SetActive(false);

        PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
        if (pc != null) pc.SetMovementEnabled(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (targetAnchorSlots == null || targetAnchorSlots.Length == 0)
        {
            Debug.LogWarning("[WandRangeManager] No targetAnchorSlots assigned!");
            return;
        }

        // Random target count between 6 and 9 inclusive
        totalTargetsInWave = Random.Range(6, Mathf.Min(10, targetAnchorSlots.Length + 1));

        // Shuffle anchor indices
        List<int> indices = new List<int>(targetAnchorSlots.Length);
        for (int i = 0; i < targetAnchorSlots.Length; i++) indices.Add(i);
        for (int i = indices.Count - 1; i > 0; i--)
        {
            int swap = Random.Range(0, i + 1);
            (indices[i], indices[swap]) = (indices[swap], indices[i]);
        }

        // Build shuffled behavior pool covering all 6 distinct behaviors cleanly
        List<MagicTargetEntity.TargetBehavior> behaviors = new List<MagicTargetEntity.TargetBehavior>();
        for (int b = 0; b < 6; b++) behaviors.Add((MagicTargetEntity.TargetBehavior)b);
        while (behaviors.Count < totalTargetsInWave)
        {
            behaviors.Add((MagicTargetEntity.TargetBehavior)Random.Range(0, 6));
        }
        for (int i = behaviors.Count - 1; i > 0; i--)
        {
            int swap = Random.Range(0, i + 1);
            (behaviors[i], behaviors[swap]) = (behaviors[swap], behaviors[i]);
        }

        Color[] palette =
        {
            new Color(1.00f, 0.42f, 0.16f), // Solar Orange
            new Color(0.18f, 0.88f, 1.00f), // Frost Cyan
            new Color(0.84f, 0.34f, 0.96f), // Arcane Magenta
            new Color(0.24f, 0.94f, 0.56f), // Emerald Wind
            new Color(1.00f, 0.80f, 0.20f), // Golden Rune
            new Color(0.98f, 0.28f, 0.46f)  // Crimson Star
        };

        for (int i = 0; i < totalTargetsInWave; i++)
        {
            Transform slot = targetAnchorSlots[indices[i]];
            if (slot == null) continue;
            var behavior = behaviors[i];
            Color col = palette[(int)behavior % palette.Length];
            var entity = SpawnTargetAt(slot.position, behavior, col, i + 1);
            activeTargets.Add(entity);
        }

        UpdateHud();
    }

    private MagicTargetEntity SpawnTargetAt(Vector3 pos, MagicTargetEntity.TargetBehavior behavior, Color themeCol, int num)
    {
        GameObject root = new GameObject($"RuneTarget_{num}_{behavior}");
        root.transform.position = pos;

        // Generous sphere collider for crisp wand projectile hits
        var sc = root.AddComponent<SphereCollider>();
        sc.radius = 0.78f;

        GameObject visual = new GameObject("VisualSpin");
        visual.transform.SetParent(root.transform, false);

        // Outer metallic rune ring frame
        GameObject outer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        outer.name = "OuterRing";
        outer.transform.SetParent(visual.transform, false);
        outer.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
        outer.transform.localScale = new Vector3(1.36f, 0.06f, 1.36f);
        Destroy(outer.GetComponent<Collider>());
        var outerMr = outer.GetComponent<MeshRenderer>();
        if (targetFrameMaterial != null) outerMr.sharedMaterial = targetFrameMaterial;

        // Glowing inner bullseye disc
        GameObject inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        inner.name = "InnerDisc";
        inner.transform.SetParent(visual.transform, false);
        inner.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
        inner.transform.localScale = new Vector3(0.96f, 0.09f, 0.96f);
        Destroy(inner.GetComponent<Collider>());
        var innerMr = inner.GetComponent<MeshRenderer>();
        Material discMat = targetRingMaterial != null ? new Material(targetRingMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        discMat.SetColor("_BaseColor", themeCol);
        discMat.EnableKeyword("_EMISSION");
        discMat.SetColor("_EmissionColor", themeCol * 1.6f);
        innerMr.sharedMaterial = discMat;

        // Central glowing crystal core
        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "CrystalCore";
        core.transform.SetParent(visual.transform, false);
        core.transform.localScale = new Vector3(0.42f, 0.42f, 0.42f);
        Destroy(core.GetComponent<Collider>());
        var coreMr = core.GetComponent<MeshRenderer>();
        Material cMat = targetCoreMaterial != null ? new Material(targetCoreMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        cMat.SetColor("_BaseColor", Color.white);
        cMat.EnableKeyword("_EMISSION");
        cMat.SetColor("_EmissionColor", themeCol * 2.4f);
        coreMr.sharedMaterial = cMat;

        var entity = root.AddComponent<MagicTargetEntity>();
        entity.Initialize(this, pos, behavior, themeCol, visual.transform);
        return entity;
    }

    public void NotifyTargetShattered(MagicTargetEntity target)
    {
        if (victoryReached) return;
        targetsShattered++;
        SceneTransitionManager.RecordGardenRangeProgress(targetsShattered, totalTargetsInWave, targetsShattered >= totalTargetsInWave);
        UpdateHud();

        if (targetsShattered >= totalTargetsInWave)
        {
            TriggerVictory();
        }
    }

    private void TriggerVictory()
    {
        victoryReached = true;
        SceneTransitionManager.RecordGardenRangeProgress(totalTargetsInWave, totalTargetsInWave, true);

        PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
        if (pc != null) pc.SetMovementEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (victoryStatsText != null)
        {
            victoryStatsText.text =
                $"<color=#34D399><b>TARGETS SHATTERED: {targetsShattered} / {totalTargetsInWave}</b></color>\n\n" +
                $"Range Time: <b>{waveElapsed:F1}s</b>   |   Equipped Wand: <b>{ActiveWandName}</b>\n" +
                $"Every wave randomizes 6–9 targets & 6 movement/scale patterns!\n\n" +
                $"<color=#38BDF8><b>[R] Play Fresh Randomized Wave</b></color>     |     <color=#FBBF24><b>[Enter / E] Return to Garden</b></color>";
        }

        if (victoryPanel != null) victoryPanel.SetActive(true);
        UpdateHud();
    }

    public void ExitToGarden()
    {
        SceneTransitionManager.RecordGardenRangeProgress(targetsShattered, totalTargetsInWave, victoryReached);
        SceneTransitionManager.LoadSceneWithLoading("SampleScene", returnToGardenPortal: true);
    }

    private void HandleShortcuts()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (victoryReached)
        {
            if (kb.rKey.wasPressedThisFrame) StartNewWave();
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame)
                ExitToGarden();
            return;
        }

        if (kb.escapeKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame) { ExitToGarden(); return; }
        if (kb.digit1Key.wasPressedThisFrame) EquipWandByIndex(0);
        else if (kb.digit2Key.wasPressedThisFrame) EquipWandByIndex(1);
        else if (kb.digit3Key.wasPressedThisFrame) EquipWandByIndex(2);
        else if (kb.digit4Key.wasPressedThisFrame) EquipWandByIndex(3);
    }

    private void UpdateHud()
    {
        if (hudStatusText != null)
        {
            hudStatusText.text =
                "<b>ARCANE WAND TARGET RANGE</b>\n" +
                $"Targets Destroyed: <color=#34D399><b>{targetsShattered} / {totalTargetsInWave}</b></color>   |   Time: <b>{waveElapsed:F1}s</b>\n" +
                "<size=78%>[LMB] Fire Wand Spell  •  [RMB] Secondary Burst  •  Shatter all rune targets!</size>";
        }

        if (hudWandText != null)
        {
            hudWandText.text =
                $"<b>EQUIPPED WAND</b>\n" +
                $"<color=#38BDF8><b>{ActiveWandName}</b></color>\n" +
                "<size=76%>[1] Inferno  [2] Glacier  [3] Arcane  [4] Tempest</size>";
        }
    }

    private void BuildHudUI()
    {
        GameObject cObj = new GameObject("WandRangeHUDCanvas");
        hudCanvas = cObj.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 60;

        var scaler = cObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        cObj.AddComponent<GraphicRaycaster>();

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        // Top-Left Range Score Card
        GameObject tl = CreatePanel(cObj.transform, "RangeScoreCard", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(640f, 124f), new Color(0.05f, 0.08f, 0.15f, 0.86f));
        hudStatusText = CreateTmp(tl.transform, "StatusText", font, 21f, TextAlignmentOptions.TopLeft, new Vector2(18f, 12f), new Vector2(-18f, -12f));

        // Top-Right Equipped Wand Card
        GameObject tr = CreatePanel(cObj.transform, "WandCard", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(460f, 118f), new Color(0.05f, 0.08f, 0.15f, 0.86f));
        hudWandText = CreateTmp(tr.transform, "WandText", font, 20f, TextAlignmentOptions.TopLeft, new Vector2(18f, 12f), new Vector2(-18f, -12f));

        // Bottom-Left Instant Exit Button
        GameObject bl = CreatePanel(cObj.transform, "ExitBar", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 24f), new Vector2(390f, 52f), new Color(0.55f, 0.14f, 0.18f, 0.90f));
        bl.AddComponent<Button>().onClick.AddListener(ExitToGarden);
        CreateTmp(bl.transform, "ExitLbl", font, 20f, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero).text = "<b>[Esc] or [X]  EXIT TO GARDEN</b>";

        // Center Crosshair
        GameObject cross = CreatePanel(cObj.transform, "Crosshair", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9f, 9f), new Color(0.95f, 0.98f, 1f, 0.90f));
        cross.GetComponent<Image>().raycastTarget = false;

        // Victory End Screen Overlay
        victoryPanel = CreatePanel(cObj.transform, "VictoryOverlay", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.10f, 0.88f));
        GameObject card = CreatePanel(victoryPanel.transform, "VictoryCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 400f), new Color(0.06f, 0.10f, 0.19f, 0.98f));

        CreateTmp(card.transform, "Title", font, 36f, TextAlignmentOptions.Center, new Vector2(20f, 280f), new Vector2(-20f, -24f)).text =
            "<color=#34D399><b>ARCANE RANGE CLEARED!</b></color>";
        victoryStatsText = CreateTmp(card.transform, "Stats", font, 22f, TextAlignmentOptions.Center, new Vector2(30f, 110f), new Vector2(-30f, -100f));

        GameObject replayGo = CreatePanel(card.transform, "BtnReplay", new Vector2(0.28f, 0.16f), new Vector2(0.28f, 0.16f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290f, 60f), new Color(0.14f, 0.56f, 0.86f, 1f));
        replayGo.AddComponent<Button>().onClick.AddListener(StartNewWave);
        CreateTmp(replayGo.transform, "Lbl", font, 22f, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero).text = "<b>[R] PLAY AGAIN</b>";

        GameObject returnGo = CreatePanel(card.transform, "BtnReturn", new Vector2(0.72f, 0.16f), new Vector2(0.72f, 0.16f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320f, 60f), new Color(0.14f, 0.74f, 0.46f, 1f));
        returnGo.AddComponent<Button>().onClick.AddListener(ExitToGarden);
        CreateTmp(returnGo.transform, "Lbl", font, 22f, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero).text = "<b>[Enter] RETURN TO GARDEN</b>";

        victoryPanel.SetActive(false);
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color bg)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        go.AddComponent<Image>().color = bg;
        return go;
    }

    private static TMP_Text CreateTmp(Transform parent, string name, TMP_FontAsset font, float fontSize, TextAlignmentOptions align, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = Color.white;
        return tmp;
    }
}
