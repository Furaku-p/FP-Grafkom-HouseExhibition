using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class MagicWandItem : MonoBehaviour, IInteractable, IHandItem
{
    public enum SecondaryCastBehavior
    {
        AimedGroundSpot = 0,
        SelfCenterBurst = 1
    }

    [Header("Wand Identity")]
    [SerializeField] private string wandDisplayName = "Inferno Wand";
    [SerializeField] private string primarySpellName = "Fireball";
    [SerializeField] private string secondarySpellName = "Flame Nova";

    [Header("Spell Prefabs")]
    [SerializeField] private GameObject primaryProjectilePrefab;
    [SerializeField] private GameObject secondaryEffectPrefab;
    [SerializeField] private SecondaryCastBehavior secondaryBehavior = SecondaryCastBehavior.AimedGroundSpot;
    [SerializeField] private float secondaryEffectLifetime = 5.5f;

    [Header("Rack Home Slot (Auto-Return on Exit)")]
    [SerializeField] private Transform homeRackSlot;

    [Header("Wand References")]
    [SerializeField] private Transform castOrigin;
    [SerializeField] private Renderer tipCrystalRenderer;
    [SerializeField] private Light tipLight;
    [SerializeField] private ParticleSystem idleTipParticles;

    [Header("Cast Settings")]
    [SerializeField] private float castCooldown = 0.35f;
    [SerializeField] private float maxAimDistance = 45f;
    [SerializeField] private float maxGroundCastDistance = 24f;
    [SerializeField] private Vector3 equippedLocalPosition = new Vector3(0.02f, -0.05f, 0.08f);
    [SerializeField] private Vector3 equippedLocalEuler = new Vector3(12f, -8f, 0f);

    [Header("Visual Theme")]
    [SerializeField] private Color wandGlowColor = new Color(1.0f, 0.45f, 0.12f, 1f);

    private bool isEquipped;
    private float nextPrimaryCastTime;
    private float nextSecondaryCastTime;
    private float recoilOffset;

    private Transform fallbackHomeParent;
    private Vector3 fallbackHomeLocalPos;
    private Quaternion fallbackHomeLocalRot;

    private MaterialPropertyBlock tipPropertyBlock;
    private HandItemSystem cachedHandSystem;
    private PlayerController cachedPlayerController;
    private Rigidbody cachedRigidbody;
    private Collider[] cachedColliders;

    public string WandDisplayName => wandDisplayName;
    public string PrimarySpellName => primarySpellName;
    public string SecondarySpellName => secondarySpellName;
    public bool IsEquipped => isEquipped;

    private void Awake()
    {
        tipPropertyBlock = new MaterialPropertyBlock();
        cachedRigidbody = GetComponent<Rigidbody>();
        cachedColliders = GetComponentsInChildren<Collider>(true);

        fallbackHomeParent = transform.parent;
        fallbackHomeLocalPos = transform.localPosition;
        fallbackHomeLocalRot = transform.localRotation;

        if (cachedRigidbody != null)
        {
            cachedRigidbody.isKinematic = true;
        }

        ApplyWandVisuals();
    }

    private void Update()
    {
        if (!isEquipped)
        {
            return;
        }

        if (recoilOffset > 0.0001f)
        {
            recoilOffset = Mathf.MoveTowards(recoilOffset, 0f, Time.deltaTime * 1.4f);
            transform.localPosition = equippedLocalPosition + new Vector3(0f, recoilOffset * 0.15f, -recoilOffset);
            transform.localRotation = Quaternion.Euler(equippedLocalEuler + new Vector3(-recoilOffset * 90f, 0f, 0f));
        }
    }

    public string GetPromptText()
    {
        if (isEquipped)
        {
            return string.Empty;
        }

        return $"[E] Pick Up {wandDisplayName}  (LMB: {primarySpellName} | RMB: {secondarySpellName} | G: Drop)";
    }

    public void Interact()
    {
        if (isEquipped)
        {
            return;
        }

        if (cachedHandSystem == null)
        {
            cachedHandSystem = Object.FindAnyObjectByType<HandItemSystem>();
        }

        if (cachedHandSystem != null)
        {
            cachedHandSystem.EquipItem(gameObject);
        }
    }

    public void OnEquip()
    {
        isEquipped = true;
        cachedPlayerController = GetComponentInParent<PlayerController>() ?? Object.FindAnyObjectByType<PlayerController>();

        transform.localPosition = equippedLocalPosition;
        transform.localRotation = Quaternion.Euler(equippedLocalEuler);
        recoilOffset = 0f;

        if (idleTipParticles != null)
        {
            idleTipParticles.Play(true);
        }

        ApplyWandVisuals();
    }

    public void OnUnequip()
    {
        isEquipped = false;
        recoilOffset = 0f;

        if (idleTipParticles != null)
        {
            idleTipParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    public void OnUsePrimary()
    {
        if (!isEquipped || Time.time < nextPrimaryCastTime)
        {
            return;
        }

        nextPrimaryCastTime = Time.time + castCooldown;
        recoilOffset = 0.08f;

        if (primaryProjectilePrefab == null)
        {
            Debug.LogWarning($"[MagicWandItem] Primary projectile prefab not assigned on {name}.", this);
            return;
        }

        Camera cam = Camera.main;
        Vector3 spawnPos = castOrigin != null ? castOrigin.position : transform.position + transform.forward * 0.45f;
        Vector3 aimDir = cam != null ? cam.transform.forward : transform.forward;

        if (cam != null)
        {
            Ray aimRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            int ignoreMask = ~(1 << LayerMask.NameToLayer("Ignore Raycast"));
            if (Physics.Raycast(aimRay, out RaycastHit hit, maxAimDistance, ignoreMask, QueryTriggerInteraction.Ignore))
            {
                Vector3 toHit = hit.point - spawnPos;
                if (toHit.sqrMagnitude > 0.25f)
                {
                    aimDir = toHit.normalized;
                }
            }
            else
            {
                Vector3 farPoint = aimRay.GetPoint(maxAimDistance);
                aimDir = (farPoint - spawnPos).normalized;
            }
        }

        GameObject projectileObj = Instantiate(primaryProjectilePrefab, spawnPos, Quaternion.LookRotation(aimDir));
        FireballProjectile projectile = projectileObj.GetComponent<FireballProjectile>();
        if (projectile != null)
        {
            GameObject ownerRoot = cachedPlayerController != null ? cachedPlayerController.gameObject : transform.root.gameObject;
            projectile.Launch(aimDir, ownerRoot);
        }
        else
        {
            WeatherAndParticleManager.Instance?.RegisterTransientEffect(projectileObj);
        }
    }

    public void OnUseSecondary()
    {
        if (!isEquipped || Time.time < nextSecondaryCastTime)
        {
            return;
        }

        nextSecondaryCastTime = Time.time + castCooldown;
        recoilOffset = 0.10f;

        if (secondaryEffectPrefab == null)
        {
            Debug.LogWarning($"[MagicWandItem] Secondary effect prefab not assigned on {name}.", this);
            return;
        }

        Vector3 spawnPos;
        Quaternion spawnRot = Quaternion.identity;

        if (secondaryBehavior == SecondaryCastBehavior.SelfCenterBurst)
        {
            Transform origin = cachedPlayerController != null ? cachedPlayerController.transform : transform;
            spawnPos = origin.position + Vector3.up * 0.9f;
            spawnRot = Quaternion.identity;

            // Flame Nova also ignites nearby braziers/torches within close range!
            Collider[] nearby = Physics.OverlapSphere(spawnPos, 4.2f, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < nearby.Length; i++)
            {
                if (nearby[i] == null) continue;
                nearby[i].GetComponentInParent<MagicTarget>()?.Ignite();
                nearby[i].GetComponentInParent<GardenTorchInteractable>()?.Ignite();
            }
        }
        else
        {
            Camera cam = Camera.main;
            spawnPos = transform.position + transform.forward * 4f;
            spawnPos.y = 0.05f;

            if (cam != null)
            {
                Ray aimRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                int ignoreMask = ~(1 << LayerMask.NameToLayer("Ignore Raycast"));

                if (Physics.Raycast(aimRay, out RaycastHit hit, maxGroundCastDistance, ignoreMask, QueryTriggerInteraction.Ignore))
                {
                    spawnPos = hit.point + hit.normal * 0.05f;
                    spawnRot = Quaternion.FromToRotation(Vector3.up, hit.normal);
                }
                else
                {
                    Vector3 flatForward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                    if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
                    Vector3 fallbackPos = cam.transform.position + flatForward * 5f;
                    spawnPos = new Vector3(fallbackPos.x, 0.05f, fallbackPos.z);
                }
            }
        }

        GameObject effect = Instantiate(secondaryEffectPrefab, spawnPos, spawnRot);
        WeatherAndParticleManager.Instance?.RegisterTransientEffect(effect);
        Destroy(effect, secondaryEffectLifetime);
    }

    public void ReturnToRack()
    {
        if (cachedHandSystem == null)
        {
            cachedHandSystem = Object.FindAnyObjectByType<HandItemSystem>();
        }

        if (cachedHandSystem != null)
        {
            cachedHandSystem.ForceUnequipIfHolding(gameObject);
        }

        isEquipped = false;
        recoilOffset = 0f;

        if (idleTipParticles != null)
        {
            idleTipParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (cachedRigidbody == null)
        {
            cachedRigidbody = GetComponent<Rigidbody>();
        }

        if (cachedRigidbody != null)
        {
            if (!cachedRigidbody.isKinematic)
            {
                cachedRigidbody.linearVelocity = Vector3.zero;
                cachedRigidbody.angularVelocity = Vector3.zero;
            }
            cachedRigidbody.isKinematic = true;
        }

        if (cachedColliders == null || cachedColliders.Length == 0)
        {
            cachedColliders = GetComponentsInChildren<Collider>(true);
        }

        for (int i = 0; i < cachedColliders.Length; i++)
        {
            if (cachedColliders[i] != null)
            {
                cachedColliders[i].enabled = true;
            }
        }

        if (homeRackSlot != null)
        {
            transform.SetParent(homeRackSlot, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }
        else
        {
            transform.SetParent(fallbackHomeParent, false);
            transform.localPosition = fallbackHomeLocalPos;
            transform.localRotation = fallbackHomeLocalRot;
        }

        ApplyWandVisuals();
    }

    private void ApplyWandVisuals()
    {
        if (tipLight != null)
        {
            tipLight.color = wandGlowColor;
        }

        if (tipCrystalRenderer != null && tipPropertyBlock != null)
        {
            tipCrystalRenderer.GetPropertyBlock(tipPropertyBlock);
            tipPropertyBlock.SetColor("_BaseColor", wandGlowColor);
            tipPropertyBlock.SetColor("_EmissionColor", wandGlowColor * 2.5f);
            tipCrystalRenderer.SetPropertyBlock(tipPropertyBlock);
        }

        if (idleTipParticles != null)
        {
            var main = idleTipParticles.main;
            main.startColor = wandGlowColor;
        }
    }
}
