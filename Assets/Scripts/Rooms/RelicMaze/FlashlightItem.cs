using UnityEngine;
using UnityEngine.InputSystem;

public class FlashlightItem : MonoBehaviour, IInteractable, IHandItem
{
    public enum BeamMode
    {
        WideFloodlight = 0,
        FocusedSpecular = 1
    }

    [Header("Light Reference")]
    [SerializeField] private Light spotLight;
    [SerializeField] private Renderer lensRenderer;

    [Header("Wide Floodlight Mode")]
    [SerializeField] private float wideSpotAngle = 65f;
    [SerializeField] private float wideInnerAngle = 42f;
    [SerializeField] private float wideRange = 16f;
    [SerializeField] private float wideIntensity = 22f;

    [Header("Focused Specular Inspection Mode")]
    [SerializeField] private float focusedSpotAngle = 24f;
    [SerializeField] private float focusedInnerAngle = 14f;
    [SerializeField] private float focusedRange = 26f;
    [SerializeField] private float focusedIntensity = 68f;

    [Header("Equip Settings")]
    [SerializeField] private bool autoEquipOnStart = true;
    [SerializeField] private Vector3 equippedLocalPosition = new Vector3(0.02f, -0.04f, 0.08f);
    [SerializeField] private Vector3 equippedLocalEuler = Vector3.zero;

    private bool isEquipped;
    private bool isLightOn = true;
    private BeamMode currentBeamMode = BeamMode.WideFloodlight;
    private PlayerController cachedPlayerController;
    private MaterialPropertyBlock lensBlock;

    public bool IsEquipped => isEquipped;
    public bool IsLightOn => isLightOn;
    public BeamMode CurrentBeamMode => currentBeamMode;

    public Vector3 BeamOrigin => spotLight != null ? spotLight.transform.position : transform.position;
    public Vector3 BeamDirection => spotLight != null ? spotLight.transform.forward : transform.forward;
    public float EffectiveRange => currentBeamMode == BeamMode.WideFloodlight ? wideRange : focusedRange;
    public float HalfConeAngle => (currentBeamMode == BeamMode.WideFloodlight ? wideSpotAngle : focusedSpotAngle) * 0.5f;

    private void Awake()
    {
        lensBlock = new MaterialPropertyBlock();
    }

    private void Start()
    {
        if (autoEquipOnStart && !isEquipped)
        {
            HandItemSystem hand = Object.FindAnyObjectByType<HandItemSystem>();
            if (hand != null)
            {
                hand.EquipItem(gameObject);
            }
        }

        ApplyLightSettings();
    }

    private void Update()
    {
        if (!isEquipped) return;

        bool canAct = cachedPlayerController == null || cachedPlayerController.IsMovementEnabled;
        if (!canAct || Cursor.lockState != CursorLockMode.Locked) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame)
        {
            CycleBeamMode();
        }
    }

    public string GetPromptText()
    {
        return isEquipped ? string.Empty : "[E] Pick Up Tactical Flashlight (LMB: On/Off | RMB/R: Wide/Focused Beam)";
    }

    public void Interact()
    {
        if (isEquipped) return;
        HandItemSystem hand = Object.FindAnyObjectByType<HandItemSystem>();
        if (hand != null)
        {
            hand.EquipItem(gameObject);
        }
    }

    public void OnEquip()
    {
        isEquipped = true;
        cachedPlayerController = GetComponentInParent<PlayerController>() ?? Object.FindAnyObjectByType<PlayerController>();
        transform.localPosition = equippedLocalPosition;
        transform.localRotation = Quaternion.Euler(equippedLocalEuler);
        ApplyLightSettings();
    }

    public void OnUnequip()
    {
        isEquipped = false;
    }

    public void OnUsePrimary()
    {
        SetLightOn(!isLightOn);
    }

    public void OnUseSecondary()
    {
        CycleBeamMode();
    }

    public void SetLightOn(bool on)
    {
        isLightOn = on;
        ApplyLightSettings();
    }

    public void CycleBeamMode()
    {
        currentBeamMode = currentBeamMode == BeamMode.WideFloodlight
            ? BeamMode.FocusedSpecular
            : BeamMode.WideFloodlight;
        ApplyLightSettings();
    }

    public void SetBeamMode(BeamMode mode)
    {
        currentBeamMode = mode;
        ApplyLightSettings();
    }

    private void ApplyLightSettings()
    {
        if (spotLight != null)
        {
            spotLight.type = LightType.Spot;
            spotLight.enabled = isLightOn;
            spotLight.shadows = LightShadows.Soft;

            if (currentBeamMode == BeamMode.WideFloodlight)
            {
                spotLight.spotAngle = wideSpotAngle;
                spotLight.innerSpotAngle = wideInnerAngle;
                spotLight.range = wideRange;
                spotLight.intensity = wideIntensity;
                spotLight.color = new Color(1.0f, 0.96f, 0.88f);
            }
            else
            {
                spotLight.spotAngle = focusedSpotAngle;
                spotLight.innerSpotAngle = focusedInnerAngle;
                spotLight.range = focusedRange;
                spotLight.intensity = focusedIntensity;
                spotLight.color = new Color(0.95f, 0.98f, 1.0f);
            }
        }

        if (lensRenderer != null && lensBlock != null)
        {
            lensRenderer.GetPropertyBlock(lensBlock);
            Color glow = !isLightOn
                ? Color.black
                : (currentBeamMode == BeamMode.WideFloodlight ? new Color(1f, 0.92f, 0.72f) * 2.2f : new Color(0.85f, 0.96f, 1f) * 3.5f);
            lensBlock.SetColor("_EmissionColor", glow);
            lensRenderer.SetPropertyBlock(lensBlock);
        }

        RelicMazeManager.Instance?.RefreshHUD();
    }
}
