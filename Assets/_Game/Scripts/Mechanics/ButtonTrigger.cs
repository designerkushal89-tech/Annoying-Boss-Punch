using UnityEngine;
using UnityEngine.Events;

// Levels 23, 44 (wall button) and 43 (ball lid). Layer: Interactable.
// onPressed -> drag DoorHinge.Open here in the Inspector.
public class ButtonTrigger : MonoBehaviour, IHittable
{
    public Renderer buttonRenderer;           // optional
    public Color pressedColor = Color.green;
    public UnityEvent onPressed = new UnityEvent();

    bool pressed;

    static readonly Color IdleColor = new Color(1f, 0.12f, 0.12f);

    // The button must be easy to see and easy to hit on a phone: bright red, and a larger hit area than the mesh.
    void Awake()
    {
        if (buttonRenderer == null) buttonRenderer = GetComponent<Renderer>();
        if (buttonRenderer != null) buttonRenderer.material.color = IdleColor;
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null) box.size = new Vector3(box.size.x * 1.6f, box.size.y * 1.6f, box.size.z * 1.5f);
    }

    public void OnHit(RaycastHit hit, Vector3 impulse)
    {
        if (pressed) return;
        pressed = true;
        if (buttonRenderer != null) buttonRenderer.material.color = pressedColor;
        onPressed?.Invoke();
    }
}
