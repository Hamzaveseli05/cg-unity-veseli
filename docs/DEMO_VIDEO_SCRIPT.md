# Demo video script (2–3 minutes)

Record with **Win + Alt + R** (Xbox Game Bar) while playing the game in the Unity editor or the Windows build. Upload to YouTube as *Unlisted* and paste the link into README.md (replace `DEMO-VIDEO-LINK`).

| Time | Show on screen | Say |
|---|---|---|
| 0:00–0:15 | Main menu | "This is Crystal Island, my Computer Graphics project in Unity 6 with URP. You collect three crystals, the gate opens, and you find the treasure." |
| 0:15–0:25 | Click **Controls**, then **Back**, then **Play** | "The menu, controls screen, pause and win screens use the new Input System." |
| 0:25–0:50 | Walk, then hold Shift to run, orbit with right mouse | "The character is a Mixamo rig. A blend tree on Speed mixes idle, walk and run." |
| 0:50–1:05 | Look at the windmill | "The windmill is my Blender model. The head turns in the tower's space and the blades spin in the head's space: a transform hierarchy." |
| 1:05–1:20 | Walk to a crystal and collect it | "Crystals move, rotate and scale every frame. They use my CrystalGlow shader with HDR colour, so Bloom makes them glow. Collecting uses a trigger, or a raycast when I click." |
| 1:20–1:35 | Look at the water and the boat | "The water is my own shader: vertex waves, scrolling normal maps and Fresnel. The boat follows a Bézier curve evaluated with De Casteljau." |
| 1:35–1:50 | Campfire, push a crate | "Point light and particles at the campfire, Rigidbody crates with collision sounds." |
| 1:50–2:00 | Press **V**, then V again; scroll the wheel | "V switches the projection between perspective and orthographic; the wheel changes the field of view." |
| 2:00–2:20 | Collect the last two crystals, gate opens | "After three crystals the gate opens with a keyframe animation with easing." |
| 2:20–2:40 | Walk to the chest, win screen | "The chest lid opens and sparkles play. That's the win screen. The island mesh is procedural and lit with my Blinn-Phong shader." |
| 2:40–2:50 | Browser with the GitHub Pages link | "The game also runs in the browser on GitHub Pages. Thank you." |
