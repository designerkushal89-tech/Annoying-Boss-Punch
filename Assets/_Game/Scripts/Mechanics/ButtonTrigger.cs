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

    public void OnHit(RaycastHit hit, Vector3 impulse)
    {
        if (pressed) return;
        pressed = true;
        if (buttonRenderer != null) buttonRenderer.material.color = pressedColor;
        onPressed?.Invoke();
    }
}
