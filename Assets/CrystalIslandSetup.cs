#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor tool: menu "Crystal Island > Setup Character, Models, Lighting and Audio".
/// - Mixamo character: Humanoid rig, looping in-place clips, Animator with Idle/Walk/Run blend tree.
/// - Blender models: windmill (hierarchy + WindmillRotator) and the crystal mesh.
/// - Lighting: light probe group, reflection probe, post-processing overrides, SMAA,
///   panoramic skybox generated from code.
/// - Audio: small sound effects and a music loop synthesised from sine waves (no external files).
/// </summary>
public static class CrystalIslandSetup
{
    [MenuItem("Crystal Island/Setup Character, Models, Lighting and Audio")]
    public static void Run()
    {
        SetupCharacter();
        SetupModels();
        SetupLighting();
        SetupAudio();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SceneManager.GetActiveScene().path, true) };
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Crystal Island: setup finished.");
    }

    // ------------------------------------------------------------------ CHARACTER
    private static void SetupCharacter()
    {
        const string body = "Assets/X Bot.fbx";
        string[] anims = { "Assets/Idle.fbx", "Assets/Walking.fbx", "Assets/Running.fbx" };

        MakeHumanoid(body, false);
        foreach (string a in anims) MakeHumanoid(a, true);

        AnimationClip idle = Clip(anims[0]), walk = Clip(anims[1]), run = Clip(anims[2]);
        if (idle == null || walk == null || run == null) { Debug.LogError("Animation clips not found."); return; }

        string ctrlPath = AssetDatabase.GenerateUniqueAssetPath("Assets/PlayerAnimator.controller");
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendParameter = "Speed";
        tree.blendType = BlendTreeType.Simple1D;
        tree.useAutomaticThresholds = false;
        tree.AddChild(idle, 0f);
        tree.AddChild(walk, 0.5f);
        tree.AddChild(run, 1f);

        GameObject player = GameObject.Find("Player");
        if (player == null) { Debug.LogError("Player not found."); return; }
        Transform capsule = player.transform.Find("Capsule");
        if (capsule != null) Undo.DestroyObjectImmediate(capsule.gameObject);

        var bodyAsset = AssetDatabase.LoadAssetAtPath<GameObject>(body);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(bodyAsset, player.transform);
        model.name = "Model";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = ctrl;
        animator.applyRootMotion = false;

        var pc = player.GetComponent<PlayerController>();
        var so = new SerializedObject(pc);
        so.FindProperty("animator").objectReferenceValue = animator;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void MakeHumanoid(string path, bool isAnimation)
    {
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) { Debug.LogError("Missing " + path); return; }
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.SaveAndReimport();
        if (!isAnimation) return;

        ModelImporterClipAnimation[] clips = imp.defaultClipAnimations;
        foreach (ModelImporterClipAnimation c in clips)
        {
            c.loopTime = true;
            c.lockRootRotation = true;     // Root Transform Rotation: Bake Into Pose
            c.lockRootHeightY = true;      // Root Transform Position (Y): Bake Into Pose
            c.lockRootPositionXZ = true;   // Root Transform Position (XZ): Bake Into Pose
            c.keepOriginalOrientation = true;
            c.keepOriginalPositionY = true;
        }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();
    }

    private static AnimationClip Clip(string path) =>
        AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));

    // ------------------------------------------------------------------ MODELS
    private static void SetupModels()
    {
        // Windmill from Blender
        const string windmillPath = "Assets/Models/Windmill.fbx";
        var imp = AssetImporter.GetAtPath(windmillPath) as ModelImporter;
        if (imp != null)
        {
            imp.bakeAxisConversion = true;     // Blender Z-up -> Unity Y-up baked into the meshes
            imp.generateSecondaryUV = true;    // lightmap UVs for baked lighting
            imp.SaveAndReimport();
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(windmillPath);
            var windmill = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            windmill.name = "Windmill";
            windmill.transform.position = new Vector3(-10f, Ground(-10f, 8f) - 0.3f, 8f);
            Transform tower = FindDeep(windmill.transform, "Windmill_Tower");
            Transform head = FindDeep(windmill.transform, "Windmill_Head");
            Transform blades = FindDeep(windmill.transform, "Windmill_Blades");
            if (tower != null)
            {
                tower.gameObject.isStatic = true;
                tower.gameObject.AddComponent<MeshCollider>();
                var rot = tower.gameObject.AddComponent<WindmillRotator>();
                var so = new SerializedObject(rot);
                so.FindProperty("head").objectReferenceValue = head;
                so.FindProperty("blades").objectReferenceValue = blades;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Undo.RegisterCreatedObjectUndo(windmill, "Windmill");
        }

        // Crystal mesh from Blender
        Mesh crystalMesh = AssetDatabase.LoadAllAssetsAtPath("Assets/Models/Crystal.fbx").OfType<Mesh>().FirstOrDefault();
        foreach (Crystal c in Object.FindObjectsByType<Crystal>(FindObjectsSortMode.None))
        {
            if (crystalMesh != null) c.GetComponent<MeshFilter>().sharedMesh = crystalMesh;
            c.transform.localScale = Vector3.one * 1.2f;
            Vector3 p = c.transform.position;
            c.transform.position = new Vector3(p.x, Ground(p.x, p.z) + 1.3f, p.z);
        }
    }

    // ------------------------------------------------------------------ LIGHTING
    private static void SetupLighting()
    {
        // Light probes over the play area (two layers)
        var probesGo = new GameObject("LightProbes");
        var group = probesGo.AddComponent<LightProbeGroup>();
        var positions = new List<Vector3>();
        for (float x = -18f; x <= 18f; x += 6f)
            for (float z = -18f; z <= 18f; z += 6f)
            {
                float g = Ground(x, z);
                positions.Add(new Vector3(x, g + 0.5f, z));
                positions.Add(new Vector3(x, g + 4f, z));
            }
        group.probePositions = positions.ToArray();
        Undo.RegisterCreatedObjectUndo(probesGo, "Light Probes");

        // Reflection probe (baked) used by the water and metallic surfaces
        var rp = new GameObject("ReflectionProbe").AddComponent<ReflectionProbe>();
        rp.transform.position = new Vector3(0f, 5f, 0f);
        rp.mode = ReflectionProbeMode.Baked;
        rp.size = new Vector3(70f, 25f, 70f);
        Undo.RegisterCreatedObjectUndo(rp.gameObject, "Reflection Probe");

        // Post-processing overrides on the global volume
        Volume volume = Object.FindFirstObjectByType<Volume>();
        if (volume != null)
        {
            VolumeProfile profile = volume.sharedProfile;
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, "Assets/CrystalIslandVolume.asset");
                volume.sharedProfile = profile;
            }
            if (!profile.TryGet(out Tonemapping tm)) tm = profile.Add<Tonemapping>(true);
            tm.active = true; tm.mode.Override(TonemappingMode.ACES);
            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true; bloom.threshold.Override(1f); bloom.intensity.Override(0.8f);
            if (!profile.TryGet(out Vignette vig)) vig = profile.Add<Vignette>(true);
            vig.active = true; vig.intensity.Override(0.25f);
            if (!profile.TryGet(out ColorAdjustments ca)) ca = profile.Add<ColorAdjustments>(true);
            ca.active = true; ca.postExposure.Override(0.2f); ca.saturation.Override(10f);
            EditorUtility.SetDirty(profile);
        }

        // Camera: post-processing + SMAA anti-aliasing
        Camera cam = Camera.main;
        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }

        // Panoramic skybox texture generated from code (gradient + Perlin clouds)
        const string skyPath = "Assets/Sky_Panoramic.png";
        const int w = 1024, h = 512;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        var px = new Color[w * h];
        Color zenith = new Color(0.18f, 0.42f, 0.78f), horizon = new Color(0.72f, 0.86f, 0.97f), ground = new Color(0.35f, 0.42f, 0.48f);
        for (int y = 0; y < h; y++)
        {
            float v = (float)y / (h - 1);             // 0 bottom, 1 top
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / w;
                Color c;
                if (v < 0.5f) c = Color.Lerp(ground, horizon, Mathf.Pow(v * 2f, 3f));
                else
                {
                    float t = (v - 0.5f) * 2f;
                    c = Color.Lerp(horizon, zenith, Mathf.Pow(t, 0.6f));
                    float n = Mathf.PerlinNoise(u * 12f, t * 6f) * 0.6f + Mathf.PerlinNoise(u * 30f, t * 15f) * 0.4f;
                    float cloud = Mathf.SmoothStep(0.55f, 0.75f, n) * (1f - t) * 0.9f;
                    c = Color.Lerp(c, Color.white, cloud);
                }
                px[y * w + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(skyPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(skyPath);
        var skyImp = (TextureImporter)AssetImporter.GetAtPath(skyPath);
        skyImp.wrapModeU = TextureWrapMode.Repeat;
        skyImp.wrapModeV = TextureWrapMode.Clamp;
        skyImp.mipmapEnabled = false;
        skyImp.SaveAndReimport();
        var skyMat = new Material(Shader.Find("Skybox/Panoramic"));
        skyMat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(skyPath));
        AssetDatabase.CreateAsset(skyMat, "Assets/Sky_Panoramic.mat");
        RenderSettings.skybox = skyMat;
        DynamicGI.UpdateEnvironment();
    }

    // ------------------------------------------------------------------ AUDIO
    private static void SetupAudio()
    {
        AudioClip music = Wav("Assets/Music_Loop.wav", MusicLoop());
        AudioClip collect = Wav("Assets/SFX_Collect.wav", Sweep(660f, 1320f, 0.35f));
        AudioClip gate = Wav("Assets/SFX_Gate.wav", Chord(new[] { 110f, 165f, 220f }, 1.6f));
        AudioClip win = Wav("Assets/SFX_Win.wav", Arpeggio(new[] { 523f, 659f, 784f, 1047f }, 0.22f));
        AudioClip hit = Wav("Assets/SFX_Hit.wav", Thump(0.18f));

        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            var so = new SerializedObject(gm);
            so.FindProperty("gateOpenSound").objectReferenceValue = gate;
            so.FindProperty("winSound").objectReferenceValue = win;
            so.ApplyModifiedPropertiesWithoutUndo();
            var musicSource = gm.gameObject.AddComponent<AudioSource>();
            musicSource.clip = music;
            musicSource.loop = true;
            musicSource.playOnAwake = true;
            musicSource.volume = 0.3f;
        }
        foreach (Crystal c in Object.FindObjectsByType<Crystal>(FindObjectsSortMode.None))
        {
            var so = new SerializedObject(c);
            so.FindProperty("collectSound").objectReferenceValue = collect;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        foreach (PhysicsCrate crate in Object.FindObjectsByType<PhysicsCrate>(FindObjectsSortMode.None))
        {
            var so = new SerializedObject(crate);
            so.FindProperty("hitSound").objectReferenceValue = hit;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private const int Rate = 44100;

    private static float[] MusicLoop()
    {
        float[] notes = { 261.6f, 329.6f, 392f, 523.3f, 392f, 329.6f, 293.7f, 349.2f, 440f, 587.3f, 440f, 349.2f,
                          246.9f, 293.7f, 392f, 493.9f, 392f, 293.7f, 261.6f, 329.6f, 392f, 523.3f, 392f, 329.6f };
        const float noteLen = 0.33f;
        int per = (int)(noteLen * Rate);
        var s = new float[per * notes.Length];
        for (int n = 0; n < notes.Length; n++)
            for (int i = 0; i < per; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Exp(-t * 4f);
                float bass = Mathf.Sin(2f * Mathf.PI * notes[(n / 6) * 6] * 0.5f * t) * 0.15f;
                s[n * per + i] = (Mathf.Sin(2f * Mathf.PI * notes[n] * t) * 0.25f * env) + bass;
            }
        return s;
    }

    private static float[] Sweep(float f0, float f1, float len)
    {
        int count = (int)(len * Rate);
        var s = new float[count];
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float k = (float)i / count;
            phase += 2f * Mathf.PI * Mathf.Lerp(f0, f1, k) / Rate;
            s[i] = Mathf.Sin(phase) * 0.5f * (1f - k);
        }
        return s;
    }

    private static float[] Chord(float[] freqs, float len)
    {
        int count = (int)(len * Rate);
        var s = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / Rate, env = Mathf.Min(1f, t * 8f) * Mathf.Exp(-t * 1.5f);
            float v = 0f;
            foreach (float f in freqs) v += Mathf.Sin(2f * Mathf.PI * f * t);
            s[i] = v / freqs.Length * 0.6f * env;
        }
        return s;
    }

    private static float[] Arpeggio(float[] freqs, float noteLen)
    {
        int per = (int)(noteLen * Rate);
        var s = new float[per * freqs.Length + Rate / 2];
        for (int n = 0; n < freqs.Length; n++)
            for (int i = 0; i < per + Rate / 2 && n * per + i < s.Length; i++)
            {
                float t = (float)i / Rate;
                s[n * per + i] += Mathf.Sin(2f * Mathf.PI * freqs[n] * t) * 0.3f * Mathf.Exp(-t * 3f);
            }
        return s;
    }

    private static float[] Thump(float len)
    {
        int count = (int)(len * Rate);
        var s = new float[count];
        var rng = new System.Random(1);
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / Rate, env = Mathf.Exp(-t * 30f);
            s[i] = (Mathf.Sin(2f * Mathf.PI * 90f * t) * 0.7f + ((float)rng.NextDouble() * 2f - 1f) * 0.3f) * env;
        }
        return s;
    }

    private static AudioClip Wav(string path, float[] samples)
    {
        using (var fs = new FileStream(path, FileMode.Create))
        using (var bw = new BinaryWriter(fs))
        {
            int dataBytes = samples.Length * 2;
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            bw.Write(16); bw.Write((short)1); bw.Write((short)1);
            bw.Write(Rate); bw.Write(Rate * 2); bw.Write((short)2); bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);
            foreach (float f in samples) bw.Write((short)(Mathf.Clamp(f, -1f, 1f) * short.MaxValue));
        }
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    // ------------------------------------------------------------------ HELPERS
    private static float Ground(float x, float z)
    {
        Physics.SyncTransforms();
        if (Physics.Raycast(new Vector3(x, 100f, z), Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point.y;
        return 0.5f;
    }

    private static Transform FindDeep(Transform root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
}
#endif
