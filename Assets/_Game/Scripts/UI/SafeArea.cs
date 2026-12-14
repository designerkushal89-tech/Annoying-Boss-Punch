using UnityEngine;

// Put on a full-screen RectTransform under the Canvas; all UI goes inside it.
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    Rect last;

    void Update()
    {
        Rect area = Screen.safeArea;
        if (area == last) return;
        last = area;
        RectTransform rt = (RectTransform)transform;
        Vector2 min = area.position, max = area.position + area.size;
        min.x /= Screen.width; min.y /= Screen.height;
        max.x /= Screen.width; max.y /= Screen.height;
        rt.anchorMin = min;
        rt.anchorMax = max;
    }
}
