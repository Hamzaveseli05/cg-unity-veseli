#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu "Crystal Island > Final Polish (Textures, PBR, Bake)".
/// - Generates tileable textures from code (Perlin noise): grass, sand, ground normal map.
/// - Generates a PBR stone set: albedo, normal map, metallic/smoothness map, and makes
///   a URP Lit material (M_StonePBR) that uses all three; assigns it to the windmill tower.
/// - Marks static scenery and bakes lighting (lightmaps + light probes + reflection probe).
/// </summary>
public static class CrystalIslandPolish
{
    private const string Dir = "Assets/Textures";

    [MenuItem("Crystal Island/Final Polish (Textures, PBR, Bake)")]
    public static void Run()
    {
        Directory.CreateDirectory(Dir);

        // ---------- island textures (vertex colour blends grass <-> sand)
        Texture2D grass = SaveColor("T_Grass", 512, (u, v) =>
        {
            float n = Fbm(u * 8f, v * 8f, 4);
            return Color.Lerp(new Color(0.20f, 0.42f, 0.14f), new Color(0.42f, 0.62f, 0.24f), n);
        });
        Texture2D sand = SaveColor("T_Sand", 512, (u, v) =>
        {
            float n = Fbm(u * 10f + 17f, v * 10f + 3f, 4);
            return Color.Lerp(new Color(0.80f, 0.70f, 0.48f), new Color(0.95f, 0.87f, 0.65f), n);
        });
        Texture2D groundN = SaveNormal("T_Ground_N", 512, (u, v) => Fbm(u * 8f, v * 8f, 4), 2f);

        Material island = AssetDatabase.LoadAssetAtPath<Material>("Assets/M_Island.mat");
        if (island == null) island = FindMaterialOn("Island");
        if (island != null)
        {
            island.SetTexture("_BaseMap", grass);
            island.SetTexture("_SecondMap", sand);
            island.SetTexture("_NormalMap", groundN);
            island.SetFloat("_NormalStrength", 0.6f);
            island.SetFloat("_VertexBlend", 1f);
            island.SetFloat("_Shininess", 16f);
            island.SetColor("_SpecularColor", new Color(0.15f, 0.15f, 0.15f));
            island.SetTextureScale("_BaseMap", new Vector2(12f, 12f));
            island.SetTextureScale("_SecondMap", new Vector2(12f, 12f));
            island.SetTextureScale("_NormalMap", new Vector2(12f, 12f));
            EditorUtility.SetDirty(island);
        }

        // ---------- PBR stone (albedo + normal + metallic/smoothness)
        System.Func<float, float, float> stoneH = (u, v) =>
        {
            // rows of stone blocks with noisy surface
            float row = Mathf.Floor(v * 6f);
            float bu = u * 4f + (row % 2f) * 0.5f;
            float fu = bu - Mathf.Floor(bu), fv = v * 6f - row;
            float edge = Mathf.Min(Mathf.Min(fu, 1f - fu) * 4f, Mathf.Min(fv, 1f - fv) * 3f);
            float mortar = Mathf.Clamp01(edge * 6f);
            return mortar * (0.7f + 0.3f * Fbm(u * 16f, v * 16f, 3));
        };
        Texture2D stoneA = SaveColor("T_Stone_Albedo", 512, (u, v) =>
        {
            float h = stoneH(u, v);
            float tint = Fbm(Mathf.Floor(u * 4f) * 3.1f, Mathf.Floor(v * 6f) * 1.7f, 1);
            Color stone = Color.Lerp(new Color(0.55f, 0.52f, 0.48f), new Color(0.75f, 0.72f, 0.66f), tint);
            return Color.Lerp(new Color(0.30f, 0.28f, 0.26f), stone, h);
        });
        Texture2D stoneN = SaveNormal("T_Stone_Normal", 512, stoneH, 4f);
        Texture2D stoneMS = SaveMetallicSmoothness("T_Stone_MetallicSmoothness", 512, (u, v) =>
            0.15f + 0.35f * stoneH(u, v)); // mortar rough, stone faces a bit smoother

        Material pbr = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        pbr.SetTexture("_BaseMap", stoneA);
        pbr.SetTexture("_BumpMap", stoneN);
        pbr.SetFloat("_BumpScale", 1f);
        pbr.EnableKeyword("_NORMALMAP");
        pbr.SetTexture("_MetallicGlossMap", stoneMS);
        pbr.EnableKeyword("_METALLICSPECGLOSSMAP");
        pbr.SetFloat("_Smoothness", 1f);
        pbr.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
        AssetDatabase.CreateAsset(pbr, AssetDatabase.GenerateUniqueAssetPath("Assets/M_StonePBR.mat"));

        GameObject tower = GameObject.Find("Windmill_Tower");
        if (tower != null) tower.GetComponent<Renderer>().sharedMaterial = pbr;
        foreach (string n in new[] { "Wall_L", "Wall_R", "Pillar_L", "Pillar_R" })
        {
            GameObject g = GameObject.Find(n);
            if (g != null) g.isStatic = true;
        }
        if (tower != null) tower.isStatic = true;

        // ---------- bake lighting (small settings so it finishes quickly)
        var settings = new LightingSettings
        {
            bakedGI = true,
            realtimeGI = false,
            mixedBakeMode = MixedLightingMode.IndirectOnly,
            lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
            lightmapResolution = 8f,
            lightmapPadding = 2,
            directSampleCount = 16,
            indirectSampleCount = 64,
            environmentSampleCount = 64,
            maxBounces = 2,
        };
        AssetDatabase.CreateAsset(settings, "Assets/CrystalIslandLighting.lighting");
        Lightmapping.lightingSettings = settings;

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Lightmapping.BakeAsync();
        Debug.Log("Crystal Island: polish done, lighting bake started.");
    }

    // ------------------------------------------------------------------ texture helpers
    private static float Fbm(float x, float y, int octaves)
    {
        float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += Mathf.PerlinNoise(x * freq + 31.7f, y * freq + 11.3f) * amp;
            norm += amp; amp *= 0.5f; freq *= 2f;
        }
        return sum / norm;
    }

    private static Texture2D SaveColor(string name, int size, System.Func<float, float, Color> f)
    {
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = f((float)x / size, (float)y / size);
        return Save(name, size, px, TextureImporterType.Default, true);
    }

    private static Texture2D SaveNormal(string name, int size, System.Func<float, float, float> h, float strength)
    {
        var px = new Color[size * size];
        float d = 1f / size;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size, v = (float)y / size;
                float dx = (h(u + d, v) - h(u - d, v)) * strength;
                float dy = (h(u, v + d) - h(u, v - d)) * strength;
                Vector3 n = new Vector3(-dx, -dy, 1f / (size * 0.02f)).normalized;
                px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
        return Save(name, size, px, TextureImporterType.NormalMap, false);
    }

    private static Texture2D SaveMetallicSmoothness(string name, int size, System.Func<float, float, float> smooth)
    {
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = new Color(0f, 0f, 0f, smooth((float)x / size, (float)y / size)); // R = metallic, A = smoothness
        return Save(name, size, px, TextureImporterType.Default, false);
    }

    private static Texture2D Save(string name, int size, Color[] px, TextureImporterType type, bool srgb)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply();
        string path = $"{Dir}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = type;
        imp.sRGBTexture = srgb;
        imp.mipmapEnabled = true;
        imp.filterMode = FilterMode.Trilinear;
        imp.anisoLevel = 8;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.alphaSource = TextureImporterAlphaSource.FromInput;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material FindMaterialOn(string objectName)
    {
        GameObject g = GameObject.Find(objectName);
        return g != null ? g.GetComponent<Renderer>()?.sharedMaterial : null;
    }
}
#endif
