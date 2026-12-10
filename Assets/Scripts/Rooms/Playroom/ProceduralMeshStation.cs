using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// East-Wall Playroom lab constructing 3D meshes purely in C# (<c>vertices</c>, <c>triangles</c>,
/// <c>uv</c>, and <c>RecalculateNormals()</c>), with real-time trigonometric vertex wave deformation
/// and a toggleable <see cref="LineRenderer"/> triangle wireframe overlay.
/// </summary>
public class ProceduralMeshStation : ExhibitionStationBase
{
    public enum ShapeMode
    {
        Cube = 0,
        Pyramid = 1,
        Octahedron = 2,
        WaveGrid = 3
    }

    [Header("Procedural Mesh Target")]
    [SerializeField] private MeshFilter targetMeshFilter;
    [SerializeField] private Transform meshTurntablePivot;
    [SerializeField] private LineRenderer wireframeOverlay;

    [Header("Interactive Controls")]
    [SerializeField] private LivingRoomLabButton cycleShapeButton;
    [SerializeField] private LivingRoomLabButton waveDeformButton;
    [SerializeField] private LivingRoomLabButton wireframeToggleButton;
    [SerializeField] private LivingRoomLabButton resetButton;
    [SerializeField] private TMP_Text meshStatsText;

    private Mesh runtimeMesh;
    private Vector3[] baseVertices;
    private int[] baseTriangles;
    private Vector2[] baseUvs;
    private ShapeMode currentShape = ShapeMode.Cube;
    private int waveLevel = 0; // 0 = Off, 1 = Gentle (0.11), 2 = Strong (0.24)
    private bool showWireframe = true;
    private float animTime;

    protected override string OwnerZoneName => "Playroom";
    public ShapeMode CurrentShape => currentShape;
    public int WaveLevel => waveLevel;
    public bool ShowWireframe => showWireframe;
    public int VertexCount => runtimeMesh != null ? runtimeMesh.vertexCount : 0;
    public int TriangleCount => runtimeMesh != null ? runtimeMesh.triangles.Length / 3 : 0;

    protected override void Awake()
    {
        base.Awake();
        runtimeMesh = new Mesh { name = "ProceduralShowcaseMesh" };
        if (targetMeshFilter != null)
        {
            targetMeshFilter.sharedMesh = runtimeMesh;
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (cycleShapeButton != null) cycleShapeButton.OnPressed += CycleShape;
        if (waveDeformButton != null) waveDeformButton.OnPressed += CycleWaveDeform;
        if (wireframeToggleButton != null) wireframeToggleButton.OnPressed += ToggleWireframe;
        if (resetButton != null) resetButton.OnPressed += ResetToDefault;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (cycleShapeButton != null) cycleShapeButton.OnPressed -= CycleShape;
        if (waveDeformButton != null) waveDeformButton.OnPressed -= CycleWaveDeform;
        if (wireframeToggleButton != null) wireframeToggleButton.OnPressed -= ToggleWireframe;
        if (resetButton != null) resetButton.OnPressed -= ResetToDefault;
    }

    private void Start()
    {
        ResetToDefault();
    }

    private void Update()
    {
        if (!stationActive) return;

        animTime += Time.deltaTime;
        if (meshTurntablePivot != null)
        {
            meshTurntablePivot.Rotate(Vector3.up, 22f * Time.deltaTime, Space.Self);
        }

        if (waveLevel > 0)
        {
            ApplyVertexDeformation();
            if (showWireframe) RebuildWireframeLines();
        }
    }

    public void CycleShape()
    {
        SetShape((ShapeMode)(((int)currentShape + 1) % 4));
    }

    public void SetShape(ShapeMode mode)
    {
        currentShape = mode;
        GenerateBaseGeometry(currentShape);
        ApplyVertexDeformation();
        RebuildWireframeLines();
        RefreshUI();
    }

    public void CycleWaveDeform()
    {
        waveLevel = (waveLevel + 1) % 3;
        ApplyVertexDeformation();
        RebuildWireframeLines();
        RefreshUI();
    }

    public void ToggleWireframe()
    {
        showWireframe = !showWireframe;
        if (wireframeOverlay != null)
        {
            wireframeOverlay.enabled = showWireframe;
        }
        if (showWireframe) RebuildWireframeLines();
        RefreshUI();
    }

    public override void ResetToDefault()
    {
        waveLevel = 0;
        showWireframe = true;
        animTime = 0f;
        if (meshTurntablePivot != null) meshTurntablePivot.localRotation = Quaternion.identity;
        SetShape(ShapeMode.Cube);
        if (wireframeOverlay != null) wireframeOverlay.enabled = true;
        RefreshUI();
    }

    private void GenerateBaseGeometry(ShapeMode mode)
    {
        switch (mode)
        {
            case ShapeMode.Pyramid:
                BuildPyramid(out baseVertices, out baseTriangles, out baseUvs);
                break;
            case ShapeMode.Octahedron:
                BuildOctahedron(out baseVertices, out baseTriangles, out baseUvs);
                break;
            case ShapeMode.WaveGrid:
                BuildWaveGrid(10, 1.15f, out baseVertices, out baseTriangles, out baseUvs);
                break;
            default:
                BuildCube(0.85f, out baseVertices, out baseTriangles, out baseUvs);
                break;
        }
    }

    private void ApplyVertexDeformation()
    {
        if (runtimeMesh == null || baseVertices == null) return;

        float amp = waveLevel == 0 ? 0f : (waveLevel == 1 ? 0.11f : 0.24f);
        Vector3[] verts = new Vector3[baseVertices.Length];

        for (int i = 0; i < baseVertices.Length; i++)
        {
            Vector3 v = baseVertices[i];
            if (amp > 0f)
            {
                float wave = Mathf.Sin((v.x * 4.2f) + animTime * 3.2f) * Mathf.Cos((v.z * 4.2f) + animTime * 2.4f);
                v.y += wave * amp;
            }
            verts[i] = v;
        }

        runtimeMesh.Clear();
        runtimeMesh.vertices = verts;
        runtimeMesh.triangles = baseTriangles;
        runtimeMesh.uv = baseUvs;
        runtimeMesh.RecalculateNormals();
        runtimeMesh.RecalculateBounds();
    }

    private void RebuildWireframeLines()
    {
        if (wireframeOverlay == null || runtimeMesh == null) return;
        wireframeOverlay.enabled = showWireframe;
        if (!showWireframe) return;

        Vector3[] verts = runtimeMesh.vertices;
        int[] tris = runtimeMesh.triangles;
        if (verts == null || tris == null || tris.Length < 3) return;

        var pts = new List<Vector3>(tris.Length * 4 / 3);
        for (int i = 0; i < tris.Length; i += 3)
        {
            Vector3 a = verts[tris[i]] * 1.008f;
            Vector3 b = verts[tris[i + 1]] * 1.008f;
            Vector3 c = verts[tris[i + 2]] * 1.008f;
            pts.Add(a);
            pts.Add(b);
            pts.Add(c);
            pts.Add(a);
        }

        wireframeOverlay.useWorldSpace = false;
        wireframeOverlay.positionCount = pts.Count;
        wireframeOverlay.SetPositions(pts.ToArray());
    }

    private void RefreshUI()
    {
        string shapeLabel = currentShape switch
        {
            ShapeMode.Pyramid => "PYRAMID",
            ShapeMode.Octahedron => "OCTAHEDRON",
            ShapeMode.WaveGrid => "WAVE GRID (10×10)",
            _ => "PROCEDURAL CUBE"
        };

        string waveLabel = waveLevel == 0 ? "OFF" : (waveLevel == 1 ? "GENTLE" : "STRONG");

        if (cycleShapeButton != null)
        {
            cycleShapeButton.SetVisualState(
                $"<b>SHAPE: {shapeLabel}</b>",
                "[E] Cycle Procedural C# Mesh (Cube / Pyramid / Octahedron / Wave Grid)",
                new Color(0.18f, 0.68f, 0.94f)
            );
        }

        if (waveDeformButton != null)
        {
            waveDeformButton.SetVisualState(
                $"<b>WAVE DEFORM: {waveLabel}</b>",
                "[E] Cycle Real-Time Vertex Wave Deformation & Normal Recalculation",
                waveLevel == 0 ? new Color(0.32f, 0.42f, 0.56f) : new Color(0.94f, 0.58f, 0.14f)
            );
        }

        if (wireframeToggleButton != null)
        {
            wireframeToggleButton.SetVisualState(
                showWireframe ? "<b>WIREFRAME: ON</b>" : "<b>WIREFRAME: OFF</b>",
                showWireframe ? "[E] Hide Triangle Wireframe Overlay" : "[E] Show Triangle Wireframe Overlay",
                showWireframe ? new Color(0.16f, 0.84f, 0.54f) : new Color(0.36f, 0.40f, 0.48f)
            );
        }

        if (resetButton != null)
        {
            resetButton.SetVisualState("<b>RESET MESH</b>", "[E] Reset Procedural Mesh Station", new Color(0.76f, 0.24f, 0.26f));
        }

        if (meshStatsText != null)
        {
            meshStatsText.text =
                "<b>PROCEDURAL MESH GENERATOR</b>\n" +
                $"Shape: <color=#38BDF8><b>{shapeLabel}</b></color>  |  Wave: <b>{waveLabel}</b>\n" +
                $"Vertices: <b>{VertexCount}</b>  |  Triangles: <b>{TriangleCount}</b>  |  Wireframe: <b>{(showWireframe ? "ON" : "OFF")}</b>";
        }
    }

    private static void BuildCube(float size, out Vector3[] verts, out int[] tris, out Vector2[] uvs)
    {
        float h = size * 0.5f;
        verts = new[]
        {
            // Front (-Z)
            new Vector3(-h,-h,-h), new Vector3(-h, h,-h), new Vector3( h, h,-h), new Vector3( h,-h,-h),
            // Back (+Z)
            new Vector3( h,-h, h), new Vector3( h, h, h), new Vector3(-h, h, h), new Vector3(-h,-h, h),
            // Left (-X)
            new Vector3(-h,-h, h), new Vector3(-h, h, h), new Vector3(-h, h,-h), new Vector3(-h,-h,-h),
            // Right (+X)
            new Vector3( h,-h,-h), new Vector3( h, h,-h), new Vector3( h, h, h), new Vector3( h,-h, h),
            // Top (+Y)
            new Vector3(-h, h,-h), new Vector3(-h, h, h), new Vector3( h, h, h), new Vector3( h, h,-h),
            // Bottom (-Y)
            new Vector3(-h,-h, h), new Vector3(-h,-h,-h), new Vector3( h,-h,-h), new Vector3( h,-h, h)
        };
        tris = new int[36];
        uvs = new Vector2[24];
        for (int f = 0; f < 6; f++)
        {
            int vi = f * 4;
            int ti = f * 6;
            tris[ti] = vi; tris[ti + 1] = vi + 1; tris[ti + 2] = vi + 2;
            tris[ti + 3] = vi; tris[ti + 4] = vi + 2; tris[ti + 5] = vi + 3;
            uvs[vi] = new Vector2(0, 0); uvs[vi + 1] = new Vector2(0, 1);
            uvs[vi + 2] = new Vector2(1, 1); uvs[vi + 3] = new Vector2(1, 0);
        }
    }

    private static void BuildPyramid(out Vector3[] verts, out int[] tris, out Vector2[] uvs)
    {
        Vector3 apex = new Vector3(0f, 0.52f, 0f);
        Vector3 fl = new Vector3(-0.48f, -0.38f, -0.48f);
        Vector3 fr = new Vector3(0.48f, -0.38f, -0.48f);
        Vector3 br = new Vector3(0.48f, -0.38f, 0.48f);
        Vector3 bl = new Vector3(-0.48f, -0.38f, 0.48f);

        verts = new[]
        {
            fl, apex, fr,
            fr, apex, br,
            br, apex, bl,
            bl, apex, fl,
            bl, fl, fr, br
        };
        tris = new[]
        {
            0,1,2, 3,4,5, 6,7,8, 9,10,11,
            12,13,14, 12,14,15
        };
        uvs = new Vector2[verts.Length];
        for (int i = 0; i < verts.Length; i++) uvs[i] = new Vector2(verts[i].x + 0.5f, verts[i].z + 0.5f);
    }

    private static void BuildOctahedron(out Vector3[] verts, out int[] tris, out Vector2[] uvs)
    {
        Vector3 top = new Vector3(0f, 0.56f, 0f);
        Vector3 bot = new Vector3(0f, -0.56f, 0f);
        Vector3 n = new Vector3(0f, 0f, 0.52f);
        Vector3 s = new Vector3(0f, 0f, -0.52f);
        Vector3 e = new Vector3(0.52f, 0f, 0f);
        Vector3 w = new Vector3(-0.52f, 0f, 0f);

        verts = new[]
        {
            top, s, e,  top, e, n,  top, n, w,  top, w, s,
            bot, e, s,  bot, n, e,  bot, w, n,  bot, s, w
        };
        tris = new int[verts.Length];
        uvs = new Vector2[verts.Length];
        for (int i = 0; i < verts.Length; i++)
        {
            tris[i] = i;
            uvs[i] = new Vector2(verts[i].x + 0.5f, verts[i].y + 0.5f);
        }
    }

    private static void BuildWaveGrid(int subdivisions, float size, out Vector3[] verts, out int[] tris, out Vector2[] uvs)
    {
        int stride = subdivisions + 1;
        verts = new Vector3[stride * stride];
        uvs = new Vector2[verts.Length];
        tris = new int[subdivisions * subdivisions * 6];

        float half = size * 0.5f;
        for (int z = 0; z < stride; z++)
        {
            for (int x = 0; x < stride; x++)
            {
                float u = (float)x / subdivisions;
                float v = (float)z / subdivisions;
                int idx = z * stride + x;
                verts[idx] = new Vector3(Mathf.Lerp(-half, half, u), 0f, Mathf.Lerp(-half, half, v));
                uvs[idx] = new Vector2(u, v);
            }
        }

        int ti = 0;
        for (int z = 0; z < subdivisions; z++)
        {
            for (int x = 0; x < subdivisions; x++)
            {
                int i0 = z * stride + x;
                int i1 = i0 + 1;
                int i2 = i0 + stride;
                int i3 = i2 + 1;
                tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
            }
        }
    }
}
