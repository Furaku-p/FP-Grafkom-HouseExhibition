using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive furniture seating component (<see cref="IInteractable"/>) attached to sofas,
/// gallery benches, study stools, lounge chairs, and garden/front-yard benches.
/// Smoothly lerps the player onto <see cref="seatAnchor"/>, disables walking via
/// <see cref="PlayerController.SetSeatedMode"/> while preserving mouse look, and restores
/// the player beside the seat on <c>[E]</c> or <c>[Space]</c>.
/// </summary>
public class InteractiveSeat : MonoBehaviour, IInteractable
{
    public static InteractiveSeat ActiveSeat { get; private set; }

    [Header("Seat Settings")]
    [SerializeField] private string seatDisplayName = "Lounge Seat";
    [SerializeField] private Transform seatAnchor;
    [SerializeField] private Transform standExitPoint;
    [SerializeField] private float seatedCameraLocalY = 1.18f;
    [SerializeField] private float transitionSpeed = 9f;

    private PlayerController seatedPlayer;
    private float savedCameraLocalY = 1.62f;
    private Vector3 savedStandPos;
    private float sitCooldown;
    private bool isTransitioning;

    public bool IsOccupied => seatedPlayer != null;
    public string SeatDisplayName => seatDisplayName;

    public void Interact()
    {
        if (sitCooldown > 0f) return;

        if (seatedPlayer != null)
        {
            StandUp();
            return;
        }

        if (ActiveSeat != null && ActiveSeat != this)
        {
            ActiveSeat.StandUp();
        }

        PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
        if (pc != null)
        {
            SitDown(pc);
        }
    }

    public string GetPromptText()
    {
        return IsOccupied
            ? "[E / Space] Stand Up"
            : $"[E] Sit on {seatDisplayName}";
    }

    public void SitDown(PlayerController pc)
    {
        if (pc == null) return;
        seatedPlayer = pc;
        ActiveSeat = this;
        sitCooldown = 0.25f;

        savedStandPos = pc.transform.position;
        if (pc.CameraTransform != null)
        {
            savedCameraLocalY = pc.CameraTransform.localPosition.y;
        }

        pc.SetSeatedMode(true);
        isTransitioning = true;

        Transform anchor = seatAnchor != null ? seatAnchor : transform;
        pc.transform.rotation = Quaternion.Euler(0f, anchor.eulerAngles.y, 0f);
    }

    public void StandUp()
    {
        if (seatedPlayer == null) return;

        PlayerController pc = seatedPlayer;
        seatedPlayer = null;
        if (ActiveSeat == this) ActiveSeat = null;
        isTransitioning = false;
        sitCooldown = 0.25f;

        Vector3 exitPos = standExitPoint != null
            ? standExitPoint.position
            : (seatAnchor != null ? seatAnchor.position + seatAnchor.forward * 0.95f : savedStandPos);
        exitPos.y = Mathf.Max(0.05f, savedStandPos.y);

        pc.transform.position = exitPos;
        if (pc.CameraTransform != null)
        {
            Vector3 clp = pc.CameraTransform.localPosition;
            clp.y = savedCameraLocalY;
            pc.CameraTransform.localPosition = clp;
        }

        Physics.SyncTransforms();
        pc.SetSeatedMode(false);
    }

    private void Update()
    {
        if (sitCooldown > 0f)
        {
            sitCooldown -= Time.deltaTime;
        }

        if (seatedPlayer == null) return;

        Transform anchor = seatAnchor != null ? seatAnchor : transform;
        if (isTransitioning)
        {
            seatedPlayer.transform.position = Vector3.Lerp(seatedPlayer.transform.position, anchor.position, Time.deltaTime * transitionSpeed);
            if (seatedPlayer.CameraTransform != null)
            {
                Vector3 clp = seatedPlayer.CameraTransform.localPosition;
                clp.y = Mathf.Lerp(clp.y, seatedCameraLocalY, Time.deltaTime * transitionSpeed);
                seatedPlayer.CameraTransform.localPosition = clp;
            }
            if (Vector3.Distance(seatedPlayer.transform.position, anchor.position) < 0.02f)
            {
                seatedPlayer.transform.position = anchor.position;
                isTransitioning = false;
            }
        }

        // Allow standing up anytime with [E] or [Space]
        if (sitCooldown <= 0f)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
            {
                StandUp();
            }
        }
    }

    private void OnGUI()
    {
        if (seatedPlayer == null) return;
        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        style.normal.textColor = new Color(1f, 0.94f, 0.60f);
        float w = 280f, h = 38f;
        GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 96f, w, h), "[E / Space] Stand Up", style);
    }
}
