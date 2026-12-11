using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// Draws the latest lidar scan as real geometry, so the beams show in the Game view with Gizmos off.
/// All beams are one line mesh, updated in place after each scan: hits in red to the measured range,
/// misses in faint grey to the maximum range. Each beam is drawn from startOffset out, so the beams
/// don't cover the drone; this only affects the display, not the ranges.
/// The L key shows or hides the beams (not the scanning), except while a text box has focus.
/// </summary>
[RequireComponent(typeof(LidarSensor))]
public class LidarView : MonoBehaviour
{
    [Tooltip("Unlit material that multiplies by vertex colour: URP Particles/Unlit, transparent.")]
    [SerializeField] Material beamMaterial;

    [SerializeField] bool showBeams = true;

    [Tooltip("Distance from the sensor, in metres, at which each beam starts to be drawn (outside the drone). Beams shorter than this are not drawn.")]
    [SerializeField, Min(0f)] float startOffset = 1.5f;

    // Semi-transparent by default, so the 180 beams that overlap near the drone don't merge into a solid blob.
    [Tooltip("Colour of beams that hit something. Alpha sets how transparent they are.")]
    [SerializeField] Color32 hitColour = new Color32(255, 0, 0, 160);

    [Tooltip("Colour of beams that hit nothing within the maximum range. Alpha sets how transparent they are.")]
    [SerializeField] Color32 missColour = new Color32(128, 128, 128, 40);

    static readonly Color32 Hidden = new Color32(0, 0, 0, 0);

    LidarSensor sensor;
    Mesh mesh;
    Vector3[] vertices;
    Color32[] colours;
    bool hasScan;

    void Awake()
    {
        sensor = GetComponent<LidarSensor>();
        mesh = new Mesh { name = "Lidar beams" };
        mesh.MarkDynamic();
    }

    void OnEnable() => sensor.ScanReady += OnScanReady;
    void OnDisable() => sensor.ScanReady -= OnScanReady;

    void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.lKey.wasPressedThisFrame && !UiFocus.IsTyping())
            showBeams = !showBeams;

        if (!showBeams || !hasScan || beamMaterial == null) return;

        var renderParams = new RenderParams(beamMaterial)
        {
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false,
            layer = gameObject.layer,
        };
        // Vertices are in world space, so the mesh is drawn with the identity matrix.
        Graphics.RenderMesh(renderParams, mesh, 0, Matrix4x4.identity);
    }

    // Called from inside LidarSensor's scan, so the sensor's position and heading are the ones the scan used.
    void OnScanReady(float[] ranges)
    {
        int beams = ranges.Length;
        if (vertices == null || vertices.Length != beams * 2) Allocate(beams);

        Vector3 origin = sensor.transform.position;
        for (int i = 0; i < beams; i++)
        {
            bool hit = !float.IsPositiveInfinity(ranges[i]);
            float length = hit ? ranges[i] : sensor.MaxRange;
            Vector3 direction = sensor.BeamDirection(i);

            if (length <= startOffset)
            {
                // Too short to reach past the drone: collapse the line and make it invisible.
                vertices[2 * i] = origin;
                vertices[2 * i + 1] = origin;
                colours[2 * i] = Hidden;
                colours[2 * i + 1] = Hidden;
                continue;
            }

            Color32 colour = hit ? hitColour : missColour;
            vertices[2 * i] = origin + direction * startOffset;
            vertices[2 * i + 1] = origin + direction * length;
            colours[2 * i] = colour;
            colours[2 * i + 1] = colour;
        }

        mesh.SetVertices(vertices);
        mesh.SetColors(colours);
        mesh.RecalculateBounds();
        hasScan = true;
    }

    // One line per beam: vertices 2i and 2i + 1. The indices never change, so they are set once.
    void Allocate(int beams)
    {
        vertices = new Vector3[beams * 2];
        colours = new Color32[beams * 2];
        var indices = new int[beams * 2];
        for (int i = 0; i < indices.Length; i++) indices[i] = i;

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(colours);
        mesh.SetIndices(indices, MeshTopology.Lines, 0);
    }
}
