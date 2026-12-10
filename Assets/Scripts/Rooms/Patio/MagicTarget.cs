using UnityEngine;

public class MagicTarget : MonoBehaviour, IInteractable
{
    [Header("Target Info")]
    [SerializeField] private string targetLabel = "Magic Brazier";

    [Header("Visual References")]
    [SerializeField] private ParticleSystem flameParticles;
    [SerializeField] private Light flameLight;
    [SerializeField] private Renderer crystalRenderer;
    [SerializeField] private Material idleMaterial;
    [SerializeField] private Material litMaterial;

    [Header("Flame Flicker")]
    [SerializeField] private float baseLightIntensity = 3.2f;
    [SerializeField] private float flickerAmplitude = 0.65f;
    [SerializeField] private float flickerSpeed = 7.5f;

    private bool isIgnited;
    private float noiseSeed;

    public bool IsIgnited => isIgnited;

    private void Awake()
    {
        noiseSeed = Random.Range(0f, 100f);
        ApplyState(false, true);
    }

    private void Update()
    {
        if (!isIgnited || flameLight == null)
        {
            return;
        }

        float n = Mathf.PerlinNoise(noiseSeed, Time.time * flickerSpeed);
        flameLight.intensity = baseLightIntensity + (n - 0.5f) * 2f * flickerAmplitude;
    }

    public void Ignite()
    {
        if (isIgnited)
        {
            return;
        }

        ApplyState(true, false);
    }

    public void Extinguish()
    {
        if (!isIgnited)
        {
            return;
        }

        ApplyState(false, false);
    }

    public void Interact()
    {
        if (isIgnited)
        {
            Extinguish();
        }
        else
        {
            Ignite();
        }
    }

    public string GetPromptText()
    {
        return isIgnited
            ? $"[E] Extinguish {targetLabel}"
            : $"[E] Ignite {targetLabel} (or hit with Fireball)";
    }

    private void ApplyState(bool ignited, bool immediate)
    {
        isIgnited = ignited;

        if (flameParticles != null)
        {
            if (ignited)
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
            flameLight.enabled = ignited;
            flameLight.intensity = baseLightIntensity;
        }

        if (crystalRenderer != null)
        {
            Material targetMat = ignited ? litMaterial : idleMaterial;
            if (targetMat != null)
            {
                crystalRenderer.sharedMaterial = targetMat;
            }
        }
    }
}
