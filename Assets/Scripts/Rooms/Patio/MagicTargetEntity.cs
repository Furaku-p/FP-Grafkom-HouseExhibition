using UnityEngine;

public class MagicTargetEntity : MonoBehaviour
{
    public enum TargetBehavior
    {
        StationaryRune = 0,
        HorizontalStrafe = 1,
        VerticalHover = 2,
        PulsingScale = 3,
        Figure8Orbit = 4,
        PhaseBlink = 5
    }

    private TargetBehavior behavior = TargetBehavior.StationaryRune;
    private Vector3 anchorPos;
    private float phaseOffset;
    private float speed;
    private float amplitude;
    private float blinkTimer;
    private bool blinkSideB;
    private bool isDestroyed;
    private Color themeColor = new Color(0.20f, 0.88f, 1.0f);
    private WandRangeManager manager;
    private Transform spinVisual;

    public TargetBehavior Behavior => behavior;
    public bool IsDestroyed => isDestroyed;

    public void Initialize(WandRangeManager owner, Vector3 basePosition, TargetBehavior assignedBehavior, Color color, Transform visualRoot)
    {
        manager = owner;
        anchorPos = basePosition;
        behavior = assignedBehavior;
        themeColor = color;
        spinVisual = visualRoot;

        phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        speed = Random.Range(1.4f, 2.3f);
        amplitude = behavior == TargetBehavior.HorizontalStrafe ? Random.Range(1.35f, 2.25f)
            : behavior == TargetBehavior.VerticalHover ? Random.Range(0.75f, 1.25f)
            : Random.Range(1.10f, 1.65f);
        blinkTimer = Random.Range(1.6f, 2.8f);
        blinkSideB = false;
        isDestroyed = false;

        transform.position = anchorPos;
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        if (isDestroyed) return;

        float t = Time.time * speed + phaseOffset;

        if (spinVisual != null)
        {
            spinVisual.Rotate(Vector3.forward, 48f * Time.deltaTime, Space.Self);
        }

        switch (behavior)
        {
            case TargetBehavior.StationaryRune:
                transform.position = anchorPos + Vector3.up * (Mathf.Sin(t * 0.8f) * 0.06f);
                break;

            case TargetBehavior.HorizontalStrafe:
                transform.position = anchorPos + Vector3.right * (Mathf.Sin(t) * amplitude);
                break;

            case TargetBehavior.VerticalHover:
                transform.position = anchorPos + Vector3.up * (Mathf.Sin(t * 1.15f) * amplitude);
                break;

            case TargetBehavior.PulsingScale:
                transform.position = anchorPos;
                float s = Mathf.Lerp(0.55f, 1.55f, 0.5f + 0.5f * Mathf.Sin(t * 1.35f));
                transform.localScale = Vector3.one * s;
                break;

            case TargetBehavior.Figure8Orbit:
                float ox = Mathf.Sin(t) * amplitude;
                float oy = Mathf.Sin(t * 2f) * (amplitude * 0.55f);
                transform.position = anchorPos + new Vector3(ox, oy, Mathf.Cos(t) * 0.45f);
                break;

            case TargetBehavior.PhaseBlink:
                blinkTimer -= Time.deltaTime;
                if (blinkTimer <= 0f)
                {
                    blinkTimer = Random.Range(1.8f, 2.9f);
                    SpawnBlinkFlash(transform.position);
                    blinkSideB = !blinkSideB;
                    transform.position = anchorPos + (blinkSideB ? new Vector3(amplitude, 0.45f, 0f) : new Vector3(-amplitude, -0.25f, 0f));
                    SpawnBlinkFlash(transform.position);
                }
                break;
        }
    }

    public void Shatter(Vector3 hitWorldPos)
    {
        if (isDestroyed) return;
        isDestroyed = true;

        SpawnShatterVfx(transform.position);

        // Disable renderers & colliders immediately, notify manager, and destroy cleanly
        var cols = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;
        var rends = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++) rends[i].enabled = false;

        manager?.NotifyTargetShattered(this);
        Destroy(gameObject, 0.05f);
    }

    private void SpawnBlinkFlash(Vector3 pos)
    {
        GameObject fx = new GameObject("BlinkFlashFX");
        fx.transform.position = pos;
        var ps = fx.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.duration = 0.35f;
        main.loop = false;
        main.startLifetime = 0.32f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        main.startColor = themeColor;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.25f;
        ConfigureParticleMaterial(ps, themeColor, additive: true);
        ps.Play();
        Destroy(fx, 0.8f);
    }

    private void SpawnShatterVfx(Vector3 pos)
    {
        GameObject root = new GameObject("TargetShatterExplosionFX");
        root.transform.position = pos;

        // Layer 1: High-velocity additive radial sparks
        GameObject sparksGo = new GameObject("RadialSparks");
        sparksGo.transform.SetParent(root.transform, false);
        var sparks = sparksGo.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var sm = sparks.main;
        sm.playOnAwake = false;
        sm.duration = 0.8f;
        sm.loop = false;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(5.0f, 12.0f);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
        sm.startColor = new ParticleSystem.MinMaxGradient(Color.white, themeColor);
        sm.gravityModifier = 0.45f;
        var se = sparks.emission;
        se.rateOverTime = 0f;
        se.SetBursts(new[] { new ParticleSystem.Burst(0f, 48) });
        var ss = sparks.shape;
        ss.shapeType = ParticleSystemShapeType.Sphere;
        ss.radius = 0.35f;
        ConfigureParticleMaterial(sparks, themeColor, additive: true);
        sparks.Play();

        // Layer 2: Expanding magic shockwave ring
        GameObject ringGo = new GameObject("ShockwaveRing");
        ringGo.transform.SetParent(root.transform, false);
        var ring = ringGo.AddComponent<ParticleSystem>();
        ring.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var rm = ring.main;
        rm.playOnAwake = false;
        rm.duration = 0.5f;
        rm.loop = false;
        rm.startLifetime = 0.42f;
        rm.startSpeed = 4.5f;
        rm.startSize = 0.22f;
        rm.startColor = themeColor;
        var re = ring.emission;
        re.rateOverTime = 0f;
        re.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });
        var rs = ring.shape;
        rs.shapeType = ParticleSystemShapeType.Circle;
        rs.radius = 0.20f;
        var rSize = ring.sizeOverLifetime;
        rSize.enabled = true;
        rSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1.4f, 1f, 0.05f));
        ConfigureParticleMaterial(ring, themeColor, additive: true);
        ring.Play();

        // Layer 3: Scattering 3D debris fragments with gravity & world collision bounce!
        GameObject debrisGo = new GameObject("ShatterDebris");
        debrisGo.transform.SetParent(root.transform, false);
        var debris = debrisGo.AddComponent<ParticleSystem>();
        debris.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var dm = debris.main;
        dm.playOnAwake = false;
        dm.duration = 1.6f;
        dm.loop = false;
        dm.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
        dm.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 8.5f);
        dm.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
        dm.startRotation3D = true;
        dm.startColor = themeColor;
        dm.gravityModifier = 1.65f;
        var de = debris.emission;
        de.rateOverTime = 0f;
        de.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });
        var ds = debris.shape;
        ds.shapeType = ParticleSystemShapeType.Sphere;
        ds.radius = 0.40f;
        var dc = debris.collision;
        dc.enabled = true;
        dc.type = ParticleSystemCollisionType.World;
        dc.bounce = 0.48f;
        dc.dampen = 0.22f;
        var dr = debris.GetComponent<ParticleSystemRenderer>();
        dr.renderMode = ParticleSystemRenderMode.Mesh;
        GameObject tmpCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dr.mesh = tmpCube.GetComponent<MeshFilter>().sharedMesh;
        Destroy(tmpCube);
        ConfigureParticleMaterial(debris, themeColor, additive: false);
        debris.Play();

        Destroy(root, 2.8f);
    }

    private static void ConfigureParticleMaterial(ParticleSystem ps, Color col, bool additive)
    {
        var r = ps.GetComponent<ParticleSystemRenderer>();
        if (r == null) return;
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        Material m = new Material(sh);
        m.SetColor("_BaseColor", col);
        if (additive && m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f); // Additive
        }
        r.material = m;
    }
}
