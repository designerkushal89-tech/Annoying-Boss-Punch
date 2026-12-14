using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Turns an imported humanoid model into a punchable, full-body ragdoll prefab.
/// Select the FBX asset in Project, configure its Humanoid rig, then create the prefab.
/// </summary>
public static class HumanoidRagdollWizard
{
    private const string PrefabFolder = "Assets/_Game/Prefabs/Characters";
    private const string PrefabPath = PrefabFolder + "/RagdollEnemy_Superhero_Male_FullBody.prefab";
    private const string PrototypeScenePath = "Assets/_Game/Scenes/Prototype.unity";

    [MenuItem("Annoying Boss Punch/1. Configure Selected FBX as Humanoid")]
    private static void ConfigureSelectedFbx()
    {
        string path = AssetDatabase.GetAssetPath(Selection.activeObject);
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null || !path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
        {
            EditorUtility.DisplayDialog("Select an FBX", "Select a character FBX in the Project window first.", "OK");
            return;
        }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.SaveAndReimport();
        Debug.Log("Configured Humanoid rig for " + path + ". Check the model's Rig tab and confirm the Avatar is valid.");
    }

    [MenuItem("Annoying Boss Punch/2. Create Ragdoll Prefab From Selected Model")]
    private static void CreatePrefab()
    {
        string modelPath = AssetDatabase.GetAssetPath(Selection.activeObject);
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (modelAsset == null)
        {
            EditorUtility.DisplayDialog("Select a character model", "Select the imported humanoid model asset in the Project window.", "OK");
            return;
        }

        string error;
        if (!TryBuildRagdollForAutomation(modelAsset, out GameObject instance, out error))
        {
            EditorUtility.DisplayDialog("Ragdoll setup stopped", error, "OK");
            return;
        }

        EnsureFolder(PrefabFolder);
        string safeName = MakeSafeName(modelAsset.name);
        string prefabPath = PrefabFolder + "/RagdollEnemy_" + safeName + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        UnityEngine.Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("Created ragdoll enemy prefab: " + prefabPath + ". Review the colliders and joints before using it in a level.");
    }

    [MenuItem("Annoying Boss Punch/3. Install Ragdoll Into Prototype Scene")]
    private static void InstallIntoPrototypeScene()
    {
        string message;
        bool installed = InstallPrefabIntoPrototypeScene(out message);
        if (!installed) EditorUtility.DisplayDialog("Ragdoll scene setup", message, "OK");
    }

    internal static bool InstallPrefabIntoPrototypeScene(out string message)
    {
        message = null;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null || prefab.GetComponent<RagdollEnemy>() == null)
        {
            message = "The generated RagdollEnemy prefab is missing. Run the character ragdoll setup first.";
            return false;
        }
        if (!File.Exists(PrototypeScenePath))
        {
            message = "The Prototype scene was not found at " + PrototypeScenePath;
            return false;
        }

        Scene previousActive = EditorSceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.GetSceneByPath(PrototypeScenePath);
        bool openedByTool = !scene.IsValid() || !scene.isLoaded;
        if (openedByTool) scene = EditorSceneManager.OpenScene(PrototypeScenePath, OpenSceneMode.Additive);

        try
        {
            var placeholders = new List<PrototypeBossTarget>();
            foreach (GameObject root in scene.GetRootGameObjects())
                placeholders.AddRange(root.GetComponentsInChildren<PrototypeBossTarget>(true));

            if (placeholders.Count == 0)
            {
                message = "No Phase 0 capsule targets were found; the scene was left as it is.";
                return false;
            }

            string backupPath = "Assets/_Game/Scenes/Prototype_Phase0Backup_" +
                                DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity";
            if (!EditorSceneManager.SaveScene(scene, backupPath, true))
                throw new InvalidOperationException("Could not save a backup of the current Prototype scene.");

            foreach (PrototypeBossTarget placeholder in placeholders)
            {
                if (placeholder == null) continue;
                Vector3 oldPosition = placeholder.transform.position;
                Quaternion oldRotation = placeholder.transform.rotation;
                string oldName = placeholder.gameObject.name;

                GameObject replacement = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                if (replacement == null)
                    throw new InvalidOperationException("Unity could not create a RagdollEnemy instance in the Prototype scene.");
                Undo.RegisterCreatedObjectUndo(replacement, "Install ragdoll enemy");
                replacement.name = oldName;
                replacement.transform.SetPositionAndRotation(oldPosition, oldRotation);
                replacement.transform.localScale = Vector3.one;

                Bounds bounds;
                if (TryGetRenderBounds(replacement, out bounds) && bounds.size.y > 0.01f)
                {
                    float scale = 2.2f / bounds.size.y;
                    replacement.transform.localScale = Vector3.one * scale;
                    if (TryGetRenderBounds(replacement, out bounds))
                        replacement.transform.position += Vector3.up * (0.27f - bounds.min.y);
                }

                UnityEngine.Object.DestroyImmediate(placeholder.gameObject);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            message = "Installed " + placeholders.Count + " ragdoll enemies. Scene backup: " + backupPath;
            Debug.Log(message);
            return true;
        }
        catch (Exception exception)
        {
            message = "Scene installation failed: " + exception.Message;
            Debug.LogException(exception);
            return false;
        }
        finally
        {
            if (openedByTool)
            {
                EditorSceneManager.CloseScene(scene, true);
                if (previousActive.IsValid() && previousActive.isLoaded)
                    EditorSceneManager.SetActiveScene(previousActive);
            }
        }
    }

    private static bool TryGetRenderBounds(GameObject instance, out Bounds bounds)
    {
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            bounds = default;
            return false;
        }
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    internal static bool TryBuildRagdollForAutomation(GameObject modelAsset, out GameObject instance, out string error)
    {
        instance = null;
        error = null;
        Animator sourceAnimator = modelAsset.GetComponentInChildren<Animator>(true);
        if (sourceAnimator == null || sourceAnimator.avatar == null || !sourceAnimator.avatar.isValid || !sourceAnimator.avatar.isHuman)
        {
            error = "This model has no valid Humanoid Avatar. Run Configure Selected FBX as Humanoid, then verify the Rig tab in the Inspector.";
            return false;
        }
        if (modelAsset.GetComponentInChildren<RagdollEnemy>(true) != null)
        {
            error = "This model already contains a RagdollEnemy component. Select the original FBX model instead of an existing ragdoll prefab.";
            return false;
        }

        instance = PrefabUtility.InstantiatePrefab(modelAsset) as GameObject;
        if (instance == null)
        {
            error = "Unity could not instantiate the selected model asset.";
            return false;
        }

        Animator animator = instance.GetComponentInChildren<Animator>(true);
        if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
        {
            UnityEngine.Object.DestroyImmediate(instance);
            instance = null;
            error = "The instantiated model did not retain its valid Humanoid Avatar.";
            return false;
        }

        animator.Rebind();
        animator.Update(0f);

        var bodyByBone = new Dictionary<HumanBodyBones, Rigidbody>();
        AddSegment(animator, bodyByBone, HumanBodyBones.Hips, HumanBodyBones.Spine, 0.16f, 4.0f);
        AddSegment(animator, bodyByBone, HumanBodyBones.Spine, HumanBodyBones.Chest, 0.16f, 3.0f);
        AddSegment(animator, bodyByBone, HumanBodyBones.Chest, HumanBodyBones.Neck, 0.13f, 2.0f);
        AddSegment(animator, bodyByBone, HumanBodyBones.Neck, HumanBodyBones.Head, 0.12f, 1.5f);
        AddSegment(animator, bodyByBone, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, 0.075f, 1.0f);
        AddSegment(animator, bodyByBone, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 0.06f, 0.7f);
        AddSegment(animator, bodyByBone, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, 0.075f, 1.0f);
        AddSegment(animator, bodyByBone, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 0.06f, 0.7f);
        AddSegment(animator, bodyByBone, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 0.11f, 2.0f);
        AddSegment(animator, bodyByBone, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 0.085f, 1.3f);
        AddSegment(animator, bodyByBone, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, 0.11f, 2.0f);
        AddSegment(animator, bodyByBone, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 0.085f, 1.3f);

        if (!bodyByBone.ContainsKey(HumanBodyBones.Hips) || !bodyByBone.ContainsKey(HumanBodyBones.Head))
        {
            UnityEngine.Object.DestroyImmediate(instance);
            instance = null;
            error = "The Avatar is valid but does not expose both Hips and Head bones. Check its Avatar mapping in the Rig tab.";
            return false;
        }

        ConnectChain(animator, bodyByBone, HumanBodyBones.Hips, HumanBodyBones.Spine,
            HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head);
        ConnectChain(animator, bodyByBone, HumanBodyBones.Chest,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
        ConnectChain(animator, bodyByBone, HumanBodyBones.Chest,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
        ConnectChain(animator, bodyByBone, HumanBodyBones.Hips,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
        ConnectChain(animator, bodyByBone, HumanBodyBones.Hips,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);

        RagdollEnemy enemy = instance.GetComponent<RagdollEnemy>();
        if (enemy == null) enemy = instance.AddComponent<RagdollEnemy>();
        enemy.animator = animator;
        enemy.pelvis = bodyByBone[HumanBodyBones.Hips];
        enemy.hitsToKO = 1;

        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0)
            foreach (Transform child in instance.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = enemyLayer;
        else
            Debug.LogWarning("No Enemy layer is defined. PunchController's hit mask must include this character's layer.");

        return true;
    }

    private static void AddSegment(Animator animator, Dictionary<HumanBodyBones, Rigidbody> bodyByBone,
        HumanBodyBones startBone, HumanBodyBones endBone, float radius, float mass)
    {
        Transform start = GetBone(animator, startBone);
        Transform end = GetBone(animator, endBone);
        if (start == null || end == null) return;

        Rigidbody body = GetOrAddBody(start, mass);
        bodyByBone[startBone] = body;
        Rigidbody endBody = GetOrAddBody(end, mass * 0.75f);
        bodyByBone[endBone] = endBody;

        Vector3 endLocal = start.InverseTransformPoint(end.position);
        if (endLocal.sqrMagnitude > 0.0001f)
        {
            GameObject colliderObject = new GameObject("RagdollCollider_" + startBone);
            colliderObject.transform.SetParent(start, false);
            colliderObject.transform.localPosition = endLocal * 0.5f;
            colliderObject.transform.localRotation = Quaternion.FromToRotation(Vector3.up, endLocal.normalized);
            CapsuleCollider capsule = colliderObject.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.radius = radius;
            capsule.height = Mathf.Max(endLocal.magnitude, radius * 2f);
        }

        if (endBone == HumanBodyBones.Head || endBone == HumanBodyBones.LeftHand || endBone == HumanBodyBones.RightHand ||
            endBone == HumanBodyBones.LeftFoot || endBone == HumanBodyBones.RightFoot)
        {
            AddSphereCollider(end, radius * (endBone == HumanBodyBones.Head ? 1.15f : 1.0f));
        }
    }

    private static void AddSphereCollider(Transform bone, float radius)
    {
        GameObject colliderObject = new GameObject("RagdollSphere_" + bone.name);
        colliderObject.transform.SetParent(bone, false);
        SphereCollider sphere = colliderObject.AddComponent<SphereCollider>();
        sphere.radius = radius;
    }

    private static Rigidbody GetOrAddBody(Transform bone, float mass)
    {
        Rigidbody body = bone.GetComponent<Rigidbody>();
        if (body == null) body = bone.gameObject.AddComponent<Rigidbody>();
        body.mass = mass;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        body.isKinematic = true;
        return body;
    }

    private static void ConnectChain(Animator animator, Dictionary<HumanBodyBones, Rigidbody> bodyByBone,
        params HumanBodyBones[] chain)
    {
        Rigidbody previous = null;
        foreach (HumanBodyBones boneId in chain)
        {
            if (!bodyByBone.TryGetValue(boneId, out Rigidbody body)) continue;
            if (previous != null && body != previous && body.GetComponent<CharacterJoint>() == null)
            {
                CharacterJoint joint = body.gameObject.AddComponent<CharacterJoint>();
                joint.connectedBody = previous;
                joint.autoConfigureConnectedAnchor = false;
                joint.anchor = Vector3.zero;
                joint.connectedAnchor = previous.transform.InverseTransformPoint(body.transform.position);
                joint.axis = Vector3.right;
                joint.swingAxis = Vector3.forward;
                joint.enableProjection = true;
                joint.projectionDistance = 0.08f;
                joint.projectionAngle = 45f;
                joint.lowTwistLimit = Limit(-25f);
                joint.highTwistLimit = Limit(25f);
                joint.swing1Limit = Limit(35f);
                joint.swing2Limit = Limit(35f);
            }
            previous = body;
        }
    }

    private static SoftJointLimit Limit(float value)
    {
        return new SoftJointLimit { limit = value };
    }

    private static Transform GetBone(Animator animator, HumanBodyBones bone)
    {
        return animator.GetBoneTransform(bone);
    }

    private static string MakeSafeName(string value)
    {
        foreach (char invalid in Path.GetInvalidFileNameChars()) value = value.Replace(invalid, '_');
        return value.Replace(' ', '_');
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}

/// <summary>
/// On editor load, imports and prepares the project's selected starter character once.
/// This keeps the model setup hands-free while avoiding any scene changes.
/// </summary>
[InitializeOnLoad]
internal static class HumanoidCharacterAutoSetup
{
    private const string ModelPath = "Assets/_Game/Art/Models/Base Characters/Unity/Superhero_Male_FullBody.fbx";
    private const string PrefabPath = "Assets/_Game/Prefabs/Characters/RagdollEnemy_Superhero_Male_FullBody.prefab";
    private static bool running;

    static HumanoidCharacterAutoSetup()
    {
        EditorApplication.delayCall += Run;
    }

    private static void Run()
    {
        if (running || EditorApplication.isPlayingOrWillChangePlaymode) return;

        running = true;
        try
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            {
                string installMessage;
                HumanoidRagdollWizard.InstallPrefabIntoPrototypeScene(out installMessage);
                return;
            }

            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceSynchronousImport);
            ModelImporter importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning("Character auto-setup is waiting for the Quaternius FBX at " + ModelPath);
                return;
            }

            if (importer.animationType != ModelImporterAnimationType.Human ||
                importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
                EditorApplication.delayCall += Run;
                return;
            }

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null)
            {
                Debug.LogError("Unity could not load the character FBX after import: " + ModelPath);
                return;
            }

            string error;
            if (!HumanoidRagdollWizard.TryBuildRagdollForAutomation(model, out GameObject instance, out error))
            {
                Debug.LogError("Character auto-setup stopped: " + error);
                return;
            }

            EnsurePrefabFolder();
            PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
            AssetDatabase.SaveAssets();
            Debug.Log("Character auto-setup complete. Ragdoll prefab created at " + PrefabPath + ". Review it before placing it in levels.");
            string sceneMessage;
            HumanoidRagdollWizard.InstallPrefabIntoPrototypeScene(out sceneMessage);
        }
        finally
        {
            running = false;
        }
    }

    private static void EnsurePrefabFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Game/Prefabs"))
            AssetDatabase.CreateFolder("Assets/_Game", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/_Game/Prefabs/Characters"))
            AssetDatabase.CreateFolder("Assets/_Game/Prefabs", "Characters");
    }
}
