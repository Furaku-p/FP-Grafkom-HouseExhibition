using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// West-Wall Playroom 2D-to-3D Modeling Lab demonstrating:
/// 1) <b>Rotational Lathe (360° Surface of Revolution)</b> sweeping a 2D cross-section profile
///    around the Y-axis (<c>x = r·cos(θ), z = r·sin(θ)</c>), and
/// 2) <b>Linear Extrusion</b> sweeping a 2D polygon along Y with closed top/bottom caps,
/// plus live radial subdivision control (4–32 segments) and vertex normal / wireframe visualization.
/// </summary>
public class ExtrusionAndLatheStation : ExhibitionStationBase
{
    public enum GenerationMode { RotationalLathe = 0, LinearExtrude = 1 }
    public enum ProfilePreset { GobletVase = 0, ClassicalColumn = 1, FlaredUrn = 2 }

    [Header("Mesh & 2D Profile Visuals")]
    [SerializeField] private MeshFilter generatedMeshFilter;
    [SerializeField] private Transform meshTurntablePivot;
    [SerializeField] private LineRenderer profile2DLine;
    [SerializeField] private LineRenderer wireframeLine;
    [SerializeField] private LineRenderer vertexNormalsLine;

    [Header("Interactive Controls")]
    [SerializeField] private LivingRoomLabButton modeToggleButton;
    [SerializeField] private LivingRoomLabButton profilePresetButton;
    [SerializeField] private LivingRoomLabSlider segmentsSlider;
    [SerializeField] private LivingRoomLabButton normalsWireToggleButton;
    [SerializeField] private LivingRoomLabButton resetButton;
    [SerializeField] private TMP_Text readoutText;

    private Mesh runtimeMesh;
    private GenerationMode currentMode = GenerationMode.RotationalLathe;
    private ProfilePreset currentProfile = ProfilePreset.GobletVase;
    private int radialSegments = 16;
    private bool showNormalsAndWire = true;

    protected override string OwnerZoneName => "Playroom";
    public GenerationMode CurrentMode => currentMode;
    public ProfilePreset CurrentProfile => currentProfile;
    public int RadialSegments => radialSegments;
    public bool ShowNormalsAndWire => showNormalsAndWire;
    public int VertexCount => runtimeMesh != null ? runtimeMesh.vertexCount : 0;
    public int TriangleCount => runtimeMesh != null ? runtimeMesh.triangles.Length / 3 : 0;

    protected override void Awake()
    {
        base.Awake();
        runtimeMesh = new Mesh { name = "ExtrudeLatheProceduralMesh" };
        if (generatedMeshFilter != null)
        {
            generatedMeshFilter.sharedMesh = runtimeMesh;
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (modeToggleButton != null) modeToggleButton.OnPressed += ToggleGenerationMode;
        if (profilePresetButton != null) profilePresetButton.OnPressed += CycleProfilePreset;
        if (segmentsSlider != null) segmentsSlider.OnValueChanged += HandleSegmentsChanged;
        if (normalsWireToggleButton != null) normalsWireToggleButton.OnPressed += ToggleNormalsAndWire;
        if (resetButton != null) resetButton.OnPressed += ResetToDefault;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (modeToggleButton != null) modeToggleButton.OnPressed -= ToggleGenerationMode;
        if (profilePresetButton != null) profilePresetButton.OnPressed -= CycleProfilePreset;
        if (segmentsSlider != null) segmentsSlider.OnValueChanged -= HandleSegmentsChanged;
        if (normalsWireToggleButton != null) normalsWireToggleButton.OnPressed -= ToggleNormalsAndWire;
        if (resetButton != null) resetButton.OnPressed -= ResetToDefault;
    }

    private void Start()
    {
        ResetToDefault();
    }

    private void Update()
    {
        if (!stationActive) return;

        ProcessSliderDragInput(segmentsSlider);

        if (meshTurntablePivot != null)
        {
            meshTurntablePivot.Rotate(Vector3.up, 20f * Time.deltaTime, Space.Self);
        }
    }

    public void ToggleGenerationMode()
    {
        currentMode = currentMode == GenerationMode.RotationalLathe
            ? GenerationMode.LinearExtrude
            : GenerationMode.RotationalLathe;
        RebuildAllGeometry();
    }

    public void CycleProfilePreset()
    {
        currentProfile = (ProfilePreset)(((int)currentProfile + 1) % 3);
        RebuildAllGeometry();
    }

    public void SetRadialSegments(int segs)
    {
        radialSegments = Mathf.Clamp(segs, 4, 32);
        if (segmentsSlider != null) segmentsSlider.SetValue(radialSegments);
        else RebuildAllGeometry();
    }

    public void ToggleNormalsAndWire()
    {
        showNormalsAndWire = !showNormalsAndWire;
        if (wireframeLine != null) wireframeLine.enabled = showNormalsAndWire;
        if (vertexNormalsLine != null) vertexNormalsLine.enabled = showNormalsAndWire;
        if (showNormalsAndWire) RebuildOverlays();
        RefreshUI();
    }

    public override void ResetToDefault()
    {
        currentMode = GenerationMode.RotationalLathe;
        currentProfile = ProfilePreset.GobletVase;
        radialSegments = 16;
        showNormalsAndWire = true;
        if (segmentsSlider != null) segmentsSlider.ResetToDefault(notify: false);
        if (meshTurntablePivot != null) meshTurntablePivot.localRotation = Quaternion.identity;
        RebuildAllGeometry();
    }

    private void HandleSegmentsChanged(float raw)
    {
        radialSegments = Mathf.Clamp(Mathf.RoundToInt(raw), 4, 32);
        RebuildAllGeometry();
    }

    private Vector2[] GetActive2DProfile()
    {
        switch (currentProfile)
        {
            case ProfilePreset.ClassicalColumn:
                return new[]
                {
                    new Vector2(0.32f, -0.45f), new Vector2(0.34f, -0.36f),
                    new Vector2(0.24f, -0.28f), new Vector2(0.20f, -0.10f),
                    new Vector2(0.19f,  0.15f), new Vector2(0.22f,  0.30f),
                    new Vector2(0.35f,  0.38f), new Vector2(0.35f,  0.46f)
                };
            case ProfilePreset.FlaredUrn:
                return new[]
                {
                    new Vector2(0.20f, -0.45f), new Vector2(0.16f, -0.32f),
                    new Vector2(0.34f, -0.14f), new Vector2(0.38f,  0.08f),
                    new Vector2(0.26f,  0.26f), new Vector2(0.18f,  0.36f),
                    new Vector2(0.30f,  0.46f)
                };
            default: // GobletVase
                return new[]
                {
                    new Vector2(0.26f, -0.46f), new Vector2(0.28f, -0.40f),
                    new Vector2(0.08f, -0.32f), new Vector2(0.07f, -0.08f),
                    new Vector2(0.22f,  0.04f), new Vector2(0.34f,  0.22f),
                    new Vector2(0.32f,  0.38f), new Vector2(0.26f,  0.46f)
                };
        }
    }

    private void RebuildAllGeometry()
    {
        Vector2[] profile = GetActive2DProfile();

        // Update 2D cross-section preview LineRenderer
        if (profile2DLine != null)
        {
            profile2DLine.useWorldSpace = false;
            profile2DLine.positionCount = profile.Length;
            for (int i = 0; i < profile.Length; i++)
            {
                profile2DLine.SetPosition(i, new Vector3(profile[i].x, profile[i].y, 0f));
            }
        }

        if (currentMode == GenerationMode.RotationalLathe)
        {
            BuildLatheMesh(profile, radialSegments);
        }
        else
        {
            BuildLinearExtrudeMesh(radialSegments);
        }

        RebuildOverlays();
        RefreshUI();
    }

    /// <summary>
    /// Sweeps a 2D radius/height cross-section <paramref name="profile"/> 360° around the Y-axis
    /// across <paramref name="segs"/> radial subdivisions using cylindrical coordinates
    /// (<c>x = r·cos(θ), y = h, z = r·sin(θ)</c>), generating indexed triangle strips and smooth vertex normals.
    /// </summary>
    private void BuildLatheMesh(Vector2[] profile, int segs)
    {
        int rings = profile.Length;
        int cols = segs + 1;
        Vector3[] verts = new Vector3[rings * cols];
        Vector2[] uvs = new Vector2[verts.Length];
        var tris = new List<int>((rings - 1) * segs * 6);

        for (int r = 0; r < rings; r++)
        {
            float rad = profile[r].x;
            float y = profile[r].y;
            float v = (float)r / (rings - 1);
            for (int c = 0; c < cols; c++)
            {
                float u = (float)c / segs;
                float ang = u * Mathf.PI * 2f;
                int idx = r * cols + c;
                verts[idx] = new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad);
                uvs[idx] = new Vector2(u * 2f, v);
            }
        }

        for (int r = 0; r < rings - 1; r++)
        {
            for (int c = 0; c < segs; c++)
            {
                int i0 = r * cols + c;
                int i1 = i0 + 1;
                int i2 = (r + 1) * cols + c;
                int i3 = i2 + 1;
                tris.Add(i0); tris.Add(i2); tris.Add(i1);
                tris.Add(i1); tris.Add(i2); tris.Add(i3);
            }
        }

        runtimeMesh.Clear();
        runtimeMesh.vertices = verts;
        runtimeMesh.triangles = tris.ToArray();
        runtimeMesh.uv = uvs;
        runtimeMesh.RecalculateNormals();
        runtimeMesh.RecalculateBounds();
    }

    private void BuildLinearExtrudeMesh(int sides)
    {
        // Extrude a 2D star/polygon cross-section vertically along Y from -0.44 to +0.44
        float h = 0.44f;
        int count = Mathf.Clamp(sides, 4, 32);
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        Vector2[] ring2D = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            float ang = (float)i / count * Mathf.PI * 2f;
            float r = currentProfile == ProfilePreset.FlaredUrn
                ? ((i % 2 == 0) ? 0.36f : 0.22f)
                : (currentProfile == ProfilePreset.ClassicalColumn ? 0.30f + 0.04f * Mathf.Cos(ang * 4f) : 0.32f);
            ring2D[i] = new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r);
        }

        // Side wall quads (split vertices per face for crisp shading)
        for (int i = 0; i < count; i++)
        {
            Vector2 a = ring2D[i];
            Vector2 b = ring2D[(i + 1) % count];
            int vi = verts.Count;
            verts.Add(new Vector3(a.x, -h, a.y));
            verts.Add(new Vector3(a.x,  h, a.y));
            verts.Add(new Vector3(b.x,  h, b.y));
            verts.Add(new Vector3(b.x, -h, b.y));

            float u0 = (float)i / count;
            float u1 = (float)(i + 1) / count;
            uvs.Add(new Vector2(u0, 0f)); uvs.Add(new Vector2(u0, 1f));
            uvs.Add(new Vector2(u1, 1f)); uvs.Add(new Vector2(u1, 0f));

            tris.Add(vi); tris.Add(vi + 1); tris.Add(vi + 2);
            tris.Add(vi); tris.Add(vi + 2); tris.Add(vi + 3);
        }

        // Top & bottom caps
        int topCenter = verts.Count;
        verts.Add(new Vector3(0f, h, 0f)); uvs.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < count; i++)
        {
            Vector2 a = ring2D[i];
            verts.Add(new Vector3(a.x, h, a.y));
            uvs.Add(new Vector2(a.x + 0.5f, a.y + 0.5f));
        }
        for (int i = 0; i < count; i++)
        {
            int cur = topCenter + 1 + i;
            int nxt = topCenter + 1 + ((i + 1) % count);
            tris.Add(topCenter); tris.Add(nxt); tris.Add(cur);
        }

        int botCenter = verts.Count;
        verts.Add(new Vector3(0f, -h, 0f)); uvs.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < count; i++)
        {
            Vector2 a = ring2D[i];
            verts.Add(new Vector3(a.x, -h, a.y));
            uvs.Add(new Vector2(a.x + 0.5f, a.y + 0.5f));
        }
        for (int i = 0; i < count; i++)
        {
            int cur = botCenter + 1 + i;
            int nxt = botCenter + 1 + ((i + 1) % count);
            tris.Add(botCenter); tris.Add(cur); tris.Add(nxt);
        }

        runtimeMesh.Clear();
        runtimeMesh.vertices = verts.ToArray();
        runtimeMesh.triangles = tris.ToArray();
        runtimeMesh.uv = uvs.ToArray();
        runtimeMesh.RecalculateNormals();
        runtimeMesh.RecalculateBounds();
    }

    private void RebuildOverlays()
    {
        if (wireframeLine != null)
        {
            wireframeLine.enabled = showNormalsAndWire;
            if (showNormalsAndWire && runtimeMesh != null)
            {
                Vector3[] v = runtimeMesh.vertices;
                int[] t = runtimeMesh.triangles;
                var pts = new List<Vector3>(t.Length * 4 / 3);
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = v[t[i]] * 1.007f;
                    Vector3 b = v[t[i + 1]] * 1.007f;
                    Vector3 c = v[t[i + 2]] * 1.007f;
                    pts.Add(a); pts.Add(b); pts.Add(c); pts.Add(a);
                }
                wireframeLine.useWorldSpace = false;
                wireframeLine.positionCount = pts.Count;
                wireframeLine.SetPositions(pts.ToArray());
            }
        }

        if (vertexNormalsLine != null)
        {
            vertexNormalsLine.enabled = showNormalsAndWire;
            if (showNormalsAndWire && runtimeMesh != null)
            {
                Vector3[] v = runtimeMesh.vertices;
                Vector3[] n = runtimeMesh.normals;
                int stride = Mathf.Max(1, v.Length / 48);
                var nPts = new List<Vector3>();
                for (int i = 0; i < v.Length; i += stride)
                {
                    Vector3 p0 = v[i];
                    Vector3 p1 = p0 + n[i] * 0.11f;
                    nPts.Add(p0);
                    nPts.Add(p1);
                    nPts.Add(p0);
                }
                vertexNormalsLine.useWorldSpace = false;
                vertexNormalsLine.positionCount = nPts.Count;
                vertexNormalsLine.SetPositions(nPts.ToArray());
            }
        }
    }

    private void RefreshUI()
    {
        string modeLbl = currentMode == GenerationMode.RotationalLathe ? "ROTATIONAL LATHE (360°)" : "LINEAR EXTRUDE";
        string profLbl = currentProfile switch
        {
            ProfilePreset.ClassicalColumn => "COLUMN",
            ProfilePreset.FlaredUrn => "FLARED URN",
            _ => "GOBLET VASE"
        };

        modeToggleButton?.SetVisualState(
            currentMode == GenerationMode.RotationalLathe ? "<b>MODE: LATHE 360°</b>" : "<b>MODE: EXTRUDE</b>",
            "[E] Switch between Linear Extrude & Rotational Lathe (Surface of Revolution)",
            currentMode == GenerationMode.RotationalLathe ? new Color(0.16f, 0.78f, 0.94f) : new Color(0.92f, 0.56f, 0.14f));

        profilePresetButton?.SetVisualState(
            $"<b>PROFILE: {profLbl}</b>",
            "[E] Cycle 2D Cross-Section Profile (Goblet / Column / Urn)",
            new Color(0.68f, 0.36f, 0.88f));

        normalsWireToggleButton?.SetVisualState(
            showNormalsAndWire ? "<b>NORMALS & WIRE: ON</b>" : "<b>NORMALS & WIRE: OFF</b>",
            "[E] Toggle Vertex Normals & Wireframe Overlay",
            showNormalsAndWire ? new Color(0.16f, 0.84f, 0.54f) : new Color(0.36f, 0.40f, 0.48f));

        resetButton?.SetVisualState("<b>RESET LATHE</b>", "[E] Reset Extrusion & Lathe Station", new Color(0.76f, 0.24f, 0.26f));

        if (readoutText != null)
        {
            readoutText.text =
                "<b>2D-TO-3D EXTRUDE & ROTATIONAL LATHE</b>\n" +
                $"<color=#38BDF8><b>{modeLbl}</b></color>  |  Profile: <b>{profLbl}</b>\n" +
                $"Segments: <b>{radialSegments}</b>  |  Verts: <b>{VertexCount}</b>  |  Tris: <b>{TriangleCount}</b>";
        }
    }
}
