# Crystal Island

**Play in the browser: https://hamzaveseli05.github.io/cg-unity-veseli/**

| | |
|---|---|
| **Student** | Hamza Veseli |
| **Course** | Computer Graphics, Winter Semester 2026/27 |
| **Lecturer** | Asst. Amra Abazi, International Balkan University |
| **Project type** | Game (short 3D exploration / collecting game) |
| **Demo video** | DEMO-VIDEO-LINK |
| **Release (Windows build)** | https://github.com/Hamzaveseli05/cg-unity-veseli/releases/tag/v1.0 |
| **Unity version** | Unity 6.3 LTS (6000.3.28f1), URP, Forward rendering path |

## Description

Crystal Island is a small 3D exploration game. The player starts on a small island in the sea. Three glowing crystals are hidden around the island. The player walks to them (or clicks them when close) to collect them. When all 3 crystals are collected, the brick gate opens with a keyframe animation and the player can walk to the treasure chest behind it. Opening the chest wins the game. While exploring, the player can push crates, watch the windmill turn, sit by the campfire and watch a boat sail around the island on a Bézier curve. The game takes about 2–3 minutes and shows the main parts of the graphics pipeline from the course: transformations, modeling, texture mapping, shading, rendering and animation.

## Controls

| Input | Action |
|---|---|
| **W A S D** / arrow keys | Walk |
| **Left Shift** (hold) | Run |
| **Right mouse button** (hold + move) | Orbit the camera |
| **Mouse wheel** | Zoom (changes the camera Field of View) |
| **V** | Switch perspective ↔ orthographic camera |
| **Left click** | Collect a crystal / push a crate (when close) |
| **Esc** / **P** | Pause menu |
| **R** | Restart |

## How to run

- Open the folder in Unity Hub with **Unity 6.3 LTS (6000.3.28f1)**.
- Open the scene `Assets/Scenes/SampleScene.unity` and press Play, then click **Play** in the menu.
- WebGL build: menu **Crystal Island → Build WebGL (docs folder)** (writes to `docs/`, served by GitHub Pages).
- Windows build: menu **Crystal Island → Build Windows** (writes to `Builds/Windows/`, zipped and attached to release v1.0).
- The whole scene can be rebuilt from code with **Crystal Island → Build Scene Objects**, then **Setup Character, Models, Lighting and Audio**, then **Final Polish (Textures, PBR, Bake)**.

---

## Topic mapping

All features are in the scene `Assets/Scenes/SampleScene.unity`. Scripts and shaders are in `Assets/`.

### 3.1 Transformations

| Req. | Where | Explanation |
|---|---|---|
| [M] Transform hierarchy | `Windmill` → `Windmill_Tower` → `Windmill_Head` → `Windmill_Blades`, `WindmillRotator.cs` | The head swings in the tower's local space and the blades spin in the head's local space, so the blade's world matrix = tower × head × blades. Gizmos draw the local axes. |
| [M] Move / rotate / scale every frame | `Crystal`, `Crystal (1)`, `Crystal (2)`, `Crystal.cs` | Each crystal bobs (translation), spins (rotation) and pulses (scale), scaled by `Time.deltaTime`. |
| [M] Quaternions | `PlayerController.cs`, `FollowCamera.cs`, `WindmillRotator.cs`, `PathFollower.cs` | `Quaternion.LookRotation` + `Quaternion.Slerp` for smooth turning; quaternion multiplication for spinning. |
| [M] Projection switch | `Main Camera`, `FollowCamera.cs` | Key **V** switches perspective ↔ orthographic at runtime; mouse wheel changes the FOV. |
| [M] MVP explanation | Section below | — |
| [B] Vertex displacement shader | `Sea`, `StylizedWater.shader` | Two sine waves move the water vertices on the GPU. |

**Why quaternions avoid gimbal lock.** Euler angles apply three rotations one after another (X, Y, Z). When the middle rotation reaches 90°, two axes line up and one degree of freedom is lost: that is gimbal lock. Interpolating Euler angles also gives uneven, wobbly paths. A quaternion stores one rotation as an axis and an angle in four numbers, with no fixed axis order that can line up. `Quaternion.Slerp` interpolates along the shortest arc on a 4D unit sphere, so the player and camera always turn smoothly the short way.

**Model → View → Projection in this scene.** A vertex of a windmill blade starts in *object space*. The **Model matrix** (tower × head × blades transforms) moves it to *world space*. The **View matrix**, built from the camera position and rotation set by `FollowCamera`, moves the world so the camera sits at the origin looking down its forward axis (*view space*). The **Projection matrix** turns view space into *clip space*: in perspective mode distant objects get smaller (FOV, near/far planes); in orthographic mode (key **V**) size does not depend on distance. In our shaders this happens in the vertex function with `GetVertexPositionInputs()` / `TransformWorldToHClip()`. The GPU then divides by *w* and maps the result to screen pixels.

### 3.2 Modeling

| Req. | Where | Explanation |
|---|---|---|
| [M] Own Blender model | `Assets/Models/Windmill.fbx`, `Chest.fbx`, `Crystal.fbx`; source `Blender/CrystalIsland_Models.blend`, script `Blender/create_crystal_island_models.py` | Low-poly polygonal models (8-sided tapered tower, head with roof, four sails, faceted crystal). Normals point outwards, exported as FBX. The crystals in the scene use `Crystal.fbx`. |
| [M] Procedural mesh (Mesh API) | `Island`, `ProceduralIsland.cs` | Vertex grid lifted by fractal Perlin noise with a radial falloff. Sets vertices, triangles, UVs and vertex colours, then `RecalculateNormals/Tangents/Bounds`. |
| [M] Own Bézier curve | `BoatPath` + `BezierPath.cs`, `Boat` + `PathFollower.cs` | Closed loop of cubic Bézier segments evaluated with our own **De Casteljau** algorithm. The boat follows it and faces along the tangent. |

### 3.3 Texture mapping

| Req. | Where | Explanation |
|---|---|---|
| [M] UV-mapped, textured model | `Windmill_Tower` with `M_StonePBR` | The Blender model is UV-mapped; the stone texture is tiled over it. |
| [M] PBR material with several maps | `M_StonePBR` (URP Lit) | Albedo `T_Stone_Albedo`, normal map `T_Stone_Normal`, metallic/smoothness map `T_Stone_MetallicSmoothness` (R = metallic, A = smoothness). All generated by `CrystalIslandPolish.cs`. `MetallicSmoothnessPacker.cs` packs downloaded roughness maps the same way (smoothness = 1 − roughness). |
| [M] Tiling / offset + animated UVs | `M_Island` tiling 12×12; `StylizedWater.shader` | Ground textures repeat across the island; the water shader scrolls two normal maps in different directions over time. |
| [M] Procedural texture | Gate walls, `ProceduralTexture.cs` | Brick texture computed pixel by pixel: offset rows, mortar lines, per-brick brightness from Perlin noise. |
| [M] Skybox + filtering | `Sky_Panoramic` material (Lighting → Environment) | Panoramic sky texture generated from code (gradient + Perlin clouds). See the filtering note below. |
| [B] Texture blending by vertex colour | `Island` + `BlinnPhongLit.shader` | Vertex colour R (from height) blends the sand texture (beach) with the grass texture (higher ground). |

**Filtering and mipmaps.** Ground and stone textures use **trilinear** filtering, **mipmaps on** and **aniso level 8**. Mipmaps are smaller pre-filtered copies of a texture; far away the GPU samples a small copy, which removes flickering and moiré on the tiled ground. Trilinear filtering blends between two mip levels so no seams appear, and anisotropic filtering keeps the ground sharp at grazing angles. Normal maps are imported as *Normal map*; the metallic/smoothness map has **sRGB off** because it stores data, not colour.

### 3.4 Shading

| Req. | Where | Explanation |
|---|---|---|
| [M] Own shaders (2+) | `BlinnPhongLit.shader`, `StylizedWater.shader`, `CrystalGlow.shader` | Three hand-written HLSL shaders for URP. |
| [M] Own lighting model | `BlinnPhongLit.shader` (island) | Lambert diffuse `max(0, N·L)` + Blinn-Phong specular `max(0, N·H)^shininess` with `H = normalize(L + V)`, shadows and attenuation, for the sun and the point/spot lights; ambient from spherical harmonics. |
| [M] Normal mapping | Island (`T_Ground_N`), windmill (`T_Stone_Normal`), water | Tangent-space normals converted to world space with the TBN matrix. |
| [M] Transparent / emissive | Water (transparent, Fresnel), crystals (HDR emissive, additive) | Crystal colours above 1.0 make Bloom glow around them. |

### 3.5 Rendering

| Req. | Where | Explanation |
|---|---|---|
| [M] Three light types + shadows | `Sun` (directional, soft shadows), campfire point light, `DockLamp` (spot, shadows), point lights inside crystals | Shadow bias tuned to Depth 1.0, Normal 0.4: removes shadow acne without making shadows detach (Peter-panning). |
| [M] Baked / mixed lighting + probes | Lighting asset `CrystalIslandLighting`, static gate and windmill tower, `LightProbes`, `ReflectionProbe` | Mixed lights (Baked Indirect). Moving objects (player, crates, boat) get indirect light from the light probe group; the reflection probe gives reflections to the water and stone. |
| [M] Linear colour + post-processing | Player Settings → Color Space **Linear**; `Global Volume` | ACES tonemapping, Bloom, Vignette, Color Adjustments; **SMAA** anti-aliasing on the camera. |
| [M] Ray casting | `Main Camera`, `RaycastPicker.cs` | `Physics.Raycast` from the camera through the mouse position to collect crystals and push crates. |
| [M] Performance | Static batching on static scenery, frustum culling | Unity culls objects outside the camera frustum using mesh bounds; static scenery is batched. |

### 3.6 Animation & simulation

| Req. | Where | Explanation |
|---|---|---|
| [M] Keyframe animation with easing | `Gate` (`GateOpen.anim`), `TreasureChest` lid (`ChestOpen.anim`) | Animation curves with ease-in/ease-out tangents, played by Animator `Open` triggers. |
| [M] Rigged character + Animator blend | `Player/Model` (Mixamo X Bot), `PlayerAnimator.controller` | Humanoid rig. 1D blend tree on `Speed`: 0 = Idle, 0.5 = Walk, 1 = Run. `PlayerController.cs` sets `Speed`. Clips loop, root motion baked into the pose. |
| [M] Physics | `Crate_0…4` (Rigidbody + BoxCollider, `PhysicsCrate.cs`), crystal and chest triggers | Gravity and pushing; `OnCollisionEnter` plays a hit sound; `OnTriggerEnter` collects crystals and opens the chest. |
| [M] Particle system | `Campfire` (fire + smoke), chest sparkles | Additive particles with colour and size over lifetime. |

### 3.7 Interaction & application

| Req. | Where | Explanation |
|---|---|---|
| [M] Input System | All scripts use `UnityEngine.InputSystem` (`Keyboard.current`, `Mouse.current`) | UI uses `InputSystemUIInputModule`. |
| [M] Menu, instructions, restart, quit | `Canvas` panels + `GameManager.cs` | Main menu (Play / Controls / Quit), controls panel, HUD crystal counter, pause menu (Resume / Restart / Quit), win screen (Play again). |
| [M] Audio | `GameManager` (music + gate + win sounds), crystals (collect), crates (hit) | All sounds are synthesised in code from sine waves by `CrystalIslandSetup.cs` and saved as WAV files. |

---

## Team contribution

| Member | Work |
|---|---|
| Hamza Veseli | Everything: concept, Blender models, C# scripts, shaders, lighting, UI, audio, builds, documentation. |

## Credits & licenses

| Asset | Source | License |
|---|---|---|
| Player character X Bot + Idle / Walking / Running animations | Mixamo (mixamo.com) | Mixamo terms (free for use in projects) |
| Windmill, chest and crystal models | Own work (Blender) | — |
| All textures, sky and sounds | Generated by our own editor scripts | — |
| TextMesh Pro, URP, Input System | Unity Technologies | Unity Companion License |

## AI-tool disclosure

Claude (Anthropic) was used as a helper to plan the project, generate starter code for the C# scripts, HLSL shaders and the Blender script, and to draft this README. The author tested and adapted the code and can explain it.
