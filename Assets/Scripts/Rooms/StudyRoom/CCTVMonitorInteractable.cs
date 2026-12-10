using UnityEngine;

public class CCTVMonitorInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private int cameraIndex = 0; // -1 means Master Focus Screen
    [SerializeField] private string monitorDisplayName = "CAM 01";

    public int CameraIndex => cameraIndex;

    public string GetPromptText()
    {
        var mgr = CCTVAnomalyGameManager.Instance;
        if (mgr == null) return "[E] Report Anomaly";

        if (cameraIndex >= 0)
        {
            mgr.FocusCamera(cameraIndex);
        }

        string label = cameraIndex >= 0 ? monitorDisplayName : mgr.FocusedCameraName;
        if (mgr.IsBaselinePhase)
        {
            return $"Observing {label} (Baseline) — [Space] Start Shift  |  [F] Fullscreen";
        }
        return $"[E] Report Anomaly on {label}  ([1-7] Switch | [F] Fullscreen)";
    }

    public void Interact()
    {
        var mgr = CCTVAnomalyGameManager.Instance;
        if (mgr == null) return;

        int targetCam = cameraIndex >= 0 ? cameraIndex : mgr.FocusedCameraIndex;
        mgr.ReportAnomalyOnCamera(targetCam);
    }
}
