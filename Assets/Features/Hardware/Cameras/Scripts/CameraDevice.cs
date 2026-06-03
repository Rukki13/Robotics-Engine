using TruOS.Features;
using UnityEngine;

public class CameraDevice : RobotDevice
{
    public ICameraDriver CameraDriver { get { return (ICameraDriver)Driver; } }

    [ExportFunction("Capture")]
    public ImageRgb Capture()
    {
        return CameraDriver.Capture();
    }
}

public class ImageRgb
{

}

public class ImageRgbD : ImageRgb
{

}

public interface ICameraDriver
{

    public ImageRgb Capture();
}