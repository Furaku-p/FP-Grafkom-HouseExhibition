using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RelicMazeManager : MonoBehaviour
{
    [System.Serializable]
    public class MazeLayoutConfig
    {
        public string layoutName = "Layout A";
        public GameObject layoutRoot;
        public Transform[] anchorNodes;
    }

    public static RelicMazeManager Instance { get; private set; }

    [Header("Pre-Built Solvable Maze Layouts (A / B / C)")]
    [SerializeField] private MazeLayoutConfig[] mazeLayouts;

    [Header("Relic Pool (5 Distinct PBR Relics, 3-5 Placed per Run)")]
    [SerializeField] private MazeRelicCollectible[] relicPool;
    [SerializeField] private int minRelicsPerRun = 3;
    [SerializeField] private int maxRelicsPerRun = 5;

    [Header("Maze References & HUD")]
    [SerializeField] private MazeExitPortal mainExitPortal;
    [SerializeField] private TMP_Text mazeHudStatusText;
    [SerializeField] private TMP_Text exitHintText;
    [SerializeField] private Button exitMazeButton;

    private int totalRelics = 4;
    private int relicsCollected;
    private int activeLayoutIndex = -1;
    private string activeLayoutName = "Layout A";
    private FlashlightItem flashlight;
    private bool exitTriggered;

    private Vector3 activeSpawnPosition;
    private Vector3 activeExitPosition;
    private readonly List<Vector3> activeRelicPositions = new List<Vector3>();

    public int RelicsCollected => relicsCollected;
    public int TotalRelics => totalRelics;
    public bool AllRelicsFound => relicsCollected >= totalRelics;
    public int ActiveLayoutIndex => activeLayoutIndex;
    public string ActiveLayoutName => activeLayoutName;
    public Vector3 ActiveSpawnPosition => activeSpawnPosition;
    public Vector3 ActiveExitPosition => activeExitPosition;
    public IReadOnlyList<Vector3> ActiveRelicPositions => activeRelicPositions;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        if (exitMazeButton != null)
        {
            exitMazeButton.onClick.AddListener(ExitMazeToLivingRoom);
        }
    }

    private void OnDisable()
    {
        if (exitMazeButton != null)
        {
            exitMazeButton.onClick.RemoveListener(ExitMazeToLivingRoom);
        }
    }

    private void Start()
    {
        flashlight = Object.FindAnyObjectByType<FlashlightItem>();

        if (exitHintText != null)
        {
            exitHintText.text = "[Esc] or [X] Exit Maze to Living Room";
        }

        SetupRandomRun();
    }

    private void Update()
    {
        if (exitTriggered) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        bool panelOpen = ExhibitionUIManager.Instance != null && ExhibitionUIManager.Instance.IsAnyPanelOpen;
        bool pressedX = keyboard.xKey.wasPressedThisFrame;
        bool pressedEsc = !panelOpen && keyboard.escapeKey.wasPressedThisFrame;

        if (pressedX || pressedEsc)
        {
            ExitMazeToLivingRoom();
        }
    }

    public void SetupRandomRun(int forcedLayoutIndex = -1)
    {
        relicsCollected = 0;
        exitTriggered = false;
        activeRelicPositions.Clear();

        // 1. Choose Maze Layout A / B / C (avoiding immediate repeat unless forced)
        if (mazeLayouts != null && mazeLayouts.Length > 0)
        {
            if (forcedLayoutIndex >= 0 && forcedLayoutIndex < mazeLayouts.Length)
            {
                activeLayoutIndex = forcedLayoutIndex;
            }
            else if (mazeLayouts.Length == 1)
            {
                activeLayoutIndex = 0;
            }
            else
            {
                List<int> candidates = new List<int>(mazeLayouts.Length);
                for (int i = 0; i < mazeLayouts.Length; i++)
                {
                    if (i != SceneTransitionManager.lastMazeLayoutIndex)
                    {
                        candidates.Add(i);
                    }
                }
                activeLayoutIndex = candidates[Random.Range(0, candidates.Count)];
            }

            SceneTransitionManager.lastMazeLayoutIndex = activeLayoutIndex;

            for (int i = 0; i < mazeLayouts.Length; i++)
            {
                if (mazeLayouts[i] != null && mazeLayouts[i].layoutRoot != null)
                {
                    mazeLayouts[i].layoutRoot.SetActive(i == activeLayoutIndex);
                }
            }

            MazeLayoutConfig selected = mazeLayouts[activeLayoutIndex];
            activeLayoutName = string.IsNullOrWhiteSpace(selected.layoutName)
                ? $"Layout {(char)('A' + activeLayoutIndex)}"
                : selected.layoutName;

            AssignRandomizedAnchors(selected.anchorNodes);
        }
        else
        {
            totalRelics = Mathf.Clamp(Random.Range(minRelicsPerRun, maxRelicsPerRun + 1), 1, 5);
        }

        // 2. Update Lecture Notes with dynamic active layout & relic count
        if (ExhibitionUIManager.Instance != null)
        {
            ExhibitionUIManager.Instance.SetActiveRoom(
                $"The Dark Relic Maze — {activeLayoutName}",
                "Spot Lights, Specular Inspection & Real-Time Shadows",
                "<b>Real-Time Spot Light Cones</b>\n" +
                "Your Tactical Flashlight is a real-time URP Spot Light casting Soft Shadows. Switching between <b>Wide Floodlight (65°)</b> and <b>Focused Specular Beam (24°)</b> demonstrates cone angle, range attenuation, and shadow resolution.\n\n" +
                "<b>PBR Specular Glints & Normal Maps</b>\n" +
                "In near-zero ambient light, metallic and normal-mapped ancient relics only reveal their specular highlights and relief detail when directly struck by your flashlight beam.\n\n" +
                $"<b>Run Objective ({activeLayoutName})</b>\n" +
                $"Illuminate and collect all <b>{totalRelics} Ancient Relics</b> with [E], then unlock the Exit Portal to return to the Living Room. Press <b>[Esc]</b> or <b>[X]</b> anytime to exit immediately."
            );
        }

        mainExitPortal?.RefreshPortalState(false, 0, totalRelics);
        RefreshHUD();
    }

    private void AssignRandomizedAnchors(Transform[] anchorNodes)
    {
        if (anchorNodes == null || anchorNodes.Length < 2)
        {
            Debug.LogWarning("[RelicMazeManager] Active layout has insufficient anchor nodes.");
            return;
        }

        // Collect valid non-null anchors and shuffle
        List<Transform> anchors = new List<Transform>(anchorNodes.Length);
        for (int i = 0; i < anchorNodes.Length; i++)
        {
            if (anchorNodes[i] != null) anchors.Add(anchorNodes[i]);
        }
        Shuffle(anchors);

        // A. Player Spawn at first shuffled anchor
        Transform spawnAnchor = anchors[0];
        activeSpawnPosition = spawnAnchor.position;
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            player.TeleportTo(spawnAnchor);
        }

        // B. Pick a distant anchor for the Main Exit Portal (randomly among top 3 farthest nodes)
        List<Transform> remaining = new List<Transform>(anchors.Count - 1);
        for (int i = 1; i < anchors.Count; i++) remaining.Add(anchors[i]);
        remaining.Sort((a, b) =>
            Vector3.SqrMagnitude(b.position - spawnAnchor.position)
            .CompareTo(Vector3.SqrMagnitude(a.position - spawnAnchor.position)));

        int distantPoolCount = Mathf.Min(3, remaining.Count);
        int exitPickIdx = Random.Range(0, distantPoolCount);
        Transform exitAnchor = remaining[exitPickIdx];
        remaining.RemoveAt(exitPickIdx);
        activeExitPosition = exitAnchor.position;

        if (mainExitPortal != null)
        {
            mainExitPortal.transform.position = exitAnchor.position;
            mainExitPortal.transform.rotation = exitAnchor.rotation;
        }

        // C. Choose random target relic count between 3 and 5 (clamped to pool & remaining anchors)
        int maxPossible = relicPool != null ? Mathf.Min(maxRelicsPerRun, relicPool.Length, remaining.Count) : 0;
        int minPossible = Mathf.Min(minRelicsPerRun, maxPossible);
        totalRelics = maxPossible > 0 ? Random.Range(minPossible, maxPossible + 1) : 0;

        if (relicPool != null && relicPool.Length > 0)
        {
            List<MazeRelicCollectible> shuffledRelics = new List<MazeRelicCollectible>(relicPool);
            Shuffle(shuffledRelics);
            Shuffle(remaining);

            for (int i = 0; i < shuffledRelics.Count; i++)
            {
                MazeRelicCollectible relic = shuffledRelics[i];
                if (relic == null) continue;

                if (i < totalRelics && i < remaining.Count)
                {
                    Transform node = remaining[i];
                    relic.transform.position = node.position;
                    relic.transform.rotation = node.rotation;
                    relic.ResetForNewRun();
                    activeRelicPositions.Add(node.position);
                }
                else
                {
                    relic.gameObject.SetActive(false);
                }
            }
        }
    }

    public void RegisterRelicCollected(MazeRelicCollectible relic)
    {
        relicsCollected = Mathf.Clamp(relicsCollected + 1, 0, totalRelics);
        bool unlocked = AllRelicsFound;
        SceneTransitionManager.RecordMazeProgress(relicsCollected, totalRelics, unlocked);

        mainExitPortal?.RefreshPortalState(unlocked, relicsCollected, totalRelics);
        RefreshHUD();
    }

    public void ExitMazeToLivingRoom()
    {
        if (exitTriggered) return;
        exitTriggered = true;

        SceneTransitionManager.RecordMazeProgress(relicsCollected, totalRelics, AllRelicsFound);
        SceneTransitionManager.LoadSceneWithLoading("SampleScene", returnToLivingRoomVase: true);
    }

    public void RefreshHUD()
    {
        if (mazeHudStatusText == null) return;

        if (flashlight == null) flashlight = Object.FindAnyObjectByType<FlashlightItem>();

        string beamLabel = flashlight == null
            ? "Flashlight Ready"
            : !flashlight.IsLightOn
                ? "Flashlight: OFF [LMB]"
                : flashlight.CurrentBeamMode == FlashlightItem.BeamMode.WideFloodlight
                    ? "Beam: Wide Flood (65°) [RMB/R]"
                    : "Beam: Focused Specular (24°) [RMB/R]";

        string relicLine = AllRelicsFound
            ? $"<color=#34D399><b>Relics Found: {relicsCollected} / {totalRelics} — EXIT PORTAL UNLOCKED!</b></color>"
            : $"<color=#FBBF24><b>Relics Found: {relicsCollected} / {totalRelics}</b></color>";

        mazeHudStatusText.text =
            $"<size=80%><color=#94A3B8>{activeLayoutName}</color></size>\n" +
            $"{relicLine}\n" +
            $"<size=82%>{beamLabel}</size>";
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }
}
