using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class DashboardOrbit : MonoBehaviour
{
    public Transform target;
    public float maxAngle = 5f;
    public float distance = -3f;
    public float smoothSpeed = 5f;
    private Quaternion initialRotation;

    void Start()
    {
        initialRotation = transform.rotation;
    }

    void Update()
    {
        Vector2 mousePos = new Vector2(Input.mousePosition.x / Screen.width, Input.mousePosition.y / Screen.height);
        mousePos = (mousePos - new Vector2(0.5f, 0.5f)) * 2f;

        transform.position = target.position;
        Quaternion targetRotation = initialRotation * Quaternion.Euler(-mousePos.y * maxAngle, mousePos.x * maxAngle, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * smoothSpeed);
        transform.Translate(Vector3.back * distance);
    }
}
