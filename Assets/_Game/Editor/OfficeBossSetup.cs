using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Replaces the old superhero boss with the cartoon office boss from the mockups (Design/Mockups):
//  1. imports Art/Models/OfficeBoss/Suit_Male.fbx (Quaternius, CC0) and the Mixamo clips in Anim/ as Humanoid;
//  2. recolours it like the mockups: yellow skin, white shirt, red tie, black suit;
//  3. builds Boss.controller (Idle / Yell / Phone idles, Stagger on a first hit) and the ragdoll prefab
//     Prefabs/Characters/RagdollEnemy_OfficeBoss.prefab, sized like the old boss so every level keeps its framing;
//  4. swaps the old boss for the new one in all 50 level prefabs (position, scale, hitsToKO, held items and
//     references such as PopUpTarget.enemy and WaveSpawner.waves are kept).
// Runs once when ProjectSettings/OfficeBossSetup.pending exists (or from the menu). Report: Logs/OfficeBossSetup.txt.
[InitializeOnLoad]
public static class OfficeBossSetup
{
    const string PendingFileName = "OfficeBossSetup.pending";
    const string ModelFolder = "Assets/_Game/Art/Models/OfficeBoss";
    const string ModelPath = ModelFolder + "/Suit_Male.fbx";
    const string AnimFolder = ModelFolder + "/Anim";
    const string MaterialFolder = "Assets/_Game/Art/Materials/OfficeBoss";
    const string ControllerPath = "Assets/_Game/Art/Animations/Boss.controller";
    public const string OldPrefabPath = "Assets/_Game/Prefabs/Characters/RagdollEnemy_Superhero_Male_FullBody.prefab";
    public const string NewPrefabPath = "Assets/_Game/Prefabs/Characters/RagdollEnemy_OfficeBoss.prefab";
    const string LevelFolder = "Assets/_Game/Prefabs/Levels";

    static readonly string[] LoopingClips = { "Yelling", "Talking On Phone", "Typing", "Sitting Idle", "Walking", "Dodging" };
    static readonly StringBuilder report = new StringBuilder();
    static bool continuing;   // a second pass after a reimport keeps the first pass's report
    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

    static OfficeBossSetup()
    {
        string pending = Path.Combine(ProjectRoot, "ProjectSettings", PendingFileName);
        if (!File.Exists(pending)) return;
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(pending) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(pending);
            Run();
        };
    }

    [MenuItem("Annoying Boss Punch/10. Build Office Boss And Swap It Into All Levels")]
    public static void Run()
    {
        if (!continuing) report.Clear();
        continuing = false;
        report.AppendLine("Office boss setup " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        try
        {
            if (!ConfigureImporters())
            {
                report.AppendLine("Importers changed; continuing after the reimport.");
                continuing = true;
                EditorApplication.delayCall += Run;   // avatars are ready on the next editor tick
                return;
            }
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null) throw new InvalidOperationException("Missing " + ModelPath);
            Material[] materials = BuildMaterials(model);
            AnimatorController controller = BuildController();
            GameObject prefab = BuildPrefab(model, materials, controller);
            int swapped = MigrateLevels(prefab);
            report.AppendLine("Swapped " + swapped + " boss instances in the level prefabs.");
            report.AppendLine("RESULT: OK");
        }
        catch (Exception exception)
        {
            report.AppendLine("RESULT: FAILED " + exception);
            Debug.LogException(exception);
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText(Path.Combine(ProjectRoot, "Logs", "OfficeBossSetup.txt"), report.ToString());
        Debug.Log("[OfficeBoss] " + report.ToString().Replace("\n", " | "));
    }

    // ---------- import ----------
    static bool ConfigureImporters()
    {
        bool allReady = true;
        foreach (string path in new[] { ModelPath }.Concat(AnimPaths()))
        {
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("Not a model: " + path);
            bool changed = false;
            if (path == ModelPath)
            {
                changed = ConfigureBossAvatar(importer);
            }
            else if (importer.animationType != ModelImporterAnimationType.Human || importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                changed = true;
            }
            if (path != ModelPath)
            {
                bool loop = LoopingClips.Any(name => Path.GetFileNameWithoutExtension(path) == name);
                ModelImporterClipAnimation[] clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
                foreach (ModelImporterClipAnimation clip in clips)
                {
                    if (clip.loopTime == loop && clip.lockRootRotation && clip.lockRootPositionXZ && clip.lockRootHeightY && clip.keepOriginalPositionY) continue;
                    clip.loopTime = loop;
                    clip.loopPose = loop;
                    clip.lockRootRotation = true;           // stay in place: the level moves the boss, not the clip
                    clip.lockRootPositionXZ = true;
                    clip.lockRootHeightY = true;
                    clip.keepOriginalPositionY = true;
                    changed = true;
                }
                if (changed) importer.clipAnimations = clips;
                if (importer.materialImportMode != ModelImporterMaterialImportMode.None) { importer.materialImportMode = ModelImporterMaterialImportMode.None; changed = true; }
            }
            if (changed)
            {
                importer.SaveAndReimport();
                report.AppendLine("Reimported " + path);
                allReady = false;
            }
        }
        return allReady;
    }

    // The Quaternius rig is IK-style: the legs hang off the "Body" bone (renamed "Pelv" in our copy of the FBX, since a
    // mesh is also called "Body"), not "Hips", and the feet sit under a separate
    // control bone, so Unity cannot auto-map it. Map it by hand: Pelv = Hips, Hips/Abdomen/Torso = spine,
    // and LowerLeg.X_end (the ankle) = foot. BuildPrefab re-parents the foot meshes' bones onto those ankles.
    static readonly string[,] BossBones =
    {
        { "Hips", "Pelv" }, { "Spine", "Hips" }, { "Chest", "Abdomen" }, { "UpperChest", "Torso" }, { "Neck", "Neck" }, { "Head", "Head" },
        { "LeftShoulder", "Shoulder.L" }, { "LeftUpperArm", "UpperArm.L" }, { "LeftLowerArm", "LowerArm.L" }, { "LeftHand", "Fist.L" },
        { "RightShoulder", "Shoulder.R" }, { "RightUpperArm", "UpperArm.R" }, { "RightLowerArm", "LowerArm.R" }, { "RightHand", "Fist.R" },
        { "LeftUpperLeg", "UpperLeg.L" }, { "LeftLowerLeg", "LowerLeg.L" }, { "LeftFoot", "LowerLeg.L_end" },
        { "RightUpperLeg", "UpperLeg.R" }, { "RightLowerLeg", "LowerLeg.R" }, { "RightFoot", "LowerLeg.R_end" },
    };

    static bool ConfigureBossAvatar(ModelImporter importer)
    {
        bool mapped = importer.animationType == ModelImporterAnimationType.Human
                      && importer.avatarSetup == ModelImporterAvatarSetup.CreateFromThisModel
                      && importer.humanDescription.human != null
                      && importer.humanDescription.human.Any(b => b.humanName == "Hips" && b.boneName == "Pelv");
        bool changed = false;
        if (!mapped)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null) throw new InvalidOperationException("Cannot load " + ModelPath);
            var skeleton = new List<SkeletonBone>();
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                skeleton.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale });
            var human = new List<HumanBone>();
            for (int i = 0; i < BossBones.GetLength(0); i++)
            {
                if (!skeleton.Any(s => s.name == BossBones[i, 1])) throw new InvalidOperationException("Bone " + BossBones[i, 1] + " not found in " + ModelPath);
                HumanBone bone = new HumanBone { humanName = BossBones[i, 0], boneName = BossBones[i, 1] };
                bone.limit.useDefaultValues = true;
                human.Add(bone);
            }
            HumanDescription description = importer.humanDescription;
            description.human = human.ToArray();
            description.skeleton = skeleton.ToArray();
            description.upperArmTwist = 0.5f;
            description.lowerArmTwist = 0.5f;
            description.upperLegTwist = 0.5f;
            description.lowerLegTwist = 0.5f;
            description.armStretch = 0.05f;
            description.legStretch = 0.05f;
            description.feetSpacing = 0f;
            description.hasTranslationDoF = false;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.humanDescription = description;
            changed = true;
        }
        ModelImporterClipAnimation[] clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
        bool clipChanged = false;
        foreach (ModelImporterClipAnimation clip in clips)
        {
            bool loop = clip.name.EndsWith("Idle") || clip.name.EndsWith("Walk");
            if (clip.loopTime == loop && clip.lockRootPositionXZ) continue;
            clip.loopTime = loop;
            clip.loopPose = loop;
            clip.lockRootRotation = true;
            clip.lockRootPositionXZ = true;
            clip.lockRootHeightY = true;
            clip.keepOriginalPositionY = true;
            clipChanged = true;
        }
        if (clipChanged && clips.Length > 0) { importer.clipAnimations = clips; changed = true; }
        return changed;
    }

    static IEnumerable<string> AnimPaths() =>
        Directory.GetFiles(Path.Combine(ProjectRoot, AnimFolder), "*.fbx").Select(p => AnimFolder + "/" + Path.GetFileName(p)).OrderBy(p => p);

    static AnimationClip Clip(string fbxPath, string preferredName = null)
    {
        AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
        if (clips.Length == 0) return null;
        if (preferredName != null)
        {
            AnimationClip exact = clips.FirstOrDefault(c => c.name.Equals(preferredName, StringComparison.OrdinalIgnoreCase)
                                                         || c.name.EndsWith("|" + preferredName, StringComparison.OrdinalIgnoreCase));
            if (exact != null) return exact;
        }
        return clips[0];
    }

    // ---------- look ----------
    static Material[] BuildMaterials(GameObject model)
    {
        EnsureFolder(MaterialFolder);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        var made = new Dictionary<string, Material>();
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            foreach (Material source in renderer.sharedMaterials)
            {
                if (source == null || made.ContainsKey(source.name)) continue;
                string path = MaterialFolder + "/Boss_" + source.name + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(lit);
                    AssetDatabase.CreateAsset(material, path);
                }
                Color original = source.HasProperty("_Color") ? source.color : Color.grey;
                Color color = Recolor(source.name, original);
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", 0.35f);
                material.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(material);
                made[source.name] = material;
                report.AppendLine("Material " + source.name + " " + ColorUtility.ToHtmlStringRGB(original) + " -> " + ColorUtility.ToHtmlStringRGB(color));
            }
        return made.Values.ToArray();
    }

    // Mockup palette: yellow skin, white shirt, red tie, black suit and shoes.
    static Color Recolor(string name, Color original)
    {
        string n = name.ToLowerInvariant();
        if (n.Contains("skin")) return new Color(1f, 0.8f, 0.16f);
        if (n.Contains("tie") || n == "details") return new Color(0.9f, 0.1f, 0.12f);
        if (n.Contains("shirt") || n.Contains("white")) return new Color(0.97f, 0.97f, 0.97f);
        if (n.Contains("eye") && original.grayscale > 0.5f) return Color.white;
        if (n.Contains("eye")) return new Color(0.06f, 0.06f, 0.08f);
        if (n.Contains("hair") || n.Contains("brow")) return new Color(0.55f, 0.55f, 0.58f);
        if (n.Contains("suit") || n.Contains("black") || n.Contains("pant") || n.Contains("shoe")) return new Color(0.1f, 0.1f, 0.12f);
        return original;
    }

    static void ApplyMaterials(GameObject instance, Material[] materials)
    {
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            Material[] current = renderer.sharedMaterials;
            for (int i = 0; i < current.Length; i++)
            {
                if (current[i] == null) continue;
                Material match = materials.FirstOrDefault(m => m.name == "Boss_" + current[i].name);
                if (match != null) current[i] = match;
            }
            renderer.sharedMaterials = current;
        }
    }

    // ---------- animation ----------
    static AnimatorController BuildController()
    {
        EnsureFolder(Path.GetDirectoryName(ControllerPath).Replace('\\', '/'));
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Stagger", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;

        AnimationClip idle = Clip(ModelPath, "Idle");
        AnimatorState idleState = AddState(machine, "Idle", idle, new Vector3(300f, 0f));
        machine.defaultState = idleState;
        AddState(machine, "Yell", Clip(AnimFolder + "/Yelling.fbx"), new Vector3(300f, 80f));
        AddState(machine, "Phone", Clip(AnimFolder + "/Talking On Phone.fbx"), new Vector3(300f, 160f));

        AnimationClip hit = Clip(AnimFolder + "/Stomach Hit.fbx") ?? Clip(ModelPath, "RecieveHit");
        AnimatorState stagger = AddState(machine, "Stagger", hit, new Vector3(600f, 0f));
        if (stagger != null)
        {
            AnimatorStateTransition toStagger = machine.AddAnyStateTransition(stagger);
            toStagger.AddCondition(AnimatorConditionMode.If, 0f, "Stagger");
            toStagger.duration = 0.05f;
            toStagger.canTransitionToSelf = false;
            AnimatorStateTransition back = stagger.AddTransition(idleState);
            back.hasExitTime = true;
            back.exitTime = 0.9f;
            back.duration = 0.15f;
        }
        report.AppendLine("Controller states: " + string.Join(", ", machine.states.Select(s => s.state.name + "=" + (s.state.motion != null ? s.state.motion.name : "none"))));
        return controller;
    }

    static AnimatorState AddState(AnimatorStateMachine machine, string name, AnimationClip clip, Vector3 position)
    {
        if (clip == null)
        {
            report.AppendLine("No clip for state " + name);
            return null;
        }
        AnimatorState state = machine.AddState(name, position);
        state.motion = clip;
        return state;
    }

    // ---------- prefab ----------
    static GameObject BuildPrefab(GameObject model, Material[] materials, AnimatorController controller)
    {
        if (!HumanoidRagdollWizard.TryBuildRagdollForAutomation(model, out GameObject body, out string error))
            throw new InvalidOperationException(error);
        PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        // Feet are skinned to IK bones that hang off the armature, not the legs: hang them on the ankles so
        // they follow both the humanoid animation and the ragdoll.
        foreach (string side in new[] { "L", "R" })
        {
            Transform foot = FindDeep(body.transform, "Foot." + side);
            Transform ankle = FindDeep(body.transform, "LowerLeg." + side + "_end");
            if (foot != null && ankle != null) foot.SetParent(ankle, true);
            else report.AppendLine("Could not re-parent Foot." + side);
        }
        ApplyMaterials(body, materials);

        // Wrapper root: RagdollEnemy lives here so levels can scale the root like the old boss.
        RagdollEnemy built = body.GetComponent<RagdollEnemy>();
        Animator animator = built.animator;
        Rigidbody pelvis = built.pelvis;
        UnityEngine.Object.DestroyImmediate(built);
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        GameObject root = new GameObject("RagdollEnemy_OfficeBoss");
        root.layer = LayerMask.NameToLayer("Enemy");
        body.transform.SetParent(root.transform, false);
        body.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // the Quaternius model faces away from the camera
        body.name = "OfficeBoss";

        // Match the old boss: same height and same feet position at scale 1.
        GameObject old = AssetDatabase.LoadAssetAtPath<GameObject>(OldPrefabPath);
        GameObject oldInstance = (GameObject)PrefabUtility.InstantiatePrefab(old);
        oldInstance.transform.localScale = Vector3.one;
        Bounds oldBounds = RenderBounds(oldInstance);
        UnityEngine.Object.DestroyImmediate(oldInstance);
        Bounds newBounds = RenderBounds(root);
        float scale = oldBounds.size.y / Mathf.Max(0.01f, newBounds.size.y);
        body.transform.localScale = Vector3.one * scale;
        newBounds = RenderBounds(root);
        body.transform.localPosition = new Vector3(0f, oldBounds.min.y - newBounds.min.y, 0f);
        report.AppendLine("Old boss height " + oldBounds.size.y.ToString("0.00") + ", new model scaled x" + scale.ToString("0.000"));

        RagdollEnemy enemy = root.AddComponent<RagdollEnemy>();
        enemy.animator = animator;
        enemy.pelvis = pelvis;
        enemy.hitsToKO = 1;
        BossIdleVariety variety = root.AddComponent<BossIdleVariety>();
        variety.animator = animator;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, NewPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        report.AppendLine("Saved " + NewPrefabPath);
        return prefab;
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        return null;
    }

    static Bounds RenderBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }

    // ---------- fixes after the first migration (2026-12-18) ----------
    // Turns the boss model to face the camera and puts cups/phones in the new fists. Safe to run again.
    public static void ApplyFixes(StringBuilder log)
    {
        GameObject contents = PrefabUtility.LoadPrefabContents(NewPrefabPath);
        try
        {
            Transform body = contents.transform.Find("OfficeBoss");
            if (body != null && Quaternion.Angle(body.localRotation, Quaternion.Euler(0f, 180f, 0f)) > 1f)
            {
                body.localRotation = Quaternion.Euler(0f, 180f, 0f);
                PrefabUtility.SaveAsPrefabAsset(contents, NewPrefabPath);
                log.AppendLine("Boss model turned to face the camera");
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }

        foreach (string file in Directory.GetFiles(Path.Combine(ProjectRoot, LevelFolder), "Level_*.prefab").OrderBy(f => f))
        {
            string path = LevelFolder + "/" + Path.GetFileName(file);
            GameObject level = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int moved = 0;
                foreach (RagdollEnemy enemy in level.GetComponentsInChildren<RagdollEnemy>(true))
                {
                    if (enemy.heldItem == null) continue;
                    Transform item = enemy.heldItem.transform;
                    if (item.parent == null || !item.parent.name.StartsWith("Fist") || item.localPosition.sqrMagnitude < 1e-6f) continue;
                    item.localPosition = Vector3.zero;
                    moved++;
                }
                if (moved > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(level, path);
                    log.AppendLine(Path.GetFileNameWithoutExtension(path) + ": " + moved + " held items set in the fist");
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(level); }
        }
    }

    // ---------- level migration ----------
    public static StringBuilder Report => report;

    static int MigrateLevels(GameObject newPrefab) =>
        MigrateLevels(AssetDatabase.LoadAssetAtPath<GameObject>(OldPrefabPath), newPrefab);

    // Swaps every instance of oldPrefab in the 50 level prefabs for newPrefab (see class comment).
    public static int MigrateLevels(GameObject oldPrefab, GameObject newPrefab)
    {
        RagdollEnemy oldAssetEnemy = oldPrefab.GetComponent<RagdollEnemy>();
        RagdollEnemy newAssetEnemy = newPrefab.GetComponent<RagdollEnemy>();
        int total = 0;
        foreach (string file in Directory.GetFiles(Path.Combine(ProjectRoot, LevelFolder), "Level_*.prefab").OrderBy(f => f))
        {
            string path = LevelFolder + "/" + Path.GetFileName(file);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var map = new Dictionary<UnityEngine.Object, UnityEngine.Object> { { oldAssetEnemy, newAssetEnemy }, { oldPrefab, newPrefab } };
                var olds = contents.GetComponentsInChildren<RagdollEnemy>(true)
                    .Where(e => PrefabUtility.GetCorrespondingObjectFromSource(e.gameObject) == oldPrefab).ToList();
                foreach (RagdollEnemy oldEnemy in olds)
                {
                    RagdollEnemy newEnemy = Swap(oldEnemy, newPrefab, map);
                    map[oldEnemy] = newEnemy;
                    map[oldEnemy.gameObject] = newEnemy.gameObject;
                    map[oldEnemy.transform] = newEnemy.transform;
                }
                RemapReferences(contents, map);
                foreach (RagdollEnemy oldEnemy in olds) UnityEngine.Object.DestroyImmediate(oldEnemy.gameObject);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                total += olds.Count;
                report.AppendLine(Path.GetFileNameWithoutExtension(path) + ": " + olds.Count + " bosses");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }
        return total;
    }

    static RagdollEnemy Swap(RagdollEnemy oldEnemy, GameObject newPrefab, Dictionary<UnityEngine.Object, UnityEngine.Object> map)
    {
        Transform oldRoot = oldEnemy.transform;
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(newPrefab, oldRoot.parent);
        instance.name = oldRoot.name;
        instance.transform.SetSiblingIndex(oldRoot.GetSiblingIndex());
        instance.transform.localPosition = oldRoot.localPosition;
        instance.transform.localRotation = oldRoot.localRotation;
        instance.transform.localScale = oldRoot.localScale;
        instance.SetActive(oldRoot.gameObject.activeSelf);
        RagdollEnemy newEnemy = instance.GetComponent<RagdollEnemy>();
        newEnemy.hitsToKO = oldEnemy.hitsToKO;
        newEnemy.invulnerableTime = oldEnemy.invulnerableTime;

        // Objects the level added under the old boss (cups, phones, hats) move to the same bone of the new one.
        Animator oldAnimator = oldEnemy.animator, newAnimator = newEnemy.animator;
        foreach (Transform child in oldRoot.GetComponentsInChildren<Transform>(true).ToArray())
        {
            if (child == oldRoot || !PrefabUtility.IsAddedGameObjectOverride(child.gameObject)) continue;
            if (child.parent != null && PrefabUtility.IsAddedGameObjectOverride(child.parent.gameObject)) continue;   // moved with its parent
            Transform target = MatchingBone(child.parent, oldAnimator, newAnimator) ?? instance.transform;
            Vector3 localPosition = child.localPosition;
            Quaternion localRotation = child.localRotation;
            Vector3 worldScale = child.lossyScale;
            child.SetParent(target, false);
            child.localPosition = localPosition;
            child.localRotation = localRotation;
            Vector3 parentScale = target.lossyScale;
            child.localScale = new Vector3(worldScale.x / parentScale.x, worldScale.y / parentScale.y, worldScale.z / parentScale.z);
            report.AppendLine("  moved " + child.name + " to " + target.name);
        }
        if (oldEnemy.heldItem != null) newEnemy.heldItem = oldEnemy.heldItem;

        foreach (HumanBodyBones bone in Enum.GetValues(typeof(HumanBodyBones)))
        {
            if (bone == HumanBodyBones.LastBone) continue;
            Transform a = oldAnimator != null ? oldAnimator.GetBoneTransform(bone) : null;
            Transform b = newAnimator != null ? newAnimator.GetBoneTransform(bone) : null;
            if (a == null || b == null) continue;
            map[a] = b;
            Rigidbody ra = a.GetComponent<Rigidbody>(), rb = b.GetComponent<Rigidbody>();
            if (ra != null && rb != null) map[ra] = rb;
        }
        return newEnemy;
    }

    static Transform MatchingBone(Transform oldParent, Animator oldAnimator, Animator newAnimator)
    {
        if (oldParent == null || oldAnimator == null || newAnimator == null) return null;
        foreach (HumanBodyBones bone in Enum.GetValues(typeof(HumanBodyBones)))
        {
            if (bone == HumanBodyBones.LastBone) continue;
            if (oldAnimator.GetBoneTransform(bone) == oldParent) return newAnimator.GetBoneTransform(bone);
        }
        return null;
    }

    // Points every serialized reference to an old boss (or its bones) at the new one.
    static void RemapReferences(GameObject contents, Dictionary<UnityEngine.Object, UnityEngine.Object> map)
    {
        foreach (MonoBehaviour behaviour in contents.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour == null) continue;
            // Components on the old bosses are deleted anyway; remapping them would only corrupt them.
            if (behaviour.GetComponentsInParent<RagdollEnemy>(true).Any(e => map.ContainsKey(e))) continue;
            SerializedObject so = new SerializedObject(behaviour);
            SerializedProperty property = so.GetIterator();
            bool changed = false;
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue == null) continue;
                if (property.propertyPath.StartsWith("m_")) continue;   // Unity's own links (m_GameObject, m_Script...) must never move
                if (map.TryGetValue(property.objectReferenceValue, out UnityEngine.Object replacement))
                {
                    property.objectReferenceValue = replacement;
                    changed = true;
                }
            }
            if (changed) so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
