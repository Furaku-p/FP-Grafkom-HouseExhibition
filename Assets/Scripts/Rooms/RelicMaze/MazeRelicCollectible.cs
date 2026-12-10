using UnityEngine;

public class MazeRelicCollectible : MonoBehaviour, IInteractable
{
    [Header("Relic Info")]
    [SerializeField] private string relicName = "Ancient Relic";
    [SerializeField] private string surfaceDescription = "Polished Gold";

    [Header("Visuals")]
    [SerializeField] private Transform visualPivot;
    [SerializeField] private ParticleSystem glintParticles;
    [SerializeField] private Light glintLight;
    [SerializeField] private Color glintColor = new Color(1.0f, 0.82f, 0.25f, 1f);

    private FlashlightItem flashlight;
    private bool isIlluminated;
    private bool isCollected;
    private Vector3 baseLocalPos;
    private int obstructionMask;

    public string RelicName => relicName;
    public bool IsIlluminated => isIlluminated;
    public bool IsCollected => isCollected;

    private void Awake()
    {
        if (visualPivot != null) baseLocalPos = visualPivot.localPosition;
        int ignoreLayer = LayerMask.NameToLayer("Ignore Raycast");
        int interactLayer = LayerMask.NameToLayer("Interactable");
        obstructionMask = ~((ignoreLayer >= 0 ? (1 << ignoreLayer) : (1 << 2)) | (interactLayer >= 0 ? (1 << interactLayer) : (1 << 8)));
        SetIlluminationVisuals(false, immediate: true);
    }

    private void Start()
    {
        flashlight = Object.FindAnyObjectByType<FlashlightItem>();
    }

    private void Update()
    {
        if (isCollected) return;

        if (flashlight == null)
        {
            flashlight = Object.FindAnyObjectByType<FlashlightItem>();
        }

        bool litNow = CheckFlashlightIllumination();
        if (litNow != isIlluminated)
        {
            SetIlluminationVisuals(litNow, immediate: false);
        }

        if (visualPivot != null)
        {
            float spinSpeed = isIlluminated ? 65f : 15f;
            float bob = isIlluminated ? Mathf.Sin(Time.time * 3.0f) * 0.05f : 0f;
            visualPivot.localPosition = baseLocalPos + new Vector3(0f, bob, 0f);
            visualPivot.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
        }
    }

    private bool CheckFlashlightIllumination()
    {
        if (flashlight == null || !flashlight.IsLightOn) return false;

        Vector3 targetPoint = visualPivot != null ? visualPivot.position : transform.position + Vector3.up * 0.9f;
        Vector3 toRelic = targetPoint - flashlight.BeamOrigin;
        float dist = toRelic.magnitude;
        if (dist > flashlight.EffectiveRange || dist < 0.05f) return false;

        float angle = Vector3.Angle(flashlight.BeamDirection, toRelic);
        float allowedAngle = Mathf.Max(flashlight.HalfConeAngle + 6f, 18f);
        if (angle > allowedAngle) return false;

        // Verify no maze wall blocks the flashlight cone
        if (Physics.Raycast(flashlight.BeamOrigin, toRelic.normalized, dist - 0.15f, obstructionMask, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }

    private void SetIlluminationVisuals(bool lit, bool immediate)
    {
        isIlluminated = lit;

        if (glintLight != null)
        {
            glintLight.color = glintColor;
            glintLight.enabled = lit;
            glintLight.intensity = lit ? 3.2f : 0f;
        }

        if (glintParticles != null)
        {
            if (lit) glintParticles.Play(true);
            else glintParticles.Stop(true, immediate ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting);
        }
    }

    public string GetPromptText()
    {
        if (isCollected) return string.Empty;

        return isIlluminated
            ? $"[E] Collect {relicName} ({surfaceDescription})"
            : $"Shine Flashlight [LMB] on {relicName} to inspect & collect";
    }

    public void Interact()
    {
        if (isCollected) return;

        // Refresh illumination check right on interact
        if (!isIlluminated && !CheckFlashlightIllumination())
        {
            return;
        }

        Collect();
    }

    public void ResetForNewRun()
    {
        isCollected = false;
        gameObject.SetActive(true);
        SetIlluminationVisuals(false, immediate: true);
    }

    public void Collect()
    {
        if (isCollected) return;
        isCollected = true;
        SetIlluminationVisuals(false, immediate: true);

        RelicMazeManager.Instance?.RegisterRelicCollected(this);
        gameObject.SetActive(false);
    }
}
