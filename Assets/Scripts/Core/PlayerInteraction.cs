using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactionRange = 3.5f;
    [SerializeField] private LayerMask interactableLayer;

    [Header("References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Camera playerCamera;

    private IInteractable currentInteractable;
    private string currentPromptText = string.Empty;
    private int ignoreRaycastMask;

    public event Action<string> OnPromptChanged;

    public string CurrentPromptText => currentPromptText;
    public IInteractable CurrentInteractable => currentInteractable;

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }

        if (interactableLayer.value == 0)
        {
            int layerIndex = LayerMask.NameToLayer("Interactable");
            if (layerIndex != -1)
            {
                interactableLayer = 1 << layerIndex;
            }
        }

        int ignoreIdx = LayerMask.NameToLayer("Ignore Raycast");
        ignoreRaycastMask = ignoreIdx >= 0 ? (1 << ignoreIdx) : (1 << 2);
    }

    private void OnDisable()
    {
        SetCurrentTarget(null, string.Empty);
    }

    private void Update()
    {
        bool canInteract = playerController == null || playerController.IsMovementEnabled;
        if (!canInteract)
        {
            SetCurrentTarget(null, string.Empty);
            return;
        }

        Camera activeCamera = playerCamera != null ? playerCamera : Camera.main;
        if (activeCamera == null)
        {
            SetCurrentTarget(null, string.Empty);
            return;
        }

        Ray ray = activeCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        IInteractable detected = null;
        string prompt = string.Empty;

        // 1. Strict line-of-sight obstruction check against all solid non-interactable geometry (walls, closed panels, furniture)
        int solidBlockerMask = ~(ignoreRaycastMask | interactableLayer.value);
        float maxVisibleDistance = interactionRange;

        if (Physics.Raycast(ray, out RaycastHit blockerHit, interactionRange, solidBlockerMask, QueryTriggerInteraction.Ignore))
        {
            maxVisibleDistance = blockerHit.distance;
        }

        // 2. Only allow targeting interactables strictly closer than any obstructing wall/surface
        if (Physics.Raycast(ray, out RaycastHit hit, maxVisibleDistance + 0.01f, interactableLayer, QueryTriggerInteraction.Collide))
        {
            if (hit.collider != null && hit.distance <= maxVisibleDistance + 0.01f)
            {
                detected = hit.collider.GetComponentInParent<IInteractable>();
                if (detected != null)
                {
                    prompt = detected.GetPromptText() ?? string.Empty;
                }
            }
        }

        SetCurrentTarget(detected, prompt);

        Keyboard keyboard = Keyboard.current;
        if (currentInteractable != null && keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            currentInteractable.Interact();
        }
    }

    private void SetCurrentTarget(IInteractable target, string prompt)
    {
        currentInteractable = target;
        string safePrompt = prompt ?? string.Empty;

        if (!string.Equals(currentPromptText, safePrompt, StringComparison.Ordinal))
        {
            currentPromptText = safePrompt;
            OnPromptChanged?.Invoke(currentPromptText);
        }
    }
}
