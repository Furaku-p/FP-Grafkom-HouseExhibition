using UnityEngine;

public class GardenTorchInteractable : MonoBehaviour, IInteractable
{
    [Header("Torch / Lantern Settings")]
    [SerializeField] private string propLabel = "Garden Torch";
    [SerializeField] private bool startLit = false;
    [SerializeField] private Color glowColor = new Color(1.0f, 0.58f, 0.18f, 1f);
    [SerializeField] private float baseLightIntensity = 2.6f;

    [Header("References")]
    [SerializeField] private ParticleSystem flameParticles;
    [SerializeField] private Light flameLight;
    [SerializeField] private Renderer coreRenderer;

    private bool isLit;
    private float flickerSeed;
    private MaterialPropertyBlock coreBlock;

    public bool IsLit => isLit;

    private void Awake()
    {
        flickerSeed = Random.Range(0f, 100f);
        coreBlock = new MaterialPropertyBlock();
        ApplyState(startLit, immediate: true);
    }

    private void Update()
    {
        if (!isLit || flameLight == null) return;

        float n = Mathf.PerlinNoise(flickerSeed, Time.time * 7.2f);
        flameLight.intensity = baseLightIntensity + (n - 0.5f) * 0.7f;
    }

    public void Interact()
    {
        if (isLit)
        {
            Extinguish();
        }
        else
        {
            Ignite();
        }
    }

    public void Ignite()
    {
        ApplyState(true, immediate: false);
    }

    public void Extinguish()
    {
        ApplyState(false, immediate: false);
    }

    public void ResetTorch()
    {
        ApplyState(false, immediate: false);
    }

    public string GetPromptText()
    {
        return isLit
            ? $"[E] Extinguish {propLabel}"
            : $"[E] Light {propLabel} (or hit with Spell)";
    }

    private void ApplyState(bool lit, bool immediate)
    {
        isLit = lit;

        if (flameParticles != null)
        {
            if (lit)
            {
                flameParticles.Play(true);
            }
            else
            {
                flameParticles.Stop(
                    true,
                    immediate ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting
                );
            }
        }

        if (flameLight != null)
        {
            flameLight.color = glowColor;
            flameLight.enabled = lit;
            flameLight.intensity = baseLightIntensity;
        }

        if (coreRenderer != null && coreBlock != null)
        {
            coreRenderer.GetPropertyBlock(coreBlock);
            coreBlock.SetColor("_BaseColor", lit ? glowColor : new Color(0.24f, 0.27f, 0.32f, 1f));
            coreBlock.SetColor("_EmissionColor", lit ? glowColor * 2.6f : Color.black);
            coreRenderer.SetPropertyBlock(coreBlock);
        }
    }
}
