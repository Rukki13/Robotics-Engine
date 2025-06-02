using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LinearAxisDevice : RobotDevice
{

    public ILinearAxisDriver linearAxisDriver { get {  return driver as ILinearAxisDriver; } }


    [ExportFunction("Goto")]
    public void MoveTo(float pos)
    {

        linearAxisDriver.GotoPosition(pos);
    }


}

public interface ILinearAxisDriver
{
    void GotoPosition(float bla);
}
