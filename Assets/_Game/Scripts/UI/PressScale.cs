using UnityEngine;
using UnityEngine.EventSystems;

// Squash on press for a little tactile feedback.
public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public void OnPointerDown(PointerEventData eventData) => transform.localScale = Vector3.one * 0.93f;
    public void OnPointerUp(PointerEventData eventData) => transform.localScale = Vector3.one;
    public void OnPointerExit(PointerEventData eventData) => transform.localScale = Vector3.one;
}
