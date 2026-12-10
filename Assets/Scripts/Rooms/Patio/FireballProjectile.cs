using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class FireballProjectile : MonoBehaviour
{
    [Header("Flight Settings")]
    [SerializeField] private float launchSpeed = 18f;
    [SerializeField] private float maxLifetime = 6f;
    [SerializeField] private float splashIgniteRadius = 1.6f;
    [SerializeField] private bool igniteTargetsOnHit = true;
    [SerializeField] private bool extinguishTargetsOnHit = false;

    [Header("VFX References")]
    [SerializeField] private GameObject impactBurstPrefab;
    [SerializeField] private ParticleSystem trailParticles;
    [SerializeField] private Light fireballLight;

    private Rigidbody rb;
    private SphereCollider sphereCollider;
    private bool hasImpacted;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        sphereCollider = GetComponent<SphereCollider>();
    }

    public void Launch(Vector3 direction, GameObject ownerToIgnore = null)
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (sphereCollider == null) sphereCollider = GetComponent<SphereCollider>();

        if (ownerToIgnore != null && sphereCollider != null)
        {
            Collider[] ownerColliders = ownerToIgnore.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < ownerColliders.Length; i++)
            {
                if (ownerColliders[i] != null && ownerColliders[i] != sphereCollider)
                {
                    Physics.IgnoreCollision(sphereCollider, ownerColliders[i], true);
                }
            }
        }

        Vector3 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
        transform.rotation = Quaternion.LookRotation(dir);

        if (rb != null)
        {
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = dir * launchSpeed;
        }

        if (trailParticles != null)
        {
            trailParticles.Play(true);
        }

        WeatherAndParticleManager.Instance?.RegisterTransientEffect(gameObject);
        Destroy(gameObject, maxLifetime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasImpacted) return;
        hasImpacted = true;

        Vector3 hitPoint = transform.position;
        Vector3 hitNormal = Vector3.up;

        if (collision != null && collision.contactCount > 0)
        {
            ContactPoint contact = collision.GetContact(0);
            hitPoint = contact.point;
            hitNormal = contact.normal;
        }

        if (collision != null && collision.collider != null)
        {
            ApplyEffectToCollider(collision.collider);
        }

        if (splashIgniteRadius > 0f)
        {
            Collider[] nearby = Physics.OverlapSphere(hitPoint, splashIgniteRadius, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < nearby.Length; i++)
            {
                if (nearby[i] != null) ApplyEffectToCollider(nearby[i]);
            }
        }

        if (impactBurstPrefab != null)
        {
            Quaternion rot = hitNormal.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(hitNormal)
                : Quaternion.identity;
            GameObject burst = Instantiate(impactBurstPrefab, hitPoint + hitNormal * 0.05f, rot);
            WeatherAndParticleManager.Instance?.RegisterTransientEffect(burst);
            Destroy(burst, 4.5f);
        }

        if (trailParticles != null)
        {
            trailParticles.transform.SetParent(null, true);
            trailParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            WeatherAndParticleManager.Instance?.RegisterTransientEffect(trailParticles.gameObject);
            Destroy(trailParticles.gameObject, 1.5f);
        }

        if (fireballLight != null)
        {
            fireballLight.enabled = false;
        }

        Destroy(gameObject);
    }

    private void ApplyEffectToCollider(Collider col)
    {
        MagicTarget target = col.GetComponentInParent<MagicTarget>();
        if (target != null)
        {
            if (extinguishTargetsOnHit) target.Extinguish();
            else if (igniteTargetsOnHit) target.Ignite();
        }

        GardenTorchInteractable torch = col.GetComponentInParent<GardenTorchInteractable>();
        if (torch != null)
        {
            if (extinguishTargetsOnHit) torch.Extinguish();
            else if (igniteTargetsOnHit) torch.Ignite();
        }

        CrystalResonancePillar pillar = col.GetComponentInParent<CrystalResonancePillar>();
        if (pillar != null)
        {
            if (extinguishTargetsOnHit) pillar.ResetPillar();
            else pillar.ActivatePillar();
        }

        MagicTargetEntity rangeTarget = col.GetComponentInParent<MagicTargetEntity>();
        if (rangeTarget != null)
        {
            rangeTarget.Shatter(transform.position);
        }
    }
}
