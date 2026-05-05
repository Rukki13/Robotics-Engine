using TruOS.Shared;
using UnityEngine;

public class CameraDevice : RobotDevice
{
   public ICameraDriver cameraDriver { get { return (ICameraDriver)driver; } }




    [ExportFunction("Capture")]
    public ImageRgb Capture() {
        return cameraDriver.Capture();
    }




}




public class ImageRgb {
    
}


public class ImageRgbD : ImageRgb {

}


public interface ICameraDriver : IDriver {

    public ImageRgb Capture();


}



