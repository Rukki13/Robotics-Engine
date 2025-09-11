using UnityEngine;

public class PortalViz : MonoBehaviour
{
    [Header("Values")]
    [Range(-1f, 1f)]
    public float xAxisTravel;
    [Range(-1f, 1f)]
    public float yAxisTravel;

    [Header("References")]
    public Transform axis;
    public Transform RobotBaseplate;

    private void Start()
    {
        xAxisTravel = axis.localPosition.x;
        yAxisTravel = RobotBaseplate.localPosition.y;
    }

    private void Update()
    {
        axis.localPosition = new Vector3(xAxisTravel, axis.localPosition.y, axis.localPosition.z);
        RobotBaseplate.localPosition = new Vector3(RobotBaseplate.localPosition.x, yAxisTravel, RobotBaseplate.localPosition.z);
    }
}
