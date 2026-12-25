#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor helper: menu "Crystal Island > Pack Metallic-Smoothness Map".
/// Free PBR textures (ambientCG, Poly Haven) give you a ROUGHNESS map, but URP Lit wants
/// Metallic in the R channel and SMOOTHNESS (= 1 - roughness) in the A channel of one texture.
/// This tool makes that texture for you (works with PNG and JPG files).
/// </summary>
public class MetallicSmoothnessPacker : EditorWindow
{
    private Texture2D roughnessMap;
    private Texture2D metallicMap;
    private float metallicValue;

    [MenuItem("Crystal Island/Pack Metallic-Smoothness Map")]
    private static void Open() => GetWindow<MetallicSmoothnessPacker>("Metallic/Smoothness");

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("URP Lit: Metallic = R channel, Smoothness = A channel.\nSmoothness = 1 - Roughness.", MessageType.Info);
        roughnessMap = (Texture2D)EditorGUILayout.ObjectField("Roughness map", roughnessMap, typeof(Texture2D), false);
        metallicMap = (Texture2D)EditorGUILayout.ObjectField("Metallic map (optional)", metallicMap, typeof(Texture2D), false);
        metallicValue = EditorGUILayout.Slider("Metallic (if no map)", metallicValue, 0f, 1f);

        using (new EditorGUI.DisabledScope(roughnessMap == null))
        {
            if (GUILayout.Button("Create packed texture")) Pack();
        }
    }

    private static Texture2D LoadReadableCopy(Texture2D texture)
    {
        // Load the file bytes directly, so the original import settings do not need "Read/Write".
        var copy = new Texture2D(2, 2);
        copy.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(texture)));
        return copy;
    }

    private void Pack()
    {
        Texture2D rough = LoadReadableCopy(roughnessMap);
        Texture2D metal = metallicMap != null ? LoadReadableCopy(metallicMap) : null;
        int width = rough.width, height = rough.height;

        Color[] roughPixels = rough.GetPixels();
        Color[] metalPixels = (metal != null && metal.width == width && metal.height == height) ? metal.GetPixels() : null;
        var result = new Color[roughPixels.Length];

        for (int i = 0; i < result.Length; i++)
        {
            float metallic = metalPixels != null ? metalPixels[i].r : metallicValue;
            float smoothness = 1f - roughPixels[i].r;
            result[i] = new Color(metallic, metallic, metallic, smoothness);
        }

        var output = new Texture2D(width, height, TextureFormat.RGBA32, false);
        output.SetPixels(result);
        output.Apply();

        string sourcePath = AssetDatabase.GetAssetPath(roughnessMap);
        string outputPath = Path.Combine(Path.GetDirectoryName(sourcePath),
            Path.GetFileNameWithoutExtension(sourcePath) + "_MetallicSmoothness.png").Replace('\\', '/');
        File.WriteAllBytes(outputPath, output.EncodeToPNG());
        AssetDatabase.ImportAsset(outputPath);

        // Data textures must NOT be treated as colour (sRGB) in Linear colour space.
        var importer = (TextureImporter)AssetImporter.GetAtPath(outputPath);
        importer.sRGBTexture = false;
        importer.SaveAndReimport();

        Debug.Log("Created " + outputPath);
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Texture2D>(outputPath));
    }
}
#endif
