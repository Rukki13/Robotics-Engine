using UnityEngine;

public class RobotViz : MonoBehaviour
{
    [System.Serializable]
    public struct Axis
    {
        public int axis;
        public Transform transform;
    }

    public string Robot;

    [Header("Values")]
    [Range(-180f, 180f)]
    public float[] robotAxisAngles;

    [Header("References")]
    public Axis[] RobotAxes;

    private void Start()
    {
        for (int i = 0; i < RobotAxes.Length; i++)
        {
            Axis axis = RobotAxes[i];
            Vector3 angle = axis.transform.localEulerAngles;
            robotAxisAngles[i] = angle[axis.axis];
        }
    }

    private void Update()
    {
        for (int i = 0; i < RobotAxes.Length; i++)
        {
            Axis axis = RobotAxes[i];
            float angle = robotAxisAngles[i];
            Quaternion rotation;
            switch (axis.axis)
            {
                case 0:
                    rotation = Quaternion.Euler(angle, 0f, 0f);
                    break;
                case 1:
                    rotation = Quaternion.Euler(0f, angle, 0f);
                    break;
                case 2:
                    rotation = Quaternion.Euler(0f, 0f, angle);
                    break;
                default:
                    rotation = Quaternion.identity;
                    break;
            }
            axis.transform.localRotation = rotation;
        }
    }
}
