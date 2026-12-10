using UnityEngine;

public class CrystalResonancePillar : MonoBehaviour, IInteractable
{
    [Header("Pillar Settings")]
    [SerializeField] private string pillarName = "Crystal Resonance Pillar";
    [SerializeField] private Color resonanceColor = new Color(0.25f, 0.85f, 1.0f, 1f);
    [SerializeField] private float activeSpinSpeed = 95f;
    [SerializeField] private float bobAmplitude = 0.08f;

    [Header("Visual References")]
    [SerializeField] private Transform crystalTransform;
    [SerializeField] private Renderer crystalRenderer;
    [SerializeField] private Light resonanceLight;
    [SerializeField] private ParticleSystem harmonicRingParticles;

    private bool isActivated;
    private Vector3 crystalBasePos;
    private MaterialPropertyBlock crystalBlock;

    public bool IsActivated => isActivated;

    private void Awake()
    {
        crystalBlock = new MaterialPropertyBlock();
        if (crystalTransform != null)
        {
            crystalBasePos = crystalTransform.localPosition;
        }
        ApplyState(false, immediate: true);
    }

    private void Update()
    {
        if (crystalTransform == null) return;

        if (isActivated)
        {
            float bob = Mathf.Sin(Time.time * 3.2f) * bobAmplitude;
            crystalTransform.localPosition = crystalBasePos + new Vector3(0f, 0.12f + bob, 0f);
            crystalTransform.Rotate(Vector3.up, activeSpinSpeed * Time.deltaTime, Space.Self);
        }
        else
        {
            crystalTransform.localPosition = Vector3.Lerp(crystalTransform.localPosition, crystalBasePos, Time.deltaTime * 5f);
            crystalTransform.Rotate(Vector3.up, 10f * Time.deltaTime, Space.Self);
        }
    }

    public void Interact()
    {
        if (isActivated)
        {
            ResetPillar();
        }
        else
        {
            ActivatePillar();
        }
    }

    public void ActivatePillar()
    {
        if (isActivated) return;
        ApplyState(true, immediate: false);
    }

    public void ResetPillar()
    {
        ApplyState(false, immediate: false);
    }

    public string GetPromptText()
    {
        return isActivated
            ? $"[E] Silence {pillarName}"
            : $"[E] Activate {pillarName} (Harmonic Ring Particles)";
    }

    private void ApplyState(bool active, bool immediate)
    {
        isActivated = active;

        if (harmonicRingParticles != null)
        {
            if (active)
            {
                harmonicRingParticles.Play(true);
            }
            else
            {
                harmonicRingParticles.Stop(
                    true,
                    immediate ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting
                );
            }
        }

        if (resonanceLight != null)
        {
            resonanceLight.color = resonanceColor;
            resonanceLight.enabled = active;
            resonanceLight.intensity = active ? 3.2f : 0f;
        }

        if (crystalRenderer != null && crystalBlock != null)
        {
            crystalRenderer.GetPropertyBlock(crystalBlock);
            crystalBlock.SetColor("_BaseColor", active ? resonanceColor : resonanceColor * 0.45f);
            crystalBlock.SetColor("_EmissionColor", active ? resonanceColor * 2.8f : resonanceColor * 0.25f);
            crystalRenderer.SetPropertyBlock(crystalBlock);
        }
    }
}
