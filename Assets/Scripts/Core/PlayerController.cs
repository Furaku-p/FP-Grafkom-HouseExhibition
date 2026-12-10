using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 4.5f;
    [SerializeField] private float sprintSpeed = 7.5f;
    [SerializeField] private float jumpHeight = 1.25f;
    [SerializeField] private float gravity = -19.62f;

    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float maxLookAngle = 85f;

    [Header("Presentation Waypoints (F1 - F5)")]
    public Transform[] roomWaypoints = new Transform[5];

    private CharacterController characterController;
    private float verticalVelocity;
    private float cameraPitch;
    private bool isMovementEnabled = true;
    private bool isSeated = false;

    public bool IsMovementEnabled => isMovementEnabled;
    public bool IsSeated => isSeated;
    public Transform CameraTransform => cameraTransform;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        if (cameraTransform == null)
        {
            Camera childCamera = GetComponentInChildren<Camera>();
            if (childCamera != null)
            {
                cameraTransform = childCamera.transform;
            }
            else if (Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }

        if (cameraTransform != null)
        {
            float initialPitch = cameraTransform.localEulerAngles.x;
            if (initialPitch > 180f)
            {
                initialPitch -= 360f;
            }
            cameraPitch = Mathf.Clamp(initialPitch, -maxLookAngle, maxLookAngle);
        }
    }

    private void Start()
    {
        SetMovementEnabled(true);
    }

    private void Update()
    {
        if (!isMovementEnabled)
        {
            return;
        }

        if (isSeated)
        {
            HandleMouseLook();
            return;
        }

        HandleWaypointHotkeys();
        HandleMouseLook();
        HandleMovement();
    }

    public void SetSeatedMode(bool seated)
    {
        isSeated = seated;
        verticalVelocity = 0f;
        if (characterController != null)
        {
            characterController.enabled = !seated;
        }
    }

    public void SetMovementEnabled(bool enabled)
    {
        isMovementEnabled = enabled;
        Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !enabled;

        if (!enabled)
        {
            verticalVelocity = 0f;
        }
    }

    public void TeleportTo(Transform target)
    {
        if (target == null)
        {
            Debug.LogWarning("[PlayerController] TeleportTo called with a null target.", this);
            return;
        }

        if (characterController == null)
        {
            characterController = GetComponent<CharacterController>();
        }

        bool wasEnabled = characterController != null && characterController.enabled;
        if (characterController != null)
        {
            characterController.enabled = false;
        }

        transform.position = target.position;
        transform.rotation = Quaternion.Euler(0f, target.eulerAngles.y, 0f);

        cameraPitch = 0f;
        if (cameraTransform != null)
        {
            cameraTransform.localRotation = Quaternion.identity;
        }

        verticalVelocity = 0f;
        Physics.SyncTransforms();

        if (characterController != null)
        {
            characterController.enabled = wasEnabled;
        }
    }

    private void HandleMouseLook()
    {
        if (cameraTransform == null || Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }

        Vector2 mouseDelta = mouse.delta.ReadValue() * mouseSensitivity;
        transform.Rotate(Vector3.up * mouseDelta.x);

        cameraPitch = Mathf.Clamp(cameraPitch - mouseDelta.y, -maxLookAngle, maxLookAngle);
        cameraTransform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    private void HandleMovement()
    {
        if (characterController == null || !characterController.enabled)
        {
            return;
        }

        bool isGrounded = characterController.isGrounded;
        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        Vector2 moveInput = Vector2.zero;
        bool isSprinting = false;
        bool jumpPressed = false;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed) moveInput.y += 1f;
            if (keyboard.sKey.isPressed) moveInput.y -= 1f;
            if (keyboard.dKey.isPressed) moveInput.x += 1f;
            if (keyboard.aKey.isPressed) moveInput.x -= 1f;

            isSprinting = keyboard.leftShiftKey.isPressed;
            jumpPressed = keyboard.spaceKey.wasPressedThisFrame;
        }

        if (moveInput.sqrMagnitude > 1f)
        {
            moveInput.Normalize();
        }

        float speed = isSprinting ? sprintSpeed : walkSpeed;
        Vector3 moveDirection = transform.right * moveInput.x + transform.forward * moveInput.y;

        if (jumpPressed && isGrounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 displacement = (moveDirection * speed) + (Vector3.up * verticalVelocity);
        characterController.Move(displacement * Time.deltaTime);
    }

    private void HandleWaypointHotkeys()
    {
        if (roomWaypoints == null || roomWaypoints.Length == 0)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.f1Key.wasPressedThisFrame) TryTeleportToIndex(0);
        else if (keyboard.f2Key.wasPressedThisFrame) TryTeleportToIndex(1);
        else if (keyboard.f3Key.wasPressedThisFrame) TryTeleportToIndex(2);
        else if (keyboard.f4Key.wasPressedThisFrame) TryTeleportToIndex(3);
        else if (keyboard.f5Key.wasPressedThisFrame) TryTeleportToIndex(4);
    }

    private void TryTeleportToIndex(int index)
    {
        if (roomWaypoints == null || index < 0 || index >= roomWaypoints.Length)
        {
            return;
        }

        if (roomWaypoints[index] != null)
        {
            TeleportTo(roomWaypoints[index]);
        }
    }
}
