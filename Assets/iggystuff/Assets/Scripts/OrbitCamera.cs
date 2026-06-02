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
    [SerializeField] private Vector3 _offset;

    float x = 0f, y = 0f;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        x = angles.y;
        y = angles.x;
    }

    void LateUpdate()
    {

        if (target == null)
        {
            var root = FindFirstObjectByType<RobotConrigurationRoot>();
            if (root != null)
                target = root.transform;
            else
                return;
        }

        if ((Input.touchCount == 1 && !IsTouchOverUI()) || (Input.GetMouseButton(0) && !EventSystem.current.IsPointerOverGameObject()))
        {
            Vector2 delta = Input.touchCount == 1 ? Input.touches[0].deltaPosition : new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
            x += delta.x * xSpeed * Time.deltaTime;
            y -= delta.y * ySpeed * Time.deltaTime;
            y = Mathf.Clamp(y, yMinLimit, yMaxLimit);
        }

        Quaternion rotation = Quaternion.Euler(y, x, 0);
        Vector3 negDistance = new(0, 0, -distance);
        transform.position = rotation * negDistance + target.position + _offset;
        transform.rotation = rotation;
    }

    bool IsTouchOverUI()
    {
        if (Input.touchCount > 0)
            return EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
        return false;
    }

}
