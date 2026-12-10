using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Standalone minigame controller for <c>TransformPuzzleScene</c> (3D Spatial TRS Alignment Challenge).
/// Hosts a 24-variant library of composite 3D sculptures testing Translation, Multi-Axis Rotation
/// (<see cref="Quaternion.AngleAxis"/>), and Uniform/Non-Uniform Scale against translucent target silhouettes
/// with real-time 4×4 <see cref="Matrix4x4.TRS"/> telemetry and a Victory End Screen.
/// </summary>
public class TransformPuzzleManager : MonoBehaviour
{
    public enum AxisMode { Translate = 0, Rotate = 1, Scale = 2 }

    [System.Serializable]
    public class PuzzleStageConfig
    {
        public string stageTitle;
        public string stageHint;
        public int sculptureStyle; // 0..23 distinct composite 3D shapes!
        public Vector3 startPos;
        public Vector3 startEuler;
        public Vector3 startScale = Vector3.one;
        public Vector3 targetPos;
        public Vector3 targetEuler;
        public Vector3 targetScale = Vector3.one;
    }

    [Header("Stage Transforms & Materials")]
    [SerializeField] private Transform stageCenterPivot;
    [SerializeField] private Material playerSolidMaterial;
    [SerializeField] private Material playerAccentMaterial;
    [SerializeField] private Material targetHologramMaterial;
    [SerializeField] private Material lockedFlashMaterial;

    [Header("Physical 3D Console Buttons")]
    [SerializeField] private LivingRoomLabButton btnTxMinus;
    [SerializeField] private LivingRoomLabButton btnTxPlus;
    [SerializeField] private LivingRoomLabButton btnTyMinus;
    [SerializeField] private LivingRoomLabButton btnTyPlus;
    [SerializeField] private LivingRoomLabButton btnTzMinus;
    [SerializeField] private LivingRoomLabButton btnTzPlus;
    [SerializeField] private LivingRoomLabButton btnRxPlus;
    [SerializeField] private LivingRoomLabButton btnRyPlus;
    [SerializeField] private LivingRoomLabButton btnRzPlus;
    [SerializeField] private LivingRoomLabButton btnScaleMinus;
    [SerializeField] private LivingRoomLabButton btnScalePlus;
    [SerializeField] private LivingRoomLabButton btnResetStage;
    [SerializeField] private TMP_Text consoleBoardText;

    [Header("Alignment Tolerances")]
    [SerializeField] private float posStep = 0.5f;
    [SerializeField] private float rotStepDegrees = 30f;
    [SerializeField] private float scaleStep = 0.25f;
    [SerializeField] private float posTolerance = 0.16f;
    [SerializeField] private float rotToleranceDegrees = 14f;
    [SerializeField] private float scaleTolerance = 0.14f;
    [SerializeField] private int stagesPerRun = 4;

    private PuzzleStageConfig[] variantLibrary;
    private PuzzleStageConfig[] activeRunStages;
    private int currentStageIndex = 0;
    private int currentVariantIndex = 0;
    private int stagesCleared = 0;
    private int moveCount = 0;
    private float runElapsed = 0f;
    private bool victoryReached = false;
    private bool stageAdvancing = false;
    private AxisMode keyboardMode = AxisMode.Translate;

    private Vector3 currentPos;
    private Quaternion currentRot = Quaternion.identity;
    private Vector3 currentScale = Vector3.one;

    private Transform playerSculptureRoot;
    private Transform targetHologramRoot;

    // Runtime uGUI HUD & Victory Overlay
    private Canvas hudCanvas;
    private TMP_Text hudStageText;
    private TMP_Text hudErrorText;
    private TMP_Text hudMatrixText;
    private GameObject hudBannerPanel;
    private TMP_Text hudBannerText;
    private GameObject victoryPanel;
    private TMP_Text victoryStatsText;
    private float bannerTimer;

    public int CurrentStageIndex => currentStageIndex;
    public int CurrentVariantIndex => currentVariantIndex;
    public int VariantLibraryCount => variantLibrary != null ? variantLibrary.Length : 0;
    public int StagesCleared => stagesCleared;
    public int TotalStages => activeRunStages != null ? activeRunStages.Length : stagesPerRun;
    public bool VictoryReached => victoryReached;
    public Vector3 CurrentPos => currentPos;
    public Quaternion CurrentRot => currentRot;
    public float CurrentScale => (currentScale.x + currentScale.y + currentScale.z) / 3f;
    public Vector3 CurrentScaleVec => currentScale;

    private void Awake()
    {
        BuildVariantLibrary24();
        BuildHudUI();
    }

    private void OnEnable()
    {
        if (btnTxMinus != null) btnTxMinus.OnPressed += () => AdjustTranslation(new Vector3(-posStep, 0f, 0f));
        if (btnTxPlus != null) btnTxPlus.OnPressed += () => AdjustTranslation(new Vector3(posStep, 0f, 0f));
        if (btnTyMinus != null) btnTyMinus.OnPressed += () => AdjustTranslation(new Vector3(0f, -posStep, 0f));
        if (btnTyPlus != null) btnTyPlus.OnPressed += () => AdjustTranslation(new Vector3(0f, posStep, 0f));
        if (btnTzMinus != null) btnTzMinus.OnPressed += () => AdjustTranslation(new Vector3(0f, 0f, -posStep));
        if (btnTzPlus != null) btnTzPlus.OnPressed += () => AdjustTranslation(new Vector3(0f, 0f, posStep));
        if (btnRxPlus != null) btnRxPlus.OnPressed += () => AdjustRotation(Vector3.right, rotStepDegrees);
        if (btnRyPlus != null) btnRyPlus.OnPressed += () => AdjustRotation(Vector3.up, rotStepDegrees);
        if (btnRzPlus != null) btnRzPlus.OnPressed += () => AdjustRotation(Vector3.forward, rotStepDegrees);
        if (btnScaleMinus != null) btnScaleMinus.OnPressed += () => AdjustScale(-scaleStep);
        if (btnScalePlus != null) btnScalePlus.OnPressed += () => AdjustScale(scaleStep);
        if (btnResetStage != null) btnResetStage.OnPressed += ResetCurrentStage;
    }

    private void Start()
    {
        SetupButtonVisuals();
        StartNewRun();
    }

    private void Update()
    {
        if (!victoryReached && !stageAdvancing)
        {
            runElapsed += Time.deltaTime;
        }

        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.deltaTime;
            if (bannerTimer <= 0f && hudBannerPanel != null)
            {
                hudBannerPanel.SetActive(false);
            }
        }

        HandleKeyboardShortcuts();
    }

    public void StartNewRun()
    {
        victoryReached = false;
        stageAdvancing = false;
        currentStageIndex = 0;
        stagesCleared = 0;
        moveCount = 0;
        runElapsed = 0f;
        keyboardMode = AxisMode.Translate;

        // Curated randomized 4-stage progression drawn from the 24-variant library
        // Tier 1 (0..5): Translation/Scale | Tier 2 (6..11): Multi-axis Rotation
        // Tier 3 (12..17): Combined TRS | Tier 4 (18..23): Precision / Non-Uniform TRS Docking
        activeRunStages = new PuzzleStageConfig[4];
        activeRunStages[0] = variantLibrary[Random.Range(0, 6)];
        activeRunStages[1] = variantLibrary[Random.Range(6, 12)];
        activeRunStages[2] = variantLibrary[Random.Range(12, 18)];
        activeRunStages[3] = variantLibrary[Random.Range(18, variantLibrary.Length)];

        if (victoryPanel != null) victoryPanel.SetActive(false);

        PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
        if (pc != null) pc.SetMovementEnabled(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        LoadStage(0);
    }

    public void LoadStage(int index)
    {
        if (activeRunStages == null || activeRunStages.Length == 0) return;
        currentStageIndex = Mathf.Clamp(index, 0, activeRunStages.Length - 1);
        var cfg = activeRunStages[currentStageIndex];
        currentVariantIndex = cfg.sculptureStyle;
        SpawnStageConfig(cfg);
    }

    // Allows players & tests to cycle directly across all 24 composite TRS variants!
    public void CycleNextVariantInStage()
    {
        if (victoryReached || stageAdvancing || variantLibrary == null || variantLibrary.Length == 0) return;
        currentVariantIndex = (currentVariantIndex + 1) % variantLibrary.Length;
        activeRunStages[currentStageIndex] = variantLibrary[currentVariantIndex];
        SpawnStageConfig(activeRunStages[currentStageIndex]);
        ShowBanner($"VARIANT #{currentVariantIndex + 1}/24: {activeRunStages[currentStageIndex].stageTitle}", new Color(0.32f, 0.86f, 1f), 1.4f);
    }

    private void SpawnStageConfig(PuzzleStageConfig cfg)
    {
        if (playerSculptureRoot != null) Destroy(playerSculptureRoot.gameObject);
        if (targetHologramRoot != null) Destroy(targetHologramRoot.gameObject);

        Transform parent = stageCenterPivot != null ? stageCenterPivot : transform;
        playerSculptureRoot = BuildCompositeSculpture($"PlayerSculpture_V{cfg.sculptureStyle + 1}", cfg.sculptureStyle, false, parent);
        targetHologramRoot = BuildCompositeSculpture($"TargetHologram_V{cfg.sculptureStyle + 1}", cfg.sculptureStyle, true, parent);

        targetHologramRoot.localPosition = cfg.targetPos;
        targetHologramRoot.localRotation = Quaternion.Euler(cfg.targetEuler);
        targetHologramRoot.localScale = cfg.targetScale;

        currentPos = cfg.startPos;
        currentRot = Quaternion.Euler(cfg.startEuler);
        currentScale = cfg.startScale;
        ApplyPlayerTransform();
        UpdateTelemetryUI();
    }

    public void ResetCurrentStage()
    {
        if (victoryReached || stageAdvancing) return;
        var cfg = activeRunStages[currentStageIndex];
        currentPos = cfg.startPos;
        currentRot = Quaternion.Euler(cfg.startEuler);
        currentScale = cfg.startScale;
        ApplyPlayerTransform();
        UpdateTelemetryUI();
    }

    public void AdjustTranslation(Vector3 delta)
    {
        if (victoryReached || stageAdvancing) return;
        currentPos = new Vector3(
            Mathf.Clamp(Mathf.Round((currentPos.x + delta.x) * 4f) * 0.25f, -2.0f, 2.0f),
            Mathf.Clamp(Mathf.Round((currentPos.y + delta.y) * 4f) * 0.25f, -0.5f, 2.0f),
            Mathf.Clamp(Mathf.Round((currentPos.z + delta.z) * 4f) * 0.25f, -1.5f, 1.5f)
        );
        moveCount++;
        ApplyPlayerTransform();
        EvaluateAlignment();
    }

    public void AdjustRotation(Vector3 worldAxis, float degrees)
    {
        if (victoryReached || stageAdvancing) return;
        currentRot = Quaternion.AngleAxis(degrees, worldAxis) * currentRot;
        moveCount++;
        ApplyPlayerTransform();
        EvaluateAlignment();
    }

    public void AdjustScale(float uniformDelta)
    {
        AdjustScaleVector(new Vector3(uniformDelta, uniformDelta, uniformDelta));
    }

    public void AdjustScaleVector(Vector3 delta)
    {
        if (victoryReached || stageAdvancing) return;
        currentScale = new Vector3(
            Mathf.Clamp(Mathf.Round((currentScale.x + delta.x) * 4f) * 0.25f, 0.5f, 2.0f),
            Mathf.Clamp(Mathf.Round((currentScale.y + delta.y) * 4f) * 0.25f, 0.5f, 2.0f),
            Mathf.Clamp(Mathf.Round((currentScale.z + delta.z) * 4f) * 0.25f, 0.5f, 2.0f)
        );
        moveCount++;
        ApplyPlayerTransform();
        EvaluateAlignment();
    }

    public void SnapToExactTargetForCurrentStage()
    {
        if (victoryReached || stageAdvancing) return;
        var cfg = activeRunStages[currentStageIndex];
        currentPos = cfg.targetPos;
        currentRot = Quaternion.Euler(cfg.targetEuler);
        currentScale = cfg.targetScale;
        moveCount++;
        ApplyPlayerTransform();
        EvaluateAlignment();
    }

    public void ExitToPlayroom()
    {
        SceneTransitionManager.RecordTrsProgress(stagesCleared, TotalStages, victoryReached);
        SceneTransitionManager.LoadSceneWithLoading("SampleScene", returnToPlayroom: true);
    }

    private void ApplyPlayerTransform()
    {
        if (playerSculptureRoot == null) return;
        playerSculptureRoot.localPosition = currentPos;
        playerSculptureRoot.localRotation = currentRot;
        playerSculptureRoot.localScale = currentScale;
    }

    private void EvaluateAlignment()
    {
        UpdateTelemetryUI();

        var cfg = activeRunStages[currentStageIndex];
        float posErr = Vector3.Distance(currentPos, cfg.targetPos);
        float rotErr = Quaternion.Angle(currentRot, Quaternion.Euler(cfg.targetEuler));
        float sclErr = Vector3.Distance(currentScale, cfg.targetScale);

        if (posErr <= posTolerance && rotErr <= rotToleranceDegrees && sclErr <= scaleTolerance)
        {
            StartCoroutine(StageLockedSequence());
        }
    }

    private IEnumerator StageLockedSequence()
    {
        stageAdvancing = true;
        stagesCleared = Mathf.Max(stagesCleared, currentStageIndex + 1);
        SceneTransitionManager.RecordTrsProgress(stagesCleared, TotalStages, stagesCleared >= TotalStages);

        if (playerSculptureRoot != null && lockedFlashMaterial != null)
        {
            var renderers = playerSculptureRoot.GetComponentsInChildren<MeshRenderer>();
            for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterial = lockedFlashMaterial;
        }

        ShowBanner($"STAGE {currentStageIndex + 1} ALIGNED!  ({stagesCleared} / {TotalStages})", new Color(0.20f, 0.90f, 0.55f), 1.35f);
        UpdateTelemetryUI();

        yield return new WaitForSeconds(0.95f);

        if (currentStageIndex + 1 < activeRunStages.Length)
        {
            stageAdvancing = false;
            LoadStage(currentStageIndex + 1);
        }
        else
        {
            stageAdvancing = false;
            TriggerVictoryScreen();
        }
    }

    private void TriggerVictoryScreen()
    {
        victoryReached = true;
        SceneTransitionManager.RecordTrsProgress(TotalStages, TotalStages, true);

        PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
        if (pc != null) pc.SetMovementEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (victoryStatsText != null)
        {
            victoryStatsText.text =
                $"<color=#34D399><b>4 / 4 STAGES ALIGNED</b></color>\n\n" +
                $"Completion Time: <b>{runElapsed:F1}s</b>   |   Transform Operations: <b>{moveCount}</b>\n" +
                $"Challenge Pool: <b>{VariantLibraryCount} Unique 3D TRS Variants</b> (Randomized Every Run!)\n\n" +
                $"<color=#38BDF8><b>[R] Play New Randomized Shift</b></color>     |     <color=#FBBF24><b>[Enter / E] Return to Playroom</b></color>";
        }

        if (victoryPanel != null) victoryPanel.SetActive(true);
        UpdateTelemetryUI();
    }

    private void HandleKeyboardShortcuts()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (victoryReached)
        {
            if (kb.rKey.wasPressedThisFrame) StartNewRun();
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame)
                ExitToPlayroom();
            return;
        }

        if (kb.escapeKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame) { ExitToPlayroom(); return; }
        if (kb.rKey.wasPressedThisFrame) { ResetCurrentStage(); return; }
        if (kb.nKey.wasPressedThisFrame) { CycleNextVariantInStage(); return; }
        if (kb.digit1Key.wasPressedThisFrame) { keyboardMode = AxisMode.Translate; UpdateTelemetryUI(); return; }
        if (kb.digit2Key.wasPressedThisFrame) { keyboardMode = AxisMode.Rotate; UpdateTelemetryUI(); return; }
        if (kb.digit3Key.wasPressedThisFrame) { keyboardMode = AxisMode.Scale; UpdateTelemetryUI(); return; }

        if (keyboardMode == AxisMode.Translate)
        {
            if (kb.leftArrowKey.wasPressedThisFrame) AdjustTranslation(new Vector3(-posStep, 0f, 0f));
            if (kb.rightArrowKey.wasPressedThisFrame) AdjustTranslation(new Vector3(posStep, 0f, 0f));
            if (kb.upArrowKey.wasPressedThisFrame) AdjustTranslation(new Vector3(0f, posStep, 0f));
            if (kb.downArrowKey.wasPressedThisFrame) AdjustTranslation(new Vector3(0f, -posStep, 0f));
            if (kb.qKey.wasPressedThisFrame) AdjustTranslation(new Vector3(0f, 0f, -posStep));
            if (kb.zKey.wasPressedThisFrame) AdjustTranslation(new Vector3(0f, 0f, posStep));
        }
        else if (keyboardMode == AxisMode.Rotate)
        {
            if (kb.leftArrowKey.wasPressedThisFrame) AdjustRotation(Vector3.up, -rotStepDegrees);
            if (kb.rightArrowKey.wasPressedThisFrame) AdjustRotation(Vector3.up, rotStepDegrees);
            if (kb.upArrowKey.wasPressedThisFrame) AdjustRotation(Vector3.right, rotStepDegrees);
            if (kb.downArrowKey.wasPressedThisFrame) AdjustRotation(Vector3.right, -rotStepDegrees);
            if (kb.qKey.wasPressedThisFrame) AdjustRotation(Vector3.forward, -rotStepDegrees);
            if (kb.zKey.wasPressedThisFrame) AdjustRotation(Vector3.forward, rotStepDegrees);
        }
        else // Scale (Uniform with Up/Down, Non-Uniform X with Left/Right, Y with Q/Z)
        {
            if (kb.upArrowKey.wasPressedThisFrame) AdjustScale(scaleStep);
            if (kb.downArrowKey.wasPressedThisFrame) AdjustScale(-scaleStep);
            if (kb.rightArrowKey.wasPressedThisFrame) AdjustScaleVector(new Vector3(scaleStep, 0f, 0f));
            if (kb.leftArrowKey.wasPressedThisFrame) AdjustScaleVector(new Vector3(-scaleStep, 0f, 0f));
            if (kb.zKey.wasPressedThisFrame) AdjustScaleVector(new Vector3(0f, scaleStep, 0f));
            if (kb.qKey.wasPressedThisFrame) AdjustScaleVector(new Vector3(0f, -scaleStep, 0f));
        }
    }

    private void UpdateTelemetryUI()
    {
        if (activeRunStages == null || currentStageIndex >= activeRunStages.Length) return;
        var cfg = activeRunStages[currentStageIndex];

        float posErr = Vector3.Distance(currentPos, cfg.targetPos);
        float rotErr = Quaternion.Angle(currentRot, Quaternion.Euler(cfg.targetEuler));
        float sclErr = Vector3.Distance(currentScale, cfg.targetScale);

        string posColor = posErr <= posTolerance ? "#34D399" : "#FBBF24";
        string rotColor = rotErr <= rotToleranceDegrees ? "#34D399" : "#FBBF24";
        string sclColor = sclErr <= scaleTolerance ? "#34D399" : "#FBBF24";

        if (hudStageText != null)
        {
            string modeStr = keyboardMode switch
            {
                AxisMode.Rotate => "<color=#F472B6>ROTATE [2]</color>",
                AxisMode.Scale => "<color=#34D399>SCALE [3]</color>",
                _ => "<color=#38BDF8>TRANSLATE [1]</color>"
            };
            hudStageText.text =
                $"<b>STAGE {currentStageIndex + 1}/{TotalStages}  •  VARIANT #{cfg.sculptureStyle + 1}/24: {cfg.stageTitle}</b>\n" +
                $"<size=80%>{cfg.stageHint}</size>\n" +
                $"<size=76%>Mode: {modeStr} (1/2/3 + Arrows/Q/Z)  |  [N] Next Variant  |  [R] Reset</size>";
        }

        if (hudErrorText != null)
        {
            hudErrorText.text =
                $"<b>ALIGNMENT DELTA</b>\n" +
                $"Pos Error: <color={posColor}><b>{posErr:F2}m</b></color> (<= {posTolerance:F2}m)\n" +
                $"Rot Error: <color={rotColor}><b>{rotErr:F0}°</b></color> (<= {rotToleranceDegrees:F0}°)\n" +
                $"Scale Err: <color={sclColor}><b>{sclErr:F2}</b></color> (<= {scaleTolerance:F2})";
        }

        Matrix4x4 m = Matrix4x4.TRS(currentPos, currentRot, currentScale);
        if (hudMatrixText != null)
        {
            hudMatrixText.text =
                $"<b>LIVE 4×4 TRS MATRIX</b>\n" +
                $"<mspace=0.56em>[{m.m00,5:F2} {m.m01,5:F2} {m.m02,5:F2} <color=#38BDF8>{m.m03,5:F2}</color>]\n" +
                $"[{m.m10,5:F2} {m.m11,5:F2} {m.m12,5:F2} <color=#38BDF8>{m.m13,5:F2}</color>]\n" +
                $"[{m.m20,5:F2} {m.m21,5:F2} {m.m22,5:F2} <color=#38BDF8>{m.m23,5:F2}</color>]\n" +
                $"[{m.m30,5:F2} {m.m31,5:F2} {m.m32,5:F2} {m.m33,5:F2}]</mspace>";
        }

        if (consoleBoardText != null)
        {
            consoleBoardText.text =
                $"<b>STAGE {currentStageIndex + 1}/{TotalStages} (#{cfg.sculptureStyle + 1}/24): {cfg.stageTitle}</b>\n" +
                $"Pos: ({currentPos.x:F2}, {currentPos.y:F2}, {currentPos.z:F2})  |  Scale: ({currentScale.x:F2},{currentScale.y:F2},{currentScale.z:F2})\n" +
                $"<size=80%>PosErr: <color={posColor}>{posErr:F2}m</color>  •  RotErr: <color={rotColor}>{rotErr:F0}°</color>  •  ScaleErr: <color={sclColor}>{sclErr:F2}</color></size>";
        }
    }

    private void ShowBanner(string msg, Color color, float duration)
    {
        if (hudBannerPanel == null || hudBannerText == null) return;
        hudBannerText.text = $"<b>{msg}</b>";
        hudBannerText.color = color;
        hudBannerPanel.SetActive(true);
        bannerTimer = duration;
    }

    private void BuildVariantLibrary24()
    {
        PuzzleStageConfig Mk(int id, string title, string hint, Vector3 sp, Vector3 se, Vector3 ss, Vector3 tp, Vector3 te, Vector3 ts)
        {
            return new PuzzleStageConfig
            {
                sculptureStyle = id, stageTitle = title, stageHint = hint,
                startPos = sp, startEuler = se, startScale = ss,
                targetPos = tp, targetEuler = te, targetScale = ts
            };
        }

        variantLibrary = new[]
        {
            // TIER 1 (0..5): Translation & Uniform Scale Calibration
            Mk(0,  "L-BEACON",           "Translate & Scale to 1.50x.", new Vector3(-1f,0f,0.5f), Vector3.zero, Vector3.one, new Vector3(1f,0.5f,0f), Vector3.zero, Vector3.one*1.5f),
            Mk(1,  "CRYSTAL OBELISK",    "Raise & enlarge the faceted obelisk.", new Vector3(1f,-0.5f,0.5f), Vector3.zero, Vector3.one*0.75f, new Vector3(-0.5f,0.5f,0f), Vector3.zero, Vector3.one*1.25f),
            Mk(2,  "ARCHWAY PORTAL",     "Center the archway and match scale.", new Vector3(-1f,0.5f,-0.5f), Vector3.zero, Vector3.one*1.5f, new Vector3(0.5f,0f,0.5f), Vector3.zero, Vector3.one),
            Mk(3,  "STEPPED ZIGGURAT",   "Position the stepped pyramid on target.", new Vector3(1f,0.5f,-0.5f), Vector3.zero, Vector3.one, new Vector3(-1f,0f,0.5f), Vector3.zero, Vector3.one*1.25f),
            Mk(4,  "HOURGLASS PRISM",    "Align vertical hourglass to center.", new Vector3(0.5f,-0.5f,0.5f), Vector3.zero, Vector3.one*0.75f, new Vector3(0f,0.5f,-0.5f), Vector3.zero, Vector3.one*1.25f),
            Mk(5,  "TWIN TOWERS",        "Translate twin spires & scale to 1.25x.", new Vector3(-0.5f,0f,0.5f), Vector3.zero, Vector3.one*0.75f, new Vector3(1f,0.5f,-0.5f), Vector3.zero, Vector3.one*1.25f),

            // TIER 2 (6..11): Multi-Axis Rotation Alignment
            Mk(6,  "WING SPIRE",         "Rotate across Yaw (Y) and Roll (Z).", new Vector3(0f,0.5f,0f), Vector3.zero, Vector3.one, new Vector3(0f,0.5f,0f), new Vector3(0f,90f,30f), Vector3.one),
            Mk(7,  "TWIN-WING DRONE",    "Pitch & Yaw the drone to target attitude.", new Vector3(0f,0.5f,0f), Vector3.zero, Vector3.one, new Vector3(0f,0.5f,0f), new Vector3(30f,60f,0f), Vector3.one),
            Mk(8,  "TRI-FIN ROCKET",     "Tilt the rocket pitch & roll angles.", new Vector3(0f,0.5f,0f), Vector3.zero, Vector3.one, new Vector3(0f,0.5f,0f), new Vector3(30f,0f,60f), Vector3.one),
            Mk(9,  "CROSS SATELLITE",    "Orient the solar array across Y & Z.", new Vector3(0f,0.5f,0f), Vector3.zero, Vector3.one, new Vector3(0f,0.5f,0f), new Vector3(0f,120f,30f), Vector3.one),
            Mk(10, "RADAR DISH",         "Aim the parabolic dish toward azimuth.", new Vector3(0f,0.5f,0f), Vector3.zero, Vector3.one, new Vector3(0f,0.5f,0f), new Vector3(30f,90f,0f), Vector3.one),
            Mk(11, "DELTA GLIDER",       "Bank and yaw the delta wing craft.", new Vector3(0f,0.5f,0f), Vector3.zero, Vector3.one, new Vector3(0f,0.5f,0f), new Vector3(0f,60f,60f), Vector3.one),

            // TIER 3 (12..17): Combined TRS Composite Sculptures
            Mk(12, "ORBITAL SATELLITE",  "Combine Translation, Yaw, and Scale.", new Vector3(0.5f,0f,0.5f), Vector3.zero, Vector3.one*0.75f, new Vector3(-0.5f,0.5f,-0.5f), new Vector3(0f,60f,0f), Vector3.one*1.25f),
            Mk(13, "SPIRAL BEACON",      "Translate, rotate 90° Y, & scale up.", new Vector3(-1f,0f,0f), Vector3.zero, Vector3.one, new Vector3(0.5f,0.5f,0.5f), new Vector3(0f,90f,0f), Vector3.one*1.25f),
            Mk(14, "CANTILEVER BRIDGE",  "Span the target gap & align yaw.", new Vector3(0.5f,0.5f,0.5f), Vector3.zero, Vector3.one*1.25f, new Vector3(-0.5f,0f,-0.5f), new Vector3(0f,60f,0f), Vector3.one),
            Mk(15, "HEXA LANTERN",       "Center the lantern & rotate 30° pitch.", new Vector3(-0.5f,-0.5f,0.5f), Vector3.zero, Vector3.one*0.75f, new Vector3(0.5f,0.5f,0f), new Vector3(30f,0f,0f), Vector3.one*1.25f),
            Mk(16, "PYLON GATE",         "Position & orient the twin-arch gate.", new Vector3(1f,0f,-0.5f), Vector3.zero, Vector3.one*0.75f, new Vector3(-0.5f,0.5f,0.5f), new Vector3(0f,90f,0f), Vector3.one*1.25f),
            Mk(17, "VORTEX TOTEM",       "Align totemic wings in 3D space.", new Vector3(-0.5f,0.5f,-0.5f), Vector3.zero, Vector3.one*1.25f, new Vector3(0.5f,0f,0.5f), new Vector3(0f,120f,0f), Vector3.one),

            // TIER 4 (18..23): Precision & Non-Uniform Scale TRS Docking Challenges
            Mk(18, "DOCKING KEY",        "Full 3-axis T, multi-axis R, & Scale.", new Vector3(-1f,0f,0.5f), Vector3.zero, Vector3.one*0.75f, new Vector3(0.5f,1f,-0.5f), new Vector3(30f,90f,0f), Vector3.one*1.5f),
            Mk(19, "ASYMMETRIC MECH CORE","Align torso + non-uniform X stretch (Key 3+Arrows)!", new Vector3(0.5f,0f,0.5f), Vector3.zero, Vector3.one, new Vector3(-0.5f,0.5f,0f), new Vector3(0f,60f,0f), new Vector3(1.5f,1.0f,1.0f)),
            Mk(20, "CANTILEVER CRANE",   "Dock crane jib with Yaw + Pitch + Scale.", new Vector3(-0.5f,0f,-0.5f), Vector3.zero, Vector3.one*0.75f, new Vector3(0.5f,0.5f,0.5f), new Vector3(30f,60f,0f), Vector3.one*1.25f),
            Mk(21, "GYRO ANCHOR",        "Precision TRS with Y stretch (Key 3+Q/Z)!", new Vector3(0.5f,0f,-0.5f), Vector3.zero, Vector3.one, new Vector3(-0.5f,0.5f,0.5f), new Vector3(0f,90f,0f), new Vector3(1.0f,1.5f,1.0f)),
            Mk(22, "PRISM COMPASS",      "Multi-axis docking calibration.", new Vector3(-1f,0.5f,0f), Vector3.zero, Vector3.one*0.75f, new Vector3(0.5f,0.5f,-0.5f), new Vector3(30f,90f,30f), Vector3.one*1.25f),
            Mk(23, "STAR MONOLITH",      "Master TRS alignment across all axes!", new Vector3(1f,0f,0.5f), Vector3.zero, Vector3.one*0.75f, new Vector3(-0.5f,0.5f,-0.5f), new Vector3(30f,120f,0f), Vector3.one*1.25f)
        };
    }

    private Transform BuildCompositeSculpture(string rootName, int style, bool isHologram, Transform parent)
    {
        GameObject root = new GameObject(rootName);
        root.transform.SetParent(parent, false);

        Material matMain = isHologram ? targetHologramMaterial : playerSolidMaterial;
        Material matSub = isHologram ? targetHologramMaterial : playerAccentMaterial;

        void P(PrimitiveType type, Vector3 lp, Vector3 le, Vector3 ls, bool accent)
        {
            GameObject p = GameObject.CreatePrimitive(type);
            p.transform.SetParent(root.transform, false);
            p.transform.localPosition = lp;
            p.transform.localEulerAngles = le;
            p.transform.localScale = ls;
            Destroy(p.GetComponent<Collider>());
            var r = p.GetComponent<MeshRenderer>();
            if (r != null)
            {
                r.sharedMaterial = accent ? matSub : matMain;
                if (isHologram) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        switch (style % 24)
        {
            case 0: // L-Beacon
                P(PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.42f, 0.96f, 0.42f), false);
                P(PrimitiveType.Cube, new Vector3(0.46f, -0.26f, 0f), Vector3.zero, new Vector3(0.56f, 0.36f, 0.38f), true);
                P(PrimitiveType.Sphere, new Vector3(0f, 0.58f, 0f), Vector3.zero, new Vector3(0.32f, 0.32f, 0.32f), true);
                break;
            case 1: // Crystal Obelisk
                P(PrimitiveType.Cube, new Vector3(0f, -0.35f, 0f), Vector3.zero, new Vector3(0.62f, 0.22f, 0.62f), true);
                P(PrimitiveType.Cube, new Vector3(0f, 0.14f, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.34f, 0.92f, 0.34f), false);
                P(PrimitiveType.Cube, new Vector3(0f, 0.66f, 0f), new Vector3(45f, 45f, 0f), new Vector3(0.24f, 0.24f, 0.24f), true);
                break;
            case 2: // Archway Portal
                P(PrimitiveType.Cube, new Vector3(-0.36f, 0f, 0f), Vector3.zero, new Vector3(0.22f, 0.92f, 0.28f), false);
                P(PrimitiveType.Cube, new Vector3( 0.36f, 0f, 0f), Vector3.zero, new Vector3(0.22f, 0.92f, 0.28f), false);
                P(PrimitiveType.Cube, new Vector3(0f, 0.44f, 0f), Vector3.zero, new Vector3(1.04f, 0.22f, 0.34f), true);
                P(PrimitiveType.Sphere, new Vector3(0f, 0.66f, 0f), Vector3.zero, new Vector3(0.22f, 0.22f, 0.22f), true);
                break;
            case 3: // Stepped Ziggurat
                P(PrimitiveType.Cube, new Vector3(0f, -0.32f, 0f), Vector3.zero, new Vector3(0.92f, 0.24f, 0.92f), false);
                P(PrimitiveType.Cube, new Vector3(0f, -0.06f, 0f), Vector3.zero, new Vector3(0.64f, 0.26f, 0.64f), true);
                P(PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(0.38f, 0.28f, 0.38f), false);
                P(PrimitiveType.Cube, new Vector3(0.18f, 0.42f, 0f), Vector3.zero, new Vector3(0.16f, 0.16f, 0.16f), true);
                break;
            case 4: // Hourglass Prism
                P(PrimitiveType.Cylinder, new Vector3(0f, -0.34f, 0f), Vector3.zero, new Vector3(0.66f, 0.12f, 0.66f), true);
                P(PrimitiveType.Cylinder, new Vector3(0f, 0.34f, 0f), Vector3.zero, new Vector3(0.66f, 0.12f, 0.66f), true);
                P(PrimitiveType.Cube, Vector3.zero, new Vector3(45f, 45f, 45f), new Vector3(0.46f, 0.46f, 0.46f), false);
                break;
            case 5: // Twin Towers
                P(PrimitiveType.Cube, new Vector3(-0.30f, 0.10f, 0f), Vector3.zero, new Vector3(0.26f, 1.05f, 0.26f), false);
                P(PrimitiveType.Cube, new Vector3( 0.30f, -0.08f, 0f), Vector3.zero, new Vector3(0.26f, 0.70f, 0.26f), false);
                P(PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), Vector3.zero, new Vector3(0.62f, 0.12f, 0.16f), true);
                break;
            case 6: // Wing Spire
                P(PrimitiveType.Cylinder, Vector3.zero, Vector3.zero, new Vector3(0.30f, 0.58f, 0.30f), false);
                P(PrimitiveType.Cube, new Vector3(0.44f, 0.16f, 0f), new Vector3(0f, 0f, -18f), new Vector3(0.72f, 0.16f, 0.30f), true);
                P(PrimitiveType.Cube, new Vector3(0f, -0.22f, 0.38f), Vector3.zero, new Vector3(0.24f, 0.24f, 0.52f), true);
                break;
            case 7: // Twin-Wing Drone
                P(PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.36f, 0.28f, 0.64f), false);
                P(PrimitiveType.Cube, new Vector3(0f, 0f, -0.05f), Vector3.zero, new Vector3(1.22f, 0.08f, 0.26f), true);
                P(PrimitiveType.Cube, new Vector3(0f, 0.20f, -0.28f), Vector3.zero, new Vector3(0.08f, 0.32f, 0.24f), true);
                break;
            case 8: // Tri-Fin Rocket
                P(PrimitiveType.Cylinder, Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.56f, 0.28f), false);
                P(PrimitiveType.Sphere, new Vector3(0f, 0.52f, 0f), Vector3.zero, new Vector3(0.28f, 0.36f, 0.28f), true);
                P(PrimitiveType.Cube, new Vector3(0.28f, -0.34f, 0f), new Vector3(0f, 0f, -20f), new Vector3(0.34f, 0.24f, 0.06f), true);
                P(PrimitiveType.Cube, new Vector3(-0.28f, -0.34f, 0f), new Vector3(0f, 0f, 20f), new Vector3(0.34f, 0.24f, 0.06f), true);
                P(PrimitiveType.Cube, new Vector3(0f, -0.34f, 0.28f), new Vector3(20f, 0f, 0f), new Vector3(0.06f, 0.24f, 0.34f), true);
                break;
            case 9: // Cross Satellite
                P(PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.34f, 0.34f, 0.34f), false);
                P(PrimitiveType.Cube, new Vector3(0f, 0f, 0f), Vector3.zero, new Vector3(1.26f, 0.06f, 0.32f), true);
                P(PrimitiveType.Cylinder, new Vector3(0f, 0.38f, 0.16f), new Vector3(45f, 0f, 0f), new Vector3(0.14f, 0.34f, 0.14f), false);
                break;
            case 10: // Radar Dish
                P(PrimitiveType.Cylinder, new Vector3(0f, -0.30f, 0f), Vector3.zero, new Vector3(0.34f, 0.24f, 0.34f), false);
                P(PrimitiveType.Cylinder, new Vector3(0f, 0.16f, 0.12f), new Vector3(58f, 0f, 0f), new Vector3(0.86f, 0.06f, 0.86f), true);
                P(PrimitiveType.Sphere, new Vector3(0f, 0.32f, 0.38f), Vector3.zero, new Vector3(0.18f, 0.18f, 0.18f), false);
                break;
            case 11: // Delta Glider
                P(PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.24f, 0.16f, 0.96f), false);
                P(PrimitiveType.Cube, new Vector3(0.38f, -0.02f, -0.14f), new Vector3(0f, -24f, 0f), new Vector3(0.68f, 0.06f, 0.36f), true);
                P(PrimitiveType.Cube, new Vector3(-0.38f, -0.02f, -0.14f), new Vector3(0f, 24f, 0f), new Vector3(0.68f, 0.06f, 0.36f), true);
                break;
            case 12: // Orbital Satellite
                P(PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.48f, 0.48f, 0.48f), false);
                P(PrimitiveType.Cube, new Vector3(0.55f, 0f, 0f), Vector3.zero, new Vector3(0.68f, 0.08f, 0.34f), true);
                P(PrimitiveType.Cube, new Vector3(-0.42f, 0.28f, 0f), new Vector3(0f, 0f, 35f), new Vector3(0.42f, 0.14f, 0.18f), false);
                P(PrimitiveType.Cylinder, new Vector3(0f, 0.38f, 0.24f), new Vector3(90f, 0f, 0f), new Vector3(0.14f, 0.30f, 0.14f), true);
                break;
            case 13: // Spiral Beacon
                P(PrimitiveType.Cylinder, Vector3.zero, Vector3.zero, new Vector3(0.18f, 0.54f, 0.18f), false);
                P(PrimitiveType.Cube, new Vector3(0.24f, -0.26f, 0f), Vector3.zero, new Vector3(0.48f, 0.12f, 0.16f), true);
                P(PrimitiveType.Cube, new Vector3(0f, 0.06f, 0.24f), Vector3.zero, new Vector3(0.16f, 0.12f, 0.48f), true);
                P(PrimitiveType.Cube, new Vector3(-0.24f, 0.36f, 0f), Vector3.zero, new Vector3(0.48f, 0.12f, 0.16f), true);
                break;
            case 14: // Cantilever Bridge
                P(PrimitiveType.Cube, new Vector3(-0.34f, -0.16f, 0f), Vector3.zero, new Vector3(0.24f, 0.68f, 0.36f), false);
                P(PrimitiveType.Cube, new Vector3(0.12f, 0.18f, 0f), Vector3.zero, new Vector3(1.16f, 0.16f, 0.34f), true);
                P(PrimitiveType.Cube, new Vector3(0.52f, 0.36f, 0f), Vector3.zero, new Vector3(0.18f, 0.24f, 0.24f), false);
                break;
            case 15: // Hexa Lantern
                P(PrimitiveType.Cylinder, new Vector3(0f, 0.42f, 0f), Vector3.zero, new Vector3(0.54f, 0.08f, 0.54f), true);
                P(PrimitiveType.Cylinder, new Vector3(0f, -0.42f, 0f), Vector3.zero, new Vector3(0.54f, 0.08f, 0.54f), true);
                P(PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.44f, 0.56f, 0.44f), false);
                P(PrimitiveType.Cube, new Vector3(0.32f, 0f, 0f), Vector3.zero, new Vector3(0.10f, 0.84f, 0.10f), true);
                break;
            case 16: // Pylon Gate
                P(PrimitiveType.Cube, new Vector3(-0.40f, 0f, 0f), new Vector3(0f, 0f, -10f), new Vector3(0.18f, 0.92f, 0.22f), false);
                P(PrimitiveType.Cube, new Vector3( 0.40f, 0f, 0f), new Vector3(0f, 0f,  10f), new Vector3(0.18f, 0.92f, 0.22f), false);
                P(PrimitiveType.Cube, new Vector3(0f, 0.42f, 0.14f), Vector3.zero, new Vector3(0.84f, 0.18f, 0.32f), true);
                break;
            case 17: // Vortex Totem
                P(PrimitiveType.Cube, Vector3.zero, new Vector3(0f, 0f, 0f), new Vector3(0.28f, 0.96f, 0.28f), false);
                P(PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0f, 30f, 0f), new Vector3(0.92f, 0.12f, 0.18f), true);
                P(PrimitiveType.Cube, new Vector3(0f, -0.18f, 0f), new Vector3(0f, -30f, 0f), new Vector3(0.76f, 0.12f, 0.18f), true);
                break;
            case 18: // Docking Key
                P(PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.38f, 0.86f, 0.38f), false);
                P(PrimitiveType.Cube, new Vector3(0.42f, 0.24f, 0f), Vector3.zero, new Vector3(0.52f, 0.24f, 0.26f), true);
                P(PrimitiveType.Cube, new Vector3(0f, -0.24f, 0.38f), Vector3.zero, new Vector3(0.26f, 0.24f, 0.48f), true);
                P(PrimitiveType.Sphere, new Vector3(0f, 0.54f, -0.14f), Vector3.zero, new Vector3(0.28f, 0.28f, 0.28f), true);
                break;
            case 19: // Asymmetric Mech Core
                P(PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.52f, 0.58f, 0.36f), false);
                P(PrimitiveType.Cube, new Vector3(0.42f, 0.18f, 0f), new Vector3(0f, 0f, -15f), new Vector3(0.42f, 0.22f, 0.24f), true);
                P(PrimitiveType.Cylinder, new Vector3(-0.34f, -0.18f, 0.20f), new Vector3(90f, 0f, 0f), new Vector3(0.18f, 0.34f, 0.18f), true);
                break;
            case 20: // Cantilever Crane
                P(PrimitiveType.Cube, new Vector3(-0.28f, 0f, 0f), Vector3.zero, new Vector3(0.24f, 0.96f, 0.24f), false);
                P(PrimitiveType.Cube, new Vector3(0.24f, 0.38f, 0f), new Vector3(0f, 0f, 12f), new Vector3(0.96f, 0.14f, 0.18f), true);
                P(PrimitiveType.Cube, new Vector3(0.64f, 0.14f, 0f), Vector3.zero, new Vector3(0.18f, 0.42f, 0.18f), false);
                break;
            case 21: // Gyro Anchor
                P(PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.38f, 0.38f, 0.38f), true);
                P(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.76f, 0.05f, 0.76f), false);
                P(PrimitiveType.Cube, new Vector3(0f, 0.40f, 0.26f), Vector3.zero, new Vector3(0.20f, 0.36f, 0.20f), true);
                break;
            case 22: // Prism Compass
                P(PrimitiveType.Cube, Vector3.zero, new Vector3(45f, 45f, 0f), new Vector3(0.44f, 0.44f, 0.44f), false);
                P(PrimitiveType.Cube, new Vector3(0.46f, 0f, 0f), Vector3.zero, new Vector3(0.52f, 0.12f, 0.12f), true);
                P(PrimitiveType.Cube, new Vector3(0f, 0.46f, 0f), Vector3.zero, new Vector3(0.12f, 0.52f, 0.12f), true);
                break;
            default: // Star Monolith (23)
                P(PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.32f, 0.92f, 0.32f), false);
                P(PrimitiveType.Cube, Vector3.zero, new Vector3(0f, 0f, 45f), new Vector3(0.86f, 0.20f, 0.22f), true);
                P(PrimitiveType.Cube, new Vector3(0f, 0f, 0.34f), Vector3.zero, new Vector3(0.24f, 0.24f, 0.44f), true);
                break;
        }

        return root.transform;
    }

    private void SetupButtonVisuals()
    {
        Color cTrans = new Color(0.16f, 0.68f, 0.94f);
        Color cRot = new Color(0.86f, 0.34f, 0.72f);
        Color cScl = new Color(0.16f, 0.82f, 0.54f);
        Color cRst = new Color(0.78f, 0.24f, 0.26f);

        btnTxMinus?.SetVisualState("<b>X -0.5</b>", "[E] Translate Left (-X)", cTrans);
        btnTxPlus?.SetVisualState("<b>X +0.5</b>", "[E] Translate Right (+X)", cTrans);
        btnTyMinus?.SetVisualState("<b>Y -0.5</b>", "[E] Translate Down (-Y)", cTrans);
        btnTyPlus?.SetVisualState("<b>Y +0.5</b>", "[E] Translate Up (+Y)", cTrans);
        btnTzMinus?.SetVisualState("<b>Z -0.5</b>", "[E] Translate Back (-Z)", cTrans);
        btnTzPlus?.SetVisualState("<b>Z +0.5</b>", "[E] Translate Forward (+Z)", cTrans);
        btnRxPlus?.SetVisualState("<b>ROT X +30°</b>", "[E] Rotate Pitch (+30° X)", cRot);
        btnRyPlus?.SetVisualState("<b>ROT Y +30°</b>", "[E] Rotate Yaw (+30° Y)", cRot);
        btnRzPlus?.SetVisualState("<b>ROT Z +30°</b>", "[E] Rotate Roll (+30° Z)", cRot);
        btnScaleMinus?.SetVisualState("<b>SCALE -0.25</b>", "[E] Decrease Scale (-0.25x)", cScl);
        btnScalePlus?.SetVisualState("<b>SCALE +0.25</b>", "[E] Increase Scale (+0.25x)", cScl);
        btnResetStage?.SetVisualState("<b>RESET STAGE</b>", "[E] Reset Stage Object to Starting Transform", cRst);
    }

    private void BuildHudUI()
    {
        GameObject cObj = new GameObject("TrsPuzzleHUDCanvas");
        hudCanvas = cObj.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 60;

        var scaler = cObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        cObj.AddComponent<GraphicRaycaster>();

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        GameObject tl = CreatePanel(cObj.transform, "StageCard", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(760f, 136f), new Color(0.05f, 0.08f, 0.14f, 0.86f));
        hudStageText = CreateTmp(tl.transform, "StageText", font, 20f, TextAlignmentOptions.TopLeft, new Vector2(18f, 14f), new Vector2(-18f, -14f));

        GameObject tr = CreatePanel(cObj.transform, "ErrorCard", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(390f, 148f), new Color(0.05f, 0.08f, 0.14f, 0.86f));
        hudErrorText = CreateTmp(tr.transform, "ErrorText", font, 20f, TextAlignmentOptions.TopLeft, new Vector2(18f, 12f), new Vector2(-18f, -12f));

        GameObject br = CreatePanel(cObj.transform, "MatrixCard", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 24f), new Vector2(440f, 156f), new Color(0.05f, 0.08f, 0.14f, 0.86f));
        hudMatrixText = CreateTmp(br.transform, "MatrixText", font, 19f, TextAlignmentOptions.TopLeft, new Vector2(18f, 12f), new Vector2(-18f, -12f));

        GameObject bl = CreatePanel(cObj.transform, "ExitBar", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 24f), new Vector2(410f, 52f), new Color(0.55f, 0.14f, 0.18f, 0.90f));
        bl.AddComponent<Button>().onClick.AddListener(ExitToPlayroom);
        CreateTmp(bl.transform, "ExitLabel", font, 20f, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero).text = "<b>[Esc] or [X]  EXIT TO PLAYROOM</b>";

        hudBannerPanel = CreatePanel(cObj.transform, "Banner", new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 70f), new Color(0.04f, 0.12f, 0.10f, 0.92f));
        hudBannerText = CreateTmp(hudBannerPanel.transform, "BannerText", font, 28f, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);
        hudBannerPanel.SetActive(false);

        victoryPanel = CreatePanel(cObj.transform, "VictoryOverlay", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.09f, 0.88f));
        GameObject card = CreatePanel(victoryPanel.transform, "VictoryCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 410f), new Color(0.06f, 0.10f, 0.18f, 0.98f));

        var vTitle = CreateTmp(card.transform, "VictoryTitle", font, 36f, TextAlignmentOptions.Center, new Vector2(20f, 290f), new Vector2(-20f, -24f));
        vTitle.text = "<color=#34D399><b>3D TRS CALIBRATION COMPLETE!</b></color>";
        victoryStatsText = CreateTmp(card.transform, "VictoryStats", font, 22f, TextAlignmentOptions.Center, new Vector2(30f, 110f), new Vector2(-30f, -100f));

        GameObject replayGo = CreatePanel(card.transform, "BtnReplay", new Vector2(0.28f, 0.16f), new Vector2(0.28f, 0.16f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290f, 60f), new Color(0.14f, 0.56f, 0.86f, 1f));
        replayGo.AddComponent<Button>().onClick.AddListener(StartNewRun);
        CreateTmp(replayGo.transform, "Lbl", font, 22f, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero).text = "<b>[R] PLAY AGAIN</b>";

        GameObject returnGo = CreatePanel(card.transform, "BtnReturn", new Vector2(0.72f, 0.16f), new Vector2(0.72f, 0.16f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320f, 60f), new Color(0.14f, 0.74f, 0.46f, 1f));
        returnGo.AddComponent<Button>().onClick.AddListener(ExitToPlayroom);
        CreateTmp(returnGo.transform, "Lbl", font, 22f, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero).text = "<b>[Enter] RETURN TO PLAYROOM</b>";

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
