#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIJoystick : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
{
    public RectTransform background;
    public RectTransform handle;
    public float handleRange = 100f;

    public Vector2 input = Vector2.zero;
    Vector2 center = Vector2.zero;

    public float smoothTime = 0.1f;
    Vector2 smoothInput = Vector2.zero;
    Vector2 inputVelocity = Vector2.zero;

    public Slider multiplierSlider;
    public Vector2 Direction => input;

    void Start()
    {
        center = background.position;
    }

    void Update()
    {
        smoothInput = Vector2.SmoothDamp(smoothInput, input, ref inputVelocity, smoothTime);
        handle.anchoredPosition = smoothInput * handleRange;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }
    
    public void OnDrag(PointerEventData eventData)
    {
        Vector2 pos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out pos);
        pos = Vector2.ClampMagnitude(pos, handleRange);
        input = pos / handleRange;
        if (multiplierSlider != null) { 
            input *= multiplierSlider.value;
        }

    }

    public void OnPointerUp(PointerEventData eventData)
    {
        input = Vector2.zero;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (background == null) return;
        Handles.color = Color.red;
        // Handles.DrawWireDisc(background.position, Vector3.forward, handleRange);
    }
#endif

}
