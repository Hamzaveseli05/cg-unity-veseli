#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor tool: menu "Crystal Island > Build Scene Objects".
/// Builds the parts of the scene that would otherwise take many clicks:
/// gate + walls, treasure chest, keyframe clips with ease-in/out curves and their Animator
/// controllers, campfire (point light + fire particles), dock lamp (spot light), crates,
/// boat on a Bezier path, and the whole UI (menu, controls, HUD, pause, win) wired to the GameManager.
/// The generated clips can be opened and edited in the Animation window.
/// </summary>
public static class CrystalIslandSceneBuilder
{
    private const string Folder = "Assets";

    [MenuItem("Crystal Island/Build Scene Objects")]
    public static void BuildAll()
    {
        BuildWorld();
        BuildUI();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Crystal Island: scene objects built.");
    }

    // ------------------------------------------------------------------ WORLD
    private static void BuildWorld()
    {
        Material wood = LitMaterial("M_Wood", new Color(0.45f, 0.28f, 0.15f));
        Material brick = LitMaterial("M_Bricks", Color.white);
        Material stone = LitMaterial("M_StoneGrey", new Color(0.5f, 0.5f, 0.52f));
        Material sail = LitMaterial("M_Sail", new Color(0.9f, 0.88f, 0.8f));

        // ---------- GATE + ENCLOSURE ----------
        float cx = 0f, cz = 4f;
        var gate = new GameObject("Gate");
        Undo.RegisterCreatedObjectUndo(gate, "Gate");
        gate.transform.position = new Vector3(cx, Ground(cx, cz), cz);

        Wall(gate.transform, "GatePillar_L", new Vector3(-1.5f, 0f, 0f), new Vector3(1f, 4f, 1f), brick, true);
        Wall(gate.transform, "GatePillar_R", new Vector3(1.5f, 0f, 0f), new Vector3(1f, 4f, 1f), brick, true);
        Wall(gate.transform, "Wall_FrontL", new Vector3(-2.5f, 0f, 0f), new Vector3(1.2f, 3f, 0.6f), brick, true);
        Wall(gate.transform, "Wall_FrontR", new Vector3(2.5f, 0f, 0f), new Vector3(1.2f, 3f, 0.6f), brick, true);
        Wall(gate.transform, "Wall_SideL", new Vector3(-3f, 0f, 3f), new Vector3(0.6f, 3f, 6.6f), brick, true);
        Wall(gate.transform, "Wall_SideR", new Vector3(3f, 0f, 3f), new Vector3(0.6f, 3f, 6.6f), brick, true);
        Wall(gate.transform, "Wall_Back", new Vector3(0f, 0f, 6f), new Vector3(6.6f, 3f, 0.6f), brick, true);

        Transform pivotL = Pivot(gate.transform, "DoorPivot_L", new Vector3(-1f, 0f, 0f));
        Transform pivotR = Pivot(gate.transform, "DoorPivot_R", new Vector3(1f, 0f, 0f));
        Box(pivotL, "Door_L", new Vector3(0.5f, 1.25f, 0f), new Vector3(1f, 2.5f, 0.2f), wood, false);
        Box(pivotR, "Door_R", new Vector3(-0.5f, 1.25f, 0f), new Vector3(1f, 2.5f, 0.2f), wood, false);

        AnimationClip gateClip = new AnimationClip { name = "GateOpen" };
        SetEuler(gateClip, "DoorPivot_L", 'y', AnimationCurve.EaseInOut(0f, 0f, 2f, -100f));
        SetEuler(gateClip, "DoorPivot_R", 'y', AnimationCurve.EaseInOut(0f, 0f, 2f, 100f));
        AddController(gate, gateClip, "Gate");

        // ---------- TREASURE CHEST ----------
        var chest = new GameObject("TreasureChest");
        Undo.RegisterCreatedObjectUndo(chest, "Chest");
        chest.transform.position = new Vector3(cx, Ground(cx, cz + 4f), cz + 4f);
        Box(chest.transform, "Chest_Base", new Vector3(0f, 0.35f, 0f), new Vector3(1.2f, 0.7f, 0.8f), wood, false);
        Transform lidPivot = Pivot(chest.transform, "LidPivot", new Vector3(0f, 0.7f, 0.4f));
        Box(lidPivot, "Chest_Lid", new Vector3(0f, 0.15f, -0.4f), new Vector3(1.25f, 0.3f, 0.85f), wood, false);

        AnimationClip chestClip = new AnimationClip { name = "ChestOpen" };
        SetEuler(chestClip, "LidPivot", 'x', AnimationCurve.EaseInOut(0f, 0f, 1f, -110f));
        Animator chestAnimator = AddController(chest, chestClip, "Chest");

        var trigger = chest.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1f, 0f);
        trigger.size = new Vector3(3f, 2f, 3f);
        ParticleSystem sparkles = Particles(chest.transform, "Sparkles", new Vector3(0f, 0.8f, 0f),
            new Color(1f, 0.85f, 0.3f), 1.2f, 2f, 0.15f, 0f, false, 40);
        var tc = chest.AddComponent<TreasureChest>();
        var tcSo = new SerializedObject(tc);
        tcSo.FindProperty("chestAnimator").objectReferenceValue = chestAnimator;
        tcSo.FindProperty("sparkles").objectReferenceValue = sparkles;
        tcSo.ApplyModifiedPropertiesWithoutUndo();

        // ---------- CAMPFIRE (point light + particles) ----------
        var fire = new GameObject("Campfire");
        Undo.RegisterCreatedObjectUndo(fire, "Campfire");
        fire.transform.position = new Vector3(-6f, Ground(-6f, -4f), -4f);
        for (int i = 0; i < 4; i++)
        {
            Transform log = Box(fire.transform, "Log_" + i, new Vector3(0f, 0.12f, 0f), new Vector3(0.2f, 0.2f, 1.2f), wood, true);
            log.localRotation = Quaternion.Euler(0f, i * 45f, 0f);
        }
        var fireLight = new GameObject("CampfireLight").AddComponent<Light>();
        fireLight.transform.SetParent(fire.transform, false);
        fireLight.transform.localPosition = new Vector3(0f, 1f, 0f);
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1f, 0.55f, 0.2f);
        fireLight.range = 8f;
        fireLight.intensity = 3f;
        Particles(fire.transform, "Fire", new Vector3(0f, 0.2f, 0f), new Color(1f, 0.6f, 0.15f), 0.8f, 1.5f, 0.5f, 10f, true, 0);
        Particles(fire.transform, "Smoke", new Vector3(0f, 1f, 0f), new Color(0.4f, 0.4f, 0.4f, 0.5f), 3f, 0.8f, 1f, 15f, true, 0);

        // ---------- DOCK LAMP (spot light with shadows) ----------
        var lamp = new GameObject("DockLamp");
        Undo.RegisterCreatedObjectUndo(lamp, "Lamp");
        lamp.transform.position = new Vector3(8f, Ground(8f, -6f), -6f);
        Box(lamp.transform, "Pole", new Vector3(0f, 2f, 0f), new Vector3(0.15f, 4f, 0.15f), stone, true);
        var spot = new GameObject("SpotLight").AddComponent<Light>();
        spot.transform.SetParent(lamp.transform, false);
        spot.transform.localPosition = new Vector3(0f, 4.2f, 0f);
        spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        spot.type = LightType.Spot;
        spot.spotAngle = 60f;
        spot.range = 12f;
        spot.intensity = 6f;
        spot.color = new Color(1f, 0.95f, 0.8f);
        spot.shadows = LightShadows.Soft;
        spot.lightmapBakeType = LightmapBakeType.Mixed;

        // ---------- CRATES (physics) ----------
        for (int i = 0; i < 5; i++)
        {
            float x = 6f + (i % 3) * 1.1f, z = -2f + (i / 3) * 1.1f;
            Transform crate = Box(null, "Crate_" + i, Vector3.zero, Vector3.one * 0.8f, wood, false);
            crate.position = new Vector3(x, Ground(x, z) + 0.6f + (i / 3) * 0.9f, z);
            var rb = crate.gameObject.AddComponent<Rigidbody>();
            rb.mass = 5f;
            crate.gameObject.AddComponent<PhysicsCrate>();
            Undo.RegisterCreatedObjectUndo(crate.gameObject, "Crate");
        }

        // ---------- BOAT ON A BEZIER PATH ----------
        var pathGo = new GameObject("BoatPath");
        Undo.RegisterCreatedObjectUndo(pathGo, "BoatPath");
        var path = pathGo.AddComponent<BezierPath>();
        const float r = 33f, k = 0.5523f; // k: handle length that makes 4 cubic curves look like a circle
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f, b = (i + 1) * Mathf.PI * 0.5f;
            Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
            Vector3 q = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * r;
            Vector3 tp = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
            Vector3 tq = new Vector3(-Mathf.Sin(b), 0f, Mathf.Cos(b));
            Point(pathGo.transform, "P" + (i * 3), p);
            Point(pathGo.transform, "P" + (i * 3 + 1), p + tp * k * r);
            Point(pathGo.transform, "P" + (i * 3 + 2), q - tq * k * r);
        }
        var boat = new GameObject("Boat");
        Undo.RegisterCreatedObjectUndo(boat, "Boat");
        Box(boat.transform, "Hull", new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 0.5f, 3.5f), wood, false);
        Box(boat.transform, "Mast", new Vector3(0f, 1.6f, 0.2f), new Vector3(0.12f, 2.6f, 0.12f), wood, false);
        Box(boat.transform, "Sail", new Vector3(0f, 1.8f, -0.3f), new Vector3(0.05f, 1.8f, 1.2f), sail, false);
        var follower = boat.AddComponent<PathFollower>();
        var fSo = new SerializedObject(follower);
        fSo.FindProperty("path").objectReferenceValue = path;
        fSo.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ UI
    private static void BuildUI()
    {
        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm == null)
        {
            gm = new GameObject("GameManager").AddComponent<GameManager>();
            Undo.RegisterCreatedObjectUndo(gm.gameObject, "GameManager");
        }
        AudioSource sfx = gm.GetComponent<AudioSource>();
        if (sfx == null) sfx = gm.gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(es, "EventSystem");
        }

        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Canvas");
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasGo.transform;

        GameObject menu = Panel(root, "MenuPanel", new Color(0f, 0f, 0f, 0.55f));
        Label(menu.transform, "Title", "Crystal Island", 110, new Vector2(0f, 270f), new Vector2(1400f, 160f));
        Label(menu.transform, "Subtitle", "Collect the 3 glowing crystals, open the gate and find the treasure!", 36,
            new Vector2(0f, 150f), new Vector2(1500f, 80f));
        Button play = MakeButton(menu.transform, "PlayButton", "Play", new Vector2(0f, 0f));
        Button controlsButton = MakeButton(menu.transform, "ControlsButton", "Controls", new Vector2(0f, -115f));
        Button quit = MakeButton(menu.transform, "QuitButton", "Quit", new Vector2(0f, -230f));

        GameObject controls = Panel(root, "ControlsPanel", new Color(0f, 0f, 0f, 0.9f));
        Label(controls.transform, "ControlsText",
            "<b>CONTROLS</b>\n\nW A S D / Arrows - Walk\nLeft Shift - Run\nRight mouse (hold) - Turn camera\n" +
            "Mouse wheel - Zoom (FOV)\nLeft click - Collect crystal / push crate\nV - Top-down map view\n" +
            "Esc or P - Pause\nR - Restart", 40, new Vector2(0f, 60f), new Vector2(1200f, 700f));
        Button back = MakeButton(controls.transform, "BackButton", "Back", new Vector2(0f, -400f));

        GameObject hud = Panel(root, "HUDPanel", new Color(0f, 0f, 0f, 0f));
        hud.GetComponent<Image>().raycastTarget = false;
        TextMeshProUGUI counter = Label(hud.transform, "CrystalCounter", "Crystals: 0 / 3", 46, Vector2.zero, new Vector2(700f, 90f));
        counter.alignment = TextAlignmentOptions.Left;
        RectTransform crt = counter.rectTransform;
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0f, 1f);
        crt.anchoredPosition = new Vector2(40f, -30f);
        TextMeshProUGUI message = Label(hud.transform, "Message", "", 56, new Vector2(0f, 300f), new Vector2(1700f, 130f));

        GameObject pause = Panel(root, "PausePanel", new Color(0f, 0f, 0f, 0.7f));
        Label(pause.transform, "PauseTitle", "Paused", 90, new Vector2(0f, 230f), new Vector2(1000f, 150f));
        Button resume = MakeButton(pause.transform, "ResumeButton", "Resume", new Vector2(0f, 60f));
        Button restart = MakeButton(pause.transform, "RestartButton", "Restart", new Vector2(0f, -55f));
        Button pauseQuit = MakeButton(pause.transform, "QuitButton", "Quit", new Vector2(0f, -170f));

        GameObject win = Panel(root, "WinPanel", new Color(0f, 0f, 0f, 0.7f));
        Label(win.transform, "WinTitle", "You found the treasure!", 90, new Vector2(0f, 150f), new Vector2(1500f, 150f));
        Button again = MakeButton(win.transform, "PlayAgainButton", "Play again", new Vector2(0f, -60f));

        UnityEventTools.AddPersistentListener(play.onClick, new UnityAction(gm.StartGame));
        UnityEventTools.AddPersistentListener(controlsButton.onClick, new UnityAction(gm.ToggleControls));
        UnityEventTools.AddPersistentListener(back.onClick, new UnityAction(gm.ToggleControls));
        UnityEventTools.AddPersistentListener(quit.onClick, new UnityAction(gm.Quit));
        UnityEventTools.AddPersistentListener(resume.onClick, new UnityAction(gm.Resume));
        UnityEventTools.AddPersistentListener(restart.onClick, new UnityAction(gm.Restart));
        UnityEventTools.AddPersistentListener(pauseQuit.onClick, new UnityAction(gm.Quit));
        UnityEventTools.AddPersistentListener(again.onClick, new UnityAction(gm.Restart));

        var so = new SerializedObject(gm);
        so.FindProperty("menuPanel").objectReferenceValue = menu;
        so.FindProperty("controlsPanel").objectReferenceValue = controls;
        so.FindProperty("hudPanel").objectReferenceValue = hud;
        so.FindProperty("pausePanel").objectReferenceValue = pause;
        so.FindProperty("winPanel").objectReferenceValue = win;
        so.FindProperty("crystalCounterText").objectReferenceValue = counter;
        so.FindProperty("messageText").objectReferenceValue = message;
        so.FindProperty("sfxSource").objectReferenceValue = sfx;
        GameObject gate = GameObject.Find("Gate");
        if (gate != null) so.FindProperty("gateAnimator").objectReferenceValue = gate.GetComponent<Animator>();
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ HELPERS
    private static float Ground(float x, float z)
    {
        Physics.SyncTransforms();
        if (Physics.Raycast(new Vector3(x, 100f, z), Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point.y;
        return 0.5f;
    }

    private static Material LitMaterial(string name, Color color)
    {
        string path = Folder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static Transform Box(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool isStatic)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.isStatic = isStatic;
        return go.transform;
    }

    private static void Wall(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool proceduralBricks)
    {
        // Walls go 1 unit into the ground so they never float on uneven terrain.
        Transform t = Box(parent, name, localPos + new Vector3(0f, scale.y * 0.5f - 1f, 0f), scale, mat, true);
        if (proceduralBricks) t.gameObject.AddComponent<ProceduralTexture>();
    }

    private static Transform Pivot(Transform parent, string name, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    private static void Point(Transform parent, string name, Vector3 worldPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
    }

    private static void SetEuler(AnimationClip clip, string path, char axis, AnimationCurve curve)
    {
        foreach (char a in new[] { 'x', 'y', 'z' })
        {
            AnimationCurve c = a == axis ? curve : AnimationCurve.Constant(0f, curve.keys[curve.length - 1].time, 0f);
            var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw." + a);
            AnimationUtility.SetEditorCurve(clip, binding, c);
        }
    }

    private static Animator AddController(GameObject owner, AnimationClip clip, string name)
    {
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        string clipPath = AssetDatabase.GenerateUniqueAssetPath(Folder + "/" + clip.name + ".anim");
        AssetDatabase.CreateAsset(clip, clipPath);

        string ctrlPath = AssetDatabase.GenerateUniqueAssetPath(Folder + "/" + name + ".controller");
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Open", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState closed = sm.AddState("Closed");
        AnimatorState open = sm.AddState("Open");
        open.motion = clip;
        sm.defaultState = closed;
        AnimatorStateTransition tr = closed.AddTransition(open);
        tr.hasExitTime = false;
        tr.duration = 0f;
        tr.AddCondition(AnimatorConditionMode.If, 0f, "Open");

        var animator = owner.AddComponent<Animator>();
        animator.runtimeAnimatorController = ctrl;
        return animator;
    }

    private static ParticleSystem Particles(Transform parent, string name, Vector3 localPos, Color color,
        float lifetime, float speed, float size, float coneAngle, bool loop, int burst)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = loop;
        main.playOnAwake = loop;
        main.startLifetime = lifetime;
        main.startSpeed = speed;
        main.startSize = size;
        main.startColor = color;
        main.duration = loop ? 5f : 1f;

        var emission = ps.emission;
        if (burst > 0)
        {
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });
        }
        else emission.rateOverTime = 25f;

        var shape = ps.shape;
        shape.shapeType = burst > 0 ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone;
        shape.angle = coneAngle;
        shape.radius = burst > 0 ? 0.5f : 0.3f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = gradient;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = ParticleMaterial();
        return ps;
    }

    private static Material ParticleMaterial()
    {
        string path = Folder + "/M_Particle.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        mat.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
        mat.SetFloat("_Surface", 1f);                 // transparent
        mat.SetFloat("_Blend", 2f);                   // additive
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static GameObject Panel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.sizeDelta = box;
        return t;
    }

    private static Button MakeButton(Transform parent, string name, string text, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(440f, 95f);
        go.GetComponent<Image>().color = new Color(0.18f, 0.49f, 0.55f, 1f);
        Label(go.transform, "Label", text, 42, Vector2.zero, new Vector2(440f, 95f));
        return go.GetComponent<Button>();
    }
}
#endif
