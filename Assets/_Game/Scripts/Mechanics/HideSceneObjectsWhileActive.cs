using System.Collections.Generic;
using UnityEngine;

// Level 49 runner track. Hides arena props (e.g. the backdrop wall) that would block the rail,
// and shows them again when the level is unloaded.
public class HideSceneObjectsWhileActive : MonoBehaviour
{
    public string[] objectNames = { "Arena_Backdrop" };

    readonly List<GameObject> hidden = new List<GameObject>();

    void OnEnable()
    {
        foreach (string objectName in objectNames)
        {
            GameObject target = GameObject.Find(objectName);
            if (target == null || target.transform.IsChildOf(transform)) continue;
            target.SetActive(false);
            hidden.Add(target);
        }
    }

    void OnDisable()
    {
        foreach (GameObject target in hidden)
            if (target != null) target.SetActive(true);
        hidden.Clear();
    }
}
