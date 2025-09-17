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
    [SerializeField]
    private float[] robotAxisAngles;
    private float[] lastRobotAxisAngles;

    [Header("References")]
    [SerializeField]
    private Axis[] RobotAxes;

    private float lerpTime;

    private void Start()
    {
        robotAxisAngles = new float[RobotAxes.Length];
        lastRobotAxisAngles = new float[RobotAxes.Length];
        
        for (int i = 0; i < RobotAxes.Length; i++)
        {
            Axis axis = RobotAxes[i];
            Vector3 angle = axis.transform.localEulerAngles;
            robotAxisAngles[i] = angle[axis.axis];
            lastRobotAxisAngles[i] = robotAxisAngles[i];
        }
    }

    private float t;
    private void Update()
    {
        t += Time.deltaTime;
        for (int i = 0; i < RobotAxes.Length; i++)
        {
            Axis axis = RobotAxes[i];
            float angle = Mathf.Lerp(lastRobotAxisAngles[i], robotAxisAngles[i], lerpTime == 0.0f ? 1 : t / lerpTime);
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

    public void UpdateAngles(float[] angles, float lerpTime = 0.0f)
    {
        t = 0;
        this.lerpTime = lerpTime;
        lastRobotAxisAngles = robotAxisAngles;
        robotAxisAngles = angles;
    }
}
