using System;
using UnityEngine;

// Create via Assets > Create > Game > Level List. Drag Level_01..Level_50 prefabs in order.
[CreateAssetMenu(menuName = "Game/Level List")]
public class LevelList : ScriptableObject
{
    public GameObject[] levels;

    public int Count => levels == null ? 0 : levels.Length;

    public GameObject Get(int index)
    {
        if (Count == 0)
            throw new InvalidOperationException("LevelList has no level prefabs assigned.");

        int wrappedIndex = ((index % Count) + Count) % Count;
        GameObject level = levels[wrappedIndex];
        if (level == null)
            throw new InvalidOperationException("LevelList entry " + wrappedIndex + " is empty.");
        return level;
    }
}
