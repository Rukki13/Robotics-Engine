using System.Collections;
using UnityEngine;

public class NeuraTester : MonoBehaviour
{
    public float pollTime = 1.0f;
    public float waitTime = 1.0f;
    public RobotViz maira;

    void Start()
    {
        StartCoroutine(timedUpdates());
    }

    IEnumerator timedUpdates()
    {
        while (true)
        {
            yield return new WaitForSeconds(pollTime + waitTime);

            float[] angles = new float[5];
            for (int i = 0; i < 5; i++) {
                angles[i] = Random.Range(-180.0f, 180.0f);
            }

            maira.UpdateAngles(angles, pollTime);
        }
    }
}
