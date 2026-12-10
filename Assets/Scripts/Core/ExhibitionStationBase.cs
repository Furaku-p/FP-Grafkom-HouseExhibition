using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Abstract base class for interactive Computer Graphics exhibition lab stations.
/// Encapsulates room-zone lifecycle management, automatic reset on room exit,
/// zone-gated animation/power state, and shared 3D raycast-plane slider dragging.
/// </summary>
public abstract class ExhibitionStationBase : MonoBehaviour
{
    /// <summary>Whether this station's Update loop and animations are currently active.</summary>
    protected bool stationActive;

    /// <summary>Whether this station is powered ON (used primarily by off-screen RenderTexture stations).</summary>
    protected bool isPoweredOn;

    /// <summary>Layer mask resolving the custom "Interactable" physics layer for slider raycasting.</summary>
    protected int interactableMask;

    /// <summary>Current slider being smoothly dragged via Left Mouse Button, if any.</summary>
    protected LivingRoomLabSlider activeDragSlider;

    /// <summary>Canonical room zone name that owns this station (e.g., "Study Room", "Playroom").</summary>
    protected abstract string OwnerZoneName { get; }

    public bool IsStationActive => stationActive;
    public virtual bool IsPoweredOn => isPoweredOn;

    protected virtual void Awake()
    {
        int layer = LayerMask.NameToLayer("Interactable");
        interactableMask = layer >= 0 ? (1 << layer) : (1 << 8);
    }

    protected virtual void OnEnable()
    {
        WeatherAndParticleManager.OnZoneTransition += HandleZoneTransitionInternal;
    }

    protected virtual void OnDisable()
    {
        WeatherAndParticleManager.OnZoneTransition -= HandleZoneTransitionInternal;
    }

    /// <summary>
    /// Enables or pauses station animations and interactive polling when entering/leaving its room.
    /// Invoked centrally by <see cref="HousePerformanceOptimizer"/>.
    /// </summary>
    public virtual void SetStationActive(bool active)
    {
        stationActive = active;
        if (!active)
        {
            activeDragSlider = null;
        }
    }

    /// <summary>
    /// Toggles station power state (override in RenderTexture camera stations to enable/disable cameras).
    /// </summary>
    public virtual void SetPowerState(bool on)
    {
        isPoweredOn = on;
    }

    /// <summary>
    /// Restores all sliders, toggles, transforms, and visual readouts back to their default state.
    /// </summary>
    public abstract void ResetToDefault();

    /// <summary>
    /// Checks whether a reported zone trigger name matches this station's owner room.
    /// </summary>
    protected virtual bool MatchesOwnerZone(string zoneName)
    {
        if (string.Equals(zoneName, OwnerZoneName, System.StringComparison.Ordinal))
        {
            return true;
        }

        // Accept both "Playroom" and "Play Room" aliases cleanly.
        if (OwnerZoneName == "Playroom" && zoneName == "Play Room")
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Invoked automatically when the player exits <see cref="OwnerZoneName"/> into another room or corridor.
    /// </summary>
    protected virtual void OnExitOwnerZone()
    {
        activeDragSlider = null;
        ResetToDefault();
    }

    private void HandleZoneTransitionInternal(string previousZone, string newZone)
    {
        if (MatchesOwnerZone(previousZone) && !MatchesOwnerZone(newZone))
        {
            OnExitOwnerZone();
        }
    }

    /// <summary>
    /// Shared raycast-plane drag handler for 3D wall/console <see cref="LivingRoomLabSlider"/> widgets.
    /// Projects the center-screen view ray onto the slider's local track plane and converts the hit X
    /// coordinate into a normalized [0, 1] parameter value.
    /// </summary>
    protected void ProcessSliderDragInput(params LivingRoomLabSlider[] ownedSliders)
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || Cursor.lockState != CursorLockMode.Locked)
        {
            activeDragSlider = null;
            return;
        }

        Camera mainCam = Camera.main;
        if (mainCam == null) return;

        // Begin drag when pressing LMB while aiming at one of this station's sliders
        if (mouse.leftButton.wasPressedThisFrame)
        {
            Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, 3.8f, interactableMask, QueryTriggerInteraction.Collide))
            {
                LivingRoomLabSlider hitSlider = hit.collider.GetComponentInParent<LivingRoomLabSlider>();
                for (int i = 0; i < ownedSliders.Length; i++)
                {
                    if (hitSlider != null && hitSlider == ownedSliders[i])
                    {
                        activeDragSlider = hitSlider;
                        break;
                    }
                }
            }
        }

        // Continuously project aim ray onto slider plane while LMB is held
        if (activeDragSlider != null && mouse.leftButton.isPressed)
        {
            Transform tr = activeDragSlider.TrackTransform;
            Plane sliderPlane = new Plane(-tr.forward, tr.position);
            Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (sliderPlane.Raycast(ray, out float enter) && enter > 0f && enter < 5.0f)
            {
                Vector3 localHit = tr.InverseTransformPoint(ray.GetPoint(enter));
                float halfW = Mathf.Max(0.05f, activeDragSlider.TrackHalfWidth);
                float normalizedT = Mathf.InverseLerp(-halfW, halfW, localHit.x);
                activeDragSlider.SetNormalizedValue(normalizedT);
            }
        }

        if (mouse.leftButton.wasReleasedThisFrame)
        {
            activeDragSlider = null;
        }
    }
}
