using UnityEngine;
using UnityEngine.EventSystems;

public class UISlider : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
{
    public enum Axis {
        X = 0,
        Y = 1
    }
    
    public RectTransform background;
    public RectTransform handle;
    public float handleRange = 100f;

    public Axis axis;
    
    float input = 0f;
    float smoothInput = 0f;
    float inputVelocity = 0f;
    public float smoothTime = 0.1f;

    public float Value => input;

    void Start()
    {
        Vector2 anchorPos = Vector2.zero;
        anchorPos[(int)axis] = smoothInput * handleRange;
        handle.anchoredPosition = anchorPos;
    }

    void Update()
    {
        smoothInput = Mathf.SmoothDamp(smoothInput, input, ref inputVelocity, smoothTime);
        Vector2 anchorPos = Vector2.zero;
        anchorPos[(int)axis] = smoothInput * handleRange;
        handle.anchoredPosition = anchorPos;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 pos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out pos);
        pos[(int)axis] = Mathf.Clamp(pos[(int)axis], -handleRange, handleRange);
        input = pos[(int)axis] / handleRange;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        input = 0f;
    }
}
