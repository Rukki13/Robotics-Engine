using UnityEngine;
using UnityEngine.EventSystems;

public class OrbitCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 5f;
    public float xSpeed = 120f;
    public float ySpeed = 120f;
    public float yMinLimit = -20f;
    public float yMaxLimit = 80f;

    float x = 0f, y = 0f;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        x = angles.y;
        y = angles.x;
    }

    void LateUpdate()
    {
        if ((Input.touchCount == 1 && !IsTouchOverUI()) || (Input.GetMouseButton(0) ))
        {
            Vector2 delta = Input.touchCount == 1 ? Input.touches[0].deltaPosition : new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
            x += delta.x * xSpeed * Time.deltaTime;
            y -= delta.y * ySpeed * Time.deltaTime;
            y = Mathf.Clamp(y, yMinLimit, yMaxLimit);
        }

        Quaternion rotation = Quaternion.Euler(y, x, 0);
        Vector3 negDistance = new Vector3(0, 0, -distance);
        transform.position = rotation * negDistance + target.position;
        transform.rotation = rotation;
    }

    bool IsTouchOverUI()
    {
        return true;
        if (Input.touchCount > 0)
            return EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
        return false;
    }
    
}
