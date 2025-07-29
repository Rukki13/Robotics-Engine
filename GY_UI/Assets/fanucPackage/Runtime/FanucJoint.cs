using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FanucJoint : MonoBehaviour
{

    public float angle;
    public float offset;
    public Vector3 axis;
    
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        transform.localRotation = Quaternion.AngleAxis(angle + offset, axis);
    }
}
