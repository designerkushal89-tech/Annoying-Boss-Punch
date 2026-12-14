# ANNOYING BOSS PUNCH — FULL STARTER PACKAGE

This package combines the supplied Claude scripts, the agreed project folder structure,
and a Unity Editor menu tool that generates a Phase 0 grey-box test scene.

## What is included
- The 18 supplied C# scripts, copied into organized folders.
- PrototypeBossTarget.cs: temporary single-Rigidbody target for testing.
- PrototypeHUD.cs: temporary on-screen LEVEL/KO/TAP text (no TMP setup needed).
- Editor/AnnoyingBossPunchSetup.cs: creates a basic test scene and materials.
- Empty folders for models, textures, animations, prefabs, audio, VFX, settings and scenes.

## IMPORTANT: Safe import (do not replace the entire Assets folder)
1. Make a backup of your blank Unity project.
2. Extract this ZIP.
3. Copy the package's `Assets/_Game` folder into your Unity project's `Assets` folder.
   Merge folders if prompted. Do NOT delete the project's existing `Assets` folder.
4. Open Unity and wait for compilation to finish.
5. In Unity menu, choose:
   `Annoying Boss Punch > Build Phase 0 Prototype Scene`
6. The tool creates and saves:
   `Assets/_Game/Scenes/Prototype.unity`
7. Open Prototype.unity and press Play. Aim the camera at the yellow capsule and click it.
   This tests the temporary arm animation, hit raycast and single-body physics push.

## What this prototype does NOT contain
- No Mixamo FBX character, humanoid Avatar or full-body ragdoll yet.
- No finished art, production UI, VFX, sounds, level prefabs or 50 finished levels.
- No Android APK/AAB build setup.
- No automatic setup of all 18 systems in the scene. The Editor tool only creates the
  grey-box Phase 0 test scene and wires the existing PunchController to a temporary target.

## Notes about supplied scripts
The original 18 scripts are preserved as supplied. They still need project-level integration
and testing. In particular, verify references and arrays before enabling mechanics:
- LevelManager needs a LevelList, LevelRoot and UIManager.
- LevelList needs at least one level prefab before LevelManager runs.
- WaveSpawner needs non-null waves and spawnPoints.
- PathMover needs at least one waypoint.
- PopUpTarget needs an assigned RagdollEnemy.
- RagdollEnemy needs a configured humanoid ragdoll hierarchy and pelvis Rigidbody.
- UIManager needs its TMP references and button/panel wiring.
- CameraRail expects a MainCamera.

## Project target
Android only, landscape. The source planning docs originally also mention WebGL; the current
project decision is Android-only.

## Troubleshooting
- If compilation fails, fix the FIRST Console error first; later errors may be cascading.
- If the menu item is missing, check that Editor/AnnoyingBossPunchSetup.cs is inside an
  `Editor` folder and wait for compilation.
- If the scene tool cannot find a free User Layer, create a User Layer named `Enemy` manually.
- If a URP shader is unavailable, the tool falls back to Standard when available.
