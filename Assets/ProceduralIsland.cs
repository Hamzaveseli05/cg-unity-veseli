using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Generates the island terrain from code with Unity's Mesh API.
/// A flat grid of vertices is lifted with Perlin noise (height map) and pushed down
/// at the edges (radial falloff) so it becomes an island in the sea.
/// Vertex colour R stores "how sandy" a vertex is - the BlinnPhongLit shader uses it
/// to blend between a grass and a sand texture.
/// Topics: Modeling (procedural mesh), Texture Mapping (UVs, tiling, vertex-colour blending).
///
/// Tip: in the editor, right-click the component header -> "Generate Island" to preview it.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ProceduralIsland : MonoBehaviour
{
    [Header("Shape")]
    [SerializeField, Range(16, 250)] private int resolution = 100; // quads per side
    [SerializeField] private float size = 50f;                     // world units
    [SerializeField] private float maxHeight = 4f;
    [SerializeField] private float noiseScale = 3f;
    [SerializeField, Range(1, 6)] private int octaves = 4;
    [SerializeField] private float seaLevelOffset = 1.2f;           // edges sink this far below y = 0
    [SerializeField] private int seed = 42;

    [Header("Texturing")]
    [SerializeField] private float uvTiling = 12f;   // how many times the texture repeats over the island
    [SerializeField] private float sandHeight = 0.6f; // below this height the ground is sand

    [SerializeField] private bool generateOnAwake = true;

    private void Awake()
    {
        if (generateOnAwake) Generate();
    }

    [ContextMenu("Generate Island")]
    public void Generate()
    {
        int vertsPerSide = resolution + 1;
        var vertices = new Vector3[vertsPerSide * vertsPerSide];
        var uvs = new Vector2[vertices.Length];
        var colors = new Color[vertices.Length];
        var triangles = new int[resolution * resolution * 6];

        Vector2 noiseOffset = new Vector2(seed * 13.37f % 1000f, seed * 7.77f % 1000f);

        // 1) VERTICES, UVs and VERTEX COLOURS
        for (int z = 0; z < vertsPerSide; z++)
        {
            for (int x = 0; x < vertsPerSide; x++)
            {
                int i = z * vertsPerSide + x;
                float u = (float)x / resolution; // 0..1 across the grid
                float v = (float)z / resolution;

                float height = SampleHeight(u, v, noiseOffset);
                vertices[i] = new Vector3((u - 0.5f) * size, height, (v - 0.5f) * size);
                uvs[i] = new Vector2(u, v) * uvTiling;

                float sand = 1f - Mathf.SmoothStep(0f, 1f, (height - sandHeight) / 0.6f);
                colors[i] = new Color(sand, 0f, 0f, 1f);
            }
        }

        // 2) TRIANGLES - two per grid square, clockwise order = front face in Unity
        int t = 0;
        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                int i = z * vertsPerSide + x;
                triangles[t++] = i;
                triangles[t++] = i + vertsPerSide;
                triangles[t++] = i + 1;

                triangles[t++] = i + 1;
                triangles[t++] = i + vertsPerSide;
                triangles[t++] = i + vertsPerSide + 1;
            }
        }

        // 3) BUILD THE MESH
        var mesh = new Mesh { name = "Procedural Island" };
        if (vertices.Length > 65000) mesh.indexFormat = IndexFormat.UInt32;
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.colors = colors;
        mesh.RecalculateNormals();  // smooth normals from the triangle faces
        mesh.RecalculateTangents(); // needed for normal mapping
        mesh.RecalculateBounds();   // needed for frustum culling

        GetComponent<MeshFilter>().sharedMesh = mesh;
        if (TryGetComponent(out MeshCollider meshCollider))
            meshCollider.sharedMesh = mesh; // so the player can walk on it and raycasts hit it
    }

    /// <summary>Fractal Perlin noise (several octaves) multiplied by a radial island mask.</summary>
    private float SampleHeight(float u, float v, Vector2 offset)
    {
        float amplitude = 1f, frequency = noiseScale, noise = 0f, total = 0f;
        for (int o = 0; o < octaves; o++)
        {
            noise += Mathf.PerlinNoise(u * frequency + offset.x, v * frequency + offset.y) * amplitude;
            total += amplitude;
            amplitude *= 0.5f; // each octave: half as strong...
            frequency *= 2f;   // ...but twice as detailed
        }
        noise /= total; // back to 0..1

        // Distance from the centre: 0 in the middle, 1 at the edge of the circle.
        float dx = u - 0.5f, dy = v - 0.5f;
        float distance = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
        float falloff = Mathf.SmoothStep(0f, 1f, 1f - distance);

        return (noise * 0.6f + 0.4f) * falloff * maxHeight - seaLevelOffset;
    }
}
