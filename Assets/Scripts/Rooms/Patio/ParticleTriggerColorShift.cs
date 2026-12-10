using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class ParticleTriggerColorShift : MonoBehaviour
{
    [SerializeField] private Color32 outsideColor = new Color32(56, 189, 248, 255);
    [SerializeField] private Color32 insideTriggerColor = new Color32(244, 114, 182, 255);

    private ParticleSystem ps;
    private readonly List<ParticleSystem.Particle> enterList = new List<ParticleSystem.Particle>();
    private readonly List<ParticleSystem.Particle> insideList = new List<ParticleSystem.Particle>();

    public int TriggeredParticleCount { get; private set; }

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();
    }

    private void OnParticleTrigger()
    {
        if (ps == null) return;

        int numEnter = ps.GetTriggerParticles(ParticleSystemTriggerEventType.Enter, enterList);
        for (int i = 0; i < numEnter; i++)
        {
            ParticleSystem.Particle p = enterList[i];
            p.startColor = insideTriggerColor;
            enterList[i] = p;
        }
        if (numEnter > 0)
        {
            ps.SetTriggerParticles(ParticleSystemTriggerEventType.Enter, enterList);
        }

        int numInside = ps.GetTriggerParticles(ParticleSystemTriggerEventType.Inside, insideList);
        for (int i = 0; i < numInside; i++)
        {
            ParticleSystem.Particle p = insideList[i];
            p.startColor = insideTriggerColor;
            insideList[i] = p;
        }
        if (numInside > 0)
        {
            ps.SetTriggerParticles(ParticleSystemTriggerEventType.Inside, insideList);
        }

        TriggeredParticleCount += numEnter + numInside;
    }

    public void ResetCounter()
    {
        TriggeredParticleCount = 0;
    }
}
