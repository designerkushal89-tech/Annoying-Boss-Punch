using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PrototypeLevelLoopSetup
{
    const string ScenePath = "Assets/_Game/Scenes/Prototype.unity";
    const string CharacterPath = "Assets/_Game/Prefabs/Characters/RagdollEnemy_Superhero_Male_FullBody.prefab";
    const string LevelFolder = "Assets/_Game/Prefabs/Levels";
    const string LevelListPath = "Assets/_Game/Levels/PrototypeLevelList.asset";

    [MenuItem("Annoying Boss Punch/4. Wire Prototype Level Loop")]
    static void WireLevelLoop()
    {
        GameObject character = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
        if (character == null || character.GetComponent<RagdollEnemy>() == null)
        {
            EditorUtility.DisplayDialog("Level setup stopped", "The generated RagdollEnemy prefab is missing.", "OK");
            return;
        }

        Scene previousActive = EditorSceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.GetSceneByPath(ScenePath);
        bool openedByTool = !scene.IsValid() || !scene.isLoaded;
        if (openedByTool) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            var sourceEnemies = new List<RagdollEnemy>();
            foreach (GameObject root in scene.GetRootGameObjects())
                sourceEnemies.AddRange(root.GetComponentsInChildren<RagdollEnemy>(true));
            if (sourceEnemies.Count == 0)
                throw new InvalidOperationException("No ragdoll enemies were found in Prototype.unity.");

            GameObject managers = FindRootOrChild(scene, "_Managers");
            if (managers == null) throw new InvalidOperationException("The _Managers object is missing from Prototype.unity.");

            string backupPath = "Assets/_Game/Scenes/Prototype_LevelLoopBackup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity";
            if (!EditorSceneManager.SaveScene(scene, backupPath, true))
                throw new InvalidOperationException("Could not save the pre-loop scene backup.");

            EnsureFolder("Assets/_Game/Levels");
            EnsureFolder(LevelFolder);
            GameObject[] levelPrefabs = BuildLevelPrefabs(scene, character, sourceEnemies);

            LevelList levelList = AssetDatabase.LoadAssetAtPath<LevelList>(LevelListPath);
            if (levelList == null)
            {
                levelList = ScriptableObject.CreateInstance<LevelList>();
                AssetDatabase.CreateAsset(levelList, LevelListPath);
            }
            levelList.levels = levelPrefabs;
            EditorUtility.SetDirty(levelList);
            AssetDatabase.SaveAssets();

            foreach (RagdollEnemy source in sourceEnemies)
                if (source != null) UnityEngine.Object.DestroyImmediate(source.gameObject);

            Transform levelRoot = managers.transform.Find("LevelRoot");
            if (levelRoot == null)
            {
                GameObject rootObject = new GameObject("LevelRoot");
                SceneManager.MoveGameObjectToScene(rootObject, scene);
                rootObject.transform.SetParent(managers.transform, false);
                levelRoot = rootObject.transform;
            }

            LevelManager manager = managers.GetComponent<LevelManager>();
            if (manager == null) manager = Undo.AddComponent<LevelManager>(managers);
            SerializedObject serializedManager = new SerializedObject(manager);
            serializedManager.FindProperty("levels").objectReferenceValue = levelList;
            serializedManager.FindProperty("levelRoot").objectReferenceValue = levelRoot;
            serializedManager.FindProperty("ui").objectReferenceValue = null;
            serializedManager.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Prototype loop wired: " + levelPrefabs.Length + " levels, KO tracking, retry, and next level. Backup: " + backupPath);
            EditorUtility.DisplayDialog("Prototype loop ready", "Created " + levelPrefabs.Length + " playable level prefabs and wired LevelManager. Scene backup: " + backupPath, "OK");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("Level setup failed", exception.Message, "OK");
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

    static GameObject[] BuildLevelPrefabs(Scene scene, GameObject character, List<RagdollEnemy> sourceEnemies)
    {
        Vector3 center = Vector3.zero;
        for (int i = 0; i < sourceEnemies.Count; i++) center += sourceEnemies[i].transform.position;
        center /= sourceEnemies.Count;
        float scale = sourceEnemies[0].transform.lossyScale.x;
        Quaternion rotation = sourceEnemies[0].transform.rotation;
        int[] counts = { 3, 4, 5, 4, 6 };
        var result = new GameObject[counts.Length];

        for (int level = 0; level < counts.Length; level++)
        {
            GameObject root = new GameObject("Level_" + (level + 1).ToString("00"));
            SceneManager.MoveGameObjectToScene(root, scene);
            int count = counts[level];
            for (int i = 0; i < count; i++)
            {
                GameObject enemy = PrefabUtility.InstantiatePrefab(character, scene) as GameObject;
                if (enemy == null) throw new InvalidOperationException("Could not instantiate the character prefab.");
                enemy.name = "Boss_" + (i + 1);
                enemy.transform.SetParent(root.transform, false);
                enemy.transform.localScale = Vector3.one * scale;
                enemy.transform.localRotation = rotation;
                enemy.transform.localPosition = FormationPosition(level, i, count, center);
            }

            string path = LevelFolder + "/Level_" + (level + 1).ToString("00") + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            if (saved == null) throw new InvalidOperationException("Could not save level prefab " + path);
            result[level] = saved;
        }
        return result;
    }

    static Vector3 FormationPosition(int level, int index, int count, Vector3 center)
    {
        if (level == 0 && index < count) return center + Vector3.right * ((index - (count - 1) * 0.5f) * 1.15f);
        if (level == 2)
        {
            int row = index / 3;
            int column = index % 3;
            int rowCount = row == 0 ? 3 : count - 3;
            return center + new Vector3((column - (rowCount - 1) * 0.5f) * 1.1f, 0f, row * 1.25f);
        }

        int columns = level == 1 ? 4 : 3;
        int currentRow = index / columns;
        int inRow = index % columns;
        int itemsInRow = Mathf.Min(columns, count - currentRow * columns);
        float spacing = level == 3 ? 1.5f : 1.1f;
        return center + new Vector3((inRow - (itemsInRow - 1) * 0.5f) * spacing, 0f, currentRow * (level == 3 ? 1.5f : 1.25f));
    }

    static GameObject FindRootOrChild(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root;
            Transform found = root.transform.Find(name);
            if (found != null) return found.gameObject;
        }
        return null;
    }

    static void EnsureFolder(string path)
    {
        string[] pieces = path.Split('/');
        string current = pieces[0];
        for (int i = 1; i < pieces.Length; i++)
        {
            string next = current + "/" + pieces[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, pieces[i]);
            current = next;
        }
    }
}
