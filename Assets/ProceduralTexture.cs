using UnityEngine;

/// <summary>
/// Creates a texture from code (pixel by pixel) and puts it on this object's material.
/// Patterns: Bricks (used on the gate walls), Checkerboard, Perlin noise.
/// Mipmaps are generated so the texture looks clean from far away.
/// Topic: Texture Mapping (procedural texture, filtering, mipmapping).
/// </summary>
[RequireComponent(typeof(Renderer))]
public class ProceduralTexture : MonoBehaviour
{
    public enum Pattern { Bricks, Checkerboard, PerlinNoise }

    [SerializeField] private Pattern pattern = Pattern.Bricks;
    [SerializeField] private int resolution = 256;
    [SerializeField] private Color colorA = new Color(0.62f, 0.30f, 0.22f, 1f); // brick
    [SerializeField] private Color colorB = new Color(0.80f, 0.78f, 0.72f, 1f); // mortar
    [SerializeField] private float noiseScale = 8f;
    [SerializeField] private int bricksPerRow = 4;
    [SerializeField] private int brickRows = 8;
    [SerializeField, Range(0f, 0.2f)] private float mortarWidth = 0.05f;
    [SerializeField] private FilterMode filterMode = FilterMode.Trilinear;
    [SerializeField] private string textureProperty = "_BaseMap"; // URP Lit albedo slot

    private void Start()
    {
        Texture2D texture = Generate();
        GetComponent<Renderer>().material.SetTexture(textureProperty, texture);
    }

    public Texture2D Generate()
    {
        var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, mipChain: true)
        {
            name = "Procedural " + pattern,
            wrapMode = TextureWrapMode.Repeat,
            filterMode = filterMode, // Trilinear = blend between mipmap levels too
            anisoLevel = 4           // sharper at grazing angles
        };

        var pixels = new Color[resolution * resolution];
        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float u = (float)x / resolution;
                float v = (float)y / resolution;
                pixels[y * resolution + x] = Sample(u, v);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(updateMipmaps: true);
        return texture;
    }

    private Color Sample(float u, float v)
    {
        switch (pattern)
        {
            case Pattern.Checkerboard:
            {
                int cx = Mathf.FloorToInt(u * 8f);
                int cy = Mathf.FloorToInt(v * 8f);
                return (cx + cy) % 2 == 0 ? colorA : colorB;
            }

            case Pattern.PerlinNoise:
            {
                float n = Mathf.PerlinNoise(u * noiseScale, v * noiseScale) * 0.65f
                        + Mathf.PerlinNoise(u * noiseScale * 3f, v * noiseScale * 3f) * 0.35f;
                return Color.Lerp(colorA, colorB, n);
            }

            default: // Bricks
            {
                float row = v * brickRows;
                int rowIndex = Mathf.FloorToInt(row);
                // Every second row is shifted by half a brick
                float column = u * bricksPerRow + (rowIndex % 2 == 0 ? 0f : 0.5f);
                int columnIndex = Mathf.FloorToInt(column);

                float fx = column - columnIndex; // 0..1 inside the brick
                float fy = row - rowIndex;
                bool isMortar = fx < mortarWidth || fy < mortarWidth * 2f;
                if (isMortar) return colorB;

                // Each brick gets a slightly different brightness
                float variation = Mathf.PerlinNoise(columnIndex * 3.1f, rowIndex * 7.3f) * 0.3f;
                Color brick = colorA * (0.85f + variation);
                brick.a = 1f;
                return brick;
            }
        }
    }
}
