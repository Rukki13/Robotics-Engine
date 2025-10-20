using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectDetectionDevice : RobotDevice
{
   //public Transformation

}


public struct ObjectDetectionResult {
    public string objectClass;
}

public interface IObjectDetection : IDriver {
    public ObjectDetectionResult[] Detect();





}
