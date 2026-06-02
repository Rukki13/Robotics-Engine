using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ProjectedOrbitCamera : MonoBehaviour, IPointerDownHandler, IDragHandler, IScrollHandler
{
    public Camera targetCamera;
    public Transform target;

    [Header("Orbit Settings")]
    public float orbitSpeed = 0.2f;
    public float zoomSpeed = 5f;
    public float panSpeed = 0.5f;

    [Header("Zoom Limits")]
    public float minDistance = 2f;
    public float maxDistance = 20f;

    private Vector3 lastMousePos;
    private float distance;

    private void Start()
    {
        distance = Vector3.Distance(targetCamera.transform.position, target.position);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        lastMousePos = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 delta = eventData.position - (Vector2)lastMousePos;
        lastMousePos = eventData.position;

        Debug.Log(delta);
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            Orbit(delta);
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            Pan(delta);
        }
    }

    public void OnScroll(PointerEventData eventData)
    {
        Zoom(eventData.scrollDelta.y);
    }

    private void Orbit(Vector2 delta)
    {
        float yaw = -delta.x * orbitSpeed;
        float pitch = -delta.y * orbitSpeed;

        Debug.Log("orbit " + yaw + " " + pitch);
        targetCamera.transform.RotateAround(target.position, Vector3.up, yaw);
        targetCamera.transform.RotateAround(target.position, targetCamera.transform.right, pitch);
    }

    private void Zoom(float scroll)
    {
        if (!target) return;

        distance -= scroll * zoomSpeed * Time.deltaTime;
        distance = Mathf.Clamp(distance, minDistance, maxDistance);

        Vector3 dir = (targetCamera.transform.position - target.position).normalized;
        targetCamera.transform.position = target.position + dir * distance;
    }

    private void Pan(Vector2 delta)
    {
        if (!target) return;

        Vector3 right = targetCamera.transform.right * -delta.x * panSpeed * Time.deltaTime;
        Vector3 up = targetCamera.transform.up * -delta.y * panSpeed * Time.deltaTime;

        target.position += right + up;
        targetCamera.transform.position += right + up;
    }
}
