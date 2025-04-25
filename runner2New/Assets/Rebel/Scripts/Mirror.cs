using UnityEngine;

public class Mirror : MonoBehaviour
{
    public Transform handR, handL;
    public Transform tcpR, tcpL;

    public Vector3 rotationOffset;

    private void Update()
    {
        tcpR.position = new Vector3(handL.position.x, handL.position.y, -handL.position.z);
        tcpL.position = new Vector3(handR.position.x, handR.position.y, -handR.position.z);

        tcpR.rotation = handL.rotation * Quaternion.Euler(rotationOffset);
        tcpL.rotation = handR.rotation * Quaternion.Euler(rotationOffset);
    }
}
