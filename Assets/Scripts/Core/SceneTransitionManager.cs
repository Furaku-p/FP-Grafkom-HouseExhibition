using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent (<c>DontDestroyOnLoad</c>) singleton managing asynchronous scene loading
/// with a procedural uGUI progress overlay and cross-scene exhibition completion state
/// across all 5 scenes (<c>SampleScene</c>, <c>RelicMazeScene</c>, <c>CCTVAnomalyScene</c>,
/// <c>TransformPuzzleScene</c>, and <c>WandRangeScene</c>).
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    // Persistent Exhibition Progress across scene loads
    public static bool mazeCompleted;
    public static int bestRelicsFound;
    public static int bestRelicsTarget = 4;
    public static int lastMazeLayoutIndex = -1;
    public static bool pendingReturnToLivingRoomVase;

    // Persistent CCTV Anomaly Duty Progress across scene loads
    public static bool cctvDutyCompleted;
    public static int bestCctvAnomaliesFixed;
    public static int bestCctvTarget = 5;
    public static bool pendingReturnToStudyRoom;

    // Persistent Playroom 3D TRS Alignment Puzzle Progress across scene loads
    public static bool trsPuzzleCompleted;
    public static int bestTrsStagesCleared;
    public static int bestTrsTarget = 4;
    public static bool pendingReturnToPlayroom;

    // Persistent Garden Arcane Wand Target Range Progress across scene loads
    public static string equippedGardenWandName = "Inferno Wand";
    public static bool gardenRangeCompleted;
    public static int bestTargetsCleared;
    public static int bestTargetsTotal = 7;
    public static bool pendingReturnToGardenPortal;

    public static void RecordGardenRangeProgress(int cleared, int total, bool completed)
    {
        int safeTotal = Mathf.Max(1, total);
        int safeCleared = Mathf.Clamp(cleared, 0, safeTotal);

        if (completed)
        {
            gardenRangeCompleted = true;
            if (safeCleared >= bestTargetsCleared)
            {
                bestTargetsCleared = safeCleared;
                bestTargetsTotal = safeTotal;
            }
        }
        else if (!gardenRangeCompleted && safeCleared >= bestTargetsCleared)
        {
            bestTargetsCleared = safeCleared;
            bestTargetsTotal = safeTotal;
        }
    }

    public static void RecordTrsProgress(int clearedCount, int target, bool completed)
    {
        int safeTarget = Mathf.Max(1, target);
        int safeCleared = Mathf.Clamp(clearedCount, 0, safeTarget);

        if (completed)
        {
            trsPuzzleCompleted = true;
            if (safeCleared >= bestTrsStagesCleared)
            {
                bestTrsStagesCleared = safeCleared;
                bestTrsTarget = safeTarget;
            }
        }
        else if (!trsPuzzleCompleted && safeCleared >= bestTrsStagesCleared)
        {
            bestTrsStagesCleared = safeCleared;
            bestTrsTarget = safeTarget;
        }
    }

    public static void RecordCctvProgress(int fixedCount, int target, bool completed)
    {
        int safeTarget = Mathf.Max(1, target);
        int safeFixed = Mathf.Clamp(fixedCount, 0, safeTarget);

        if (completed)
        {
            cctvDutyCompleted = true;
            if (safeFixed >= bestCctvAnomaliesFixed)
            {
                bestCctvAnomaliesFixed = safeFixed;
                bestCctvTarget = safeTarget;
            }
        }
        else if (!cctvDutyCompleted && safeFixed >= bestCctvAnomaliesFixed)
        {
            bestCctvAnomaliesFixed = safeFixed;
            bestCctvTarget = safeTarget;
        }
    }

    public static void RecordMazeProgress(int found, int target, bool completed)
    {
        int safeTarget = Mathf.Max(1, target);
        int safeFound = Mathf.Clamp(found, 0, safeTarget);

        if (completed)
        {
            mazeCompleted = true;
            if (safeFound >= bestRelicsFound)
            {
                bestRelicsFound = safeFound;
                bestRelicsTarget = safeTarget;
            }
        }
        else if (!mazeCompleted && safeFound >= bestRelicsFound)
        {
            bestRelicsFound = safeFound;
            bestRelicsTarget = safeTarget;
        }
    }

    private Canvas loadingCanvas;
    private CanvasGroup canvasGroup;
    private TMP_Text titleText;
    private TMP_Text percentText;
    private UnityEngine.UI.Image progressFillImage;
    private bool isTransitioning;

    public bool IsTransitioning => isTransitioning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildLoadingScreenUI();
    }

    public static SceneTransitionManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        SceneTransitionManager existing = Object.FindAnyObjectByType<SceneTransitionManager>();
        if (existing != null) return existing;

        GameObject go = new GameObject("SceneTransitionManager");
        return go.AddComponent<SceneTransitionManager>();
    }

    public static void LoadSceneWithLoading(string sceneName, bool returnToLivingRoomVase = false, bool returnToStudyRoom = false, bool returnToPlayroom = false, bool returnToGardenPortal = false)
    {
        SceneTransitionManager mgr = EnsureInstance();
        if (mgr.isTransitioning) return;

        string currentScene = SceneManager.GetActiveScene().name;
        if (returnToGardenPortal || (sceneName == "SampleScene" && currentScene == "WandRangeScene"))
        {
            pendingReturnToGardenPortal = true;
            pendingReturnToPlayroom = false;
            pendingReturnToStudyRoom = false;
            pendingReturnToLivingRoomVase = false;
        }
        else if (returnToPlayroom || (sceneName == "SampleScene" && currentScene == "TransformPuzzleScene"))
        {
            pendingReturnToPlayroom = true;
            pendingReturnToGardenPortal = false;
            pendingReturnToStudyRoom = false;
            pendingReturnToLivingRoomVase = false;
        }
        else if (returnToStudyRoom || (sceneName == "SampleScene" && currentScene == "CCTVAnomalyScene"))
        {
            pendingReturnToStudyRoom = true;
            pendingReturnToGardenPortal = false;
            pendingReturnToLivingRoomVase = false;
            pendingReturnToPlayroom = false;
        }
        else if (returnToLivingRoomVase || (sceneName == "SampleScene" && currentScene == "RelicMazeScene"))
        {
            pendingReturnToLivingRoomVase = true;
            pendingReturnToGardenPortal = false;
            pendingReturnToStudyRoom = false;
            pendingReturnToPlayroom = false;
        }

        mgr.StartCoroutine(mgr.LoadSceneRoutine(sceneName));
    }

    private IEnumerator LoadSceneRoutine(string targetSceneName)
    {
        isTransitioning = true;

        if (loadingCanvas == null)
        {
            BuildLoadingScreenUI();
        }

        string label = targetSceneName == "RelicMazeScene"
            ? "ENTERING THE DARK RELIC MAZE..."
            : targetSceneName == "CCTVAnomalyScene"
                ? "LAUNCHING CCTV ANOMALY DUTY..."
                : targetSceneName == "TransformPuzzleScene"
                    ? "LAUNCHING 3D TRS ALIGNMENT CHALLENGE..."
                    : targetSceneName == "WandRangeScene"
                        ? "ENTERING ARCANE WAND TARGET RANGE..."
                        : targetSceneName == "SampleScene"
                            ? "RETURNING TO EXHIBITION HOUSE..."
                            : $"LOADING {targetSceneName.ToUpperInvariant()}...";

        if (titleText != null) titleText.text = label;
        SetProgressVisual(0f);

        loadingCanvas.gameObject.SetActive(true);
        yield return FadeCanvas(0f, 1f, 0.22f);

        AsyncOperation loadOp = SceneManager.LoadSceneAsync(targetSceneName);
        if (loadOp == null)
        {
            Debug.LogError($"[SceneTransitionManager] Failed to start async load for scene '{targetSceneName}'. Is it added to Build Settings?");
            yield return FadeCanvas(1f, 0f, 0.2f);
            loadingCanvas.gameObject.SetActive(false);
            isTransitioning = false;
            yield break;
        }

        loadOp.allowSceneActivation = false;
        float displayedProgress = 0f;

        while (loadOp.progress < 0.9f || displayedProgress < 0.96f)
        {
            float targetProgress = Mathf.Clamp01(loadOp.progress / 0.9f);
            displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, Time.unscaledDeltaTime * 2.5f);
            SetProgressVisual(displayedProgress);
            yield return null;
        }

        SetProgressVisual(1f);
        loadOp.allowSceneActivation = true;

        while (!loadOp.isDone)
        {
            yield return null;
        }

        // Wait one frame for Awake/Start on newly loaded scene objects
        yield return null;

        if (targetSceneName == "SampleScene" && pendingReturnToGardenPortal)
        {
            pendingReturnToGardenPortal = false;
            PlacePlayerAtGardenPortal();
        }
        else if (targetSceneName == "SampleScene" && pendingReturnToPlayroom)
        {
            pendingReturnToPlayroom = false;
            PlacePlayerAtPlayroomPortal();
        }
        else if (targetSceneName == "SampleScene" && pendingReturnToStudyRoom)
        {
            pendingReturnToStudyRoom = false;
            PlacePlayerAtStudyRoomCctv();
        }
        else if (targetSceneName == "SampleScene" && pendingReturnToLivingRoomVase)
        {
            pendingReturnToLivingRoomVase = false;
            PlacePlayerAtLivingRoomVase();
        }

        // Ensure cursor & movement are cleanly unlocked for gameplay
        PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
        if (pc != null)
        {
            pc.SetMovementEnabled(true);
        }

        yield return FadeCanvas(1f, 0f, 0.25f);
        loadingCanvas.gameObject.SetActive(false);
        isTransitioning = false;
    }

    private static void PlacePlayerAtGardenPortal()
    {
        PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
        WandRangePortal portal = Object.FindAnyObjectByType<WandRangePortal>();

        if (portal != null)
        {
            portal.RefreshPortalStatus();
            if (pc != null && portal.ReturnSpawnPoint != null)
            {
                pc.TeleportTo(portal.ReturnSpawnPoint);
                WeatherAndParticleManager.Instance?.OnPlayerZoneChanged("Garden Area", true);
                return;
            }
        }

        if (pc != null)
        {
            GameObject fallback = new GameObject("TempGardenReturn");
            fallback.transform.position = new Vector3(3.2f, 0.05f, 23.2f);
            fallback.transform.rotation = Quaternion.Euler(0f, 30f, 0f);
            pc.TeleportTo(fallback.transform);
            WeatherAndParticleManager.Instance?.OnPlayerZoneChanged("Garden Area", true);
            Destroy(fallback);
        }
    }

    private static void PlacePlayerAtPlayroomPortal()
    {
        PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
        TransformPuzzlePortal portal = Object.FindAnyObjectByType<TransformPuzzlePortal>();

        if (portal != null)
        {
            portal.RefreshPortalStatus();
            if (pc != null && portal.ReturnSpawnPoint != null)
            {
                pc.TeleportTo(portal.ReturnSpawnPoint);
                return;
            }
        }

        if (pc != null)
        {
            GameObject fallback = new GameObject("TempPlayroomReturn");
            fallback.transform.position = new Vector3(16.0f, 0.05f, 3.8f);
            fallback.transform.rotation = Quaternion.Euler(0f, -40f, 0f);
            pc.TeleportTo(fallback.transform);
            Destroy(fallback);
        }
    }

    private static void PlacePlayerAtStudyRoomCctv()
    {
        PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
        CCTVSecurityStation cctv = Object.FindAnyObjectByType<CCTVSecurityStation>();

        if (cctv != null)
        {
            cctv.RefreshMinigameStatus();
            if (pc != null && cctv.ReturnSpawnPoint != null)
            {
                pc.TeleportTo(cctv.ReturnSpawnPoint);
                return;
            }
        }

        if (pc != null)
        {
            GameObject fallback = new GameObject("TempStudyReturn");
            fallback.transform.position = new Vector3(-20.0f, 0.05f, 3.6f);
            fallback.transform.rotation = Quaternion.identity;
            pc.TeleportTo(fallback.transform);
            Destroy(fallback);
        }
    }

    private static void PlacePlayerAtLivingRoomVase()
    {
        PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
        AncientRelicVasePortal vase = Object.FindAnyObjectByType<AncientRelicVasePortal>();

        if (vase != null)
        {
            vase.RefreshTrophyDisplay();
            if (pc != null && vase.ReturnSpawnPoint != null)
            {
                pc.TeleportTo(vase.ReturnSpawnPoint);
            }
        }
        else if (pc != null)
        {
            GameObject fallback = new GameObject("TempLivingReturn");
            fallback.transform.position = new Vector3(0f, 0f, -2.5f);
            fallback.transform.rotation = Quaternion.identity;
            pc.TeleportTo(fallback.transform);
            Destroy(fallback);
        }
    }

    private IEnumerator FadeCanvas(float fromAlpha, float toAlpha, float duration)
    {
        if (canvasGroup == null) yield break;

        float elapsed = 0f;
        canvasGroup.alpha = fromAlpha;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        canvasGroup.alpha = toAlpha;
    }

    private void SetProgressVisual(float normalized)
    {
        float clamped = Mathf.Clamp01(normalized);
        if (progressFillImage != null)
        {
            progressFillImage.rectTransform.anchorMax = new Vector2(clamped, 1f);
        }
        if (percentText != null)
        {
            percentText.text = $"{Mathf.RoundToInt(clamped * 100f)}%";
        }
    }

    private void BuildLoadingScreenUI()
    {
        GameObject canvasObj = new GameObject("LoadingScreenCanvas");
        canvasObj.transform.SetParent(transform, false);

        loadingCanvas = canvasObj.AddComponent<Canvas>();
        loadingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        loadingCanvas.sortingOrder = 999;

        UnityEngine.UI.CanvasScaler scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        canvasGroup = canvasObj.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 0f;

        // Dark full-screen backdrop
        GameObject bg = new GameObject("Backdrop", typeof(RectTransform));
        bg.transform.SetParent(canvasObj.transform, false);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        UnityEngine.UI.Image bgImg = bg.AddComponent<UnityEngine.UI.Image>();
        bgImg.color = new Color(0.015f, 0.028f, 0.055f, 0.98f);

        // Center card
        GameObject card = new GameObject("LoadingCard", typeof(RectTransform));
        card.transform.SetParent(bg.transform, false);
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(780f, 220f);
        UnityEngine.UI.Image cardImg = card.AddComponent<UnityEngine.UI.Image>();
        cardImg.color = new Color(0.06f, 0.09f, 0.16f, 0.95f);

        // Gold top accent
        GameObject accent = new GameObject("GoldAccent", typeof(RectTransform));
        accent.transform.SetParent(card.transform, false);
        RectTransform acRt = accent.GetComponent<RectTransform>();
        acRt.anchorMin = new Vector2(0f, 1f);
        acRt.anchorMax = new Vector2(1f, 1f);
        acRt.pivot = new Vector2(0.5f, 1f);
        acRt.sizeDelta = new Vector2(0f, 5f);
        accent.AddComponent<UnityEngine.UI.Image>().color = new Color(0.96f, 0.62f, 0.04f, 1f);

        // Title Text
        GameObject titleObj = new GameObject("TitleText", typeof(RectTransform));
        titleObj.transform.SetParent(card.transform, false);
        RectTransform tRt = titleObj.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0f, 0.58f);
        tRt.anchorMax = new Vector2(1f, 0.88f);
        tRt.offsetMin = new Vector2(36f, 0f);
        tRt.offsetMax = new Vector2(-36f, 0f);
        titleText = titleObj.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) titleText.font = TMP_Settings.defaultFontAsset;
        titleText.text = "LOADING EXHIBITION...";
        titleText.fontSize = 30f;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(0.97f, 0.98f, 1f, 1f);

        // Progress Bar Track
        GameObject trackObj = new GameObject("ProgressTrack", typeof(RectTransform));
        trackObj.transform.SetParent(card.transform, false);
        RectTransform trRt = trackObj.GetComponent<RectTransform>();
        trRt.anchorMin = new Vector2(0.08f, 0.36f);
        trRt.anchorMax = new Vector2(0.92f, 0.48f);
        trRt.offsetMin = Vector2.zero;
        trRt.offsetMax = Vector2.zero;
        trackObj.AddComponent<UnityEngine.UI.Image>().color = new Color(0.15f, 0.21f, 0.30f, 1f);

        // Progress Fill
        GameObject fillObj = new GameObject("ProgressFill", typeof(RectTransform));
        fillObj.transform.SetParent(trackObj.transform, false);
        RectTransform flRt = fillObj.GetComponent<RectTransform>();
        flRt.anchorMin = Vector2.zero;
        flRt.anchorMax = new Vector2(0f, 1f);
        flRt.offsetMin = Vector2.zero;
        flRt.offsetMax = Vector2.zero;
        progressFillImage = fillObj.AddComponent<UnityEngine.UI.Image>();
        progressFillImage.color = new Color(0.96f, 0.62f, 0.04f, 1f);

        // Percentage Readout
        GameObject pctObj = new GameObject("PercentText", typeof(RectTransform));
        pctObj.transform.SetParent(card.transform, false);
        RectTransform pRt = pctObj.GetComponent<RectTransform>();
        pRt.anchorMin = new Vector2(0f, 0.12f);
        pRt.anchorMax = new Vector2(1f, 0.32f);
        pRt.offsetMin = Vector2.zero;
        pRt.offsetMax = Vector2.zero;
        percentText = pctObj.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) percentText.font = TMP_Settings.defaultFontAsset;
        percentText.text = "0%";
        percentText.fontSize = 22f;
        percentText.fontStyle = FontStyles.Bold;
        percentText.alignment = TextAlignmentOptions.Center;
        percentText.color = new Color(0.58f, 0.64f, 0.72f, 1f);

        canvasObj.SetActive(false);
    }
}
