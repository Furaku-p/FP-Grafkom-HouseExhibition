using UnityEngine;

public class InteractiveDoor : MonoBehaviour, IInteractable
{
    [Header("Door Identity")]
    [SerializeField] private string doorLabel = "Door";

    [Header("Hinge Pivots")]
    [SerializeField] private Transform primaryHinge;
    [SerializeField] private Transform secondaryHinge;

    [Header("Swing Settings")]
    [SerializeField] private float openAngle = 95f;
    [SerializeField] private float swingSpeed = 240f;
    [SerializeField] private bool startOpen = false;

    private bool isOpen;
    private float currentAngle;
    private float targetAngle;
    private Quaternion primaryClosedRot = Quaternion.identity;
    private Quaternion secondaryClosedRot = Quaternion.identity;

    public bool IsOpen => isOpen;
    public string DoorLabel => doorLabel;

    private void Awake()
    {
        if (primaryHinge != null)
        {
            primaryClosedRot = primaryHinge.localRotation;
        }
        if (secondaryHinge != null)
        {
            secondaryClosedRot = secondaryHinge.localRotation;
        }

        isOpen = startOpen;
        targetAngle = isOpen ? openAngle : 0f;
        currentAngle = targetAngle;
        ApplyHingeAngles();
    }

    private void Update()
    {
        if (Mathf.Approximately(currentAngle, targetAngle))
        {
            return;
        }

        currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, swingSpeed * Time.deltaTime);
        ApplyHingeAngles();
    }

    public void Interact()
    {
        Toggle();
    }

    public void Toggle()
    {
        SetOpen(!isOpen);
    }

    public void SetOpen(bool open)
    {
        isOpen = open;
        targetAngle = isOpen ? openAngle : 0f;
    }

    public string GetPromptText()
    {
        return isOpen ? $"[E] Close {doorLabel}" : $"[E] Open {doorLabel}";
    }

    private void ApplyHingeAngles()
    {
        if (primaryHinge != null)
        {
            primaryHinge.localRotation = primaryClosedRot * Quaternion.Euler(0f, -currentAngle, 0f);
        }

        if (secondaryHinge != null)
        {
            secondaryHinge.localRotation = secondaryClosedRot * Quaternion.Euler(0f, currentAngle, 0f);
        }
    }
}
