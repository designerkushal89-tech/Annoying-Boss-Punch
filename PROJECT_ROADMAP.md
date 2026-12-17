# Annoying Boss Punch - Project Roadmap

Android remains the delivery target. Iterate in Unity Play mode and Device Simulator first; create an APK only for an actual phone check or release build.

## Current checkpoint

- **Phase 0 Android prototype:** complete. The Nothing phone opens the game and touch punching works (user confirmed).
- **Character and ragdoll:** integrated in the launch scene. The Quaternius male superhero FBX is Humanoid, and the editor wizard generated a reusable ragdoll prefab.
- **Prototype scene:** three ragdoll enemies replace the grey-box capsules. The pre-ragdoll scene is backed up as `Prototype_Phase0Backup_20261215_020551.unity`.
- **Editor gameplay check:** Unity Device Simulator Play mode confirmed all three ragdolls respond to punches, KO reaches 3/3, and the level-complete panel appears. This check needed no Android build.
- **Updated Android build:** `Builds/AnnoyingBossPunch.apk`, rebuilt 2026-12-17 with all 50 levels and the Phase 4 UI (48,637,550 bytes, 0 errors) by `AndroidApkBuild.cs` (menu *Annoying Boss Punch > Build Android APK*). The 2026-12-15 APK is kept as `Builds/AnnoyingBossPunch_20261215_0210.apk`. The new build has not yet been installed and played on the phone.
- **Progression loop:** save/unlock, KO counting, retry/next routing, and completion flow are wired. Device Simulator confirmed Level 1 completion, Next to Level 2, and resuming the saved Level 2 after Play Mode restart.
- **Prototype level data:** five level prefabs and `PrototypeLevelList.asset` are wired into `Prototype.unity`. The editor setup script prepares distinct mechanics and colored interactables for Levels 2-5, with a one-time startup request queued for the matching Unity editor. The HUD now shows a per-level hint for those mechanics. The setup was applied on 2026-12-17 after fixing a null `ButtonTrigger.onPressed` crash that had stopped the first run at Level 3; backups are in `ProjectBackups/FirstSlice_20261217_214939`. Levels 2-5 are not yet playtested.
- **Level 6 (pop-up pipes):** added 2026-12-17 by `Level06PopUpPipesSetup.cs`. Four green pipes sit on the stage; each boss pops up on its own rhythm via `PopUpTarget` and has colliders off while hidden. Level_06 is entry 6 of `PrototypeLevelList.asset`, and the HUD hint reads "PUNCH THE BOSSES WHEN THEY POP UP". Not yet playtested.
- **Levels 7-10:** added 2026-12-17 by `Levels07To10Setup.cs`: 7 trampolines (bouncing bosses), 8 karts on an oval track (PathMover), 9 bosses frozen in breakable ice, 10 finale (three-hit armored boss, two bouncing guards, two parachute reinforcements). `PrototypeLevelList.asset` now holds 10 levels and the HUD has hints for each. Not yet playtested.
- **Levels 11-15:** added 2026-12-17 by `Levels11To15Setup.cs`: 11 door gauntlet (two button-opened doors), 12 wave rush (six bosses in total), 13 bosses riding planes, 14 bosses holding a cup or phone (two hits), 15 bosses floating in UFO beams. `PrototypeLevelList.asset` now holds 15 levels. Not yet playtested.
- **Levels 16-50:** added 2026-12-17 by `Levels16To50Setup.cs`, which composes each level from the shared `LevelKit.cs` blocks (pipes, trampolines, karts, ice, walls, crates, pods, planes, UFOs, flyers, held items, waves). Difficulty rises through more bosses, faster motion and more hits; every fifth level is a milestone mix, Level 49 is the runner track (`CameraRail` now waits for bosses ahead, and `HideSceneObjectsWhileActive` hides the backdrop), and Level 50 is a five-hit giant boss. Each new level carries its HUD hint in a `LevelHint` component. `PrototypeLevelList.asset` now holds all 50 levels. Not yet playtested by hand.
- **Automated smoke test:** `LevelSmokeTest.cs` (menu *Annoying Boss Punch > Test: Smoke Test All Levels*) plays every level in Play mode by hitting buttons, shells and bosses directly. On 2026-12-17 all 50 levels completed with no errors, no boss falling out of the world and every boss on screen. It checks logic only, not looks, aiming or difficulty; the report is written to `Logs/LevelSmokeTest.txt`.

- **Production UI and feedback (Phase 4):** added 2026-12-17. `UIManager` now builds its own Canvas at runtime (legacy uGUI Text, no TMP resources needed): safe-area HUD with level, KO counter, pause button and hint, a first-level tap prompt, a Level Complete screen (Retry / Next, Play Again after Level 50) and a Pause screen (Resume, Retry, Sound, Vibration; Android Back / Esc). `AudioManager` plays swing, hit, KO, complete and click sounds synthesized by `ProceduralSfx` (real clips can be assigned later). `HitFeedback` adds camera shake, hit sparks, a short hit-stop on KO and phone vibration. `ProductionUISetup.cs` wired them into `Prototype.unity` and disabled the IMGUI `PrototypeHUD`. Fixed on the way: a stale Level Complete screen could open on the next level, and knocked-away cups and phones were left in the scene across levels. The smoke test passes all 50 levels with screenshots of the HUD, Pause and key levels.
- **UI redesign from the mockups (2026-12-18):** the seven screens in `Design/Mockups` (splash, HUD, Level Clear, Settings, Skins, Unlock Skin, Rate Us) are rebuilt in-game. Art was cut from the mockups into `Assets/_Game/Resources/UI` by the PowerShell scripts in `Design/AssetScripts`; the six glove skins without clean art are recoloured from the blue and yellow gloves. Text uses Lilita One (OFL). New features: ten glove skins unlocked by level and applied to the 3D glove, a total-KO badge, 1-3 stars per level by punch accuracy, music and meme-sound toggles with procedural audio, and a Rate Us prompt after Levels 5, 15 and 30 that opens the Play Store page. The mockups' "Unlock with ad" buttons are left out: no ad SDK is integrated, so locked gloves unlock only by level. `UIScreenshotTour.cs` saves a screenshot of every screen to `Logs/UI_*.png`. The 3D bosses and arena still use the old models, not the mockups' cartoon office style.
- **Menus from the second mockup batch (2026-12-18):** a Main Menu opens after the splash and from Pause > Home; Level Select shows all 50 levels (done = blue with stars, current = yellow, locked = grey) and a completed-levels bar; the HUD Settings button opens a Pause popup (Resume, Restart, Home, sound and music). The HUD KO badge shows this level's progress ("KO 0/3"), "TAP TO HIT" shows at the start of every level, and levels with 2-hit bosses show a "2 HITS TO KO!" bubble. The 39 level concept images are kept in `Design/Mockups/Levels` as the target look for each level's 3D scene.
- **Office boss and arena (2026-12-18):** the old T-posed superhero is replaced in all 50 levels by a cartoon office boss (Quaternius Suit_Male, CC0, hand-mapped to a Humanoid avatar; yellow skin, white shirt, red tie) that plays Mixamo idles (Idle, Yell, Phone) at random offsets and a Stomach Hit stagger on 2-hit bosses. The shared arena gets a light-blue tiled floor, a light sky and Kenney office furniture (CC0) at the sides. Next for the mockup look: a custom boss with facial expressions (Meshy AI, an artist, or a Mixamo-rigged model), a real boxing-glove model, themed sets per level from more CC0 packs, and lighting/post-processing.

## Roadmap

| Order | Work | Acceptance checkpoint | Status |
| --- | --- | --- | --- |
| 0 | Android grey-box prototype | APK opens on the phone; tapping a boss punches it | Complete |
| 1 | Humanoid character and ragdoll | Valid Humanoid FBX, reusable ragdoll prefab, characters in the launch scene | Implemented; Editor playthrough complete; APK awaits phone playthrough |
| 2 | Stable game loop and level data | Level list, spawning, KO count, save/progress, retry and next-level flow work together | Wired; Device Simulator verified completion, next level, and saved-level resume. Retry still needs a fresh tap pass |
| 3 | First content slice | Levels 1-5 have distinct layouts/mechanics and can be completed in sequence | In progress; Level 2-5 mechanics applied 2026-12-17, awaiting Device Simulator playtest |
| 4 | Production UI and feedback | Safe-area HUD, pause/settings, retry/next screens, audio and hit feedback | Implemented 2026-12-17; procedural placeholder sounds; needs a hand feel check on the phone |
| 5 | Expand content | Reusable mechanics and level prefabs support levels 6-50 with a sensible difficulty curve | All 50 levels built 2026-12-17 and pass the automated smoke test; hand playtest and difficulty tuning still needed |
| 6 | Android release pass | Updated APK installed and checked on the target phone; safe areas and performance reviewed | APK built 2026-12-17; awaiting install and check on the Nothing phone |

## Next actions

1. Playtest Levels 2-5 in Device Simulator (setup applied 2026-12-17).
2. Playtest Level 6: bosses hide fully under the stage, punches only land while shown, and Level 5 Next reaches Level 6.
3. Playtest Levels 7-10: bounce height is reachable, karts stay on the stage, ice shatters before the boss can be hit, and Level 10 completes only after both parachute reinforcements are knocked out.
4. Playtest Levels 11-15: doors hide the bosses until their button is hit, all six wave-rush bosses count, plane pilots are reachable, held items fly off on the first hit, and UFO beams look right.
5. Playtest Levels 16-50, especially the walls, crates and pods (Levels 23, 26, 39, 43), the runner track (Level 49) and the giant boss (Level 50); tune the difficulty curve.
6. Verify Retry, Next, the Level 2 reinforcement queue, the Level 3 door button, the Level 4 moving targets, and the Level 5 armored boss.
7. Install the updated ragdoll APK on the Nothing phone when a device build/check is needed.

## Scope notes

- Keep the original capsule prototype scene backup until the ragdoll version is confirmed on device.
- Keep Android as the active build target; WebGL is out of scope.
- All 50 levels were built before the first slice was playtested (user request on 2026-12-17); fix problems found in playtesting in `LevelKit.cs` and rebuild rather than editing prefabs by hand.
