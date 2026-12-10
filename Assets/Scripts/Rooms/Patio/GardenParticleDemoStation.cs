using TMPro;
using UnityEngine;

public class GardenParticleDemoStation : MonoBehaviour, IInteractable
{
    [Header("Station Info")]
    [SerializeField] private string demoTitle = "Particle Showcase";
    [SerializeField] private string demoSubtitle = "Advanced Particle Technique";
    [SerializeField] private Color activeColor = new Color(0.22f, 0.88f, 1.0f, 1f);

    [Header("References")]
    [SerializeField] private ParticleSystem demoParticles;
    [SerializeField] private Renderer indicatorRenderer;
    [SerializeField] private Light indicatorLight;
    [SerializeField] private TMP_Text statusPlateText;

    private bool isRunning;
    private MaterialPropertyBlock block;

    public bool IsRunning => isRunning;
    public int LiveParticleCount => demoParticles != null ? demoParticles.particleCount : 0;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        ApplyState(false, immediate: true);
    }

    public void Interact()
    {
        SetRunning(!isRunning);
    }

    public void SetRunning(bool running)
    {
        ApplyState(running, immediate: false);
    }

    public void ResetDemo()
    {
        ApplyState(false, immediate: true);
    }

    public string GetPromptText()
    {
        return isRunning
            ? $"[E] Stop {demoTitle} ({demoSubtitle})"
            : $"[E] Start {demoTitle} ({demoSubtitle})";
    }

    private void ApplyState(bool running, bool immediate)
    {
        isRunning = running;

        if (demoParticles != null)
        {
            if (running)
            {
                demoParticles.Play(true);
            }
            else
            {
                demoParticles.Stop(
                    true,
                    immediate ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting
                );
                if (immediate)
                {
                    demoParticles.Clear(true);
                }
            }
        }

        if (indicatorLight != null)
        {
            indicatorLight.color = activeColor;
            indicatorLight.intensity = running ? 2.4f : 0.45f;
        }

        if (indicatorRenderer != null && block != null)
        {
            indicatorRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", running ? activeColor : new Color(0.25f, 0.28f, 0.34f, 1f));
            block.SetColor("_EmissionColor", running ? activeColor * 2.4f : Color.black);
            indicatorRenderer.SetPropertyBlock(block);
        }

        if (statusPlateText != null)
        {
            string stateTag = running ? "<color=#34D399>● RUNNING</color>" : "<color=#94A3B8>○ OFF</color>";
            statusPlateText.text = $"<b>{demoTitle.ToUpperInvariant()}</b>\n<size=78%>{stateTag}</size>";
        }
    }
}
