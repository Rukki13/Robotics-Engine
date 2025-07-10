using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectDetectionDevice : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

}


public struct ObjectDetectionResult {
    public string objectClass;
}

public interface IObjectDetection : IDriver {
    public ObjectDetectionResult[] Detect();





}
